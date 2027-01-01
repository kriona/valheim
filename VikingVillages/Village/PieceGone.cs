using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Writes to the log, in test or debug mode, each of a village's noted pieces going and why - taken away with a
	/// player's hammer, fallen for lack of support, worn down, broken by a hit or taken away by the mod - with its
	/// support and its height above the ground (see PieceGonePatches). Only what this client does is seen - a piece it
	/// owns going, and one its player takes away with the hammer - and any other is noted as not seen once it's found
	/// missing (see VillageRecords.ReportMissing)
	/// </summary>
	internal static class PieceGone
	{
		/// <summary>
		/// Why a piece goes
		/// </summary>
		internal enum Reason
		{
			Hammer,
			OthersHammer,
			Support,
			Wear,
			Hit,
			Mod
		}

		/// <summary>
		/// Whether the player on this client is taking a piece away with the hammer right now
		/// </summary>
		internal static bool Hammering;

		/// <summary>
		/// The session whose request to take a piece away is being answered right now, or 0 outside of it
		/// </summary>
		internal static long RemovedBy;

		/// <summary>
		/// The piece breaking or being taken away right now, or none, with why, how it's said, and its support before the
		/// game clears it
		/// </summary>
		private static ZDOID breaking = ZDOID.None;
		private static Reason breakingReason;
		private static string breakingWhy;
		private static float breakingSupport;

		/// <summary>
		/// The noted pieces seen going, by prefab and where they were noted (see VillageRecords.MissingKey)
		/// </summary>
		private static readonly HashSet<(int, Vector3Int)> seen = new HashSet<(int, Vector3Int)>();

		/// <summary>
		/// Sums up the pieces of a burst past the first handful
		/// </summary>
		private static readonly PieceGoneBurst burst = new PieceGoneBurst();

		/// <summary>
		/// Whether pieces going are written to the log
		/// </summary>
		internal static bool Logging
		{
			get
			{
				return(TestLog.On || Player.m_debugMode);
			}
		}

		/// <summary>
		/// Picks why a piece the game breaks or takes away goes
		/// </summary>
		/// <param name="removing">Whether it was asked to be taken away, rather than broken</param>
		/// <param name="hammering">Whether the player on this client is taking it away with the hammer</param>
		/// <param name="elsewhere">Whether another client asked - always for its player's hammer, since the mod takes a
		/// piece over before taking it away</param>
		/// <param name="hit">Whether a hit broke it</param>
		/// <param name="support">Its support</param>
		/// <param name="least">The least support it stands with</param>
		/// <returns>Why it goes</returns>
		internal static Reason Pick(bool removing, bool hammering, bool elsewhere, bool hit, float support, float least)
		{
			if (removing)
			{
				return(hammering ? Reason.Hammer : (elsewhere ? Reason.OthersHammer : Reason.Mod));
			}
			if (hit)
			{
				return(Reason.Hit);
			}
			return((support < least) ? Reason.Support : Reason.Wear);
		}

		/// <summary>
		/// Keeps why a piece breaks or is taken away, for when its ZDO is destroyed (see Destroying)
		/// </summary>
		/// <param name="wear">The piece, before the game clears its health and support</param>
		/// <param name="hit">The hit that broke it, or null</param>
		internal static void Breaking(WearNTear wear, HitData hit)
		{
			ZDO zdo = ((wear.m_nview != null) ? wear.m_nview.GetZDO() : null);
			bool boat = (zdo != null && BoatLog.IsBoat(zdo));
			if (zdo == null || (!boat && !MayBeNoted(zdo)))
			{
				return;
			}
			breaking = zdo.m_uid;
			breakingSupport = wear.m_support;
			// A boat floats, so its support never brings it down
			breakingReason = Pick(RemovedBy != 0L, Hammering, RemovedBy != ZDOMan.GetSessionID(), hit != null, (boat ? float.MaxValue : wear.m_support), wear.GetMinSupport());
			breakingWhy = Describe(breakingReason, hit);
		}

		/// <summary>
		/// Forgets the piece that was breaking
		/// </summary>
		internal static void Broken()
		{
			breaking = ZDOID.None;
		}

		/// <summary>
		/// Writes a piece the player on this client takes away with the hammer while another client owns it
		/// </summary>
		/// <param name="wear">The piece</param>
		internal static void Asking(WearNTear wear)
		{
			ZDO zdo = ((wear.m_nview != null) ? wear.m_nview.GetZDO() : null);
			if (zdo == null || zdo.IsOwner() || !MayBeNoted(zdo))
			{
				return;
			}
			Report(zdo, Reason.Hammer, Describe(Reason.Hammer, null), zdo.GetFloat(ZDOVars.s_support, wear.GetMaxSupport()));
		}

		/// <summary>
		/// Writes a village's piece, or a boat of the vikings' (see BoatLog.Gone), whose ZDO this client is destroying - one
		/// the game isn't breaking is taken away by the mod, or by another
		/// </summary>
		/// <param name="zdo">The ZDO</param>
		internal static void Destroying(ZDO zdo)
		{
			if (zdo == null || !zdo.IsOwner())
			{
				return;
			}
			if (BoatLog.IsBoat(zdo))
			{
				bool broken = (zdo.m_uid == breaking);
				BoatLog.Gone(zdo, !broken || breakingReason == Reason.Mod, (broken ? breakingWhy : Describe(Reason.Mod, null)));
				return;
			}
			if (!MayBeNoted(zdo))
			{
				return;
			}
			if (zdo.m_uid == breaking)
			{
				Report(zdo, breakingReason, breakingWhy, breakingSupport);
				return;
			}
			Report(zdo, Reason.Mod, null, zdo.GetFloat(ZDOVars.s_support, -1f));
		}

		/// <summary>
		/// Writes the pieces summed up once their burst is over. Call it every frame
		/// </summary>
		internal static void Update()
		{
			if (burst.Due(Time.time))
			{
				WriteSum();
			}
		}

		/// <summary>
		/// Writes the pieces summed up so far, if any
		/// </summary>
		internal static void WriteSum()
		{
			string sum = burst.Take();
			if (sum != null)
			{
				Plugin.Log.LogInfo("Piece gone: " + sum);
			}
		}

		/// <summary>
		/// Checks whether a noted piece found missing was seen going
		/// </summary>
		/// <param name="record">The piece</param>
		/// <returns>True when it was</returns>
		internal static bool Seen(PieceRecord record)
		{
			return(seen.Contains(VillageRecords.MissingKey(record)));
		}

		/// <summary>
		/// Forgets that a noted piece was seen going, as it's built back
		/// </summary>
		/// <param name="record">The piece</param>
		internal static void BuiltBack(PieceRecord record)
		{
			seen.Remove(VillageRecords.MissingKey(record));
		}

		/// <summary>
		/// Writes what's summed up and forgets the pieces and boats seen going in the world being left
		/// </summary>
		internal static void Forget()
		{
			WriteSum();
			BoatLog.Forget();
			seen.Clear();
		}

		/// <summary>
		/// Checks whether a ZDO could be a village's noted piece - a building piece no player built
		/// </summary>
		/// <param name="zdo">The ZDO</param>
		/// <returns>True when it could</returns>
		private static bool MayBeNoted(ZDO zdo)
		{
			return((VillageRecords.WoodCost(zdo.GetPrefab()) >= 0 || DvergrPiecesLink.SkinOf(zdo) != 0) && zdo.GetLong(ZDOVars.s_creator, 0L) == 0L);
		}

		/// <summary>
		/// Writes a piece going when it's one of a village's noted pieces, or sums it up when many go at once, counting it
		/// by prefab and by why
		/// </summary>
		/// <param name="zdo">The piece's ZDO</param>
		/// <param name="reason">Why it goes</param>
		/// <param name="why">How that's said, or null for one taken away by the mod, to say what in it did</param>
		/// <param name="support">Its support before it went, or below 0 when it isn't known</param>
		private static void Report(ZDO zdo, Reason reason, string why, float support)
		{
			int prefab = zdo.GetPrefab();
			Vector3 position = zdo.GetPosition();
			if (!VillageRecords.FindNoted(prefab, position, out Village village, out PieceRecord record))
			{
				return;
			}
			seen.Add(VillageRecords.MissingKey(record));
			GameObject asset = ZNetScene.instance.GetPrefab(prefab);
			why = why ?? Describe(reason, null);
			TestLog.Count("Noted pieces gone", asset.name);
			TestLog.Count("Noted pieces gone, by why", reason.ToString());
			if (burst.Note(asset.name, why, Time.time))
			{
				Plugin.Log.LogInfo("Piece gone: the " + asset.name + " at " + Coords.Of(position, "F1") + " of the village at " + Coords.Of(village.Farm) + " " + why + " - " + Standing(asset, position, support));
			}
		}

		/// <summary>
		/// Says why a piece goes, for the log
		/// </summary>
		/// <param name="reason">Why</param>
		/// <param name="hit">The hit that broke it, or null</param>
		/// <returns>The words, following the piece</returns>
		private static string Describe(Reason reason, HitData hit)
		{
			switch (reason)
			{
				case Reason.Hammer:
					return("taken away with the hammer of " + TestLog.Label(Player.m_localPlayer));
				case Reason.OthersHammer:
					return("taken away with the hammer of " + PlayerOf(RemovedBy));
				case Reason.Support:
					return("fell for lack of support");
				case Reason.Wear:
					return("wore down");
				case Reason.Hit:
					Character attacker = hit.GetAttacker();
					return("broken by a hit from " + ((attacker != null) ? TestLog.Label(attacker) : "nothing known") + " (" + hit.m_hitType + ")");
				default:
					return("taken away by " + Caller());
			}
		}

		/// <summary>
		/// Describes how a piece stood, for the log - its support, its height above the ground, whether a fire is under
		/// the terrain the way the game checks it (see Fireplace.CheckUnderTerrain), and the fire nearest a station that
		/// needs one, like a cauldron
		/// </summary>
		/// <param name="asset">The piece's prefab</param>
		/// <param name="position">Where it stood</param>
		/// <param name="support">Its support, or below 0 when it isn't known</param>
		/// <returns>The description</returns>
		private static string Standing(GameObject asset, Vector3 position, float support)
		{
			string text = "support " + ((support >= 0f) ? support.ToString("F1") : "never worked out") + ", at least " + asset.GetComponent<WearNTear>().GetMinSupport().ToString("F1") + " needed";
			if (Heightmap.GetHeight(position, out float ground))
			{
				text += ", " + (position.y - ground).ToString("F2") + "m above the ground";
				Fireplace fire = asset.GetComponent<Fireplace>();
				if (fire != null)
				{
					text += ((ground > position.y + fire.m_checkTerrainOffset) ? ", under the terrain" : ", not under the terrain");
				}
			}
			CraftingStation station = asset.GetComponent<CraftingStation>();
			if (station != null && station.m_craftRequireFire)
			{
				text += (FireSafety.NearestFire(position, out Fireplace nearest, out float _) ? ", the nearest fire the " + Utils.GetPrefabName(nearest.gameObject) + " at " + Coords.Of(nearest.transform.position, "F1") : ", no fire loaded");
			}
			return(text);
		}

		/// <summary>
		/// Names the player on a client, for the log
		/// </summary>
		/// <param name="session">The client's session</param>
		/// <returns>The player's name, or "another player" when it isn't known</returns>
		private static string PlayerOf(long session)
		{
			foreach (ZNet.PlayerInfo info in ZNet.instance.GetPlayerList())
			{
				if (info.m_characterID.UserID == session)
				{
					return(info.m_name);
				}
			}
			return("another player");
		}

		/// <summary>
		/// Finds what's taking a piece away - the nearest method on the call stack outside the game, Harmony and this class
		/// </summary>
		/// <returns>The method, like "VillageBeds.Swap", or "the game" when there's none</returns>
		private static string Caller()
		{
			Assembly game = typeof(WearNTear).Assembly;
			Assembly harmony = typeof(Harmony).Assembly;
			foreach (System.Diagnostics.StackFrame frame in new System.Diagnostics.StackTrace(false).GetFrames())
			{
				MethodBase method = frame.GetMethod();
				System.Type type = ((method != null) ? method.DeclaringType : null);
				// A patched method runs as one Harmony made, which has no type
				if (type == null || type.Assembly == game || type.Assembly == harmony || type.Assembly == typeof(object).Assembly || type == typeof(PieceGone) || type == typeof(PieceGonePatch) || type == typeof(PieceGoneBreakPatch))
				{
					continue;
				}
				return(type.Name + "." + method.Name);
			}
			return("the game");
		}
	}
}
