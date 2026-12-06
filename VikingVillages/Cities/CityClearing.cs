using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Clears a city's ground before it's built - what the world grew on it, but for what grew past its banks' least
	/// reach where the ground hardly moves (see CityPlan.KeepsGrowth), the wild creatures on it, every location
	/// reaching into it whole, like a fuling village or a tar pit, and every other building, spawner, chest, pickable and
	/// pool of tar on it, leaving whatever players built
	/// </summary>
	/// <remarks>
	/// A location's own parts that have no ZDO, like a tar pit's hollow or a ruin's stones, go with its proxy, and the
	/// ground it shaped goes back to the world's own
	/// </remarks>
	internal static class CityClearing
	{
		/// <summary>
		/// What a prefab is, for clearing it - kept, built (a building piece, spawner, chest, pickable, rock or a farm's
		/// generator), a pool of tar, or a location's proxy
		/// </summary>
		private enum Kind
		{
			Keep,
			Built,
			Tar,
			Proxy
		}

		/// <summary>
		/// A location reaching into a city's ground - where it stands, how far it reaches and its name
		/// </summary>
		private struct Footprint
		{
			public Vector3 Center;
			public float Radius;
			public string Name;
		}

		/// <summary>
		/// How far past a city's ground a location can stand and still reach into it, in meters - farther than the widest
		/// location reaches
		/// </summary>
		private const float LocationReach = 64f;

		/// <summary>
		/// What each prefab is, by its name's hash, and how far a pool of tar reaches from its middle
		/// </summary>
		private static readonly Dictionary<int, KeyValuePair<Kind, float>> kinds = new Dictionary<int, KeyValuePair<Kind, float>>();

		/// <summary>
		/// Clears a city's ground, writing to the log what was cleared
		/// </summary>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="plan">The city's plan</param>
		/// <param name="level">The height the city's ground is leveled to</param>
		public static void Clear(Vector3 anchor, CityPlan plan, float level)
		{
			HashSet<int> wilds = VillagePaths.WildPrefabs();
			float reach = Mathf.Max(plan.Site.Max.x - plan.Site.Min.x, plan.Site.Max.y - plan.Site.Min.y) * 0.75f;
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(anchor, reach + LocationReach, zdos);
			List<Footprint> locations = ClearLocations(anchor, plan, zdos);
			int grown = 0;
			int built = 0;
			int tar = 0;
			foreach (ZDO zdo in zdos)
			{
				if (!zdo.IsValid())
				{
					continue;
				}
				int prefab = zdo.GetPrefab();
				Vector3 position = zdo.GetPosition();
				Vector2 local = new Vector2(position.x - anchor.x, position.z - anchor.z);
				if (wilds.Contains(prefab))
				{
					if (plan.InSite(local) && !plan.KeepsGrowth(local, WorldGenerator.instance.GetHeight(position.x, position.z) - level))
					{
						Remove(zdo);
						grown++;
					}
					continue;
				}
				KeyValuePair<Kind, float> kind = KindOf(prefab);
				if (kind.Key == Kind.Keep || kind.Key == Kind.Proxy || zdo.GetLong(ZDOVars.s_creator, 0L) != 0L || zdo.GetString(Livestock.KindKey).Length > 0)
				{
					continue;
				}
				if (!plan.Reaches(local, kind.Value) && !locations.Exists((Footprint location) => Utils.DistanceXZ(location.Center, position) <= location.Radius))
				{
					continue;
				}
				Remove(zdo);
				if (kind.Key == Kind.Tar)
				{
					tar++;
				}
				else
				{
					built++;
				}
			}
			int creatures = VillagePaths.ClearCreatures(anchor, reach);
			Plugin.Log.LogInfo("City: cleared " + grown + " trees, rocks and plants, " + built + " pieces, spawners and chests, " + tar + " pools of tar and " + creatures + " creatures from the city's ground at " + anchor.ToString("F0"));
			if (locations.Count > 0)
			{
				Plugin.Log.LogInfo("City: took away the " + locations.Count + " locations reaching into the city's ground at " + anchor.ToString("F0") + ": " + string.Join(", ", locations.ConvertAll((Footprint location) => location.Name + " at " + location.Center.ToString("F0") + ", " + location.Radius.ToString("F0") + "m around")));
			}
		}

		/// <summary>
		/// Takes away the proxy of every location reaching into a city's ground, which takes its parts with no ZDO with it
		/// </summary>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="plan">The city's plan</param>
		/// <param name="zdos">The ZDOs around the city</param>
		/// <returns>The locations taken away, for their other parts to be cleared</returns>
		private static List<Footprint> ClearLocations(Vector3 anchor, CityPlan plan, List<ZDO> zdos)
		{
			List<Footprint> found = new List<Footprint>();
			foreach (ZDO zdo in zdos)
			{
				if (KindOf(zdo.GetPrefab()).Key != Kind.Proxy)
				{
					continue;
				}
				ZoneSystem.ZoneLocation location = ZoneSystem.instance.GetLocation(zdo.GetInt(ZDOVars.s_location));
				float radius = ((location != null) ? Mathf.Max(location.m_exteriorRadius, location.m_interiorRadius) : 0f);
				Vector3 position = zdo.GetPosition();
				if (!plan.Reaches(new Vector2(position.x - anchor.x, position.z - anchor.z), radius))
				{
					continue;
				}
				found.Add(new Footprint { Center = position, Radius = radius, Name = ((location != null) ? location.m_prefabName : "an unknown location") });
				Remove(zdo);
			}
			return(found);
		}

		/// <summary>
		/// Works out what a prefab is, for clearing it, the first time it's asked about - a character or an item lying
		/// about is kept, since the creatures are cleared on their own and loot is left where it lies
		/// </summary>
		/// <param name="prefab">The prefab's name hash</param>
		/// <returns>What it is, and for a pool of tar how far it reaches from its middle, in meters</returns>
		private static KeyValuePair<Kind, float> KindOf(int prefab)
		{
			if (kinds.TryGetValue(prefab, out KeyValuePair<Kind, float> known))
			{
				return(known);
			}
			KeyValuePair<Kind, float> kind = new KeyValuePair<Kind, float>(Kind.Keep, 0f);
			GameObject made = ZNetScene.instance.GetPrefab(prefab);
			GameObject proxy = ZoneSystem.instance.m_locationProxyPrefab;
			LiquidVolume liquid = ((made != null) ? made.GetComponentInChildren<LiquidVolume>() : null);
			bool kept = (made == null || made.GetComponent<Character>() != null || made.GetComponent<ItemDrop>() != null || CityAnchor.IsAnchor(prefab) || CityAnchor.IsLayout(prefab));
			if (kept)
			{
				kinds[prefab] = kind;
				return(kind);
			}
			if (proxy != null && prefab == proxy.name.GetStableHashCode())
			{
				kind = new KeyValuePair<Kind, float>(Kind.Proxy, 0f);
			}
			else if (liquid != null && liquid.m_liquidType == LiquidType.Tar)
			{
				kind = new KeyValuePair<Kind, float>(Kind.Tar, liquid.m_width * liquid.m_scale / 2f);
			}
			else if (IsBuilt(made) || prefab == VillagePaths.GeneratorPrefab.GetStableHashCode())
			{
				kind = new KeyValuePair<Kind, float>(Kind.Built, 0f);
			}
			kinds[prefab] = kind;
			return(kind);
		}

		/// <summary>
		/// Checks whether a prefab is something a location puts up - a building piece, a spawner, a chest, something
		/// picked or a rock or other thing that's broken
		/// </summary>
		/// <param name="prefab">The prefab</param>
		/// <returns>True when it is</returns>
		private static bool IsBuilt(GameObject prefab)
		{
			return(prefab.GetComponent<WearNTear>() != null || prefab.GetComponent<CreatureSpawner>() != null || prefab.GetComponent<SpawnArea>() != null || prefab.GetComponent<Container>() != null || prefab.GetComponent<Pickable>() != null || prefab.GetComponent<Destructible>() != null || prefab.GetComponent<MineRock>() != null || prefab.GetComponent<MineRock5>() != null);
		}

		/// <summary>
		/// Takes away an object, loaded or not
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		private static void Remove(ZDO zdo)
		{
			ZNetView view = ZNetScene.instance.FindInstance(zdo);
			if (view != null)
			{
				view.ClaimOwnership();
				ZNetScene.instance.Destroy(view.gameObject);
			}
			else
			{
				zdo.SetOwner(ZDOMan.GetSessionID());
				ZDOMan.instance.DestroyZDO(zdo);
			}
		}
	}
}
