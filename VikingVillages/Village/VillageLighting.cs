using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The standing torches by a village's doors and along its paths - wood or iron torches its vikings keep fueled, and
	/// in the Mistlands wisp torches, which burn nothing. They stand only within the village's core, never along a path
	/// running out of it or at an outpost
	/// </summary>
	/// <remarks>
	/// The torches a village is generated with are worked out with its paths, on its ground with the paths marked, and
	/// put up once the ground has been reshaped, each one of the village's own pieces, which its vikings build back. A
	/// village of the Mistlands has those planned by VillageWisps. By a door or along a path with no light, like one to a
	/// house added for a player's bed, a viking adds them in every biome (see FindUnlitSpot)
	/// </remarks>
	internal static class VillageLighting
	{
		/// <summary>
		/// The standing wood torch, the standing iron torch, and resin, which both burn
		/// </summary>
		public const string WoodTorchPrefab = "piece_groundtorch_wood";
		public const string IronTorchPrefab = "piece_groundtorch";
		public const string ResinPrefab = "Resin";

		/// <summary>
		/// Every light a village keeps lit, or counts as lighting its paths - the standing torches, the wisp torch, and
		/// the game's other torches, sconce and braziers a player may have built in the village
		/// </summary>
		private static readonly string[] LightPrefabs = { WoodTorchPrefab, IronTorchPrefab, VillageWisps.TorchPrefab, "piece_groundtorch_green", "piece_groundtorch_blue", "piece_walltorch", "piece_brazierfloor01", "piece_brazierfloor02", "piece_brazierceiling01" };
		private static readonly HashSet<int> LightHashes = Hashes(LightPrefabs);

		/// <summary>
		/// The candles a village keeps lit, refilling them with resin though a player can't - like the lights, but lit
		/// indoors, so they never count as lighting its paths
		/// </summary>
		private static readonly string[] CandlePrefabs = { "Candle_resin" };
		private static readonly HashSet<int> CandleHashes = Hashes(CandlePrefabs);

		/// <summary>
		/// The standing torches, kept at the ground's height wherever a village has them (see SettleTorches)
		/// </summary>
		private static readonly string[] StandingTorchPrefabs = { WoodTorchPrefab, IronTorchPrefab, VillageWisps.TorchPrefab, "piece_groundtorch_green", "piece_groundtorch_blue" };
		private static readonly HashSet<int> StandingTorchHashes = Hashes(StandingTorchPrefabs);

		/// <summary>
		/// Checks whether a piece is a standing torch, which is kept at the ground's height wherever a village has it (see
		/// SettleTorches)
		/// </summary>
		/// <param name="prefab">The piece's prefab name</param>
		/// <returns>True when it is</returns>
		public static bool IsStandingTorch(string prefab)
		{
			return(StandingTorchHashes.Contains(prefab.GetStableHashCode()));
		}

		/// <summary>
		/// How far above or below the ground a standing torch can stand before it's moved onto it, and how far over and
		/// under its foot something holding it up is looked for, in meters
		/// </summary>
		private const float SettleTolerance = 0.05f;
		private const float RestReach = 0.3f;

		/// <summary>
		/// How far below where each standing torch stands its foot is, by prefab, worked out once (see FootDrop)
		/// </summary>
		private static readonly Dictionary<int, float> footDrops = new Dictionary<int, float>();

		/// <summary>
		/// Works out how far below where a standing torch stands its foot is - the bottom of its colliders. A torch stands
		/// above its foot, and the game sets that foot on the ground when a player places one (see
		/// Player.UpdatePlacementGhost), so a torch on the ground stands this far over it
		/// </summary>
		/// <param name="prefab">The torch's prefab</param>
		/// <returns>How far, in meters, or 0 for a piece with no colliders below where it stands</returns>
		internal static float FootDrop(GameObject prefab)
		{
			int hash = prefab.name.GetStableHashCode();
			if (footDrops.TryGetValue(hash, out float drop))
			{
				return(drop);
			}
			drop = 0f;
			float standing = prefab.transform.position.y;
			foreach (BoxCollider box in prefab.GetComponentsInChildren<BoxCollider>(true))
			{
				if (box.isTrigger)
				{
					continue;
				}
				for (int corner = 0; corner < 8; corner++)
				{
					Vector3 sign = new Vector3((((corner & 1) == 0) ? -0.5f : 0.5f), (((corner & 2) == 0) ? -0.5f : 0.5f), (((corner & 4) == 0) ? -0.5f : 0.5f));
					float y = box.transform.TransformPoint(box.center + Vector3.Scale(box.size, sign)).y;
					drop = Mathf.Max(drop, standing - y);
				}
			}
			footDrops[hash] = drop;
			return(drop);
		}

		/// <summary>
		/// Works out where a standing torch stands so its foot is on the ground (see FootDrop)
		/// </summary>
		/// <param name="prefabName">The torch's prefab</param>
		/// <param name="ground">The spot, on the ground</param>
		/// <returns>Where it stands</returns>
		internal static Vector3 OnGround(string prefabName, Vector3 ground)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(prefabName);
			return((prefab != null) ? ground + Vector3.up * FootDrop(prefab) : ground);
		}

		/// <summary>
		/// How far along a path runs from every light before it gets a torch, and how often along it that's looked at,
		/// in meters - the same as the wisp torches
		/// </summary>
		private const float PathGap = 10f;
		private const float PathStep = 2f;

		/// <summary>
		/// How much room a torch needs around it, how far from where it's wanted it's looked for, and the most the ground
		/// under it can rise and fall, in meters
		/// </summary>
		private const float TorchRoom = 0.5f;
		private const float TorchSearch = 2.5f;
		private const float TorchFlatness = 0.5f;

		/// <summary>
		/// Where a torch stands by a house's door - how far out from the wall and how far to the side of the doorway's
		/// middle, in meters, so it lights the way in without standing in it - and how far from the line a path runs
		/// along it stands at the least, so a path leaving the door to the side doesn't run through it
		/// </summary>
		private const float DoorOut = 1f;
		private const float DoorSide = 1.8f;
		private const float DoorPathRoom = 1.5f;

		/// <summary>
		/// How near a house's door a light has to stand for the door to count as lit, in meters - far enough to take in a
		/// torch on either side of it
		/// </summary>
		private const float DoorLitReach = 3f;

		/// <summary>
		/// How far from a house's walls a door can stand and still be its door, in meters - as far as its paths look
		/// </summary>
		private const float DoorReach = 3f;

		/// <summary>
		/// How far down from full a light burns before it's fueled, as a share of what it holds
		/// </summary>
		private const float FuelShare = 0.5f;

		/// <summary>
		/// For a torch added along a path - how far from the spot along the path's line its paint is looked for, and how
		/// far beside the paint the torch stands, the nearest and farthest, in meters
		/// </summary>
		private const float PaintSearch = 4f;
		private const float BesideMin = 1.5f;
		private const float BesideMax = 2.5f;

		/// <summary>
		/// How long a spot along a path that had no room for a torch is left before it's looked at again, how long a
		/// village's lights are kept before they're looked for again, and how long its spot for a new torch is, in
		/// seconds
		/// </summary>
		private const float NoRoomWait = 600f;
		private const float LightsInterval = 5f;
		private const float UnlitInterval = 30f;

		/// <summary>
		/// Each village's lights and when they were looked for, its spot for a new torch, or none, and when it was looked
		/// for, and the spots along its paths that had no room for one, until when, by its generator's ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<float, List<ZNetView>>> lights = new Dictionary<ZDOID, KeyValuePair<float, List<ZNetView>>>();
		private static readonly Dictionary<ZDOID, KeyValuePair<float, Vector3?>> unlit = new Dictionary<ZDOID, KeyValuePair<float, Vector3?>>();
		private static readonly Dictionary<long, float> noRoom = new Dictionary<long, float>();

		/// <summary>
		/// Gets the hashes of some prefabs
		/// </summary>
		/// <param name="names">The prefabs' names</param>
		/// <returns>Their hashes</returns>
		private static HashSet<int> Hashes(string[] names)
		{
			HashSet<int> hashes = new HashSet<int>();
			foreach (string name in names)
			{
				hashes.Add(name.GetStableHashCode());
			}
			return(hashes);
		}

		/// <summary>
		/// Gets the torch a village of a biome lights its doors and paths with - the standing iron torch in the Ashlands
		/// and the Deep North, the wisp torch in the Mistlands, and the standing wood torch everywhere else
		/// </summary>
		/// <param name="biome">The village's biome (see VillageCooking.GameBiomeAt)</param>
		/// <returns>The torch's prefab</returns>
		public static string TorchPrefab(Heightmap.Biome biome)
		{
			if (VillageWisps.GetsWisps(biome))
			{
				return(VillageWisps.TorchPrefab);
			}
			return((biome == Heightmap.Biome.AshLands || biome == Heightmap.Biome.DeepNorth) ? IronTorchPrefab : WoodTorchPrefab);
		}

		/// <summary>
		/// Works out where a village's torches go - along its paths wherever they run more than PathGap from every light
		/// within its core, on the open ground nearest each spot, kept apart from the next
		/// </summary>
		/// <param name="grid">The village's ground, with its paths marked</param>
		/// <param name="legs">The village's paths, each as its points</param>
		/// <param name="fire">Where the village's fire stands or goes</param>
		/// <param name="coreMiddle">The middle of the village's core, its houses less its outposts</param>
		/// <param name="coreRadius">How far from it the core reaches, in meters</param>
		/// <returns>Where they go</returns>
		public static List<Vector3> Find(VillagePaths.Grid grid, List<List<Vector3>> legs, Vector3 fire, Vector3 coreMiddle, float coreRadius)
		{
			return(Find(grid, legs, fire, coreMiddle, coreRadius, new List<Vector3>()));
		}

		/// <summary>
		/// Works out where a village's torches go along its paths (see Find), with some lit already, like the torches by
		/// its doors
		/// </summary>
		/// <param name="grid">The village's ground, with its paths marked</param>
		/// <param name="legs">The village's paths, each as its points</param>
		/// <param name="fire">Where the village's fire stands or goes</param>
		/// <param name="coreMiddle">The middle of the village's core, its houses less its outposts</param>
		/// <param name="coreRadius">How far from it the core reaches, in meters</param>
		/// <param name="lit">The torches already going up, which light the paths near them</param>
		/// <returns>Where they go</returns>
		public static List<Vector3> Find(VillagePaths.Grid grid, List<List<Vector3>> legs, Vector3 fire, Vector3 coreMiddle, float coreRadius, List<Vector3> lit)
		{
			return(Plan(legs, fire, coreMiddle, coreRadius, (Vector3 wanted) => OpenSpot(grid, wanted, TorchSearch), lit));
		}

		/// <summary>
		/// Finds the open ground for a torch nearest where it's wanted, within a search radius, keeping the ground around
		/// it clear of the next
		/// </summary>
		/// <param name="grid">The village's ground</param>
		/// <param name="wanted">Where it's wanted</param>
		/// <param name="search">How far from there it's looked for, in meters</param>
		/// <returns>The spot, or null when there's no room near</returns>
		private static Vector3? OpenSpot(VillagePaths.Grid grid, Vector3 wanted, float search)
		{
			if (!grid.FindOpenSpot(wanted, TorchRoom, 0f, search, TorchFlatness, out Vector3 spot, out float _))
			{
				return(null);
			}
			grid.Mark(new List<VillagePaths.Blocker> { new VillagePaths.Blocker { Center = spot, Radius = TorchRoom, Kind = VillagePaths.Kind.Avoid } });
			return(spot);
		}

		/// <summary>
		/// Works out where the torches by the doors of a village's houses go - one by each door of a house of its core
		/// that opens to the outside, beside the doorway rather than in front of it (see DoorSides), on whichever side has
		/// room for it right there, off the line its paths run along. The room is measured from the spot itself rather
		/// than the grid's open ground, which keeps a path's width from every wall and path. A door whose sides are both
		/// indoors, between two rooms, gets none, since the floor under them leaves no room
		/// </summary>
		/// <param name="grid">The village's ground, with its buildings and paths marked</param>
		/// <param name="core">The houses of the village's core whose doors get torches - not those built from blueprints,
		/// which have the lights they were designed with</param>
		/// <param name="blockers">The objects around the village, its doors among them</param>
		/// <param name="legs">The village's paths, each as its points</param>
		/// <returns>Where they go</returns>
		public static List<Vector3> FindAtDoors(VillagePaths.Grid grid, List<VillagePaths.House> core, List<VillagePaths.Blocker> blockers, List<List<Vector3>> legs)
		{
			List<Vector3> torches = new List<Vector3>();
			foreach (VillagePaths.Blocker blocker in blockers)
			{
				Door door = ((blocker.View != null) ? blocker.View.GetComponent<Door>() : null);
				if (door == null)
				{
					continue;
				}
				Vector3 at = VikingDoors.DoorwayMiddle(door);
				int house = core.FindIndex((VillagePaths.House each) => Utils.DistanceXZ(at, each.Center) <= each.HalfSize + DoorReach);
				if (house < 0)
				{
					continue;
				}
				foreach (Vector3 side in DoorSides(at, door.transform.forward, core[house].Center))
				{
					if (PathDistance(side, legs) < DoorPathRoom || !grid.HasRoomAt(side, TorchRoom, TorchFlatness, blockers, out float height))
					{
						continue;
					}
					Vector3 spot = new Vector3(side.x, height, side.z);
					grid.Mark(new List<VillagePaths.Blocker> { new VillagePaths.Blocker { Center = spot, Radius = TorchRoom, Kind = VillagePaths.Kind.Avoid } });
					torches.Add(spot);
					break;
				}
			}
			return(torches);
		}

		/// <summary>
		/// Measures how far a point is across the ground from the nearest line some paths run along
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="legs">The paths, each as its points</param>
		/// <returns>The distance, in meters, or float.MaxValue when there are no paths</returns>
		internal static float PathDistance(Vector3 point, List<List<Vector3>> legs)
		{
			Vector2 at = new Vector2(point.x, point.z);
			float nearest = float.MaxValue;
			foreach (List<Vector3> leg in legs)
			{
				for (int i = 0; i < leg.Count; i++)
				{
					Vector2 from = new Vector2(leg[i].x, leg[i].z);
					Vector2 to = ((i + 1 < leg.Count) ? new Vector2(leg[i + 1].x, leg[i + 1].z) : from);
					Vector2 line = to - from;
					float share = ((line.sqrMagnitude > 0.0001f) ? Mathf.Clamp01(Vector2.Dot(at - from, line) / line.sqrMagnitude) : 0f);
					nearest = Mathf.Min(nearest, Vector2.Distance(at, from + line * share));
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Works out the two spots a torch could stand by a door, outside the house - DoorOut out from the wall and
		/// DoorSide to either side of the doorway's middle, clear of the way in
		/// </summary>
		/// <param name="door">The middle of the door's doorway (see VikingDoors.DoorwayMiddle)</param>
		/// <param name="forward">Which way it faces, either way through it</param>
		/// <param name="house">The middle of the house it's a door of</param>
		/// <returns>The spots, on the door's height</returns>
		internal static Vector3[] DoorSides(Vector3 door, Vector3 forward, Vector3 house)
		{
			Vector3 outward = new Vector3(forward.x, 0f, forward.z);
			outward = ((outward.sqrMagnitude > 0.0001f) ? outward.normalized : Vector3.forward);
			Vector3 away = new Vector3(door.x - house.x, 0f, door.z - house.z);
			if (Vector3.Dot(outward, away) < 0f)
			{
				outward = -outward;
			}
			Vector3 along = new Vector3(-outward.z, 0f, outward.x);
			Vector3 front = door + outward * DoorOut;
			return(new[] { front + along * DoorSide, front - along * DoorSide });
		}

		/// <summary>
		/// Works out where a village's torches go along its paths (see Find), with what finds the spot for each
		/// </summary>
		/// <param name="legs">The village's paths, each as its points</param>
		/// <param name="fire">Where the village's fire stands or goes</param>
		/// <param name="coreMiddle">The middle of the village's core</param>
		/// <param name="coreRadius">How far from it the core reaches, in meters</param>
		/// <param name="spotFor">Finds the spot for a torch wanted at a point, keeping it clear of the next, or null when
		/// there's no room near it</param>
		/// <param name="already">Torches already going up, which light the paths near them, or null</param>
		/// <returns>Where they go, leaving out those already going up</returns>
		internal static List<Vector3> Plan(List<List<Vector3>> legs, Vector3 fire, Vector3 coreMiddle, float coreRadius, System.Func<Vector3, Vector3?> spotFor, List<Vector3> already = null)
		{
			List<Vector3> torches = new List<Vector3>();
			List<Vector3> lit = new List<Vector3> { fire };
			if (already != null)
			{
				lit.AddRange(already);
			}
			foreach (List<Vector3> leg in legs)
			{
				foreach (Vector3 point in VillageWisps.Along(leg, PathStep))
				{
					if (Utils.DistanceXZ(point, coreMiddle) > coreRadius || !VillageWisps.NeedsLight(point, lit, PathGap))
					{
						continue;
					}
					Vector3? spot = spotFor(point);
					if (spot.HasValue)
					{
						torches.Add(spot.Value);
						lit.Add(spot.Value);
					}
				}
			}
			return(torches);
		}

		/// <summary>
		/// Puts a village's torches up where they go, on the ground as it stands, and notes those within the village among
		/// its pieces, for its vikings to build back - the fields and pens leveled after them can change the ground under
		/// them, so they're settled onto it once it has settled (see SettleTorches)
		/// </summary>
		/// <param name="prefab">The torch</param>
		/// <param name="spots">Where they go</param>
		/// <param name="farm">Where the farm's generator stands</param>
		public static void Build(string prefab, List<Vector3> spots, Vector3 farm)
		{
			List<PieceRecord> placed = new List<PieceRecord>();
			foreach (Vector3 spot in spots)
			{
				Vector3 at = spot;
				at.y = ZoneSystem.instance.GetGroundHeight(spot);
				VillageWisps.Place(prefab, OnGround(prefab, at), placed);
			}
			Village village = Village.ForFarm(farm);
			if (village != null)
			{
				VillageRecords.Add(village, placed.FindAll((PieceRecord piece) => village.OwnsPiece(piece.Position)));
			}
			Plugin.Log.LogInfo("Put up " + placed.Count + " " + prefab + " by the doors and along the paths of the village at " + Coords.Of(farm));
		}

		/// <summary>
		/// Moves each of a village's own standing torches loaded in a settled zone so its foot is on the ground (see
		/// FootDrop) - up out of the ground when it's sunk into it, or down onto it when it's left floating with nothing
		/// under it (see SettleChange) - and
		/// notes it where it stands now among the village's pieces, so it's built back there. A torch standing on a floor
		/// or anything else solid stays where it is
		/// </summary>
		/// <param name="village">The village, whose generator this client owns</param>
		/// <returns>How many torches were moved</returns>
		public static int SettleTorches(Village village)
		{
			if (ZNetScene.instance == null || ZoneSystem.instance == null)
			{
				return(0);
			}
			List<ZNetView> torches = new List<ZNetView>();
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				ZDO zdo = instance.Key;
				if (StandingTorchHashes.Contains(zdo.GetPrefab()) && instance.Value != null && instance.Value.IsValid() && zdo.GetLong(ZDOVars.s_creator, 0L) == 0L && !CityPlayerHouse.IsPiece(zdo) && village.OwnsPiece(zdo.GetPosition()))
				{
					torches.Add(instance.Value);
				}
			}
			List<ZNetView> moved = new List<ZNetView>();
			foreach (ZNetView view in torches)
			{
				Vector3 from = view.transform.position;
				if (!VillageRespawn.ZoneSettled(from) || !ZoneSystem.instance.GetGroundHeight(from, out float ground))
				{
					continue;
				}
				GameObject torch = ZNetScene.instance.GetPrefab(view.GetZDO().GetPrefab());
				float foot = from.y - ((torch != null) ? FootDrop(torch) : 0f);
				float change = SettleChange(foot, ground, (foot > ground && RestsOnSomething(view, foot)));
				if (change == 0f)
				{
					continue;
				}
				view.ClaimOwnership();
				Vector3 to = from + new Vector3(0f, change, 0f);
				view.transform.position = to;
				view.GetZDO().SetPosition(to);
				WearNTear wear = view.GetComponent<WearNTear>();
				if (wear != null)
				{
					// It works out what holds it up again from where it stands now
					wear.m_colliders = null;
				}
				int prefab = view.GetZDO().GetPrefab();
				if (VillageRecords.Find(village, (PieceRecord record) => record.Prefab == prefab && Vector3.Distance(record.Position, from) <= VillageRecords.MatchReach).Count > 0)
				{
					VillageRecords.Swap(village, prefab, from, new PieceRecord { Prefab = prefab, Position = to, Rotation = view.transform.rotation, Wood = VillageRecords.WoodCost(prefab) });
				}
				moved.Add(view);
				Plugin.Log.LogInfo("Moved a " + Utils.GetPrefabName(view.gameObject) + " of the village at " + Coords.Of(village.Farm) + " " + ((change > 0f) ? "up out of" : "down onto") + " the ground by " + Mathf.Abs(change).ToString("F2") + "m, to " + Coords.Of(to, "F1"));
			}
			if (moved.Count > 0)
			{
				Physics.SyncTransforms();
				VillagePaths.SendMoved(moved);
			}
			return(moved.Count);
		}

		/// <summary>
		/// Works out how far a standing torch moves to sit at the ground - up by however far the ground has come up over
		/// its foot, or down onto the ground when it stands over it with nothing holding it up, and not at all within
		/// SettleTolerance of it
		/// </summary>
		/// <param name="standing">How high its foot stands</param>
		/// <param name="ground">How high the ground is under it</param>
		/// <param name="held">Whether something other than the ground holds it up where it stands, like a floor</param>
		/// <returns>How far it moves, up when above 0 and down when below, in meters</returns>
		internal static float SettleChange(float standing, float ground, bool held)
		{
			float change = ground - standing;
			if (Mathf.Abs(change) <= SettleTolerance || (change < 0f && held))
			{
				return(0f);
			}
			return(change);
		}

		/// <summary>
		/// Checks whether something solid other than the ground stands just under a standing torch's foot, holding it up -
		/// a floor, a rock or the like, within RestReach of its foot
		/// </summary>
		/// <param name="view">The torch</param>
		/// <param name="foot">How high its foot stands (see FootDrop)</param>
		/// <returns>True when something does</returns>
		private static bool RestsOnSomething(ZNetView view, float foot)
		{
			int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "vehicle");
			Vector3 from = new Vector3(view.transform.position.x, foot + RestReach, view.transform.position.z);
			foreach (RaycastHit hit in Physics.RaycastAll(from, Vector3.down, RestReach * 2f, mask, QueryTriggerInteraction.Ignore))
			{
				if (hit.collider != null && hit.collider.GetComponentInParent<ZNetView>() != view)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a point is in a village's core - one of its own, within the reach of its houses less its
		/// outposts
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		private static bool InCore(Village village, Vector3 point)
		{
			return(village.OwnsPiece(point) && Utils.DistanceXZ(point, village.CoreMiddle) <= village.CoreRadius);
		}

		/// <summary>
		/// Lists the loaded lights and candles in a village's core and on its dock, kept for LightsInterval seconds -
		/// leaving out a city's Player House's, which are the player's to keep lit (see CityPlayerHouse)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The lights</returns>
		public static List<ZNetView> Lights(Village village)
		{
			ZDOID id = village.Zdo.m_uid;
			if (lights.TryGetValue(id, out KeyValuePair<float, List<ZNetView>> kept) && Time.time - kept.Key < LightsInterval)
			{
				kept.Value.RemoveAll((ZNetView view) => view == null || !view.IsValid());
				return(kept.Value);
			}
			List<ZNetView> found = new List<ZNetView>();
			bool hasDock = VillageDocks.Read(village.Zdo, out VillageDocks.Plan dock);
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				int prefab = instance.Key.GetPrefab();
				if ((LightHashes.Contains(prefab) || CandleHashes.Contains(prefab)) && instance.Value != null && instance.Value.IsValid() && !CityPlayerHouse.IsPiece(instance.Key))
				{
					Vector3 at = instance.Key.GetPosition();
					if (InCore(village, at) || (hasDock && VillageDocks.OnDock(dock, at.x, at.z)))
					{
						found.Add(instance.Value);
					}
				}
			}
			lights[id] = new KeyValuePair<float, List<ZNetView>>(Time.time, found);
			return(found);
		}

		/// <summary>
		/// Gets the fuel a light burns
		/// </summary>
		/// <param name="light">The light</param>
		/// <returns>The fuel's prefab, or null for a light that burns none</returns>
		public static string FuelOf(Fireplace light)
		{
			return((light != null && !light.m_infiniteFuel && light.m_fuelItem != null) ? light.m_fuelItem.gameObject.name : null);
		}

		/// <summary>
		/// Works out how much fuel a light takes to fill
		/// </summary>
		/// <param name="light">The light</param>
		/// <returns>The fuel, or 0 when it's full, burns none or isn't loaded</returns>
		public static int FuelWanted(Fireplace light)
		{
			if (FuelOf(light) == null || light.m_nview == null || !light.m_nview.IsValid())
			{
				return(0);
			}
			return(Mathf.Max(0, Mathf.FloorToInt(light.m_maxFuel - Mathf.Ceil(light.m_nview.GetZDO().GetFloat(ZDOVars.s_fuel)))));
		}

		/// <summary>
		/// Checks whether a light has burnt down far enough to be fueled - to FuelShare of what it holds
		/// </summary>
		/// <param name="light">The light</param>
		/// <returns>True when it has</returns>
		public static bool Low(Fireplace light)
		{
			if (FuelOf(light) == null || light.m_nview == null || !light.m_nview.IsValid())
			{
				return(false);
			}
			return(light.m_nview.GetZDO().GetFloat(ZDOVars.s_fuel) <= light.m_maxFuel * FuelShare);
		}

		/// <summary>
		/// Switches a light that can be put out, like a resin candle, back on after fuel is put on it - through the game's
		/// own toggle, as a player's E does - leaving one that's wet off, since the game would only put it out again. The
		/// fuel's RPC_AddFuelAmount goes to the light's owner ahead of the toggle, so the light already has it when it comes on,
		/// even while this peer's copy of its fuel hasn't caught up
		/// </summary>
		/// <param name="light">The light</param>
		/// <returns>True when it switched it on</returns>
		public static bool SwitchOn(Fireplace light)
		{
			if (light == null || !light.m_canTurnOff || light.m_wet || light.m_nview == null || !light.m_nview.IsValid())
			{
				return(false);
			}
			if (light.m_nview.GetZDO().GetInt(ZDOVars.s_state, 1) == 1)
			{
				return(false);
			}
			light.m_nview.InvokeRPC("RPC_ToggleOn");
			return(true);
		}

		/// <summary>
		/// Lists the lights in a village's core that have burnt down far enough to be fueled (see Low)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The lights</returns>
		public static List<Fireplace> NeedingFuel(Village village)
		{
			List<Fireplace> low = new List<Fireplace>();
			foreach (ZNetView view in Lights(village))
			{
				Fireplace light = view.GetComponent<Fireplace>();
				if (Low(light))
				{
					low.Add(light);
				}
			}
			return(low);
		}

		/// <summary>
		/// Checks whether a village needs resin for its torches - it has torches to keep fueled and no resin in its chests
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when it does</returns>
		public static bool WantsResin(Village village)
		{
			if (village == null || !NeedingFuel(village).Exists((Fireplace light) => FuelOf(light) == ResinPrefab))
			{
				return(false);
			}
			foreach (Container chest in VillageLife.VillageChests(village))
			{
				if (chest.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => item.m_dropPrefab != null && item.m_dropPrefab.name == ResinPrefab && !VikingItems.IsCarried(item)))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Works out how much Yggdrasil wood a village of the Mistlands goes for to add its next wisp torch - when it has a
		/// spot for one (see FindUnlitSpot) and everything the torch takes but the wood (see VillageWisps.WoodShort)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="holdings">What it has</param>
		/// <returns>How much, or 0 when it goes for none</returns>
		public static int WispTorchWoodShort(Village village, VillageHoldings holdings)
		{
			if (village == null || !VillageWisps.GetsWisps(VillageCooking.GameBiomeAt(village.Farm)) || !Cost(VillageWisps.TorchPrefab, out int _, out List<KeyValuePair<string, int>> others))
			{
				return(0);
			}
			int wood = VillageWisps.WoodShort(others, holdings);
			return((wood > 0 && FindUnlitSpot(village, out Vector3 _)) ? wood : 0);
		}

		/// <summary>
		/// Works out what a torch takes to build - its wood, and the rest of what it takes by prefab
		/// </summary>
		/// <param name="prefab">The torch</param>
		/// <param name="wood">Set to the wood it takes</param>
		/// <param name="others">Set to the rest it takes</param>
		/// <returns>False when the torch can't be found</returns>
		public static bool Cost(string prefab, out int wood, out List<KeyValuePair<string, int>> others)
		{
			wood = 0;
			others = new List<KeyValuePair<string, int>>();
			GameObject found = ((ZNetScene.instance != null && prefab != null) ? ZNetScene.instance.GetPrefab(prefab) : null);
			Piece piece = ((found != null) ? found.GetComponent<Piece>() : null);
			if (piece == null)
			{
				return(false);
			}
			foreach (Piece.Requirement requirement in piece.m_resources)
			{
				if (requirement.m_resItem == null || requirement.m_amount <= 0)
				{
					continue;
				}
				string name = requirement.m_resItem.gameObject.name;
				if (name == "Wood")
				{
					wood += requirement.m_amount;
				}
				else
				{
					others.Add(new KeyValuePair<string, int>(name, requirement.m_amount));
				}
			}
			return(true);
		}

		/// <summary>
		/// Finds a spot for a new torch, looked for again every UnlitInterval seconds - first by the door of a house of the
		/// village's core with no light within DoorLitReach, beside the doorway the way the torches by its doors go up as
		/// it's laid out (see FindAtDoors), then along the lines its paths run between its houses (see
		/// VillagePaths.PathLines), within its core, where one runs more than PathGap from every light, beside the path's
		/// paint there. The lights that were destroyed and are still to be built back count as lights. Spots that had no
		/// room are left for NoRoomWait
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="spot">Set to where the torch would stand, on the ground</param>
		/// <returns>False when no door or path needs one</returns>
		public static bool FindUnlitSpot(Village village, out Vector3 spot)
		{
			spot = Vector3.zero;
			ZDOID id = village.Zdo.m_uid;
			if (unlit.TryGetValue(id, out KeyValuePair<float, Vector3?> kept) && Time.time - kept.Key < UnlitInterval)
			{
				spot = kept.Value ?? Vector3.zero;
				return(kept.Value.HasValue);
			}
			Vector3? found = LookForUnlitSpot(village);
			unlit[id] = new KeyValuePair<float, Vector3?>(Time.time, found);
			spot = found ?? Vector3.zero;
			return(found.HasValue);
		}

		/// <summary>
		/// Looks along a village's paths for a spot for a new torch (see FindUnlitSpot)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The spot, or null when there's none</returns>
		private static Vector3? LookForUnlitSpot(Village village)
		{
			if (!VillagePaths.Laid(village.Zdo))
			{
				return(null);
			}
			List<Vector3> lit = new List<Vector3>();
			foreach (ZNetView view in Lights(village))
			{
				if (!CandleHashes.Contains(view.GetZDO().GetPrefab()))
				{
					lit.Add(view.transform.position);
				}
			}
			foreach (Fireplace fire in village.GatherFires())
			{
				lit.Add(fire.transform.position);
			}
			foreach (PieceRecord record in VillageRecords.Find(village, (PieceRecord piece) => LightHashes.Contains(piece.Prefab)))
			{
				lit.Add(record.Position);
			}
			// A Mistlands village's fountain lights the paths near it, as it does when its torches are planned (see
			// VillageWisps.Find)
			if (VillageWisps.GetsWisps(VillageCooking.GameBiomeAt(village.Farm)))
			{
				lit.AddRange(VillageWisps.Fountains(village).ConvertAll((WispSpawner fountain) => fountain.transform.position));
				int fountainHash = VillageWisps.FountainPrefab.GetStableHashCode();
				foreach (PieceRecord record in VillageRecords.Find(village, (PieceRecord piece) => piece.Prefab == fountainHash))
				{
					lit.Add(record.Position);
				}
			}
			List<KeyValuePair<Vector3, Vector3>> lines = VillagePaths.PathLines(village);
			Vector3? atDoor = UnlitDoorSpot(village, lit, lines);
			if (atDoor.HasValue)
			{
				return(atDoor);
			}
			foreach (KeyValuePair<Vector3, Vector3> line in lines)
			{
				foreach (Vector3 point in VillageWisps.Along(new List<Vector3> { line.Key, line.Value }, PathStep))
				{
					if (!InCore(village, point) || village.InHouse(point, 1f) || !VillageWisps.NeedsLight(point, lit, PathGap))
					{
						continue;
					}
					long key = SpotKey(point);
					if (noRoom.TryGetValue(key, out float until) && Time.time < until)
					{
						continue;
					}
					if (SpotBeside(village, point, out Vector3 spot))
					{
						return(spot);
					}
					noRoom[key] = Time.time + NoRoomWait;
				}
			}
			return(null);
		}

		/// <summary>
		/// Finds a spot for a torch by the door of a house of a village's core that no light stands near - beside the
		/// doorway, on whichever side has room (see DoorSides and HasRoom), off the lines its paths run along - leaving
		/// out the houses built from blueprints
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="lit">Where its lights stand</param>
		/// <param name="lines">The lines its paths run along</param>
		/// <returns>The spot, on the ground, or null when every door with room for a torch has a light</returns>
		private static Vector3? UnlitDoorSpot(Village village, List<Vector3> lit, List<KeyValuePair<Vector3, Vector3>> lines)
		{
			List<List<Vector3>> legs = lines.ConvertAll((KeyValuePair<Vector3, Vector3> line) => new List<Vector3> { line.Key, line.Value });
			foreach (VillagePaths.House house in village.Houses)
			{
				// A house built from a blueprint has the lights it was designed with
				if (!InCore(village, house.Center) || VillageBlueprints.IsBlueprintHouse(village, house))
				{
					continue;
				}
				foreach (ZNetView door in Village.DoorPieces(house))
				{
					Vector3 at = VikingDoors.DoorwayMiddle(door.GetComponent<Door>());
					if (lit.Exists((Vector3 light) => Utils.DistanceXZ(light, at) <= DoorLitReach))
					{
						continue;
					}
					foreach (Vector3 side in DoorSides(at, door.transform.forward, house.Center))
					{
						long key = SpotKey(side);
						if ((noRoom.TryGetValue(key, out float until) && Time.time < until) || PathDistance(side, legs) < DoorPathRoom)
						{
							continue;
						}
						Vector3 spot = side;
						spot.y = ZoneSystem.instance.GetGroundHeight(side);
						if (HasRoom(village, spot))
						{
							return(spot);
						}
						noRoom[key] = Time.time + NoRoomWait;
					}
				}
			}
			return(null);
		}

		/// <summary>
		/// Gets the key a spot along a path is left alone by, its 4 meter square of the ground
		/// </summary>
		/// <param name="point">The spot</param>
		/// <returns>The key</returns>
		internal static long SpotKey(Vector3 point)
		{
			return(((long)Mathf.FloorToInt(point.x / 4f) << 32) ^ (uint)Mathf.FloorToInt(point.z / 4f));
		}

		/// <summary>
		/// Finds a spot for a torch beside a path near a point on the line it runs along - the path's paint nearest the
		/// point within PaintSearch, then open, level ground off the path BesideMin to BesideMax from it
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="point">The point</param>
		/// <param name="spot">Set to the torch's spot, on the ground</param>
		/// <returns>False when there's no paint near or no room beside it</returns>
		private static bool SpotBeside(Village village, Vector3 point, out Vector3 spot)
		{
			spot = Vector3.zero;
			Vector3 paint = Vector3.zero;
			float nearest = float.MaxValue;
			for (float x = -PaintSearch; x <= PaintSearch; x += 1f)
			{
				for (float z = -PaintSearch; z <= PaintSearch; z += 1f)
				{
					Vector3 cell = point + new Vector3(x, 0f, z);
					float distance = x * x + z * z;
					if (distance < nearest && VillageGroundPaths.IsPath(cell))
					{
						nearest = distance;
						paint = cell;
					}
				}
			}
			if (nearest == float.MaxValue)
			{
				return(false);
			}
			for (float beside = BesideMin; beside <= BesideMax; beside += 0.5f)
			{
				for (int i = 0; i < 8; i++)
				{
					float angle = i * Mathf.PI / 4f;
					Vector3 at = paint + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * beside;
					at.y = ZoneSystem.instance.GetGroundHeight(at);
					if (HasRoom(village, at))
					{
						spot = at;
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a torch has room at a spot - in the village's core, off its paths and out of its houses, out of
		/// the water, on level ground, with nothing standing there
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="at">The spot, on the ground</param>
		/// <returns>True when it has</returns>
		public static bool HasRoom(Village village, Vector3 at)
		{
			if (!InCore(village, at) || village.InHouse(at, 1f) || VillageGroundPaths.IsPath(at))
			{
				return(false);
			}
			if (ZoneSystem.instance == null || at.y <= ZoneSystem.instance.m_waterLevel)
			{
				return(false);
			}
			float lowest = at.y;
			float highest = at.y;
			for (int corner = 0; corner < 4; corner++)
			{
				Vector3 side = at + new Vector3(((corner & 1) != 0) ? TorchRoom : -TorchRoom, 0f, ((corner & 2) != 0) ? TorchRoom : -TorchRoom);
				float height = ZoneSystem.instance.GetGroundHeight(side);
				lowest = Mathf.Min(lowest, height);
				highest = Mathf.Max(highest, height);
			}
			if (highest - lowest > TorchFlatness)
			{
				return(false);
			}
			int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid", "vehicle");
			return(!Physics.CheckSphere(at + Vector3.up * 0.8f, TorchRoom, mask));
		}

		/// <summary>
		/// Builds a torch a viking put up in a village, noting it among the village's pieces for its vikings to build back,
		/// and forgets the village's spot for a new one
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="prefabName">The torch</param>
		/// <param name="ground">The spot, on the ground</param>
		public static void BuildTorch(Village village, string prefabName, Vector3 ground)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(prefabName);
			if (prefab == null)
			{
				return;
			}
			Vector3 at = ground + Vector3.up * FootDrop(prefab);
			Quaternion rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
			GameObject instance = Object.Instantiate(prefab, at, rotation);
			VillageRecords.MarkBuilt(instance);
			WearNTear wear = instance.GetComponent<WearNTear>();
			if (wear != null)
			{
				wear.OnPlaced();
			}
			Piece piece = instance.GetComponent<Piece>();
			if (piece != null)
			{
				piece.m_placeEffect.Create(at, rotation, instance.transform);
			}
			int hash = prefabName.GetStableHashCode();
			VillageRecords.Add(village, new List<PieceRecord> { new PieceRecord { Prefab = hash, Position = at, Rotation = rotation, Wood = VillageRecords.WoodCost(hash) } });
			unlit.Remove(village.Zdo.m_uid);
			lights.Remove(village.Zdo.m_uid);
			Plugin.Log.LogInfo("A viking added a " + prefabName + " at " + Coords.Of(at, "F1") + " by a door or along a path of the village at " + Coords.Of(village.Farm));
		}
	}
}
