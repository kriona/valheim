using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Flattens the ground around a village and lays dirt paths between its houses - an abandoned farm's farmhouses and
	/// the abandoned houses near it that its PC vikings have taken in - with a fire in its middle
	/// </summary>
	/// <remarks>
	/// A farm notes its farmhouses in its generator's ZDO as it's generated. The paths can only be laid once everything
	/// around the village has loaded, since they wind around what stands there, so whoever owns the generator lays them
	/// the first time the whole village is loaded around them, and marks the generator so they're only laid once. The
	/// houses are joined by the shortest set of paths that connects them all, and each path is found on a grid that
	/// steers around buildings, fences, large trees, bushes and large rocks, prefers flat ground and keeps out of the
	/// water and the Ashlands' lava, which it treats as water - or, when there's no way around them, goes through as few
	/// of them and as little water as it can. It's
	/// painted with the hoe's path, and the branches, stones, small trees and small rocks on it are cleared. A farm with
	/// no open ground for its bonfire stays abandoned - nothing is built or painted, and no PC vikings come to it.
	/// An Ashlands or Deep North village, and the village its portal leads to, get the portal as their paths are laid,
	/// with a path of its own (see VillagePortals)
	/// </remarks>
	internal static partial class VillagePaths
	{
		/// <summary>
		/// On a farm's generator, its farmhouses, and that its paths have been laid
		/// </summary>
		public static readonly int HousesKey = "kriona.VikingVillages.villageHouses".GetStableHashCode();
		private static readonly int PathsLaidKey = "kriona.VikingVillages.villageJoined".GetStableHashCode();

		/// <summary>
		/// On a farm's generator, that it had no open ground for its bonfire, or no farmhouses, so it stays an abandoned
		/// farm rather than a village
		/// </summary>
		public static readonly int AbandonedKey = "kriona.VikingVillages.villageAbandoned".GetStableHashCode();

		/// <summary>
		/// How far past the area a village's paths are laid across its PC vikings are looked for, when it stays
		/// abandoned and they're taken away, in meters
		/// </summary>
		private const float AbandonReach = 50f;

		/// <summary>
		/// On a farm's generator, that its paths have their bridges over the water, so a village whose paths were laid
		/// without them gets them once
		/// </summary>
		private static readonly int BridgedKey = "kriona.VikingVillages.villageBridged".GetStableHashCode();

		/// <summary>
		/// On a bonfire or campfire, that it's a village's
		/// </summary>
		public static readonly int BonfireKey = "kriona.VikingVillages.villageBonfire".GetStableHashCode();

		/// <summary>
		/// The bonfire built in the middle of a village, how much open ground it needs around its middle when it's built
		/// on its own rather than from its biome's design (see BlueprintPlan.BonfireRoom), and how far from the middle to
		/// look for that, in meters
		/// </summary>
		private const string BonfirePrefab = "bonfire";
		private const float BonfireRadius = 2.5f;
		private const float BonfireSearch = 30f;

		/// <summary>
		/// The most the ground under a fire can rise and fall as it is, and before it's flattened, in meters
		/// </summary>
		private const float FireFlatness = 0.75f;
		private const float FlattenLimit = 2f;

		/// <summary>
		/// How far a fire is set into the ground so it touches it, in meters
		/// </summary>
		private const float FireSink = 0.1f;

		/// <summary>
		/// The terrain operation that flattens the ground for a fire, built from the hoe's path - it levels the ground
		/// out to LevelRadius, smooths it into the slope around out to LevelSmoothRadius and paints it dirt, in meters
		/// </summary>
		private const string LevelOpName = "kriona_VikingVillages_villageLevel";
		private const float LevelRadius = 3.5f;
		private const float LevelSmoothRadius = 5f;
		private const float LevelSmoothPower = 3f;

		/// <summary>
		/// How far from a house's floor piece's middle the ground under it is painted at the least, so no grass grows
		/// through it, in meters - reaching the corners of a 2 meter floor - and the part of the name of every floor piece
		/// </summary>
		private const float FloorPaintRadius = 1.5f;
		private const string FloorName = "floor";

		/// <summary>
		/// The terrain operation that clears the Deep North's deep snow off the ground, setting its paint back to the
		/// ground's own - its radius, how far apart the spots it's put down at are, and how far past a farm's fence and
		/// its houses' walls it clears, in meters
		/// </summary>
		private const string SnowOpName = "kriona_VikingVillages_villageSnow";
		private const float SnowPaintRadius = 4f;
		private const float SnowSpacing = 5f;
		private const float SnowFenceMargin = 8f;
		private const float SnowHouseMargin = 8f;

		/// <summary>
		/// The terrain operation that paints a village's training circle the way the hoe's path does, out to the same
		/// radius the ground is flattened to (see VillageTraining), without moving the ground
		/// </summary>
		private const string CircleOpName = "kriona_VikingVillages_villageCircle";

		/// <summary>
		/// The terrain operation that paints a village's paths - the hoe's path at full strength out to its edge, so each
		/// spot it's put down at is solid dirt, as on snow, where the ground shows dirt only where the paint is full
		/// </summary>
		private const string PathOpName = "kriona_VikingVillages_villagePath";

		/// <summary>
		/// How much stronger than the hoe's the village's paint is put down, so the hoe's falloff is full nearly to the
		/// paint's edge
		/// </summary>
		internal const float SolidPaintStrength = 10f;

		private static GameObject pathOp;
		private static GameObject levelOp;
		private static GameObject snowOp;
		private static GameObject circleOp;
		private static GameObject opHolder;

		/// <summary>
		/// How far from a farm's planned spot its generator can stand, in meters
		/// </summary>
		private const float GeneratorReach = 16f;

		internal const string GeneratorPrefab = "DG_MeadowsFarm";
		public static readonly int GeneratorHash = GeneratorPrefab.GetStableHashCode();

		/// <summary>
		/// The hoe's path, painted along each path
		/// </summary>
		private const string PathPiece = "path_v2";

		/// <summary>
		/// Seconds between looks for a village to lay paths in, and between looks while one is waiting for what's around
		/// it to load, and the fewest milliseconds a try at laying them has to take to be written to the log
		/// </summary>
		private const float CheckInterval = 5f;
		private const float WaitingInterval = 1f;
		private const double TimingLogMin = 10.0;

		/// <summary>
		/// How far past a farm's fence the trees, bushes, rocks and logs are cleared, in meters
		/// </summary>
		private const float FarmClearMargin = 6f;

		/// <summary>
		/// The grid's cell size, how far past the houses it reaches, and how far apart the zones checked for being loaded
		/// are, in meters
		/// </summary>
		private const float CellSize = 1f;
		private const float Margin = 24f;
		private const float ZoneCheckSpacing = 32f;

		/// <summary>
		/// How far a path keeps from what it steers around, how far from it its clutter is cleared, how far apart the
		/// spots a Viking paints a new house's path at are, and how far either side of its line a path is painted - the
		/// hoe's path's reach - in meters
		/// </summary>
		private const float PathClearance = 1f;
		private const float ClearRadius = 1.5f;
		private const float PaintSpacing = 1.5f;
		internal const float PathPaintRadius = 2f;

		/// <summary>
		/// How the ground around a village is flattened - fully out to the core distance from the farm's middle and
		/// from each house, fading out by the fade distance and before the edge of the ground measured, in meters
		/// </summary>
		private const float FarmFlatCore = 30f;
		private const float FarmFlatFade = 44f;
		private const float HouseFlatCore = 10f;
		private const float HouseFlatFade = 20f;
		private const float EdgeFade = 8f;

		/// <summary>
		/// The ground is moved toward a blurred version of itself, taking out its bumps, and that is pulled part of the
		/// way toward the village's average height, taking out some of its slope - FlatStrength of the way there, by no
		/// more than MaxFlatten, with the blur reaching FlatBlur meters
		/// </summary>
		private const float FlatBlur = 10f;
		private const float FlatMeanPull = 0.4f;
		private const float FlatStrength = 0.85f;
		internal const float MaxFlatten = 3f;

		/// <summary>
		/// Checks whether a village of a biome has its ground raised out of the water as it's laid (see
		/// Grid.RaiseOutOfWater) - one of the Swamp, or the Plains, which can stand by the sea
		/// </summary>
		/// <param name="biome">The village's biome</param>
		/// <returns>True when it does</returns>
		internal static bool RaisesGround(Heightmap.Biome biome)
		{
			return(biome == Heightmap.Biome.Swamp || biome == Heightmap.Biome.Plains);
		}

		/// <summary>
		/// How far above the water flattening leaves the ground it lowers, and raises a swamp village's ground to, so it
		/// stays dry, in meters, and how far short of that ground raised to it can come for rounding and still be dry
		/// </summary>
		private const float WaterClearance = 0.5f;
		private const float RaisedSlack = 0.01f;

		/// <summary>
		/// The most the game lets terrain move from where the world made it, up or down, in meters (see
		/// TerrainComp.LevelTerrain)
		/// </summary>
		internal const float TerrainChangeMost = 8f;

		/// <summary>
		/// The ground within StructureKeep of a building piece is left as it is, so nothing built is left floating or
		/// buried, blending into the flattened ground over StructureFade, in meters
		/// </summary>
		private const float StructureKeep = 1.5f;
		private const float StructureFade = 5f;

		/// <summary>
		/// The steepest the flattened ground in front of a house's door climbs or drops to the ground at the door, as
		/// meters of rise for each meter out from it, so a house standing lower or higher than the ground around it
		/// isn't left in a hollow or behind a bank
		/// </summary>
		internal const float DoorSlope = 0.3f;

		/// <summary>
		/// The least a spot moves for the ground there to be changed and what stands on it moved with it, in meters
		/// </summary>
		internal const float MinFlatten = 0.02f;
		private const float MinMove = 0.05f;

		/// <summary>
		/// How far past a house's walls its doors can stand, and how far out from a door a path can start, in meters
		/// </summary>
		private const float DoorReach = 3f;
		private const float DoorstepReach = 8f;

		/// <summary>
		/// The extra cost of a step that climbs or drops a meter, of a step through clutter that will be cleared, and of
		/// a step closer to something steered around than PathClearance, which a path only takes to squeeze through a
		/// gap like a gate
		/// </summary>
		private const float SlopeCost = 4f;
		private const float ClutterCost = 2f;
		private const float ClearanceCost = 4f;

		/// <summary>
		/// The extra cost of a step through something a path steers around and of a step through water, which a path
		/// only takes when there's no way around, so two houses are always joined
		/// </summary>
		private const float ForcedCost = 30f;
		private const float WetCost = 100f;

		/// <summary>
		/// How far above the water level the ground still counts as water, in meters
		/// </summary>
		private const float WetHeight = 0.5f;

		/// <summary>
		/// The extra cost of a step over water a bridge can cross, so a path crosses a river where it's narrow and goes
		/// around a pond it can walk around
		/// </summary>
		private const float BridgeCost = 6f;

		/// <summary>
		/// The widest water a wood bridge crosses, from bank to bank, in meters - a wood floor holds up 4 more floors out
		/// from one resting on the ground, so a bridge resting on both banks spans a little more than this. A bridge of
		/// another piece spans what its floors hold up (see BridgeSpan)
		/// </summary>
		internal const float BridgeSpanMax = 14f;

		/// <summary>
		/// How much of the reach of a bridge's floors rests on its banks rather than over the water, in meters - so a
		/// wood bridge spans BridgeSpanMax
		/// </summary>
		private const float BankRest = 3.1f;

		/// <summary>
		/// The widest water a bridge of each piece crosses, by the piece's name, worked out the first time (see
		/// BridgeSpanOf)
		/// </summary>
		private static readonly Dictionary<string, float> bridgeSpans = new Dictionary<string, float>();

		/// <summary>
		/// How many times a path is looked for again around water too wide to bridge
		/// </summary>
		private const int BridgeTries = 4;

		/// <summary>
		/// The piece bridges are built of - a grausten floor in a village of the Ashlands or the Deep North, and a wood
		/// floor anywhere else - how far apart its floors are laid, so each overlaps the next a little, how far above the
		/// bank a bridge's ends are, in meters, and the steepest a bridge can be, in degrees
		/// </summary>
		private const string BridgePiece = "wood_floor";
		private const string StoneBridgePiece = "Piece_grausten_floor_2x2";
		private const float BridgeStep = 1.9f;
		private const float BridgeLift = 0.05f;
		private const float BridgeSlopeMax = 25f;

		/// <summary>
		/// The shortest a bridge can be and still be built, from end to end, in meters
		/// </summary>
		private const float BridgeSpanMin = 0.1f;

		/// <summary>
		/// The largest an object can be across and still be cleared off a path as a small tree or rock, in meters
		/// </summary>
		private const float SmallSize = 2.5f;

		/// <summary>
		/// The largest an object can be across and still be steered around, in meters - anything bigger holds other
		/// objects, which are measured on their own
		/// </summary>
		private const float MaxSize = 40f;

		/// <summary>
		/// The pickables cleared off a path
		/// </summary>
		private static readonly HashSet<string> ClutterPickables = new HashSet<string> { "Pickable_Branch", "Pickable_Stone", "Pickable_Flint" };

		/// <summary>
		/// Parts of names that mark a bush, which a path steers around
		/// </summary>
		private static readonly string[] BushNames = new[] { "bush", "shrub" };

		private static float nextCheck;

		/// <summary>
		/// When each farm generated on this client was, by Time.time, by where it stands (see SinceGenerated)
		/// </summary>
		private static readonly Dictionary<Vector3, float> generatedAt = new Dictionary<Vector3, float>();

		/// <summary>
		/// What a path does about an object in its way
		/// </summary>
		internal enum Kind
		{
			Ignore,
			Avoid,
			Clear
		}

		/// <summary>
		/// Where tar lay in a village's ground before it was cleared (see ClearTar) - its middle, and half the width of
		/// the square it covered, in meters
		/// </summary>
		internal struct Hollow
		{
			public Vector3 Center;
			public float Half;
		}

		/// <summary>
		/// An object near a village's paths, with how far it reaches from its middle
		/// </summary>
		internal struct Blocker
		{
			public ZNetView View;
			public Vector3 Center;
			public float Radius;
			public Kind Kind;

			/// <summary>
			/// Its solid colliders, which give its true shape, or empty when it's measured as a circle - by what's drawn
			/// of it, or an oak by its trunk
			/// </summary>
			public List<Collider> Colliders;

			/// <summary>
			/// Whether it's a building piece or an oak, which the ground around isn't flattened under
			/// </summary>
			public bool Structure;

			/// <summary>
			/// Whether it's one of a small group of building pieces standing on their own, like a signpost, which the
			/// ground under is flattened like the rest, and which rises and falls with it (see LooseGroups)
			/// </summary>
			public bool Rides;
		}

		/// <summary>
		/// A bridge a path crosses water on, from the ground on one bank to the ground on the other
		/// </summary>
		internal struct Bridge
		{
			public Vector3 Start;
			public Vector3 End;
		}

		/// <summary>
		/// A house a path leads to, with how far its walls reach from its middle
		/// </summary>
		public struct House
		{
			public Vector3 Center;

			/// <summary>
			/// How far its farthest walls reach from its middle, in meters
			/// </summary>
			public float HalfSize;

			/// <summary>
			/// How far its walls reach from its middle across it and along it, in meters, before it's turned by Yaw - or
			/// zero for a square reaching HalfSize each way, lined up with the world (see Village.HouseHalf)
			/// </summary>
			public Vector2 Half;

			/// <summary>
			/// Which way the house is turned, in degrees about the vertical, the way Unity measures it
			/// </summary>
			public float Yaw;

			/// <summary>
			/// Where the middles of the house's doors' doorways stand (see VikingDoors.DoorwayMiddle), or null before
			/// they're found
			/// </summary>
			public List<Vector3> Doors;
		}

		/// <summary>
		/// Checks whether a village's paths have been laid and its bonfire built, so it's set up and its vikings come
		/// </summary>
		/// <param name="generator">The farm's generator's ZDO</param>
		/// <returns>True once they have</returns>
		public static bool Laid(ZDO generator)
		{
			return(generator.GetBool(PathsLaidKey));
		}

		/// <summary>
		/// Sets up a village a player started with no farmhouses, and with its paths noted as laid and bridged, since
		/// none are laid for it (see VillageFounding)
		/// </summary>
		/// <param name="anchor">The village's anchor's ZDO, owned by this client</param>
		public static void RecordFounded(ZDO anchor)
		{
			anchor.Set(HousesKey, Village.WriteHouses(new List<House>()));
			anchor.Set(PathsLaidKey, true);
			anchor.Set(BridgedKey, true);
			Village.RefreshSoon();
		}

		/// <summary>
		/// Notes a farm's farmhouses in its generator's ZDO as it's generated, for its paths to be laid later
		/// </summary>
		/// <param name="farm">Where the farm stands</param>
		/// <param name="houses">Its farmhouses</param>
		public static void RecordVillage(Vector3 farm, List<House> houses)
		{
			DungeonGenerator generator = FindGenerator(farm);
			ZNetView view = ((generator != null) ? generator.GetComponent<ZNetView>() : null);
			if (view == null || view.GetZDO() == null)
			{
				Plugin.Log.LogWarning("Couldn't find the generator of the farm at " + Coords.Of(farm) + " to note its farmhouses for paths");
				return;
			}
			view.GetZDO().Set(HousesKey, Village.WriteHouses(houses));
			Village.RefreshSoon();
			// Its paths are looked for on the next update, rather than waiting out CheckInterval
			generatedAt[farm] = Time.time;
			nextCheck = 0f;
		}

		/// <summary>
		/// Leaves a farm generated with no farmhouses as an abandoned farm, marking its generator so it's no village and
		/// no other village's Vikings or paths go to it
		/// </summary>
		/// <param name="farm">Where the farm stands</param>
		public static void RecordAbandoned(Vector3 farm)
		{
			DungeonGenerator generator = FindGenerator(farm);
			ZNetView view = ((generator != null) ? generator.GetComponent<ZNetView>() : null);
			if (view == null || view.GetZDO() == null)
			{
				Plugin.Log.LogWarning("Couldn't find the generator of the farm at " + Coords.Of(farm) + " to leave it abandoned");
				return;
			}
			view.GetZDO().Set(AbandonedKey, true);
		}

		/// <summary>
		/// Finds how long ago a farm was generated on this client, for timing how long its village takes to be set up
		/// </summary>
		/// <param name="farm">Where the farm stands</param>
		/// <returns>The seconds since, or -1 when it wasn't generated here in this session</returns>
		public static float SinceGenerated(Vector3 farm)
		{
			foreach (KeyValuePair<Vector3, float> entry in generatedAt)
			{
				if (Utils.DistanceXZ(entry.Key, farm) <= GeneratorReach)
				{
					return(Time.time - entry.Value);
				}
			}
			return(-1f);
		}

		/// <summary>
		/// Finds the farm's dungeon generator nearest to a point, among the objects just placed
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The generator, or null</returns>
		private static DungeonGenerator FindGenerator(Vector3 point)
		{
			DungeonGenerator nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (DungeonGenerator generator in Object.FindObjectsByType<DungeonGenerator>(FindObjectsSortMode.None))
			{
				float distance = Utils.DistanceXZ(generator.transform.position, point);
				if (distance < nearestDistance && (generator.m_themes & Room.Theme.MeadowsFarm) != 0)
				{
					nearest = generator;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Looks for a loaded village owned by this client that still needs its paths, every CheckInterval seconds, and
		/// lays them once everything around it has loaded - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (laying != null)
			{
				StepLaying();
				return;
			}
			if (Time.time < nextCheck || ZNetScene.instance == null || ZoneSystem.instance == null || !ServerCheck.Active)
			{
				return;
			}
			List<ZNetView> waiting = new List<ZNetView>();
			List<ZNetView> unbridged = new List<ZNetView>();
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				ZDO zdo = instance.Key;
				if (zdo.GetPrefab() != GeneratorHash || instance.Value == null || !instance.Value.IsOwner() || zdo.GetByteArray(HousesKey) == null || zdo.GetBool(AbandonedKey))
				{
					continue;
				}
				if (!zdo.GetBool(PathsLaidKey))
				{
					waiting.Add(instance.Value);
				}
				else if (!zdo.GetBool(BridgedKey))
				{
					unbridged.Add(instance.Value);
				}
			}
			// A farm waiting on its paths or bridges is looked at again every WaitingInterval, so they follow as soon as
			// what's around it has loaded
			nextCheck = Time.time + ((waiting.Count + unbridged.Count > 0) ? WaitingInterval : CheckInterval);
			// One village's paths are laid at a time, a step a frame (see StepLaying) - each waiting village is tried in
			// turn until one gets past its first step, and the rest wait for the next look
			foreach (ZNetView view in waiting)
			{
				StartLaying(view);
				if (laying != null)
				{
					break;
				}
			}
			foreach (ZNetView view in unbridged)
			{
				System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
				TryBridge(view);
				watch.Stop();
				if (watch.Elapsed.TotalMilliseconds >= TimingLogMin)
				{
					Plugin.Log.LogInfo("Timing: bridging the paths of the village at " + Coords.Of(view.transform.position) + " took " + watch.Elapsed.TotalMilliseconds.ToString("F0") + "ms");
				}
			}
		}

		/// <summary>
		/// The laying of a village's paths under way, a step a frame (see Lay), or null - with the farm's generator, where
		/// the farm stands, the frame of its last step, the step it's on, and how long its steps have taken, in all and at
		/// most in a frame, in milliseconds
		/// </summary>
		private static IEnumerator<bool> laying;
		private static ZNetView layingView;
		private static Vector3 layingFarm;
		private static int layingFrame;
		private static string layingStep;
		private static StepTimer layingTimer;
		private static double layingTotal;
		private static double layingWorst;
		private static int layingFrames;

		/// <summary>
		/// The parts of the laying's step this frame, timed only while a test run is going and only for the steps that
		/// time their parts, or null
		/// </summary>
		private static StepTimer layingParts;

		/// <summary>
		/// Starts laying a village's paths, its first step this frame
		/// </summary>
		/// <param name="view">The farm's generator</param>
		private static void StartLaying(ZNetView view)
		{
			layingView = view;
			layingFarm = view.transform.position;
			layingTimer = new StepTimer();
			layingTotal = 0.0;
			layingWorst = 0.0;
			layingFrames = 0;
			layingStep = "";
			layingParts = null;
			laying = Lay(view);
			layingFrame = Time.frameCount - 1;
			StepLaying();
		}

		/// <summary>
		/// Takes the next step of laying a village's paths, timing it, and once it's done or stops short, writes how long
		/// it took to the log and has the village set up when its paths were laid. A laying that missed a frame, as while
		/// the mod was off, stops short, and is started again from the top on a later look
		/// </summary>
		private static void StepLaying()
		{
			bool more = false;
			System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
			if (Time.frameCount == layingFrame + 1 && ZNetScene.instance != null)
			{
				try
				{
					more = laying.MoveNext();
				}
				catch (System.Exception error)
				{
					Plugin.Log.LogWarning("Laying the paths of the village at " + Coords.Of(layingFarm) + " stopped short at " + layingStep + ": " + error);
					more = false;
				}
			}
			watch.Stop();
			double milliseconds = watch.Elapsed.TotalMilliseconds;
			layingFrame = Time.frameCount;
			layingFrames++;
			layingTotal += milliseconds;
			layingWorst = System.Math.Max(layingWorst, milliseconds);
			if (layingStep.Length > 0)
			{
				layingTimer.Add(layingStep, milliseconds);
			}
			if (layingParts != null && layingParts.Milliseconds >= TimingLogMin)
			{
				Plugin.Log.LogInfo("Timing: laying the paths of the village at " + Coords.Of(layingFarm) + ", " + layingStep + " took " + layingParts.Describe() + ", in one frame");
			}
			layingParts = null;
			if (more)
			{
				return;
			}
			laying = null;
			bool laid = (layingView != null && layingView.GetZDO() != null && layingView.GetZDO().GetBool(PathsLaidKey));
			if (layingTotal >= TimingLogMin || laid)
			{
				Plugin.Log.LogInfo("Timing: " + (laid ? "laying" : "trying to lay") + " the paths of the village at " + Coords.Of(layingFarm) + " took " + layingTotal.ToString("F0") + "ms over " + layingFrames + " frames, the slowest " + StepTimer.Format(layingWorst) + " - " + layingTimer.Describe(layingTotal) + ((laid && SinceGenerated(layingFarm) >= 0f) ? ", " + SinceGenerated(layingFarm).ToString("F1") + "s after its farm was generated" : ""));
			}
			layingView = null;
			if (laid)
			{
				// Setting the village up follows later in the same update
				VillageRespawn.CheckSoon();
			}
			else
			{
				nextCheck = Mathf.Min(nextCheck, Time.time + WaitingInterval);
			}
		}

		/// <summary>
		/// Checks whether a village's paths can still be laid after a step - its generator still loaded and this client's,
		/// and everything around it still loaded
		/// </summary>
		/// <param name="view">The farm's generator</param>
		/// <param name="min">The area's lowest corner</param>
		/// <param name="max">The area's highest corner</param>
		/// <returns>True when they can</returns>
		private static bool StillLaying(ZNetView view, Vector3 min, Vector3 max)
		{
			return(StillOurs(view) && AreaLoaded(min, max));
		}

		/// <summary>
		/// Checks whether a farm's generator is still loaded and this client's
		/// </summary>
		/// <param name="view">The farm's generator</param>
		/// <returns>True when it is</returns>
		private static bool StillOurs(ZNetView view)
		{
			return(view != null && view.IsValid() && view.IsOwner());
		}

		/// <summary>
		/// Lays a village's paths when everything around it has loaded, a step a frame - first finding its dock the first
		/// time it's tried, over as many frames as that takes (see DockSearch), then clearing around the farm, finding
		/// what stands on its ground, flattening the grid of the ground, fitting it to the buildings, fitting it to the
		/// fields and pens, finding the paths and fire, finding the sites and lights along them, reshaping the ground
		/// itself, leveling the ground of the fields, pens and windmill when there are any, and building - each step after
		/// the clearing going on only while the paths can still be laid (see StillLaying). Everything is built in the last
		/// step, so a laying that stops short builds nothing - what the clearing takes away and rebuilds and the ground the
		/// steps before the last reshape and level stay as they are, and a laying started again works from them
		/// </summary>
		/// <param name="view">The farm's generator</param>
		/// <returns>The steps, each naming itself in layingStep</returns>
		private static IEnumerator<bool> Lay(ZNetView view)
		{
			layingStep = "clearing";
			layingParts = (TestLog.On ? new StepTimer() : null);
			ZDO zdo = view.GetZDO();
			Vector3 farm = view.transform.position;
			List<House> houses = ReadHouses(zdo.GetByteArray(HousesKey));
			List<House> farmhouses = new List<House>(houses);
			Vector3 middle = Middle(houses);
			bool outposts = VillageLocations.FindOutposts(zdo, farm, houses);
			layingParts?.Lap("finding the outposts");
			if (!outposts)
			{
				yield break;
			}
			Village.RecordHouses(zdo, houses);
			if (houses.Count == 0)
			{
				zdo.Set(PathsLaidKey, true);
				zdo.Set(BridgedKey, true);
				yield break;
			}
			bool prepared = VillagePortals.Prepare(zdo, farm, out VillagePortals.Plan portal);
			layingParts?.Lap("preparing the portal");
			if (!prepared)
			{
				yield break;
			}
			bool nearby = VillageLocations.FindNearbyFarms(zdo, farm, out Vector3 planned, out List<Vector3> neighbors);
			layingParts?.Lap("finding the nearby farms");
			if (!nearby)
			{
				yield break;
			}
			Vector3 min = houses[0].Center;
			Vector3 max = houses[0].Center;
			foreach (House house in houses)
			{
				min = Vector3.Min(min, house.Center);
				max = Vector3.Max(max, house.Center);
			}
			// Only the first of two villages by position joins them, so the path is only laid once
			List<House> neighborHouses = new List<House>();
			foreach (Vector3 neighbor in neighbors)
			{
				if (!ComesFirst(planned, neighbor))
				{
					continue;
				}
				if (!ZoneSystem.instance.IsZoneLoaded(neighbor))
				{
					yield break;
				}
				House nearest;
				if (FindNearestFarmhouse(neighbor, middle, out nearest))
				{
					neighborHouses.Add(nearest);
					min = Vector3.Min(min, nearest.Center);
					max = Vector3.Max(max, nearest.Center);
				}
			}
			// The ground where the dock out to the village's boat meets the land is taken in, for the path to it
			layingParts?.Lap("finding the neighbors' houses");
			if (!VillageDocks.Prepared(farm, out VillageDocks.Plan dock))
			{
				yield return(true);
				layingStep = "finding the dock";
				DockSearch search = VillageDocks.StartSearch(zdo, farm, houses);
				while (!search.Step())
				{
					yield return(true);
					if (!StillOurs(view))
					{
						yield break;
					}
				}
				dock = search.Plan;
				VillageDocks.Prepare(farm, dock);
				yield return(true);
				layingStep = "clearing";
				if (!StillOurs(view))
				{
					yield break;
				}
				layingParts = (TestLog.On ? new StepTimer() : null);
			}
			if (dock != null)
			{
				min = Vector3.Min(min, dock.Landing);
				max = Vector3.Max(max, dock.Landing);
			}
			min -= new Vector3(Margin, 0f, Margin);
			max += new Vector3(Margin, 0f, Margin);
			float clearRadius = FarmClearRadius(zdo);
			min = Vector3.Min(min, farm - new Vector3(clearRadius, 0f, clearRadius));
			max = Vector3.Max(max, farm + new Vector3(clearRadius, 0f, clearRadius));
			bool loaded = AreaReady(zdo, min, max);
			layingParts?.Lap("checking the area has loaded");
			if (!loaded)
			{
				yield break;
			}
			int wilds = ClearWilds(farm, clearRadius, houses);
			layingParts?.Lap("clearing the trees, bushes, rocks and logs");
			// What's picked is cleared only from the ground the fields, pens and windmill are leveled on, before anything is
			// found around them, so the paths don't steer around a bush that's gone
			List<FarmPlots.Plot> plots = FarmPlots.Of(zdo);
			List<FarmPens.Pen> pens = FarmPens.Of(zdo);
			List<House> leveled = plots.ConvertAll((FarmPlots.Plot plot) => FarmFields.LeveledGround(plot.Center, plot.Yaw, FarmPlots.FenceHalf(plot.Beds.Count)));
			leveled.AddRange(pens.ConvertAll((FarmPens.Pen pen) => FarmFields.LeveledGround(pen.Center, pen.Yaw, FarmPens.Half(pen.Animal))));
			if (FarmMill.Planned(zdo, out Vector3 millSpot, out float millYaw))
			{
				leveled.Add(FarmFields.LeveledGround(millSpot, millYaw, FarmMill.GroundHalf(VillageCooking.BiomeAt(zdo.GetPosition()))));
			}
			List<string> pickables = ClearPickables(leveled);
			layingParts?.Lap("clearing what's picked off the fields and pens");
			if (pickables.Count > 0)
			{
				Plugin.Log.LogInfo("Cleared " + pickables.Count + " wild pickables from the ground of the fields, pens and windmill of the village at " + Coords.Of(farm) + ": " + string.Join(", ", pickables));
			}
			int creatures = ClearCreatures(farm, clearRadius);
			layingParts?.Lap("clearing the wild creatures");
			// An abandoned house taken in after it was generated is fixed up before it's rebuilt, since tearing it down
			// takes only its pieces and leaves its wild beehive
			FarmSpawns.FixUpLateHouses(farm, houses, farmhouses);
			layingParts?.Lap("fixing up the late houses");
			// The abandoned houses taken in are rebuilt from blueprints before anything is found around them, so the
			// ground, doors and paths go by the new houses
			if (AbandonedHouses.Rebuild(zdo, farm, farmhouses, houses) > 0)
			{
				Village.RecordHouses(zdo, houses);
			}
			layingParts?.Lap("rebuilding the abandoned houses");
			List<Hollow> tar = ClearTar(farm, clearRadius);
			layingParts?.Lap("clearing the tar");
			yield return(true);
			layingStep = "finding what stands on the ground";
			if (!StillLaying(view, min, max))
			{
				yield break;
			}
			layingParts = (TestLog.On ? new StepTimer() : null);
			List<Blocker> blockers = FindBlockers(min, max);
			VillagePortals.LeaveOut(blockers, portal);
			layingParts?.Lap("finding the objects");
			// A small group of pieces on its own, like a signpost, rides the ground rather than keeping a patch of its own
			LooseRiders(blockers);
			layingParts?.Lap("picking out the loose pieces");
			// The doors are found first, since the ground in front of them is eased to their doorsteps as it's flattened
			FindDoors(houses, blockers);
			FindDoors(neighborHouses, blockers);
			layingParts?.Lap("finding the doors");
			yield return(true);
			layingStep = "flattening the ground";
			if (!StillLaying(view, min, max))
			{
				yield break;
			}
			layingParts = (TestLog.On ? new StepTimer() : null);
			Grid grid = new Grid(min, max, farm);
			layingParts?.Lap("making the grid");
			grid.Flatten(farm, houses, blockers);
			layingParts?.Lap("flattening it");
			// A village of the Swamp, or the Plains by the sea, can stand in the water, so its ground is raised out of it
			// before the paths are found - ground that's already dry is left as it is
			Heightmap.Biome biome = VillageCooking.GameBiomeAt(farm);
			int raised = 0;
			if (RaisesGround(biome))
			{
				raised = grid.RaiseOutOfWater(farm, houses, blockers);
				layingParts?.Lap("raising it out of the water");
			}
			if (raised > 0)
			{
				Plugin.Log.LogInfo("Raised " + raised + " cells of the ground of the village at " + Coords.Of(farm) + " in the " + biome + " out of the water");
			}
			// Tar cleared out of the village, like a tar pit's, leaves the hollow it lay in, which is filled in
			if (tar.Count > 0)
			{
				int filled = grid.FillHollows(tar);
				layingParts?.Lap("filling the tar's hollows");
				Plugin.Log.LogInfo("Cleared " + tar.Count + " pools of tar from the ground of the village at " + Coords.Of(farm) + ", raising " + filled + " cells of the hollows they lay in");
			}
			yield return(true);
			layingStep = "fitting the ground to the buildings";
			if (!StillLaying(view, min, max))
			{
				yield break;
			}
			layingParts = (TestLog.On ? new StepTimer() : null);
			// The ground around the blueprint buildings is fitted to their ground floors and doors, and under the raised
			// ones to their stilts, before the paths are found, so they go by it, and what stands on it moves with it - the
			// raised ones first, so a ground floor's banks win where the two meet. The floors are found in the same step
			// they're fitted in, so all of them still stand
			List<RaisedGround> raisedGrounds = FindRaisedGrounds(zdo, houses, blockers);
			List<GroundFloor> groundFloors = FindGroundFloors(zdo, houses, blockers);
			List<FloorDoor> floorDoors = FindFloorDoors(zdo, houses, blockers, groundFloors);
			List<Blocker> outsideBlueprints = OutsideBlueprints(zdo, houses, blockers);
			layingParts?.Lap("finding the blueprint floors and doors");
			int stilted = grid.FitToRaised(raisedGrounds, outsideBlueprints);
			layingParts?.Lap("fitting it to the stilts");
			if (stilted > 0)
			{
				Plugin.Log.LogInfo("Fitted " + stilted + " cells of the ground of the village at " + Coords.Of(farm) + " to the stilts of its " + raisedGrounds.Count + " raised blueprint buildings");
			}
			int fitted = grid.FitToFloors(groundFloors, floorDoors, outsideBlueprints);
			layingParts?.Lap("fitting it to the floors");
			if (fitted > 0)
			{
				Plugin.Log.LogInfo("Fitted " + fitted + " cells of the ground of the village at " + Coords.Of(farm) + " to the " + groundFloors.Count + " ground floors and " + floorDoors.Count + " doors of its blueprint buildings");
			}
			yield return(true);
			layingStep = "fitting the ground to the fields and pens";
			if (!StillLaying(view, min, max))
			{
				yield break;
			}
			layingParts = (TestLog.On ? new StepTimer() : null);
			// The fields, pens and windmill are leveled flat as they're built, so the ground around them is banked to them
			// first, with the rest of the village's ground
			int banked = grid.FitToPlots(leveled, outsideBlueprints);
			layingParts?.Lap("fitting it to the fields and pens");
			if (banked > 0)
			{
				Plugin.Log.LogInfo("Fitted " + banked + " cells of the ground of the village at " + Coords.Of(farm) + " to its " + leveled.Count + " fields, pens and windmills");
			}
			// The dock was planned over the ground as it stood, so it's fitted again to the ground as it'll be
			if (dock != null)
			{
				dock = VillageDocks.Refit(dock, (float x, float z) => VillageShoreBoat.GroundHeight(x, z) + (grid.TryGetChange(new Vector3(x, 0f, z), out float change) ? change : 0f));
				layingParts?.Lap("fitting the dock");
				if (dock == null)
				{
					Plugin.Log.LogInfo("The dock of the village at " + Coords.Of(farm) + " no longer reaches its boat over the ground as it's reshaped, so it has none");
				}
			}
			grid.Mark(blockers);
			// The fields, pens and windmill planned as the farm was generated are kept clear of the paths and what's put up
			// along them
			FarmFields.Keep(grid, plots);
			FarmPens.Keep(grid, pens);
			FarmMill.Keep(grid, zdo);
			// The boardwalks out to the ladders of the raised houses standing in the water come before the paths, which
			// lead to where they meet dry ground
			List<Boardwalk> boardwalks = FindBoardwalks(zdo, houses, blockers, grid);
			grid.MarkBridgeable();
			layingParts?.Lap("marking what's kept clear and what's bridged");
			yield return(true);
			layingStep = "finding the paths";
			if (!StillLaying(view, min, max))
			{
				yield break;
			}
			// The paths and the bonfire's spot are worked out before the ground is reshaped or anything is built or
			// painted, so a farm with no room for its bonfire gets none of it but the ground under its buildings
			List<List<Vector3>> legs = new List<List<Vector3>>();
			List<Vector3> path = new List<Vector3>();
			List<Bridge> bridges = new List<Bridge>();
			List<Vector3> linked = new List<Vector3>();
			int laid = 0;
			// The bonfire takes its spot in the middle of the houses before the paths are found, so they go around it
			bool hasFire = FindBonfire(farm, out Vector3 standingFire);
			VillageBlueprints.Design fireDesign = (hasFire ? null : VillageBlueprints.BonfireFor(biome));
			float fireRoom = BlueprintPlan.BonfireRoom((fireDesign != null) ? fireDesign.Half : Vector2.zero, BonfireRadius, FlattenReach);
			Vector3 fireSpot = farm;
			bool flatten = false;
			bool inMiddle = (!hasFire && grid.FindMiddleSpot(farm, fireRoom, VillageLayout.PlazaRadius, levelOp != null, out fireSpot, out flatten));
			if (inMiddle)
			{
				grid.Mark(new List<Blocker> { new Blocker { Center = fireSpot, Radius = fireRoom, Kind = Kind.Avoid } });
			}
			foreach (KeyValuePair<int, int> edge in SpanningTree(houses))
			{
				List<Vector3> leg = grid.FindPath(houses[edge.Key], houses[edge.Value]);
				if (leg == null)
				{
					Plugin.Log.LogWarning("Couldn't find a path between the houses at " + Coords.Of(houses[edge.Key].Center) + " and " + Coords.Of(houses[edge.Value].Center));
					continue;
				}
				bridges.AddRange(grid.FindBridges(leg));
				legs.Add(leg);
				path.AddRange(leg);
				laid++;
			}
			foreach (House neighbor in neighborHouses)
			{
				House own = houses[0];
				foreach (House house in houses)
				{
					if (Utils.DistanceXZ(house.Center, neighbor.Center) < Utils.DistanceXZ(own.Center, neighbor.Center))
					{
						own = house;
					}
				}
				List<Vector3> link = grid.FindPath(own, neighbor);
				if (link == null)
				{
					Plugin.Log.LogWarning("Couldn't find a path from the village at " + Coords.Of(farm) + " to the one at " + Coords.Of(neighbor.Center));
					continue;
				}
				bridges.AddRange(grid.FindBridges(link));
				legs.Add(link);
				path.AddRange(link);
				linked.Add(neighbor.Center);
			}
			grid.MarkPath(path);
			if (!hasFire && !inMiddle)
			{
				Plugin.Log.LogInfo("Found no room for a bonfire in the middle of the village at " + Coords.Of(farm) + ", so it goes on the nearest open ground. Ground ruled out, " + grid.WhyNoOpenSpot(farm, fireRoom, 0f, VillageLayout.PlazaRadius - fireRoom, FlattenLimit));
			}
			if (!hasFire && !inMiddle && !FindFireSpot(grid, farm, fireRoom, out fireSpot, out flatten))
			{
				// With no open ground left, the fire goes where the ground takes the least leveling, so a farm whose houses
				// are built still becomes a village
				string why = grid.WhyNoOpenSpot(farm, fireRoom, 0f, BonfireSearch, FlattenLimit);
				if (levelOp == null || !grid.FindLevelableSpot(farm, fireRoom, BonfireSearch, out fireSpot))
				{
					// Its buildings stand on the ground fitted to them, like a Swamp house's stilts, which would break
					// without it
					Reshape(grid, min, max, blockers);
					LevelBlueprintFloors(groundFloors);
					Abandon(zdo, farm, min, max, why);
					yield break;
				}
				flatten = true;
				TestLog.Count("Troubles", "village bonfire on leveled ground with no open ground left");
				Plugin.Log.LogWarning("Found no open ground for a bonfire near " + Coords.Of(farm) + ", so it's built at " + Coords.Of(fireSpot, "F1") + ", " + Utils.DistanceXZ(fireSpot, farm).ToString("F1") + "m out, on ground leveled for it. Ground ruled out, " + why);
			}
			yield return(true);
			layingStep = "finding the sites and lights";
			if (!StillLaying(view, min, max))
			{
				yield break;
			}
			VillagePortals.Site portalSite = null;
			if (portal != null)
			{
				portalSite = VillagePortals.FindSite(grid, farm, (hasFire ? (Vector3?)null : fireSpot), path, houses);
				if (portalSite != null && portalSite.Leg != null)
				{
					bridges.AddRange(grid.FindBridges(portalSite.Leg));
					legs.Add(portalSite.Leg);
					path.AddRange(portalSite.Leg);
				}
			}
			// Half the villages from the Black Forest on get a training circle, with a path of its own, before the lights
			// are found so they light its path too
			VillageTraining.Site training = null;
			if (VillageTraining.GetsCircle(VillageCooking.BiomeAt(farm)) && Random.value < VillageTraining.CircleChance)
			{
				training = VillageTraining.FindSite(grid, farm, (hasFire ? standingFire : fireSpot), path);
				if (training != null && training.Leg != null)
				{
					bridges.AddRange(grid.FindBridges(training.Leg));
					legs.Add(training.Leg);
					path.AddRange(training.Leg);
				}
			}
			if (dock != null)
			{
				List<Vector3> dockLeg = VillageDocks.FindLeg(grid, dock, path, (hasFire ? standingFire : fireSpot), farm);
				if (dockLeg != null)
				{
					bridges.AddRange(grid.FindBridges(dockLeg));
					legs.Add(dockLeg);
					path.AddRange(dockLeg);
				}
			}
			// A walled village's gates go where its other paths cross the wall, and those no path runs through get their own
			VillageStakeWall.Plan wall = null;
			if (VillageStakeWall.GetsWall(VillageCooking.BiomeAt(farm)))
			{
				wall = VillageStakeWall.Find(grid, farm, zdo.GetFloat(VillageFarmhouses.FenceKey, 0f), VillageStakeWall.Backs(pens, farm), legs, (hasFire ? standingFire : fireSpot), () => Random.Range(0f, 2f * Mathf.PI), VillageStakeWall.Footprints(farm, houses, plots, pens, zdo));
				foreach (List<Vector3> gateLeg in wall.Legs)
				{
					bridges.AddRange(grid.FindBridges(gateLeg));
					legs.Add(gateLeg);
					path.AddRange(gateLeg);
				}
			}
			// A village of the Mistlands lights its ground with wisps, found once the portal's path is in
			VillageWisps.Plan wisps = null;
			if (VillageWisps.GetsWisps(biome))
			{
				wisps = VillageWisps.Find(grid, (hasFire ? standingFire : fireSpot), farm, zdo.GetFloat(VillageFarmhouses.FenceKey, VillageFarmhouses.FenceRadiusMax), legs);
			}
			// A village of the Deep North has an Eternal Pyre for the embers its ember charges take
			VillagePyre.Plan pyre = (VillagePyre.GetsPyre(biome) ? VillagePyre.Find(grid, (hasFire ? standingFire : fireSpot)) : null);
			// A village whose biome has wild food that grows back plants a patch of it
			VillageForagePatch.Plan forage = VillageForagePatch.Find(grid, (hasFire ? standingFire : fireSpot), biome);
			// Any other village lights the doors of its houses and its paths with torches, within its core, leaving out
			// the outposts and the paths that run out of it
			string torchPrefab = VillageLighting.TorchPrefab(biome);
			List<Vector3> torches = null;
			if (!VillageWisps.GetsWisps(biome))
			{
				List<House> core = Village.Core(farmhouses, houses);
				Village.Reach(core, farm, out Vector3 coreMiddle, out float coreRadius);
				torches = VillageLighting.FindAtDoors(grid, core.FindAll((House house) => !VillageBlueprints.IsBlueprintHouse(zdo, house)), blockers, legs);
				torches.AddRange(VillageLighting.Find(grid, legs, (hasFire ? standingFire : fireSpot), coreMiddle, coreRadius, torches));
			}
			yield return(true);
			layingStep = "reshaping the ground";
			if (!StillLaying(view, min, max))
			{
				yield break;
			}
			layingParts = (TestLog.On ? new StepTimer() : null);
			Reshape(grid, min, max, blockers);
			// The blueprint buildings' ground floors are set on the ground the reshaping leaves around them
			LevelBlueprintFloors(groundFloors);
			yield return(true);
			// The fields, pens and windmill are leveled together before anything is built, so building each one has no
			// ground to rebuild
			List<FarmFields.LeveledPlot> grounds = plots.ConvertAll((FarmPlots.Plot plot) => new FarmFields.LeveledPlot { Center = plot.Center, Yaw = plot.Yaw, Half = FarmPlots.FenceHalf(plot.Beds.Count), GateWay = true });
			grounds.AddRange(pens.ConvertAll((FarmPens.Pen pen) => new FarmFields.LeveledPlot { Center = pen.Center, Yaw = pen.Yaw, Half = FarmPens.Half(pen.Animal), GateWay = true }));
			if (FarmMill.Planned(zdo, out millSpot, out millYaw))
			{
				grounds.Add(new FarmFields.LeveledPlot { Center = millSpot, Yaw = millYaw, Half = FarmMill.GroundHalf(VillageCooking.BiomeAt(zdo.GetPosition())) });
			}
			if (grounds.Count > 0)
			{
				layingStep = "leveling the fields and pens";
				if (!StillLaying(view, min, max))
				{
					yield break;
				}
				layingParts = (TestLog.On ? new StepTimer() : null);
				int moved = FarmFields.LevelAll(grounds);
				layingParts?.Lap("leveling and rebuilding the ground");
				Plugin.Log.LogInfo("Leveled " + moved + " ground points of the village at " + Coords.Of(farm) + " for its " + grounds.Count + " fields, pens and windmills");
				yield return(true);
			}
			layingStep = "building";
			if (!StillLaying(view, min, max))
			{
				yield break;
			}
			layingParts = (TestLog.On ? new StepTimer() : null);
			int snow = 0;
			int built = 0;
			int walks = 0;
			int floors = 0;
			int insides = 0;
			int cleared = 0;
			// The terrain operations are applied as they come and each zone's terrain saved once they're all in, so the
			// ground and everything built on it comes out as if each were saved on its own
			TerrainBatch.Begin();
			try
			{
				// Before the paths, so their paint goes on over the cleared ground
				snow = ClearSnow(zdo, farm, houses, min, max);
				layingParts?.Lap("clearing the snow");
				Paint(legs);
				foreach (Vector3 neighbor in linked)
				{
					Plugin.Log.LogInfo("Laid a path from the village at " + Coords.Of(farm) + " to the farmhouse at " + Coords.Of(neighbor));
				}
				layingParts?.Lap("painting the paths");
				built = BuildBridges(farm, bridges, BridgePieceAt(farm));
				layingParts?.Lap("building the bridges");
				walks = BuildBoardwalks(farm, boardwalks);
				layingParts?.Lap("building the boardwalks");
				floors = PaintFloors(zdo, houses, blockers);
				insides = PaintInsides(zdo, houses);
				layingParts?.Lap("painting under the floors");
				cleared = Clear(blockers, path);
				if (!hasFire)
				{
					cleared += Clear(blockers, new List<Vector3> { fireSpot }, fireRoom);
				}
				layingParts?.Lap("clearing the paths");
				if (portal != null)
				{
					VillagePortals.Build(portal, portalSite, zdo, farm);
					layingParts?.Lap("the portal");
				}
				if (!hasFire)
				{
					PlaceBonfire(fireSpot, flatten, fireDesign);
					layingParts?.Lap("the bonfire");
				}
				if (training != null)
				{
					VillageTraining.Build(training, zdo, farm);
					layingParts?.Lap("the training circle");
				}
				if (wisps != null)
				{
					VillageWisps.Build(wisps, farm);
					layingParts?.Lap("the wisps");
				}
				if (pyre != null)
				{
					VillagePyre.Build(pyre, farm);
					layingParts?.Lap("the pyre");
				}
				if (forage != null)
				{
					VillageForagePatch.Build(forage, farm);
					layingParts?.Lap("the forage patch");
				}
				if (torches != null)
				{
					VillageLighting.Build(torchPrefab, torches, farm);
					layingParts?.Lap("the torches");
				}
				FarmFields.Build(plots, zdo, farm);
				layingParts?.Lap("the fields");
				FarmPens.Build(pens, zdo, farm);
				layingParts?.Lap("the pens");
				FarmMill.Build(zdo, farm);
				layingParts?.Lap("the mill");
				// After the pens, whose backs it runs along
				if (wall != null)
				{
					VillageStakeWall.Build(farm, wall, pens);
					layingParts?.Lap("the stake wall");
				}
			}
			finally
			{
				TerrainBatch.End();
				layingParts?.Lap("saving the ground");
			}
			// The dock itself is built with the boat, once the water's zones have loaded (see VillageShoreBoat)
			if (dock != null)
			{
				VillageDocks.Write(zdo, dock);
			}
			zdo.Set(PathsLaidKey, true);
			zdo.Set(BridgedKey, true);
			// Its pieces are put right on the ground the paths reshaped, once it's in place (see VillageSupport)
			VillageSupport.NoteLaid(zdo);
			Plugin.Log.LogInfo("Laid " + laid + " paths between " + houses.Count + " houses of the village at " + Coords.Of(farm) + ", building " + built + " bridges over the water and " + walks + " boardwalks out to ladders, clearing " + cleared + " things off them and painting under " + floors + " floor pieces and across the insides of " + insides + " blueprint buildings, after clearing " + wilds + " trees, bushes, rocks and logs and " + creatures + " wild creatures around the farm" + ((snow > 0) ? " and the deep snow at " + snow + " spots" : ""));
		}

		/// <summary>
		/// Checks whether one village comes before another by position, west to east and then south to north, which
		/// decides which of two neighbors joins them
		/// </summary>
		/// <param name="farm">One village's farm</param>
		/// <param name="other">The other's</param>
		/// <returns>True when the first comes first</returns>
		internal static bool ComesFirst(Vector3 farm, Vector3 other)
		{
			if (Mathf.Abs(farm.x - other.x) > 0.5f)
			{
				return(farm.x < other.x);
			}
			return(farm.z < other.z);
		}

		/// <summary>
		/// Finds the farmhouse of a neighboring village nearest a point, from what its generator noted
		/// </summary>
		/// <param name="farm">Where the neighbor's farm stands</param>
		/// <param name="toward">The point</param>
		/// <param name="nearest">The farmhouse</param>
		/// <returns>False when the neighbor's generator isn't loaded or noted no farmhouses - a farm without vikings - or
		/// it stays abandoned</returns>
		private static bool FindNearestFarmhouse(Vector3 farm, Vector3 toward, out House nearest)
		{
			nearest = new House();
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				ZDO zdo = instance.Key;
				if (zdo.GetPrefab() != GeneratorHash || Utils.DistanceXZ(zdo.GetPosition(), farm) > GeneratorReach)
				{
					continue;
				}
				byte[] bytes = zdo.GetByteArray(HousesKey);
				if (bytes == null || zdo.GetBool(AbandonedKey))
				{
					return(false);
				}
				List<House> houses = ReadHouses(bytes);
				if (houses.Count == 0)
				{
					return(false);
				}
				nearest = houses[0];
				foreach (House house in houses)
				{
					if (Utils.DistanceXZ(house.Center, toward) < Utils.DistanceXZ(nearest.Center, toward))
					{
						nearest = house;
					}
				}
				return(true);
			}
			return(false);
		}

		/// <summary>
		/// Leaves a farm with no ground for its bonfire as an abandoned farm - marking its generator so it's no
		/// village, its paths are never laid and no other village's path leads to it, and taking away any PC vikings
		/// that came to it before it was found to have no room
		/// </summary>
		/// <param name="generator">The generator's ZDO, owned by this client</param>
		/// <param name="farm">Where the generator stands</param>
		/// <param name="min">The lowest corner of the area its paths would have been laid across</param>
		/// <param name="max">The highest corner of it</param>
		/// <param name="why">Why no ground was open for its bonfire, for the log (see Grid.WhyNoOpenSpot)</param>
		private static void Abandon(ZDO generator, Vector3 farm, Vector3 min, Vector3 max, string why)
		{
			generator.Set(AbandonedKey, true);
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear((min + max) / 2f, Utils.DistanceXZ(min, max) / 2f + AbandonReach, zdos);
			int removed = 0;
			foreach (ZDO zdo in zdos)
			{
				Vector3 village = zdo.GetVec3(Village.VillageKey, Vector3.zero);
				if (!VikingCore.IsPlayerLikePrefab(zdo.GetPrefab()) || village == Vector3.zero || Utils.DistanceXZ(village, farm) > GeneratorReach)
				{
					continue;
				}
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
				removed++;
			}
			Plugin.Log.LogWarning("Found no ground for a bonfire near " + Coords.Of(farm) + ", even leveled, so the farm stays abandoned - took away its " + removed + " vikings. Ground ruled out, " + why);
		}

		/// <summary>
		/// Finds a village's bonfire already burning within BonfireSearch of a point
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="at">Set to where the bonfire stands, or the point when there's none</param>
		/// <returns>True when one does</returns>
		private static bool FindBonfire(Vector3 point, out Vector3 at)
		{
			at = point;
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				if (instance.Key.GetBool(BonfireKey) && Utils.DistanceXZ(instance.Key.GetPosition(), point) <= BonfireSearch)
				{
					at = instance.Key.GetPosition();
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// How many bytes a list of noted houses' count takes, and each house - its middle, half size, half its width and
		/// depth, and which way it's turned
		/// </summary>
		private const int HouseCountBytes = 4;
		private const int HouseBytes = 28;

		/// <summary>
		/// Reads the farmhouses noted in a farm's generator, as Village.WriteHouses writes them - none from nothing, and
		/// only the houses fully written from a list cut short
		/// </summary>
		/// <param name="bytes">The noted farmhouses, or null</param>
		/// <returns>The farmhouses</returns>
		public static List<House> ReadHouses(byte[] bytes)
		{
			List<House> houses = new List<House>();
			if (bytes == null || bytes.Length < HouseCountBytes)
			{
				return(houses);
			}
			ZPackage pkg = new ZPackage(bytes);
			int count = Mathf.Min(pkg.ReadInt(), (bytes.Length - HouseCountBytes) / HouseBytes);
			for (int i = 0; i < count; i++)
			{
				House house = new House();
				house.Center = pkg.ReadVector3();
				house.HalfSize = pkg.ReadSingle();
				house.Half = new Vector2(pkg.ReadSingle(), pkg.ReadSingle());
				house.Yaw = pkg.ReadSingle();
				houses.Add(house);
			}
			return(houses);
		}
	}
}
