using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Where a viking stands to use something - on floor that joins the floor of the house the thing is in, so it never
	/// uses it from outside or from a corner it can't get to, clear of every fire's flames and with the thing in its
	/// reach. Each caller says what kind of thing it is, which decides the spots tried and their order (see
	/// StandCandidates), and every spot is put to the same tests (see RankStand)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The kinds of things a viking stands somewhere to use, by the spots tried for them - a cooking station or
		/// cauldron, a crafting station worked at from its front, a chest, or anything else that's part of a building,
		/// like a smelter, fermenter, beehive, fire or light
		/// </summary>
		private enum StandKind
		{
			Cook,
			Station,
			Chest,
			Thing
		}

		/// <summary>
		/// What a look for the spot to use a thing from found, kept for every viking (see FindStand)
		/// </summary>
		private class StandLook
		{
			/// <summary>
			/// When it was looked for, by Time.time, and where the thing stood
			/// </summary>
			public float LookedAt;
			public Vector3 At;

			/// <summary>
			/// Whether any spot tried had floor, and how good the spot found is
			/// </summary>
			public bool AnyFloor;
			public StandRules.Rank Rank;

			/// <summary>
			/// Whether there's a spot to walk to - one that passed the tests, or else the one its kind falls back on (see
			/// FallBackStand) - where it is and how near it a viking walks, in meters
			/// </summary>
			public bool Found;
			public Vector3 Spot;
			public float Within;

			/// <summary>
			/// Whether a walk to the spot failed, so the next viking has it looked for again
			/// </summary>
			public bool WalkFailed;

			/// <summary>
			/// For a crafting station, the spots found so far that vikings work at it from side by side, Spot the first of
			/// them, none when no spot tried passed the tests - and which of those StandRules.StationSpots lists is tried
			/// next once they're all taken (see FindNextStationSpot)
			/// </summary>
			public readonly List<Vector3> Spots = new List<Vector3>();
			public int Next;
		}

		/// <summary>
		/// The spots found to use things from (see KeyOf)
		/// </summary>
		private static readonly Dictionary<(ZDOID Id, StandKind Kind, Vector3Int Opening), StandLook> standLooks = new Dictionary<(ZDOID Id, StandKind Kind, Vector3Int Opening), StandLook>();

		/// <summary>
		/// The things whose missing good spot has been written to the log this session (see LogNoGoodStand)
		/// </summary>
		private static readonly HashSet<(ZDOID Id, StandKind Kind, Vector3Int Opening)> standsLogged = new HashSet<(ZDOID Id, StandKind Kind, Vector3Int Opening)>();

		/// <summary>
		/// How far a thing moves before the spot to use it from is looked for again, in meters, as a cart's chest does
		/// </summary>
		private const float StandMoved = 0.5f;

		/// <summary>
		/// How far above or below a spot tried its floor can lie, in meters - more for one out from a fire, whose ground
		/// can slope away from it
		/// </summary>
		private const float StandRise = 0.5f;
		private const float StandFireRise = 1f;

		/// <summary>
		/// Points on a house's floor every spot in the house has to have a way from, and when they were found, by
		/// Time.time (see HouseFloorPoints)
		/// </summary>
		private class HouseFloor
		{
			public float FoundAt;
			public List<Vector3> Points;
		}

		/// <summary>
		/// The points on each house's floor, by the house's middle
		/// </summary>
		private static readonly Dictionary<Vector3, HouseFloor> houseFloors = new Dictionary<Vector3, HouseFloor>();

		/// <summary>
		/// How long the points on a house's floor are kept, and how long a house where none were found is left before
		/// they're looked for again, in seconds
		/// </summary>
		private const float HouseFloorLife = 300f;
		private const float NoHouseFloorLife = 30f;

		/// <summary>
		/// How many of the points on its house's floor a spot is searched for a way from, the nearest first
		/// </summary>
		private const int HouseFloorTries = 8;

		/// <summary>
		/// How far across and along a house its floor is sampled, from -1 to 1 (see FloorSampleLocal), how far above its
		/// floor's height the samples start and how far from there the navmesh is looked for, in meters
		/// </summary>
		private static readonly float[] HouseFloorSteps = { -0.75f, -0.25f, 0.25f, 0.75f };
		private const float HouseFloorLook = 1f;
		private const float HouseFloorSnap = 1.5f;

		/// <summary>
		/// The corners of the last path searched for from a spot (see OnHouseFloorPatch)
		/// </summary>
		private static readonly List<Vector3> standPath = new List<Vector3>();

		/// <summary>
		/// The seat the viking last walked to and where it walks for it, kept while it does (see SeatFloor)
		/// </summary>
		private Chair seatFloorOf;
		private Vector3 seatFloor;

		/// <summary>
		/// Works out what the spot found to use a thing from is kept under - its ZDO and kind, and where on it it's used,
		/// to half a meter, so the ore, fuel and output openings of one smelter each keep their own spot
		/// </summary>
		/// <param name="view">The thing's networked object</param>
		/// <param name="kind">What kind of thing it is</param>
		/// <param name="at">Where on it it's used, which only a Thing has more than one of</param>
		/// <returns>The key</returns>
		private static (ZDOID Id, StandKind Kind, Vector3Int Opening) KeyOf(ZNetView view, StandKind kind, Vector3 at)
		{
			Vector3Int opening = ((kind == StandKind.Thing) ? Vector3Int.RoundToInt(view.transform.InverseTransformPoint(at) * 2f) : Vector3Int.zero);
			return((view.GetZDO().m_uid, kind, opening));
		}

		/// <summary>
		/// Finds the spot to use a thing from, kept for all the vikings and looked for again only once in a while (see
		/// StandRules.LooksAgain), since a walk asks for it every update
		/// </summary>
		/// <param name="view">The thing's networked object</param>
		/// <param name="thing">The thing, for the reach to it</param>
		/// <param name="kind">What kind of thing it is</param>
		/// <param name="at">Where on it a viking uses it, like a smelter's opening, or where it stands</param>
		/// <param name="reach">How near it a fire's flames can be for it to stand over the fire, and how near a viking
		/// walks to it with no spot found, in meters</param>
		/// <param name="past">Cooking stations the viking reaches past, or null (see Reaches)</param>
		/// <returns>What was found, or null for a thing no longer in the world</returns>
		private StandLook FindStand(ZNetView view, GameObject thing, StandKind kind, Vector3 at, float reach, List<CookingStation> past = null)
		{
			if (view == null || !view.IsValid())
			{
				return(null);
			}
			(ZDOID Id, StandKind Kind, Vector3Int Opening) key = KeyOf(view, kind, at);
			if (standLooks.TryGetValue(key, out StandLook known) && !StandRules.LooksAgain(Time.time - known.LookedAt, known.Rank, known.AnyFloor, known.WalkFailed || Vector3.Distance(known.At, at) > StandMoved))
			{
				return(known);
			}
			long start = PerfLog.Start();
			StandLook look = LookForStand(key, thing, at, reach, past);
			standLooks[key] = look;
			PerfLog.End(PerfLog.LifeGroup, "stand spots", start);
			return(look);
		}

		/// <summary>
		/// Finds where the viking stands to cook at a cooking station or cauldron
		/// </summary>
		/// <param name="view">The station's networked object</param>
		/// <param name="reach">How near a fire's flames can be for the station to stand over the fire, in meters</param>
		/// <param name="past">The cook's other stations, which it reaches past, or null</param>
		/// <param name="spot">Set to where it stands</param>
		/// <param name="within">Set to how near the spot it walks, in meters</param>
		private void CookStand(ZNetView view, float reach, List<CookingStation> past, out Vector3 spot, out float within)
		{
			StandLook look = FindStand(view, view.gameObject, StandKind.Cook, view.transform.position, reach, past);
			spot = ((look != null) ? look.Spot : view.transform.position);
			within = ((look != null) ? look.Within : reach);
		}

		/// <summary>
		/// Finds the spot to use a piece in one of the village's houses from
		/// </summary>
		/// <param name="thing">The thing</param>
		/// <param name="at">Where on it it's used</param>
		/// <returns>What was found, or null for something outdoors, which is walked to from whichever side a viking comes,
		/// something lying about or growing, or a piece with no spot found</returns>
		private StandLook ThingStand(GameObject thing, Vector3 at)
		{
			Piece piece = thing.GetComponentInParent<Piece>();
			if (piece == null)
			{
				return(null);
			}
			StandLook look = FindStand(piece.m_nview, thing, StandKind.Thing, at, 0f);
			return((look != null && look.Found) ? look : null);
		}

		/// <summary>
		/// Has the next viking to use a chest, cooking station or crafting station look for the spot to use it from again,
		/// after a walk to the spot failed
		/// </summary>
		/// <param name="view">Its networked object</param>
		/// <param name="kind">What kind of thing it is</param>
		private static void NoteStandFailed(ZNetView view, StandKind kind)
		{
			if (view != null && view.IsValid() && standLooks.TryGetValue(KeyOf(view, kind, view.transform.position), out StandLook look))
			{
				look.WalkFailed = true;
			}
		}

		/// <summary>
		/// Gets the spot a viking last found to use a chest from, for a guest of the village walking to the chest, which
		/// looks for none itself
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="stand">Set to the spot, or where the chest stands when there's none</param>
		/// <returns>False when no viking found one where the chest stands now</returns>
		internal static bool KnownChestStand(Container chest, out Vector3 stand)
		{
			stand = chest.transform.position;
			if (chest.m_nview == null || !chest.m_nview.IsValid() || !standLooks.TryGetValue(KeyOf(chest.m_nview, StandKind.Chest, stand), out StandLook look) || look.Rank == StandRules.Rank.None || Vector3.Distance(look.At, stand) > StandMoved)
			{
				return(false);
			}
			stand = look.Spot;
			return(true);
		}

		/// <summary>
		/// Looks for the spot to use a thing from - the first good one of those tried, or else the best of them, or else
		/// the one its kind falls back on (see FallBackStand), counting how good it is
		/// </summary>
		/// <param name="key">What it's kept under (see KeyOf)</param>
		/// <param name="thing">The thing</param>
		/// <param name="at">Where on it it's used, or where it stands</param>
		/// <param name="reach">How near a fire's flames can be for it to stand over the fire, in meters</param>
		/// <param name="past">Cooking stations the viking reaches past, or null</param>
		/// <returns>What it found</returns>
		private StandLook LookForStand((ZDOID Id, StandKind Kind, Vector3Int Opening) key, GameObject thing, Vector3 at, float reach, List<CookingStation> past)
		{
			StandLook look = new StandLook { LookedAt = Time.time, At = at, Spot = at, Within = reach };
			VillagePaths.House house = new VillagePaths.House();
			bool hasHouse = (village != null && village.HouseAround(at, 0f, out house));
			if (key.Kind == StandKind.Thing && !hasHouse)
			{
				look.AnyFloor = true;
				return(look);
			}
			List<string> misses = ((TestLog.On || Player.m_debugMode) ? new List<string>() : null);
			bool overFire = StandsOverFire(thing, key.Kind, at, reach, out Vector3 middle, out float flames);
			List<Vector3> tried = new List<Vector3>();
			List<float> floors = new List<float>();
			int candidates = 0;
			foreach (Vector3 candidate in StandCandidates(thing, key.Kind, at, overFire, middle, flames, floors))
			{
				candidates++;
				if (!StandFloor(candidate, (overFire ? StandFireRise : StandRise), out Vector3 spot))
				{
					misses?.Add(Coords.Of(candidate, "F1") + " no floor");
					continue;
				}
				look.AnyFloor = true;
				if (tried.Exists((Vector3 other) => Vector3.Distance(other, spot) < StandRules.SameSpot))
				{
					continue;
				}
				tried.Add(spot);
				StandRules.Rank rank = RankStand(spot, thing, key.Kind, at, past, hasHouse, house, look.Rank, misses);
				if (rank > look.Rank)
				{
					look.Rank = rank;
					look.Found = true;
					look.Spot = spot;
					look.Within = ArriveReach;
				}
				if (rank == StandRules.Rank.Good)
				{
					break;
				}
			}
			if (look.Rank == StandRules.Rank.None && key.Kind != StandKind.Station && (!overFire || key.Kind == StandKind.Thing))
			{
				LookLower(look, thing, key.Kind, past, hasHouse, house, floors, tried, misses);
			}
			if (look.Rank == StandRules.Rank.None)
			{
				FallBackStand(look, thing, key.Kind, overFire, middle, flames);
			}
			else if (key.Kind == StandKind.Station)
			{
				look.Spots.Add(look.Spot);
				// With no good spot, every one was tried only for a better one than the best before it, so any of them can
				// still be as good as the best
				look.Next = ((look.Rank == StandRules.Rank.Good) ? candidates : 0);
			}
			TestLog.Count("Spots to use things from, by how good", key.Kind + ", " + (look.AnyFloor ? StandName(look.Rank) : "no floor by it"));
			if (look.Rank != StandRules.Rank.Good && look.AnyFloor)
			{
				LogNoGoodStand(key, thing, look, misses);
			}
			// A spot at the station's end is level with it, give or take where the navmesh lies
			if (key.Kind == StandKind.Station && Vector3.Dot(look.Spot - at, thing.transform.forward) < -StandRules.Snap)
			{
				LogStationBack(key.Id, thing, look.Spot, misses);
			}
			return(look);
		}

		/// <summary>
		/// Looks for the spot to use a thing from on the floor under it, when no spot by the floors found nearest it
		/// passed the tests - as for a feast on a long table, whose top has its own navmesh that hides the floor from a
		/// look down through it. With no spot near the thing, those farther out are tried (see StandRules.RingFar), as for
		/// the feast at the end of a barracks' table by a gate whose open leaf fills the gap beside it. Only a spot that
		/// joins the floor of the thing's house, or outdoors the open ground, is taken, never one reached from outside the
		/// house
		/// </summary>
		/// <param name="look">What the look found, given the spot</param>
		/// <param name="thing">The thing</param>
		/// <param name="kind">What kind of thing it is</param>
		/// <param name="past">Cooking stations the viking reaches past, or null</param>
		/// <param name="hasHouse">Whether the thing is in one of the village's houses</param>
		/// <param name="house">The house</param>
		/// <param name="floors">The heights of the floors already tried</param>
		/// <param name="tried">The spots already tried, added to</param>
		/// <param name="misses">Given what's wrong with each spot, for the log, or null</param>
		private void LookLower(StandLook look, GameObject thing, StandKind kind, List<CookingStation> past, bool hasHouse, VillagePaths.House house, List<float> floors, List<Vector3> tried, List<string> misses)
		{
			List<float> lower = StandRules.LowerFloors(look.At.y, ChestStandDrops, floors, StandRise);
			LookAround(look, thing, kind, past, hasHouse, house, lower, StandRules.RingOut, tried, misses);
			if (look.Rank == StandRules.Rank.None)
			{
				LookAround(look, thing, kind, past, hasHouse, house, lower, StandRules.RingFar, tried, misses);
			}
		}

		/// <summary>
		/// Tries the spots around a thing at one distance on the floors under it, up to the first good one (see LookLower)
		/// </summary>
		/// <param name="look">What the look found, given the best spot</param>
		/// <param name="thing">The thing</param>
		/// <param name="kind">What kind of thing it is</param>
		/// <param name="past">Cooking stations the viking reaches past, or null</param>
		/// <param name="hasHouse">Whether the thing is in one of the village's houses</param>
		/// <param name="house">The house</param>
		/// <param name="lower">The heights its floor is looked for at (see StandRules.LowerFloors)</param>
		/// <param name="distance">How far out from the thing the spots are, in meters</param>
		/// <param name="tried">The spots already tried, added to</param>
		/// <param name="misses">Given what's wrong with each spot, for the log, or null</param>
		private void LookAround(StandLook look, GameObject thing, StandKind kind, List<CookingStation> past, bool hasHouse, VillagePaths.House house, List<float> lower, float distance, List<Vector3> tried, List<string> misses)
		{
			Vector3 forward = Flat(thing.transform.forward);
			foreach (float floor in lower)
			{
				foreach (Vector3 candidate in StandRules.RingSpots(look.At, forward, floor, distance))
				{
					if (!StandFloor(candidate, StandRise, out Vector3 spot))
					{
						misses?.Add(Coords.Of(candidate, "F1") + " no floor");
						continue;
					}
					if (!StandFitsChest(spot.y, look.At.y) || tried.Exists((Vector3 other) => Vector3.Distance(other, spot) < StandRules.SameSpot))
					{
						continue;
					}
					tried.Add(spot);
					StandRules.Rank best = ((look.Rank > StandRules.Rank.LeavesHouse) ? look.Rank : StandRules.Rank.LeavesHouse);
					StandRules.Rank rank = RankStand(spot, thing, kind, look.At, past, hasHouse, house, best, misses);
					if (rank <= best)
					{
						continue;
					}
					look.AnyFloor = true;
					look.Rank = rank;
					look.Found = true;
					look.Spot = spot;
					look.Within = ArriveReach;
					if (rank == StandRules.Rank.Good)
					{
						return;
					}
				}
			}
		}

		/// <summary>
		/// Finds the floor at a spot tried to use a thing from
		/// </summary>
		/// <param name="candidate">The spot tried</param>
		/// <param name="rise">How far above or below it its floor can lie, in meters</param>
		/// <param name="spot">Set to the navmesh nearest it</param>
		/// <returns>False when it has no floor</returns>
		private static bool StandFloor(Vector3 candidate, float rise, out Vector3 spot)
		{
			return(NavmeshPoints.FindValidPoint(out spot, candidate, StandRules.Snap + rise, Pathfinding.AgentType.Humanoid) && StandRules.OnFloor(candidate, spot, rise));
		}

		/// <summary>
		/// Finds one more spot to work at a crafting station from, once every one found so far is taken - carrying on
		/// through the spots around it from where the last look stopped, for one as good as the first that leaves room
		/// for the vikings at the others (see StandRules.Clear). Each spot is tried once until the station's look is
		/// made again (see StandRules.LooksAgain), so a crowded station isn't searched around for every viking
		/// </summary>
		/// <param name="look">What was found for the station, given the spot</param>
		/// <param name="station">The station</param>
		/// <returns>False when there's no other</returns>
		private bool FindNextStationSpot(StandLook look, CraftingStation station)
		{
			if (look.Spots.Count == 0)
			{
				return(false);
			}
			List<Vector3> candidates = StandRules.StationSpots(look.At, Flat(station.transform.forward));
			if (look.Next >= candidates.Count)
			{
				return(false);
			}
			long start = PerfLog.Start();
			VillagePaths.House house = new VillagePaths.House();
			bool hasHouse = (village != null && village.HouseAround(look.At, 0f, out house));
			bool found = false;
			while (!found && look.Next < candidates.Count)
			{
				Vector3 candidate = candidates[look.Next];
				look.Next++;
				if (!StandFloor(candidate, StandRise, out Vector3 spot) || !StandRules.Clear(spot, look.Spots))
				{
					continue;
				}
				// RankStand gives None for a spot no better than the best it's told of, so it's told of one rank lower
				if (RankStand(spot, station.gameObject, StandKind.Station, look.At, null, hasHouse, house, look.Rank - 1, null) >= look.Rank)
				{
					look.Spots.Add(spot);
					found = true;
				}
			}
			PerfLog.End(PerfLog.LifeGroup, "stand spots: another by a station", start);
			return(found);
		}

		/// <summary>
		/// Checks whether a thing stands over a fire, or is one, so it's used from outside the fire's flames - a cooking
		/// station or cauldron that needs a fire (see FireSafety.FireUnder), or a fire whose flames burn
		/// </summary>
		/// <param name="thing">The thing</param>
		/// <param name="kind">What kind of thing it is</param>
		/// <param name="at">Where it stands</param>
		/// <param name="reach">How near the flames can be, in meters</param>
		/// <param name="middle">Set to the fire's middle</param>
		/// <param name="flames">Set to how far its flames reach from its middle, in meters</param>
		/// <returns>True when it does</returns>
		private static bool StandsOverFire(GameObject thing, StandKind kind, Vector3 at, float reach, out Vector3 middle, out float flames)
		{
			middle = at;
			flames = 0f;
			if (kind == StandKind.Cook)
			{
				CookingStation cooker = thing.GetComponent<CookingStation>();
				CraftingStation cauldron = thing.GetComponent<CraftingStation>();
				bool needsFire = ((cooker != null) ? cooker.m_requireFire : (cauldron == null || cauldron.m_craftRequireFire));
				return(needsFire && FireSafety.FireUnder(at, reach, out middle, out flames));
			}
			Fireplace fire = ((kind == StandKind.Thing) ? thing.GetComponent<Fireplace>() : null);
			if (fire == null)
			{
				return(false);
			}
			middle = fire.transform.position;
			flames = FireSafety.AreaReach(fire, EffectArea.Type.Burning);
			return(flames > 0f);
		}

		/// <summary>
		/// Lists the spots tried to use a thing from, best first, each worked out only once those before it have failed -
		/// for one over a fire, the sides of the fire from the thing's own around (see FireSafety.SpotSides). For a crafting
		/// station, its front, then its back, then its ends (see StandRules.StationSpots). For anything else, and a fire
		/// itself after its sides, the floor nearest it, on its own floor or under it, and then around it there (see
		/// StandRules.RingSpots)
		/// </summary>
		/// <param name="thing">The thing</param>
		/// <param name="kind">What kind of thing it is</param>
		/// <param name="at">Where on it it's used, or where it stands</param>
		/// <param name="overFire">Whether it stands over a fire</param>
		/// <param name="middle">The fire's middle</param>
		/// <param name="flames">How far the fire's flames reach from its middle, in meters</param>
		/// <param name="floors">Given the heights of the floors found nearest it, as they're found</param>
		/// <returns>The spots</returns>
		private IEnumerable<Vector3> StandCandidates(GameObject thing, StandKind kind, Vector3 at, bool overFire, Vector3 middle, float flames, List<float> floors)
		{
			if (overFire)
			{
				foreach (Vector3 side in FireSafety.SpotSides(FireSafety.StationSide(at, transform.position, middle)))
				{
					yield return FireSafety.SpotOn(side, at, middle, flames);
				}
				// A fire can hang or stand high above the floor, which none of its sides then has at its height
				if (kind != StandKind.Thing)
				{
					yield break;
				}
			}
			Vector3 forward = Flat(thing.transform.forward);
			if (kind == StandKind.Station)
			{
				foreach (Vector3 spot in StandRules.StationSpots(at, forward))
				{
					yield return spot;
				}
				yield break;
			}
			foreach (float drop in ChestStandDrops)
			{
				if (!NavmeshPoints.FindValidPoint(out Vector3 nearest, at + Vector3.down * drop, ChestStandSearch, Pathfinding.AgentType.Humanoid) || !StandFitsChest(nearest.y, at.y))
				{
					continue;
				}
				if (!floors.Exists((float floor) => Mathf.Abs(floor - nearest.y) < StandRise))
				{
					floors.Add(nearest.y);
				}
				yield return nearest;
			}
			foreach (float floor in floors)
			{
				foreach (Vector3 spot in StandRules.RingSpots(at, forward, floor))
				{
					yield return spot;
				}
			}
		}

		/// <summary>
		/// Works out how good a spot is to use a thing from (see StandRules.RankOf) - none at all in a fire's flames, past
		/// how near the thing has to be, with the thing out of the reach of the eyes the viking would have there (see
		/// ReachesFrom), or with no way to it. The cheapest tests come first, and the last ones are left out for a spot
		/// that couldn't be better than the best so far
		/// </summary>
		/// <param name="spot">The spot, on the navmesh</param>
		/// <param name="thing">The thing</param>
		/// <param name="kind">What kind of thing it is</param>
		/// <param name="at">Where on it it's used, or where it stands</param>
		/// <param name="past">Cooking stations the viking reaches past, or null</param>
		/// <param name="hasHouse">Whether the thing is in one of the village's houses</param>
		/// <param name="house">The house</param>
		/// <param name="best">How good the best spot so far is</param>
		/// <param name="misses">Given what's wrong with the spot, for the log, or null</param>
		/// <returns>How good it is, or None when it's no better than the best so far</returns>
		private StandRules.Rank RankStand(Vector3 spot, GameObject thing, StandKind kind, Vector3 at, List<CookingStation> past, bool hasHouse, VillagePaths.House house, StandRules.Rank best, List<string> misses)
		{
			if (FireSafety.ByFire(spot, 0f))
			{
				misses?.Add(Coords.Of(spot, "F1") + " in a fire's flames");
				return(StandRules.Rank.None);
			}
			CraftingStation station = ((kind == StandKind.Station) ? thing.GetComponent<CraftingStation>() : null);
			if ((station != null && Vector3.Distance(at, spot) >= station.m_useDistance) || (kind == StandKind.Chest && !WithinChestClose(Vector3.Distance(at, spot))))
			{
				misses?.Add(Coords.Of(spot, "F1") + " too far from it");
				return(StandRules.Rank.None);
			}
			bool clear = FireSafety.ClearOfFires(spot);
			bool inside = (!hasHouse || (Village.InHouse(house, spot, 0f) && !NavmeshRoofs.OnRoof(spot)));
			if (StandRules.RankOf((inside ? StandRules.Way.Inside : StandRules.Way.Outside), clear) <= best)
			{
				misses?.Add(Coords.Of(spot, "F1") + " no better, " + (inside ? "near a fire" : "outside the house"));
				return(StandRules.Rank.None);
			}
			if (!ReachesFrom(EyesAt(spot), thing, past, misses != null, out string miss))
			{
				misses?.Add(Coords.Of(spot, "F1") + " out of reach, " + miss);
				return(StandRules.Rank.None);
			}
			StandRules.Rank rank = StandRules.RankOf(WayToStand(spot, at, hasHouse, house, inside), clear);
			if (rank != StandRules.Rank.Good)
			{
				misses?.Add(Coords.Of(spot, "F1") + " " + StandName(rank));
			}
			return(rank);
		}

		/// <summary>
		/// Finds how a spot to use something from is reached - in a house, from the house's floor without leaving it, or
		/// else from the village's open ground, and outdoors from the open ground or the pen it's in. A thing outside the
		/// village, like a chest on a cart on the road, has no open ground to search for a way to, so its spots all count
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="at">Where the thing stands</param>
		/// <param name="hasHouse">Whether the thing is in one of the village's houses</param>
		/// <param name="house">The house</param>
		/// <param name="inside">Whether the spot is within the house, and not on its roof</param>
		/// <returns>How it's reached</returns>
		private StandRules.Way WayToStand(Vector3 spot, Vector3 at, bool hasHouse, VillagePaths.House house, bool inside)
		{
			if (village == null)
			{
				return(StandRules.Way.Inside);
			}
			if (hasHouse)
			{
				if (inside && OnHouseFloorPatch(house, spot))
				{
					return(StandRules.Way.Inside);
				}
				return(PathSearch.WayOrOpen(spot, village.RallyPoint()) ? StandRules.Way.Outside : StandRules.Way.None);
			}
			if (!village.Contains(at) || PathSearch.WayOrOpen(spot, village.RallyPoint()) || VikingDoors.InRoom(spot))
			{
				return(StandRules.Way.Inside);
			}
			return(StandRules.Way.None);
		}

		/// <summary>
		/// Checks whether a spot in a house joins its floor - a whole path to it from one of the points on the floor (see
		/// HouseFloorPoints), the nearest first, that never leaves the house
		/// </summary>
		/// <param name="house">The house</param>
		/// <param name="spot">The spot</param>
		/// <returns>True when it does</returns>
		private static bool OnHouseFloorPatch(VillagePaths.House house, Vector3 spot)
		{
			List<Vector3> points = HouseFloorPoints(house);
			points.Sort((Vector3 a, Vector3 b) => Vector3.Distance(a, spot).CompareTo(Vector3.Distance(b, spot)));
			for (int i = 0; i < points.Count && i < HouseFloorTries; i++)
			{
				if (WayInHouse(house, spot, points[i]))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether there's a whole path between two spots in a house that never leaves it
		/// </summary>
		/// <param name="house">The house</param>
		/// <param name="from">The first spot</param>
		/// <param name="to">The other spot</param>
		/// <returns>True when there is</returns>
		private static bool WayInHouse(VillagePaths.House house, Vector3 from, Vector3 to)
		{
			return(PathSearch.ShortWay(from, to, standPath) && standPath.TrueForAll((Vector3 corner) => Village.InHouse(house, corner, 0f)));
		}

		/// <summary>
		/// Gets points on a house's floor that every spot in the house worth standing at has a way from - just inside
		/// each of its doors, for each room behind one (see VikingDoors.RoomPoints), and in a house with no door on its
		/// ground floor, like a city Cookhouse open at the front, a point on the patch of floor most of that floor lies on
		/// (see StandRules.LargestPatch)
		/// </summary>
		/// <param name="house">The house</param>
		/// <returns>The points, in no order</returns>
		private static List<Vector3> HouseFloorPoints(VillagePaths.House house)
		{
			if (houseFloors.TryGetValue(house.Center, out HouseFloor known) && Time.time - known.FoundAt < ((known.Points.Count > 0) ? HouseFloorLife : NoHouseFloorLife))
			{
				return(known.Points);
			}
			long start = PerfLog.Start();
			List<Vector3> points = VikingDoors.RoomPoints(house);
			List<Vector3> doors = Village.Doors(house);
			if (points.Count == 0 || !Village.HasDownstairsDoor(house, doors))
			{
				List<Vector3> samples = HouseFloorSamples(house, Village.FloorHeight(house, doors));
				int largest = StandRules.LargestPatch(samples.Count, (int first, int other) => WayInHouse(house, samples[other], samples[first]));
				if (largest >= 0)
				{
					points.Add(samples[largest]);
				}
			}
			houseFloors[house.Center] = new HouseFloor { FoundAt = Time.time, Points = points };
			PerfLog.End(PerfLog.LifeGroup, "stand spots: a house's floor", start);
			return(points);
		}

		/// <summary>
		/// Samples a house's ground floor evenly across it - the navmesh by each sample that's in the house, on that floor
		/// (see OnHouseFloor), under a roof and not on one
		/// </summary>
		/// <param name="house">The house</param>
		/// <param name="floor">The floor's height (see Village.FloorHeight)</param>
		/// <returns>The samples on the floor</returns>
		private static List<Vector3> HouseFloorSamples(VillagePaths.House house, float floor)
		{
			List<Vector3> samples = new List<Vector3>();
			Vector2 half = Village.HouseHalf(house);
			foreach (float across in HouseFloorSteps)
			{
				foreach (float along in HouseFloorSteps)
				{
					Vector3 point = VillageBarrels.HouseWorld(house, FloorSampleLocal(half, across, along));
					point.y = floor + HouseFloorLook;
					if (NavmeshPoints.FindValidPoint(out Vector3 valid, point, HouseFloorSnap, Pathfinding.AgentType.Humanoid) && Village.InHouse(house, valid, 0f) && OnHouseFloor(valid.y, floor) && !NavmeshRoofs.OnRoof(valid) && Indoors(valid, false))
					{
						samples.Add(valid);
					}
				}
			}
			return(samples);
		}

		/// <summary>
		/// Sets where a viking walks to use a thing when no spot tried passed the tests - out from the fire it stands over
		/// (see FireSafety.CookSpot), the floor nearest an oven or cauldron with no fire, the front or back of a crafting
		/// station (see StationSpot), or the floor nearest a chest that's in its room or in sight of it (see
		/// FindChestStand). A chest with none is walked to itself, as is anything else
		/// </summary>
		/// <param name="look">What the look found, given the spot</param>
		/// <param name="thing">The thing</param>
		/// <param name="kind">What kind of thing it is</param>
		/// <param name="overFire">Whether it stands over a fire</param>
		/// <param name="middle">The fire's middle</param>
		/// <param name="flames">How far the fire's flames reach from its middle, in meters</param>
		private void FallBackStand(StandLook look, GameObject thing, StandKind kind, bool overFire, Vector3 middle, float flames)
		{
			if (kind == StandKind.Station)
			{
				look.Found = true;
				look.Spot = StationSpot(thing.transform);
				look.Within = ArriveReach;
			}
			else if (kind == StandKind.Chest)
			{
				look.Found = FindChestStand(look.At, out look.Spot, out Vector3 _);
			}
			else if (kind == StandKind.Cook && overFire)
			{
				look.Found = true;
				look.Spot = FireSafety.CookSpot(look.At, transform.position, middle, flames);
				look.Within = StandRules.Snap;
			}
			else if (kind == StandKind.Cook && NavmeshPoints.FindValidPoint(out Vector3 nearest, look.At, look.Within, Pathfinding.AgentType.Humanoid) && Mathf.Abs(nearest.y - look.At.y) <= StandRise)
			{
				look.Found = true;
				look.Spot = nearest;
				look.Within = ArriveReach;
			}
		}

		/// <summary>
		/// Checks whether a spot beside a bed or other furniture joins the floor of the house the furniture is in, or
		/// outdoors the open ground (see WayToStand), timed for the test log's PerfLog
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="piece">Where the furniture stands</param>
		/// <returns>True when it does</returns>
		private bool JoinsFloorOf(Vector3 spot, Vector3 piece)
		{
			long start = PerfLog.Start();
			VillagePaths.House house = new VillagePaths.House();
			bool hasHouse = (village != null && village.HouseAround(piece, 0f, out house));
			bool inside = (!hasHouse || (Village.InHouse(house, spot, 0f) && !NavmeshRoofs.OnRoof(spot)));
			bool joins = (inside && WayToStand(spot, piece, hasHouse, house, inside) == StandRules.Way.Inside);
			PerfLog.End(PerfLog.LifeGroup, "stand spots: beside furniture", start);
			return(joins);
		}

		/// <summary>
		/// Finds where the viking walks to sit on a seat - in one of the village's houses, the floor beside the seat (see
		/// FloorBeside), so it isn't sat on from past the wall it stands against. Anywhere else, or with no floor beside it
		/// that joins the house's, it walks to the seat itself. Kept for the seat, since a walk asks for it every update
		/// </summary>
		/// <param name="seat">The seat</param>
		/// <returns>Where it walks to</returns>
		private Vector3 SeatFloor(Chair seat)
		{
			if (seat == seatFloorOf)
			{
				return(seatFloor);
			}
			seatFloorOf = seat;
			seatFloor = seat.m_attachPoint.position;
			ZNetView view = seat.GetComponentInParent<ZNetView>();
			if (view != null && village != null && village.InHouse(seatFloor, 0f) && FloorBeside(view, out Vector3 beside, out int _) && JoinsFloorOf(beside, view.transform.position))
			{
				seatFloor = beside;
			}
			return(seatFloor);
		}

		/// <summary>
		/// Names how good a spot to use something from is, for the log and the totals
		/// </summary>
		/// <param name="rank">How good it is</param>
		/// <returns>The words, like "near a fire's flames"</returns>
		private static string StandName(StandRules.Rank rank)
		{
			switch (rank)
			{
				case StandRules.Rank.Good:
					return("good");
				case StandRules.Rank.ByFire:
					return("near a fire's flames");
				case StandRules.Rank.LeavesHouse:
					return("reached only from outside its house");
			}
			return("no way to it");
		}

		/// <summary>
		/// Writes to the log, in a test run or debug mode, a thing with no good spot to use it from - where the vikings
		/// walk to use it instead and what was wrong with each spot tried - the first time this session
		/// </summary>
		/// <param name="key">What it's kept under (see KeyOf)</param>
		/// <param name="thing">The thing</param>
		/// <param name="look">What the look found</param>
		/// <param name="misses">What was wrong with each spot tried, or null when it isn't noted</param>
		private void LogNoGoodStand((ZDOID Id, StandKind Kind, Vector3Int Opening) key, GameObject thing, StandLook look, List<string> misses)
		{
			if (misses == null || !standsLogged.Add(key))
			{
				return;
			}
			string walks = (look.Found ? "walks to " + Coords.Of(look.Spot, "F1") + ", " + ((look.Rank == StandRules.Rank.None) ? "which passed none of the tests" : StandName(look.Rank)) : "walks to the thing itself");
			Plugin.Log.LogInfo("Stand: " + TestLog.Name(humanoid, "F1") + " (" + LogJobName() + ") finds no good spot to use the " + Utils.GetPrefabName(thing) + " at " + Coords.Of(look.At, "F1") + " from, so it " + walks + " - tried " + string.Join("; ", misses));
		}
	}
}
