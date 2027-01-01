using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The damage a boat has taken since it was last whole, by what did it
	/// </summary>
	internal class BoatHits
	{
		/// <summary>
		/// The boat's health before the last of it, and when the first came, in seconds
		/// </summary>
		public float Before;
		private float since;

		/// <summary>
		/// How many times each thing hurt the boat and how much health it took, in the order they first did
		/// </summary>
		private readonly List<string> sources = new List<string>();
		private readonly Dictionary<string, (int Times, float Damage)> taken = new Dictionary<string, (int, float)>();

		/// <summary>
		/// Notes some damage, starting over when the boat was whole before it
		/// </summary>
		/// <param name="source">What did it</param>
		/// <param name="damage">How much health it takes</param>
		/// <param name="before">The boat's health before it</param>
		/// <param name="whole">The boat's health when whole</param>
		/// <param name="now">The time, in seconds</param>
		public void Add(string source, float damage, float before, float whole, float now)
		{
			if (sources.Count == 0 || before >= whole)
			{
				sources.Clear();
				taken.Clear();
				since = now;
			}
			Before = before;
			if (!taken.TryGetValue(source, out (int Times, float Damage) sum))
			{
				sources.Add(source);
			}
			taken[source] = (sum.Times + 1, sum.Damage + damage);
		}

		/// <summary>
		/// Sums the damage up, for the log
		/// </summary>
		/// <param name="now">The time, in seconds</param>
		/// <returns>The words, like "40 from lying upside down in 2 hits, over 12s"</returns>
		public string Describe(float now)
		{
			List<string> parts = sources.ConvertAll((string source) => taken[source].Damage.ToString("F0") + " from " + source + " in " + taken[source].Times + ((taken[source].Times == 1) ? " hit" : " hits"));
			return(string.Join(", ", parts) + ", over " + (now - since).ToString("F0") + "s");
		}
	}

	/// <summary>
	/// Writes to the log, in test or debug mode, what becomes of the villages' own boats - one being destroyed or taken
	/// out of the world, with where it lay, what did it and its health (see PieceGone, which tells why), and why a quest
	/// passes one over (see VillageQuests.OwnBoats). Only what this client does is seen, so one another player's game
	/// destroys isn't written here
	/// </summary>
	internal static class BoatLog
	{
		/// <summary>
		/// The prefabs of the kinds of boats vikings have, by hash
		/// </summary>
		private static HashSet<int> kinds;

		/// <summary>
		/// The damage each boat has taken since it was last whole
		/// </summary>
		private static readonly Dictionary<ZDOID, BoatHits> hits = new Dictionary<ZDOID, BoatHits>();

		/// <summary>
		/// What's been written of boats quests pass over - the boat, or the village's ZDO for one with no boat, and why
		/// </summary>
		private static readonly HashSet<(ZDOID, string)> written = new HashSet<(ZDOID, string)>();

		/// <summary>
		/// Checks whether a prefab is one of the kinds of boats vikings have
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <returns>True when it is</returns>
		internal static bool IsKind(int prefab)
		{
			if (kinds == null)
			{
				kinds = new HashSet<int>();
				foreach (string name in TravelTime.BoatPrefabNames())
				{
					kinds.Add(name.GetStableHashCode());
				}
			}
			return(kinds.Contains(prefab));
		}

		/// <summary>
		/// Checks whether a ZDO is a boat of the vikings' - of one of their kinds, that no player built
		/// </summary>
		/// <param name="zdo">The ZDO</param>
		/// <returns>True when it is</returns>
		internal static bool IsBoat(ZDO zdo)
		{
			return(IsKind(zdo.GetPrefab()) && zdo.GetLong(ZDOVars.s_creator, 0L) == 0L);
		}

		/// <summary>
		/// Notes damage about to be done to a boat of the vikings'
		/// </summary>
		/// <param name="wear">The boat</param>
		/// <param name="damage">How much</param>
		/// <param name="hit">The hit, or null for wear</param>
		internal static void Damaging(WearNTear wear, float damage, HitData hit)
		{
			ZDO zdo = ((wear.m_nview != null) ? wear.m_nview.GetZDO() : null);
			if (zdo == null || !IsBoat(zdo))
			{
				return;
			}
			float before = zdo.GetFloat(ZDOVars.s_health, wear.m_health);
			if (before <= 0f)
			{
				return;
			}
			if (!hits.TryGetValue(zdo.m_uid, out BoatHits taken))
			{
				taken = new BoatHits();
				hits[zdo.m_uid] = taken;
			}
			taken.Add(SourceOf(wear, hit), Mathf.Min(damage, before), before, wear.m_health, Time.time);
		}

		/// <summary>
		/// Names what hurts a boat - who dealt the hit, or what the game hurts it for (see Ship.UpdateUpsideDmg)
		/// </summary>
		/// <param name="wear">The boat</param>
		/// <param name="hit">The hit, or null for wear</param>
		/// <returns>The name</returns>
		private static string SourceOf(WearNTear wear, HitData hit)
		{
			if (hit == null)
			{
				return("wear");
			}
			Character attacker = hit.GetAttacker();
			if (attacker != null)
			{
				return(TestLog.Label(attacker));
			}
			return((wear.transform.up.y < 0f) ? "lying upside down" : "no one (" + hit.m_hitType + ")");
		}

		/// <summary>
		/// Writes a boat of the vikings' being destroyed or taken out of the world. One the mod takes out with its crew
		/// has its own line (see VikingBoat.Vanish and VikingBoat.Break)
		/// </summary>
		/// <param name="zdo">The boat's ZDO</param>
		/// <param name="byMod">Whether the mod or the game takes it away, rather than a hit, wear or a hammer</param>
		/// <param name="why">What did it, following the boat</param>
		internal static void Gone(ZDO zdo, bool byMod, string why)
		{
			bool known = hits.TryGetValue(zdo.m_uid, out BoatHits taken);
			hits.Remove(zdo.m_uid);
			string group = zdo.GetString(VikingBoat.GroupKey, "");
			if (byMod && group.Length > 0)
			{
				return;
			}
			TestLog.Count("Boats", "gone from the world");
			string health = (known ? "it had " + taken.Before.ToString("F0") + " of " + Whole(zdo).ToString("F0") + " health before the last damage, and had taken " + taken.Describe(Time.time) : HealthOf(zdo));
			Plugin.Log.LogWarning("Boat gone: " + Describe(zdo) + " " + why + " - " + health + ((group.Length > 0) ? ", sailed by " + group : ""));
		}

		/// <summary>
		/// Writes why a quest passes over a boat by a village, once for each boat and reason
		/// </summary>
		/// <param name="zdo">The boat's ZDO</param>
		/// <param name="why">Why, the same words each time for the same reason</param>
		internal static void PassedOver(ZDO zdo, string why)
		{
			if (written.Add((zdo.m_uid, why)))
			{
				TestLog.Count("Boats", "passed over by a quest");
				Plugin.Log.LogInfo("Boat: " + Describe(zdo) + " is passed over by a quest, as " + why + " - " + HealthOf(zdo));
			}
		}

		/// <summary>
		/// Writes that a village has no boat around for a quest, once for each village
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="reach">How far past its edge was looked, in meters</param>
		internal static void NoBoat(Village village, float reach)
		{
			if (written.Add((village.Zdo.m_uid, "")))
			{
				Plugin.Log.LogInfo("Boat: the village at " + Coords.Of(village.Farm) + " has no boat for a quest within " + reach.ToString("F0") + "m of its edge, loaded or not");
			}
		}

		/// <summary>
		/// Forgets the damage the boats took and what's been written, as a run starts or the world is left
		/// </summary>
		internal static void Forget()
		{
			hits.Clear();
			written.Clear();
		}

		/// <summary>
		/// Describes where a boat lies, for the log - by the loaded village nearest it, how deep the water is there, which
		/// way it faces, how far it leans, and its home
		/// </summary>
		/// <param name="zdo">The boat's ZDO</param>
		/// <returns>The description, like "the Karve at (1 2 30)"</returns>
		private static string Describe(ZDO zdo)
		{
			Vector3 at = zdo.GetPosition();
			GameObject asset = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(zdo.GetPrefab()) : null);
			string text = "the " + ((asset != null) ? asset.name : "boat") + " at " + Coords.Of(at, "F1");
			Village nearest = null;
			foreach (Village village in Village.Loaded())
			{
				if (nearest == null || village.DistanceOutside(at) < nearest.DistanceOutside(at))
				{
					nearest = village;
				}
			}
			if (nearest != null)
			{
				text += ", " + nearest.DistanceOutside(at).ToString("F0") + "m outside the village at " + Coords.Of(nearest.Farm);
			}
			if (ZoneSystem.instance != null)
			{
				text += ", over " + (ZoneSystem.instance.m_waterLevel - VillageShoreBoat.GroundHeight(at.x, at.z)).ToString("F1") + "m of water";
			}
			Quaternion rotation = zdo.GetRotation();
			text += ", facing " + rotation.eulerAngles.y.ToString("F0") + " degrees, leaning " + Vector3.Angle(rotation * Vector3.up, Vector3.up).ToString("F0");
			if (BoatHomes.HomeOf(zdo, out Vector3 home, out Vector3 _))
			{
				text += ", " + Utils.DistanceXZ(home, at).ToString("F0") + "m from its home at " + Coords.Of(home);
			}
			return(text + ",");
		}

		/// <summary>
		/// Says how much health a boat has, for the log
		/// </summary>
		/// <param name="zdo">The boat's ZDO</param>
		/// <returns>The words</returns>
		private static string HealthOf(ZDO zdo)
		{
			float whole = Whole(zdo);
			return("it has " + zdo.GetFloat(ZDOVars.s_health, whole).ToString("F0") + " of " + whole.ToString("F0") + " health");
		}

		/// <summary>
		/// Gets the health of a boat's kind when whole
		/// </summary>
		/// <param name="zdo">The boat's ZDO</param>
		/// <returns>The health, or 0 when it isn't known</returns>
		private static float Whole(ZDO zdo)
		{
			GameObject asset = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(zdo.GetPrefab()) : null);
			WearNTear wear = ((asset != null) ? asset.GetComponent<WearNTear>() : null);
			return((wear != null) ? wear.m_health : 0f);
		}
	}
}
