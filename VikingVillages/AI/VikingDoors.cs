using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Walks PC vikings in and out of houses through their doors, opening a closed door in a viking's way and
	/// closing it behind them - keeping right through the doorway while anyone's around, so one coming the other way
	/// passes on its left
	/// </summary>
	/// <remarks>
	/// A closed door's collider is on the piece layer the navmesh is built from, so it walls off the doorway and a house
	/// with its doors shut is an island of navmesh of its own. Opening a door doesn't rebuild the navmesh either - a tile
	/// is only rebuilt when something pathfinds near it and it's been 10 seconds since its last build, one tile at a
	/// time - so a path through a doorway can lag well behind the door. Steer has a viking pathfind to a point just
	/// before the door on its side, then walk straight through the doorway to a point just past it, which needs no
	/// navmesh, while Update opens the door as the viking comes up to it.
	///
	/// A house is worked out from each door on its own: either side of the door that's walled in all around, with a roof
	/// over it, is a room, and a point is in that room when it's on that side of the door and can see the point just
	/// inside it. That covers an interior door between two rooms as well as an outer door.
	///
	/// A double door - two wings like wooden gates, each with its post on its outer side, whose leaves meet in the
	/// middle of one doorway - is one door to the vikings: its first wing stands for both (see DoorInfo.Door), its
	/// doorway's middle is between the wings, and opening or closing it moves both
	/// </remarks>
	internal static class VikingDoors
	{
		/// <summary>
		/// How far in front of a viking a closed door gets opened, in meters from the door's plane
		/// </summary>
		internal const float OpenReach = 1.5f;

		/// <summary>
		/// How far to either side of a doorway's middle a viking still walks through it, in meters - a double door's
		/// doorway reaches farther (see DoorInfo.HalfWidth)
		/// </summary>
		internal const float DoorwayHalfWidth = 0.9f;

		/// <summary>
		/// The least and most a double door's wings stand apart, middle to middle, how far one can stand out of the
		/// other's plane or above or below it, all in meters, and the cosine of the widest angle between one's facing and
		/// straight opposite the other's (see DoorGeometry.PairsWith)
		/// </summary>
		internal const float PairSpacingMin = 1.6f;
		internal const float PairSpacingMax = 2.4f;
		internal const float PairOffset = 0.3f;
		internal const float PairFacing = 0.985f;

		/// <summary>
		/// The cosine of the widest angle between a viking's heading and straight through a door that has it open the door
		/// </summary>
		internal const float HeadingCosine = 0.5f;

		/// <summary>
		/// How far past a door a viking has to be before it closes the door, and how close a character has to be to a
		/// doorway's middle to be standing in it, in meters
		/// </summary>
		internal const float CloseClearance = 2.5f;
		internal const float DoorwayRadius = 1.5f;

		/// <summary>
		/// How far from the middle of a pen's or field's gate a viking has to be before it closes the gate, in meters - a
		/// little less than it gets across the 2 meters of ground between two of a city farm's fences (see CityFarms.Gap),
		/// where the open gate's leaf bars its way along the lane, and out past where the leaf swings
		/// </summary>
		internal const float GateClearance = 1.9f;

		/// <summary>
		/// Where a viking that's come through a single pen's or field's gate steps to before going on its way, so the gate
		/// can shut without its leaf sweeping them back into the gateway - how far to the side of the gateway's middle,
		/// away from the hinge, and how far out from it, in meters - and how far out it steps instead where there's no
		/// ground to walk on that way
		/// </summary>
		internal const float StepClearAside = 2.5f;
		internal const float StepClearOut = 1.5f;
		internal const float StepClearAhead = 2.3f;

		/// <summary>
		/// The longest a viking steps clear of a gate for, in seconds, how close to the point it steps to it stops, and how
		/// far to the side an open gate's leaf has to hang to tell which side its hinge is on, in meters
		/// </summary>
		private const float StepClearTimeout = 3f;
		private const float StepClearReach = 0.4f;
		internal const float LeafAside = 0.2f;

		/// <summary>
		/// How long a viking waits to get through a door they opened before closing it wherever they are, in seconds,
		/// unless their way still goes through the door
		/// </summary>
		private const float OpenTimeout = 30f;

		/// <summary>
		/// How far along its way a viking can be from a wall's gate and still have it left open for it, in meters, and how
		/// long after its way last went through the gate it still counts as on its way, in seconds, so a swing or a path
		/// being found again doesn't shut the gate on it
		/// </summary>
		private const float LeaveOpenReach = 12f;
		private const float WantedFor = 2f;

		/// <summary>
		/// How long after opening or closing a door a viking waits before trying it again, in seconds, while the door
		/// swings
		/// </summary>
		private const float SwingWait = 1.5f;

		/// <summary>
		/// How many doors the doors looked through hold before the ones that are gone are dropped as another wakes, on
		/// top of twice what's left after the last time
		/// </summary>
		private const int PruneMin = 256;

		/// <summary>
		/// How far out from a door the points a viking walks between on either side stand, in meters
		/// </summary>
		internal const float StepOut = 1.2f;

		/// <summary>
		/// How close to the point before a door a viking has to come to start walking through the doorway, in meters,
		/// and the longest it walks straight for before looking again, in seconds
		/// </summary>
		internal const float CrossStart = 1.5f;
		private const float CrossTimeout = 6f;

		/// <summary>
		/// How far a door is looked for around a point, and how far from a door a point in its room can be, in meters
		/// </summary>
		private const float DoorRange = 25f;
		internal const float RoomReach = 15f;

		/// <summary>
		/// How far above or below a viking a door can be and still be its door, in meters
		/// </summary>
		internal const float FloorReach = 1.5f;

		/// <summary>
		/// How far above a door's floor a point has to stand to be on an upper floor, over the room beside the door rather
		/// than on its floor, in meters - more than a step or a stair's landing, less than a storey
		/// </summary>
		internal const float UpperFloorRise = 2f;

		/// <summary>
		/// How high above a point on an upper floor it's checked for a roof overhead, about a body's middle, in meters
		/// </summary>
		private const float UpperRoofHeight = 1f;

		/// <summary>
		/// How long a viking's route is kept before it's worked out again, in seconds, and how far its target can move
		/// before then, in meters
		/// </summary>
		private const float RouteRefresh = 0.25f;
		private const float RouteTargetMove = 0.5f;

		/// <summary>
		/// How long a route worked out with no room on either side - neither the viking nor its target in a room - is
		/// kept, in seconds, and how far the viking can move before then, in meters
		/// </summary>
		private const float QuietRouteRefresh = 1f;
		private const float QuietRouteMove = 2f;

		/// <summary>
		/// How long what's either side of a door is kept before it's looked at again, in seconds - each door's for this
		/// give or take DoorRefreshSpread of it (see DoorGeometry.InfoLife), so doors first worked out together aren't
		/// all worked out again together
		/// </summary>
		internal const float DoorRefresh = 30f;
		internal const float DoorRefreshSpread = 0.25f;

		/// <summary>
		/// How many doors whose info has run out are worked out again in one frame - the rest keep what they had until a
		/// later frame, while a door with no info at all is always worked out at once
		/// </summary>
		internal const int InfoRefreshesPerFrame = 2;

		/// <summary>
		/// How long the doors found around a viking for opening the one it walks into are kept, in seconds, and how far
		/// it can move before then, in meters - looked for that much farther than they open from, so every door near
		/// enough to open from where it stands now is among them
		/// </summary>
		private const float NearDoorsLife = 0.5f;
		private const float NearDoorsMove = 1f;

		/// <summary>
		/// How far past a barracks' walls a doorway still counts as in it, in meters - a door stands in the wall, and a
		/// back door in its porch
		/// </summary>
		private const float BarracksPadding = 1.5f;

		/// <summary>
		/// How far the rays that look for walls around a side of a door reach, in meters, how many there are, and the
		/// height above the floor they're cast from
		/// </summary>
		private const float WallReach = 12f;
		private const int WallRays = 8;
		private const float WallRayHeight = 1.5f;

		/// <summary>
		/// How far the ray that looks for a roof over a side of a door reaches, in meters
		/// </summary>
		private const float RoofReach = 10f;

		/// <summary>
		/// The score a side of a door needs to be a room - one for each wall ray that hits and one for a roof - and the
		/// lower score that's enough when the other side scores no more than OpenScore
		/// </summary>
		internal const int RoomScore = 8;
		internal const int PartRoomScore = 6;
		internal const int OpenScore = 3;

		/// <summary>
		/// The heights above the floor a room is looked across at, in meters - over a table, and over most else
		/// </summary>
		internal static readonly float[] SightHeights = { 1.0f, 1.6f };

		/// <summary>
		/// The heights above the floor a pen inside its gate is looked across at, in meters - low, in the middle and high
		/// on a fence, all below its top, so a spot past the pen's fence is never seen as in the pen and the gaps between
		/// its rails don't hide it (see DoorGeometry.PenSightEnds)
		/// </summary>
		internal static readonly float[] PenSightHeights = { 0.25f, 0.5f, 0.8f };

		/// <summary>
		/// The ends of the lines a pen is looked across at for one of the PenSightHeights (see DoorGeometry.PenSightEnds)
		/// </summary>
		private static readonly Vector3[] penEnds = new Vector3[2];

		/// <summary>
		/// The points on a body a room is looked into at (see DoorGeometry.BodySightPoints)
		/// </summary>
		private static readonly Vector3[] bodyPoints = new Vector3[3];

		/// <summary>
		/// What's either side of a door
		/// </summary>
		internal class DoorInfo
		{
			/// <summary>
			/// The door this was worked out for - for a double door, its first wing, which stands for both - and the
			/// double door's other wing, or null for a door of one wing
			/// </summary>
			public Door Door;
			public Door Partner;

			/// <summary>
			/// The floor in the middle of the doorway
			/// </summary>
			public Vector3 Floor;

			/// <summary>
			/// How far to either side of the doorway's middle a viking still walks through it, in meters - DoorwayHalfWidth,
			/// and for a double door half the way between its wings' middles on top
			/// </summary>
			public float HalfWidth = DoorwayHalfWidth;

			/// <summary>
			/// The door's forward direction, level
			/// </summary>
			public Vector3 Facing;

			/// <summary>
			/// Whether the side the door faces is a room, and whether the side behind it is
			/// </summary>
			public bool FrontRoom;
			public bool BackRoom;

			/// <summary>
			/// How walled in the side the door faces scored, and the side behind it (see SideScore)
			/// </summary>
			public int FrontScore;
			public int BackScore;

			/// <summary>
			/// Whether the rooms were settled with the door shut yet (see DoorGeometry.ShutRoomSides), and the rooms found
			/// then - kept while it stands open, since an open door joins the ground either side of it
			/// </summary>
			public bool SidesFoundShut;
			public bool ShutFrontRoom;
			public bool ShutBackRoom;

			/// <summary>
			/// Whether the side the door faces is a dead end, and whether the side behind it is - a part of its house left
			/// only back through this door, like a closed-in balcony (see FindDeadEnds). Worked out with the door shut and
			/// kept while it stands open, so they only hold while SidesFoundShut does
			/// </summary>
			public bool FrontDeadEnd;
			public bool BackDeadEnd;

			/// <summary>
			/// Whether each side was found cut off from every other door of the house, or null before it's known (see
			/// CutOffFromDoors), with the house's middle and its other doors then, and when it's looked at again even with
			/// those the same, in Time.time seconds
			/// </summary>
			public bool? FrontCutOff;
			public bool? BackCutOff;
			public Vector3 CutOffHouse;
			public List<Door> CutOffDoors = new List<Door>();
			public float CutOffUntil;

			/// <summary>
			/// Whether the rooms found with the door shut come from the way to the open ground, which made them other than
			/// the scores did (see DoorGeometry.RoomSides)
			/// </summary>
			public bool ByOpenGround;

			/// <summary>
			/// The city whose barracks the door is in, whose doors the vikings leave open while no raid is on it, or null
			/// for any other door (see KeptOpen)
			/// </summary>
			public Village Barracks;

			/// <summary>
			/// For a barracks' door, how its rooms were last written to the log as worked out (see LogBarracksSides), or
			/// null before they were
			/// </summary>
			public string BarracksSides;

			/// <summary>
			/// How its sides that reach the open ground only through another of its house's doors while it's shut, but
			/// aren't rooms, were last written to the log (see NoteThroughOther), or null while it has none
			/// </summary>
			public string ThroughOtherNote;

			/// <summary>
			/// What was last written to the log about its navmesh leading to the open ground past it while it's shut (see
			/// NoteStaleWays), or null while it doesn't
			/// </summary>
			public string StaleWaysNote;

			/// <summary>
			/// Whether the door is a pen's gate - one side of it inside a pen or a city's field as the farm was laid out,
			/// or else fenced in and open to the sky (see DoorGeometry.PenSides) and not the outside of a house (see
			/// OutsideHouse), which counts as a room, so the vikings go through the gate rather than jumping the fence
			/// </summary>
			public bool Gate;

			/// <summary>
			/// The fenced-in side last found to be the outside of a house (see OutsideHouse), 1 for the side the door faces
			/// or -1 for behind it, or 0 for none - kept while the navmesh there is being built again and shows no way
			/// </summary>
			public int OutsideSide;

			/// <summary>
			/// What its fenced-in side was last written to the log as taken for (see NoteFencedSide), or null before it was
			/// </summary>
			public string FencedSideNote;

			/// <summary>
			/// For a pen's gate, whether the pen is on the side the gate faces, and whether it's on the side behind it
			/// </summary>
			public bool FrontPen;
			public bool BackPen;

			/// <summary>
			/// How far the doorway's frame stands from its middle on its narrower side, in meters - ClearReach when nothing
			/// is found that near (see MeasureClearHalf)
			/// </summary>
			public float ClearHalf;

			/// <summary>
			/// When this is worked out again, in Time.time seconds
			/// </summary>
			public float Until;
		}

		/// <summary>
		/// A room beside a door - the door, what's either side of it, and the side of it the room is on, 1 for the side
		/// it faces or -1 for behind
		/// </summary>
		internal struct Room
		{
			public Door Door;
			public DoorInfo Info;
			public int Side;
		}

		/// <summary>
		/// A door a viking opened, which it closes once it's through
		/// </summary>
		private class OpenedDoor
		{
			/// <summary>
			/// The door
			/// </summary>
			public Door Door;

			/// <summary>
			/// The side of the door the viking opened it from
			/// </summary>
			public int Side;

			/// <summary>
			/// When the door times out, after which the viking closes it once their way no longer goes through it, in
			/// Time.time seconds
			/// </summary>
			public float Until;

			/// <summary>
			/// Whether another viking left the door open for it (see LeaveToNext), and when its way last went through the
			/// door, in Time.time seconds
			/// </summary>
			public bool Left;
			public float WantedAt;
		}

		/// <summary>
		/// What a viking is doing with doors
		/// </summary>
		private class VikingState
		{
			/// <summary>
			/// The doors it opened and hasn't closed yet
			/// </summary>
			public readonly List<OpenedDoor> Opened = new List<OpenedDoor>();

			/// <summary>
			/// The door it's walking straight through, or null, the point past it it's walking to, the side of the
			/// door that point is on, how far to the side of the doorway's middle it goes through (see
			/// DoorGeometry.Lateral), and when it stops walking straight, in Time.time seconds
			/// </summary>
			public Door CrossDoor;
			public Vector3 CrossTo;
			public int CrossSide;
			public float CrossLane;
			public float CrossUntil;

			/// <summary>
			/// The gate it's stepping clear of after coming through it, or null, the point it steps to, and when it stops
			/// even if the gate still stands open, in Time.time seconds
			/// </summary>
			public Door ClearDoor;
			public Vector3 ClearTo;
			public float ClearUntil;

			/// <summary>
			/// The door its route goes through next, or null when it needs none, the side of the door it's coming
			/// from, the target the route was worked out for, and when it's worked out again, in Time.time seconds
			/// </summary>
			public Door RouteDoor;
			public int RouteSide;
			public Vector3 RouteTarget;
			public float RouteUntil;

			/// <summary>
			/// The lane through its route's door it's heading for (see DoorGeometry.Lateral), and how many lanes it had
			/// to pick from
			/// </summary>
			public float RouteLane;
			public int RouteLanes = 1;

			/// <summary>
			/// Where it stood when its route was worked out, which is worked out again once it's moved QuietRouteMove from
			/// there
			/// </summary>
			public Vector3 RouteFrom;

			/// <summary>
			/// The door its route last left out for standing wholly on another floor than it and its target (see
			/// DoorOnOtherFloor), so that's written to the log once rather than each time its route is worked out
			/// </summary>
			public Door OtherFloorDoor;

			/// <summary>
			/// The house's outer door its route last went in by once every door of the rooms its target was seen in was
			/// left out (see FindRoute), so that's written to the log once rather than each time its route is worked out
			/// </summary>
			public Door HouseDoorTaken;

			/// <summary>
			/// The door its route last left out because its own path leaves the room another way (see
			/// PathLeavesAnotherWay), so that's written to the log once rather than each time its route is worked out
			/// </summary>
			public Door OwnPathDoor;

			/// <summary>
			/// The doors whose rooms it was found in past RoomReach (see FindRoomsPastReach), so that's written to the log
			/// once for each door rather than each time its route is worked out
			/// </summary>
			public readonly HashSet<Door> PastReachDoors = new HashSet<Door>();

			/// <summary>
			/// The shut doors it was seen from inside while standing outside their rooms (see SeenIntoOnly), so that's
			/// written to the log once for each door rather than each time it's worked out
			/// </summary>
			public readonly HashSet<Door> SeenIntoDoors = new HashSet<Door>();

			/// <summary>
			/// The shut doors its route left its room through, written to the log once for each target rather than each
			/// time its route is worked out (see NoteShutDoorOut)
			/// </summary>
			public readonly LoggedGates ShutDoorsOut = new LoggedGates();

			/// <summary>
			/// The gates its route left out for coming through them from the pen side (see ComesFromPen), written to the
			/// log and counted once for each target rather than each time its route is worked out
			/// </summary>
			public readonly LoggedGates PenSideGates = new LoggedGates();

			/// <summary>
			/// The gates its route left out for going through them into a pen its target isn't in (see GoesIntoPen),
			/// written to the log and counted once for each target rather than each time its route is worked out
			/// </summary>
			public readonly LoggedGates PenPastGates = new LoggedGates();

			/// <summary>
			/// The doors its route left out for going through them into a dead end its target isn't in (see GoesIntoDeadEnd),
			/// written to the log and counted once for each target rather than each time its route is worked out
			/// </summary>
			public readonly LoggedGates DeadEndDoors = new LoggedGates();

			/// <summary>
			/// The doors into its target's rooms it was found to have no way to the point before (see NoWayToDoor), and
			/// until when that's kept wherever it stands, in Time.time seconds
			/// </summary>
			public readonly Dictionary<Door, float> NoWayDoors = new Dictionary<Door, float>();

			/// <summary>
			/// The doors into its target's rooms its own path reached the target without (see PathGoesInAnotherWay), until
			/// when each is kept left out, in Time.time seconds, and the target they were left out for
			/// </summary>
			public readonly Dictionary<Door, float> OwnWayInDoors = new Dictionary<Door, float>();
			public Vector3 OwnWayInTarget = Vector3.positiveInfinity;

			/// <summary>
			/// The doors left out that way, written to the log and counted once for each target rather than each time its
			/// route is worked out
			/// </summary>
			public readonly LoggedGates OwnWayInLogged = new LoggedGates();

			/// <summary>
			/// The doors found around it for opening the one it walks into (see Update), where it stood when they were
			/// found, and until when they're kept, in Time.time seconds
			/// </summary>
			public readonly List<Door> NearDoors = new List<Door>();
			public Vector3 NearFrom;
			public float NearUntil;

			/// <summary>
			/// When it last worked out its way through the doors (see Steer), in Time.time seconds, or -1 before it has -
			/// so the debug hover text tells a door state it's acting on from one left over from a walk it stopped, like a
			/// wait at a door it isn't walking through any more
			/// </summary>
			public float SteeredAt = -1f;

			/// <summary>
			/// Whether it's waiting beside a door for the doorway to clear, since when, in Time.time seconds, or -1 while
			/// it isn't, the door it's waiting at, and when it last waited there - so its wait carries on while it steps
			/// about beside the door
			/// </summary>
			public bool Waiting;
			public float WaitSince = -1f;
			public Door WaitDoor;
			public float LastWaited;

			/// <summary>
			/// Who it last waited for at a door and when their crossing ahead runs out, or -1 when they stood in the
			/// doorway, for the debug hover text (see BlockerText) - null once it goes through - and who and why, for
			/// the log
			/// </summary>
			public Character Blocker;
			public float BlockerCrossingUntil;
			public int BlockerKey;

			/// <summary>
			/// Who stands in the doorway it waits at, when that's what it waits for, or null
			/// </summary>
			public Character Standing;

			/// <summary>
			/// Whether it's lined up with the doorway it's crossing, after stepping in front of it from beside it
			/// </summary>
			public bool LinedUp;

			/// <summary>
			/// The door whose open leaf keeps it from starting through, since when, in Time.time seconds, or -1 before one
			/// has, and when the leaf last did (see HeldByLeaf)
			/// </summary>
			public Door LeafDoor;
			public float LeafSince = -1f;
			public float LeafLast;

			/// <summary>
			/// When it can next open or close a door to get itself unstuck (see Unstick), in Time.time seconds
			/// </summary>
			public float UnstickAt;

			/// <summary>
			/// The wall's gate it last left open while stuck in its swing, and when, in Time.time seconds (see NoteLeftOpen)
			/// </summary>
			public Door LeftOpen;
			public float LeftOpenAt;

			/// <summary>
			/// The door it last crossed and the side its crossings of it are counted toward (see
			/// DoorGeometry.CountCrossing), how many times it's crossed that door toward that side since when, in Time.time
			/// seconds, and where it was heading each of those times, for the log
			/// </summary>
			public Door LoopDoor;
			public int LoopSide;
			public int LoopCount;
			public float LoopSince;
			public readonly List<Vector3> LoopTargets = new List<Vector3>();

			/// <summary>
			/// The gate, or door standing open, it went back and forth through, which its way to the target it was
			/// heading for doesn't go through until when, in Time.time seconds, or null
			/// </summary>
			public Door SkipDoor;
			public Vector3 SkipTarget;
			public float SkipUntil;

			/// <summary>
			/// The target it went back and forth through a door toward and found cut off from where it stood (see
			/// NoteCrossing), the door, and when, in Time.time seconds, or -1 when there's none - its walk there gives up
			/// (see GivesUpCutOff)
			/// </summary>
			public Vector3 CutOffTarget;
			public Door CutOffDoor;
			public float CutOffAt = -1f;

			/// <summary>
			/// The target it kept walking to though it was found cut off, since a shut door leads in to it (see
			/// NoteCrossing), and until when, in Time.time seconds, going back and forth through a door toward it again
			/// gives up on it
			/// </summary>
			public Vector3 KeptOnTarget;
			public float KeptOnUntil;

			/// <summary>
			/// For the log of its route's door changing while it's on a ladder run's rungs (see LogLadderRoute) - when a
			/// "Door route:" line was last written for each door it turned to, by the door's name, and how many times its
			/// route's door changed there since the last line
			/// </summary>
			public readonly Dictionary<string, float> LadderRouteLogAt = new Dictionary<string, float>();
			public int LadderRouteTurns;
		}

		/// <summary>
		/// A viking crossing a door - who, the lane it goes through (see DoorGeometry.Lateral), and until when it's held,
		/// in Time.time seconds
		/// </summary>
		private class Crossing
		{
			public Character Viking;
			public float Lane;
			public float Until;
		}

		/// <summary>
		/// The vikings crossing each door toward each side (see Way), one to a lane - the others in its lane wait for it
		/// to get through the doorway (see DoorwayTaken)
		/// </summary>
		private static readonly Dictionary<Door, List<Crossing>>[] crossings = { new Dictionary<Door, List<Crossing>>(), new Dictionary<Door, List<Crossing>>() };

		/// <summary>
		/// How far to the side of the point before a door a viking waits for its way through the doorway to clear, so
		/// it's out of the way of whoever comes through, how far out from the door's plane counts as in the doorway, both
		/// in meters, and how long it waits before it goes through anyway, in seconds - squeezing past whoever's there
		/// (see CrowdPassing)
		/// </summary>
		internal const float WaitAside = 1.3f;
		internal const float DoorwayDepth = 0.6f;
		internal const float WaitMax = 5f;

		/// <summary>
		/// How far to the right of a doorway's middle a viking goes through it at most while anyone's around, leaving room
		/// on its left for someone coming the other way, how far from the doorway's middle anyone makes it keep right, and
		/// how far to the side of that way through someone standing in the doorway is out of it, in meters - a narrower
		/// doorway takes it less far right, or through its middle (see DoorGeometry.KeepRightLane)
		/// </summary>
		internal const float KeepRight = 0.45f;
		private const float KeepRightCompany = 8f;
		internal const float LaneClear = 0.6f;

		/// <summary>
		/// How far apart the lanes through a doorway wide enough for more than one run, middle to middle, in meters - a
		/// body's width and a little room between, so the vikings going one way through a pair of wooden gates go three
		/// abreast (see DoorGeometry.DoorLanes) - and how much farther out than the point before such a doorway a viking
		/// waits behind its lane, since the lanes take the doorway's whole width, leaving no room to wait beside it
		/// </summary>
		internal const float LaneSpacing = 1.1f;
		internal const float WaitBack = 1f;

		/// <summary>
		/// How far from a doorway's middle a viking coming at it looks for the lanes that are free to pick one, in meters
		/// - from farther it heads for the lane nearest it
		/// </summary>
		private const float LanePickReach = 4f;

		/// <summary>
		/// What a viking keeping right leaves between its body and the doorway's frame, in meters - room for a door's leaf
		/// swung open beside it, which stands inside the frame at its hinge (a wooden door's by 0.1m), and a margin beyond
		/// that - and the least way to the right of the doorway's middle worth keeping, since a way any nearer the middle
		/// leaves no room on its left for anyone else
		/// </summary>
		internal const float LeafRoom = 0.1f;
		internal const float FrameMargin = 0.05f;
		internal const float KeepRightMin = 0.15f;

		/// <summary>
		/// How far to either side of a doorway's middle its frame is looked for, and the heights above its floor it's
		/// looked for at, in meters (see MeasureClearHalf)
		/// </summary>
		internal const float ClearReach = 2f;
		private static readonly float[] ClearHeights = { 0.5f, 1.2f };

		/// <summary>
		/// A viking's body radius when it has no body collider, in meters - a player's, which vikings are made from
		/// </summary>
		internal const float BodyRadius = 0.49f;

		/// <summary>
		/// How far to either side of its way through a doorway a viking can start crossing straight through it from, and
		/// how much farther than that way from the doorway's middle, toward the doorway's edge, in meters - from farther it
		/// steps in front of the doorway first (see DoorGeometry.LinedUp)
		/// </summary>
		internal const float LineUpWidth = 0.4f;
		internal const float LineUpOuter = 0.15f;

		/// <summary>
		/// How far to either side of its way through a doorway a viking that lined up with it can drift before it steps in
		/// front of the doorway again, in meters - wider than LineUpWidth, so it doesn't turn back and forth between
		/// stepping in front and walking on (see DoorGeometry.DriftedAside)
		/// </summary>
		internal const float LineUpDrift = 0.6f;

		/// <summary>
		/// How long a viking can go without waiting at a door before its wait there starts over, in seconds
		/// </summary>
		internal const float WaitGap = 3f;

		/// <summary>
		/// How many times a viking crosses a door toward the same side within how long, in seconds, before the log notes
		/// it going back and forth through the door - and for a gate, how long after that it no longer goes through the
		/// gate to the target it was heading for
		/// </summary>
		internal const int LoopCrossings = 3;
		internal const float LoopWindow = 60f;

		/// <summary>
		/// How long after a viking keeps walking to a target found cut off, for a shut door that leads in to it, going
		/// back and forth through a door toward it again gives up on it, in seconds - longer than a viking going back and
		/// forth for good takes to be noted again (see DoorGeometry.CountCrossing), so its walk always ends
		/// </summary>
		internal const float KeepOnLife = LoopWindow * 3f;

		/// <summary>
		/// How far a target can be from the one a viking went back and forth through a gate for and still be that
		/// target, in meters
		/// </summary>
		private const float LoopTargetMove = 1f;

		/// <summary>
		/// Whether a room's door is left out of the way to a target - the path from just inside it leads back out through
		/// the doorway (see PathBackOut), the path from just past it leads back in (see PathBackIn), or the floor inside
		/// it has no way up or down (see NoWayUpInto and NoWayDown) - worked out for a door and a target, and until when
		/// it's kept, in Time.time seconds. For a path through the doorway, the door's stamp when it was worked out (see
		/// DoorStamp), and for a viking's spot, the viking it was worked out for, whose spots a few steps on use it too
		/// (see DoorGeometry.SameWalk)
		/// </summary>
		private class BackPath
		{
			public Door Door;
			public Vector3 Target;
			public bool Back;
			public float Until;
			public uint Stamp;
			public VikingState Viking;
		}

		/// <summary>
		/// The paths worked out from inside rooms' doors to the targets the vikings head for, and how long each is kept
		/// before it's worked out again, in seconds, since what stands around the door can change - dropped as soon as
		/// the door opens or closes, and one that doesn't lead back out worked out just after that kept for less, since
		/// the ground the vikings walk on can take a moment to open up through a door that was just opened, as is one
		/// whose search was given up, which found no path at all (see DoorGeometry.ThroughPathLife)
		/// </summary>
		private static readonly List<BackPath> backPaths = new List<BackPath>();
		internal const float BackPathLife = 10f;
		internal const float NoBackPathLife = 2f;

		/// <summary>
		/// How long a door has to have been shut before its sides are looked at for dead ends (see FindDeadEnds), since the
		/// ground the vikings walk on can take a moment to close up at a door that was just shut, and how long what's
		/// found is kept while its house's doors stay the same, for a wall or stairs built or broken between them, in
		/// seconds
		/// </summary>
		private const float DeadEndSettle = 2f;
		private const float DeadEndLife = 600f;

		/// <summary>
		/// A stamp of each door's state looked at for the paths through its doorway (see DoorStamp), and when it was first
		/// seen with it, in Time.time seconds
		/// </summary>
		private static readonly Dictionary<Door, KeyValuePair<uint, float>> stamps = new Dictionary<Door, KeyValuePair<uint, float>>();

		/// <summary>
		/// How far from where a viking stood when whether it has a way to or from a door was worked out it can walk and
		/// still use what was found, seen from above, in meters, as long as it stays on the same floor (see
		/// DoorGeometry.SameWalk)
		/// </summary>
		internal const float WalkReuse = 4f;

		/// <summary>
		/// Whether the floor just inside a room's door has no way up to where a viking stands over the room on an upper
		/// floor (see NoWayDown), worked out for a door and the viking's spot, the spot kept in BackPath.Target, and kept
		/// for BackPathLife when it hasn't, or NoBackPathLife when it has
		/// </summary>
		private static readonly List<BackPath> downPaths = new List<BackPath>();

		/// <summary>
		/// Whether the floor just inside a room's door has no way up to a target standing over the room on an upper floor
		/// (see NoWayUpInto), worked out for a door and the target, and kept for BackPathLife when it hasn't, or
		/// NoBackPathLife when it has
		/// </summary>
		private static readonly List<BackPath> upPaths = new List<BackPath>();

		/// <summary>
		/// Whether a target seen from inside a room's shut door is only walked to from outside it (see
		/// ReachedOnlyFromOutside), worked out for a door, its stamp and the target, and kept for BackPathLife when it is,
		/// or NoBackPathLife when it isn't
		/// </summary>
		private static readonly List<BackPath> outsidePaths = new List<BackPath>();

		/// <summary>
		/// Whether a viking seen from inside a room's shut door stands where it's only walked to from outside it (see
		/// SeenIntoOnly), worked out for a door, its stamp and the viking's spot, the spot kept in BackPath.Target, and
		/// kept for NoBackPathLife
		/// </summary>
		private static readonly List<BackPath> seenIntoPaths = new List<BackPath>();

		/// <summary>
		/// Whether a viking has no way to the point before a door into its target's room that stands on another floor
		/// (see NoWayToDoor), worked out for a door and the viking's spot, the spot kept in BackPath.Target, and kept for
		/// BackPathLife when it hasn't, or NoBackPathLife when it has
		/// </summary>
		private static readonly List<BackPath> doorPaths = new List<BackPath>();

		/// <summary>
		/// How long a viking keeps having no way to the point before a door into its target's room once that's found
		/// (see NoWayToDoor), wherever it stands, in seconds - so a viking on a ladder's rungs, where the path found from
		/// one rung can fail to be found from the next, doesn't turn back to that door between one and the other - and how
		/// long it keeps a door left out once its own path reached the target without it (see PathGoesInAnotherWay)
		/// </summary>
		internal const float NoWayKeep = 5f;

		/// <summary>
		/// Whether the path from just past a room's door, out of the room, to a target leads back in through the doorway
		/// (see PathBackIn), worked out for a door and the target, and kept for BackPathLife when it does, or
		/// NoBackPathLife when it doesn't
		/// </summary>
		private static readonly List<BackPath> inPaths = new List<BackPath>();

		/// <summary>
		/// A viking's own navmesh path from where it stood to a target (see OwnPathTo) - where it stood, the
		/// target, the viking it was worked out for, whose spots a few steps on use it too (see DoorGeometry.SameWalk), or
		/// null for a spot looked at for no viking of its own, whether it reaches the target, its corners, and until when
		/// it's kept, in Time.time seconds
		/// </summary>
		private class OwnPath
		{
			public Vector3 From;
			public Vector3 Target;
			public VikingState Viking;
			public bool Reaches;
			public readonly List<Vector3> Corners = new List<Vector3>();
			public float Until;
		}

		/// <summary>
		/// The gates a viking's route left out for one reason and wrote to the log on its way to a target, and the target
		/// they were written for - so each gate is written and counted once for each target, however the route turns
		/// between two gates left out alike, like the gates onto a house's two balconies
		/// </summary>
		private class LoggedGates
		{
			public readonly HashSet<Door> Doors = new HashSet<Door>();
			public Vector3 Target = Vector3.positiveInfinity;

			/// <summary>
			/// Notes a gate left out on the way to a target, starting over when the target is another one, more than
			/// LoopTargetMove from the one the gates were noted for
			/// </summary>
			/// <param name="door">The gate</param>
			/// <param name="target">Where the viking is heading</param>
			/// <returns>True the first time the gate is noted for the target</returns>
			public bool First(Door door, Vector3 target)
			{
				if (Vector3.Distance(target, Target) > LoopTargetMove)
				{
					Doors.Clear();
					Target = target;
				}
				return(Doors.Add(door));
			}
		}

		/// <summary>
		/// The vikings' own paths worked out from where they stood to their targets (see OwnPathTo), each kept for
		/// NoBackPathLife
		/// </summary>
		private static readonly List<OwnPath> ownPaths = new List<OwnPath>();

		/// <summary>
		/// How far from a point a navmesh path ending short of it can end and still reach it, seen from above, in meters
		/// - room for a path to a bed, whose spot stands on the bed off the floor the path runs on, to end at its foot
		/// (see ReachesNear)
		/// </summary>
		internal const float SpotReach = 2f;

		/// <summary>
		/// How far from the point just inside a door and from a target on an upper floor the navmesh is looked for when
		/// checking whether the room's floor has a way up to the target, in meters - less than UpperFloorRise, so the
		/// target isn't moved down onto the floor below it
		/// </summary>
		private const float UpstairsSnap = 1.5f;

		/// <summary>
		/// How many of the navmesh's polygons the search for a path between two points around a door looks through
		/// before it's given up (see SnappedPath) - plenty for a way through a house or around it, while a search across
		/// a city's whole navmesh for a spot it can't reach is cut short
		/// </summary>
		private const int PathSearchPolygons = 2048;

		/// <summary>
		/// Whether the navmesh has a path reaching a point in a house from just inside or just outside one of its outer
		/// doors (see FindHouseRooms and ReachesNear), worked out for the two points, and until when it's kept, in Time.time
		/// seconds - and when the point is where a viking stands, the viking, whose spots a few steps on use it too (see
		/// DoorGeometry.SameWalk), or null
		/// </summary>
		private class HouseWay
		{
			public Vector3 From;
			public Vector3 To;
			public bool Whole;
			public float Until;
			public VikingState Walker;
		}

		/// <summary>
		/// The ways worked out from houses' outer doors, how long each is kept before it's worked out again, in seconds,
		/// since a door opening or closing joins the house's floors to the ground outside or cuts them off, and how far
		/// each end can be from the one a way was worked out for and still use it, in meters
		/// </summary>
		private static readonly List<HouseWay> houseWays = new List<HouseWay>();
		private const float HouseWayLife = 2f;
		private const float HouseWayMove = 0.5f;

		/// <summary>
		/// How far past a house's bounds its outer doors are looked for around its middle, and how far past them a door's
		/// floor can stand and still be one of the house's, in meters
		/// </summary>
		private const float HouseDoorReach = 2f;
		private const float HouseDoorPadding = 1f;

		/// <summary>
		/// How far to the side of a doorway's middle a path can cross the door's plane and still count as going through
		/// the doorway, in meters
		/// </summary>
		internal const float BackThroughWidth = 1.5f;

		/// <summary>
		/// How far from a stuck viking a door can be for it to open or close it to get itself unstuck, in meters, and how
		/// long before it does so again, in seconds, so it doesn't swing a door back and forth
		/// </summary>
		internal const float UnstickReach = 2.5f;
		private const float UnstickWait = 6f;

		/// <summary>
		/// How far from a stuck viking doors are looked for, in meters - as far from the middle of a 4-meter pair of
		/// gates as it can stand at the end of an open leaf (see DoorGeometry.UnstickDistance)
		/// </summary>
		internal const float UnstickLook = 3.6f;

		/// <summary>
		/// The doors that have woken in the world
		/// </summary>
		private static readonly List<Door> doors = new List<Door>();

		/// <summary>
		/// How many doors the doors looked through hold before the ones that are gone are dropped as the next wakes -
		/// FindDoors drops them too, but only runs on a client that owns a viking
		/// </summary>
		private static int nextPrune = PruneMin;

		/// <summary>
		/// What's either side of each door looked at
		/// </summary>
		private static readonly Dictionary<Door, DoorInfo> infos = new Dictionary<Door, DoorInfo>();

		/// <summary>
		/// How far each door piece's doorway middle stands from its position along its own x, in meters, by the hash of
		/// its prefab's name (see MiddleOffset), and the list its snap points are gathered into
		/// </summary>
		private static readonly Dictionary<int, float> middleOffsets = new Dictionary<int, float>();
		private static readonly List<Transform> snapPoints = new List<Transform>();

		/// <summary>
		/// How many times what's either side of a door has been worked out, for FindDoors to tell how many it worked out
		/// again in one look for the test log's PerfLog
		/// </summary>
		private static int infoRefreshes;

		/// <summary>
		/// The frame doors' info was last worked out in, and how many doors' info was worked out in it (see
		/// FrameRefreshes)
		/// </summary>
		private static int refreshFrame = -1;
		private static int frameRefreshes;

		/// <summary>
		/// When each door asked to open or close can be asked again, in Time.time seconds
		/// </summary>
		private static readonly Dictionary<Door, float> waits = new Dictionary<Door, float>();

		/// <summary>
		/// Who last opened each door, for the log, and when, in Time.time seconds - noted in test or debug mode (see
		/// NoteOpener)
		/// </summary>
		private static readonly Dictionary<Door, KeyValuePair<string, float>> openers = new Dictionary<Door, KeyValuePair<string, float>>();

		/// <summary>
		/// When each door was last shut, for the log, in Time.time seconds - noted in test or debug mode (see NoteShut)
		/// </summary>
		private static readonly Dictionary<Door, float> shutTimes = new Dictionary<Door, float>();

		/// <summary>
		/// What each viking is doing with doors
		/// </summary>
		private static readonly ConditionalWeakTable<Character, VikingState> states = new ConditionalWeakTable<Character, VikingState>();

		/// <summary>
		/// Buffers reused while working out routes and casting rays
		/// </summary>
		private static readonly List<Door> nearby = new List<Door>();
		private static readonly List<Room> vikingRooms = new List<Room>();
		private static readonly List<Room> targetRooms = new List<Room>();
		private static readonly List<Room> houseRooms = new List<Room>();
		private static readonly List<Room> cutOffRooms = new List<Room>();
		private static readonly RaycastHit[] hits = new RaycastHit[32];
		private static readonly RaycastHit[] clearHits = new RaycastHit[32];
		private static readonly List<float> lanes = new List<float>();
		private static readonly List<bool> lanesTaken = new List<bool>();
		private static readonly List<Vector3> openPath = new List<Vector3>();
		private static readonly List<Vector3> deadEndPath = new List<Vector3>();

		/// <summary>
		/// What's either side of a wing of another door that a path to the open ground is checked against (see
		/// ReachesOpenGround) or a way to is looked for (see CutOffFromDoors) - its middle and facing, worked out from the
		/// wing alone
		/// </summary>
		private static readonly DoorInfo wingProbe = new DoorInfo();

		/// <summary>
		/// The state a route is worked out into by WayThroughDoor, so the viking's own is left as it is
		/// </summary>
		private static readonly VikingState probe = new VikingState();

		/// <summary>
		/// The layers of building pieces, looked up on first use
		/// </summary>
		private static int pieceMask;

		/// <summary>
		/// Adds a door that woke to the doors looked through, dropping the doors that are gone once there are nextPrune
		/// </summary>
		/// <param name="door">The door</param>
		public static void Register(Door door)
		{
			if (doors.Count >= nextPrune)
			{
				for (int i = doors.Count - 1; i >= 0; i--)
				{
					if (!doors[i])
					{
						Forget(doors[i]);
						doors.RemoveAt(i);
					}
				}
				nextPrune = doors.Count * 2 + PruneMin;
			}
			doors.Add(door);
		}

		/// <summary>
		/// Adds every door loaded that isn't among the doors looked through, for when the mod is turned on, as those that
		/// woke while it was off weren't
		/// </summary>
		public static void RegisterLoaded()
		{
			HashSet<Door> known = new HashSet<Door>(doors);
			foreach (Door door in Object.FindObjectsByType<Door>(FindObjectsSortMode.None))
			{
				if (!known.Contains(door) && door.m_nview != null && door.m_nview.GetZDO() != null)
				{
					Register(door);
				}
			}
		}

		/// <summary>
		/// Gets the doors that have woken in the world, which can still hold doors that are gone
		/// </summary>
		/// <returns>The doors</returns>
		internal static IReadOnlyList<Door> Loaded()
		{
			return(doors);
		}

		/// <summary>
		/// Forgets what's noted about a door that's gone
		/// </summary>
		/// <param name="door">The door</param>
		private static void Forget(Door door)
		{
			infos.Remove(door);
			waits.Remove(door);
			crossings[0].Remove(door);
			crossings[1].Remove(door);
			openers.Remove(door);
			shutTimes.Remove(door);
			stamps.Remove(door);
			penReachLogged.Remove(door);
		}

		/// <summary>
		/// Notes who opened a door, for the log, in test or debug mode
		/// </summary>
		/// <param name="door">The door</param>
		/// <param name="who">Who opened it, as the log names them</param>
		public static void NoteOpener(Door door, string who)
		{
			if (door == null || (!TestLog.On && !Player.m_debugMode))
			{
				return;
			}
			openers[door] = new KeyValuePair<string, float>(who, Time.time);
		}

		/// <summary>
		/// Notes that a door is being shut, for the log, in test or debug mode
		/// </summary>
		/// <param name="door">The door</param>
		public static void NoteShut(Door door)
		{
			if (door == null || (!TestLog.On && !Player.m_debugMode))
			{
				return;
			}
			shutTimes[door] = Time.time;
		}

		/// <summary>
		/// Describes for the log a pen's gate nearest a point where one of its animals got out - whether it's shut or
		/// which side it's swung open toward, which side is the pen, how far it is from the point, who opened it last
		/// and how long ago, how long ago it was last shut, and what keeps an open one from being closed (see HoldNote)
		/// </summary>
		/// <param name="center">The pen's middle</param>
		/// <param name="reach">How far from the middle its gates stand at most, in meters</param>
		/// <param name="point">Where the animal got out</param>
		/// <returns>The words, like "the gate at (...), open toward side 1, the pen's side -1, 2.1m from it, opened last by
		/// Kol the Lucky at (...) 14s ago, last shut 60.0s ago, held open by Kol the Lucky at (...), 1.8m from its doorway in
		/// the pen; no one in its doorway", or that no gate of the pen was found</returns>
		public static string PenGateNote(Vector3 center, float reach, Vector3 point)
		{
			FindDoors(center, reach);
			Door gate = null;
			float best = float.MaxValue;
			foreach (Door door in nearby)
			{
				if (!door || door.m_nview == null || !door.m_nview.IsValid() || !GetInfo(door).Gate)
				{
					continue;
				}
				float distance = Utils.DistanceXZ(point, door.transform.position);
				if (distance < best)
				{
					gate = door;
					best = distance;
				}
			}
			if (gate == null)
			{
				return("no gate of the pen found");
			}
			DoorInfo info = GetInfo(gate);
			int open = gate.m_nview.GetZDO().GetInt(ZDOVars.s_state);
			// Opened from behind, a door swings away toward the side it faces, and opened from in front, toward behind it
			string note = "the gate at " + Coords.Of(gate.transform.position, "F1") + ((open == 0) ? ", shut" : ", open toward side " + ((open > 0) ? 1 : -1)) + ", the pen's side " + (info.FrontPen ? 1 : -1) + ", " + best.ToString("F1") + "m from it";
			if (!openers.TryGetValue(gate, out KeyValuePair<string, float> opener))
			{
				note += ", opened by no one seen this run";
			}
			else
			{
				note += ", opened last by " + opener.Key + " " + (Time.time - opener.Value).ToString("F0") + "s ago";
			}
			if (shutTimes.TryGetValue(gate, out float shutAt))
			{
				note += ", last shut " + (Time.time - shutAt).ToString("F1") + "s ago";
			}
			return(note + ", " + HoldNote(gate, info, open != 0));
		}

		/// <summary>
		/// Describes for the log what keeps a gate from being closed - for an open one, each viking loaded that opened it
		/// and hasn't closed it yet, how far it stands from the doorway and on which side, and whether it's crossing the
		/// gate or its way goes through it (see OnOwnWay) - and who stands in the doorway, and whether that's in the
		/// gateway itself (see DoorGeometry.HoldsDoorway)
		/// </summary>
		/// <param name="gate">The gate</param>
		/// <param name="info">What's either side of it</param>
		/// <param name="open">Whether the gate stands open</param>
		/// <returns>The words, like "held open by Kol the Lucky at (...), 1.8m from its doorway in the pen, crossing it;
		/// in its doorway Hen (tamed) at (...) in the gateway"</returns>
		private static string HoldNote(Door gate, DoorInfo info, bool open)
		{
			List<string> holders = new List<string>();
			List<string> standing = new List<string>();
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character.IsDead())
				{
					continue;
				}
				Vector3 position = character.transform.position;
				if (open && states.TryGetValue(character, out VikingState state) && state.Opened.Exists((OpenedDoor opened) => opened.Door == gate))
				{
					string side = (IsPenSide(info, DoorGeometry.OpenedSide(info, position)) ? " in the pen" : " outside the pen");
					string way = (!OnOwnWay(state, gate) ? "" : ((state.CrossDoor == gate) ? ", crossing it" : ", its way going through it"));
					holders.Add(DebugName(character) + ", " + Utils.DistanceXZ(position, info.Floor).ToString("F1") + "m from its doorway" + side + way);
				}
				if (Utils.DistanceXZ(position, info.Floor) < DoorwayRadius && Mathf.Abs(position.y - info.Floor.y) < 2f)
				{
					standing.Add(DebugName(character) + (DoorGeometry.InDoorway(info, position) ? " in the gateway" : ""));
				}
			}
			string note = (open ? ((holders.Count > 0) ? "held open by " + string.Join("; ", holders) : "held open by no viking") + "; " : "");
			return(note + ((standing.Count > 0) ? "in its doorway " + string.Join(", ", standing) : "no one in its doorway"));
		}

		/// <summary>
		/// Opens or closes a door this client owns, the way the game does for a player, leaving it be when it's already
		/// open or closed as wanted, so a door a player just closed isn't opened again by closing it
		/// </summary>
		/// <param name="door">The door</param>
		/// <param name="state">1 or -1 to open it toward either side, or 0 to close it</param>
		private static void SetDoor(Door door, int state)
		{
			if (!door || door.m_nview == null || !door.m_nview.IsValid() || !door.m_nview.IsOwner() || door.m_animator == null || !door.CanInteract())
			{
				return;
			}
			ZDO zdo = door.m_nview.GetZDO();
			if ((zdo.GetInt(ZDOVars.s_state) != 0) == (state != 0))
			{
				return;
			}
			zdo.Set(ZDOVars.s_state, Mathf.Clamp(state, -1, 1));
			door.UpdateState();
			if (state == 0)
			{
				NoteShut(door);
			}
		}

		/// <summary>
		/// Works out where a viking heading for a target walks next, when getting there means going through a house's
		/// door - to the point just before the door on its side, pathfinding, then straight through the doorway to the
		/// point just past it, in a lane through it (see PickLane): to the right of the doorway's middle while anyone's
		/// around (see Company), or in a wide doorway, through whichever of its lanes is free, and waiting by the door
		/// while its way through is taken (see DoorwayTaken) - beside it, or behind its lane in a doorway wide enough for
		/// more than one
		/// </summary>
		/// <param name="viking">The viking, on its owner</param>
		/// <param name="target">Where it's heading</param>
		/// <param name="waypoint">Where it walks next - the target when it needs no door</param>
		/// <param name="direct">Whether it walks straight at the waypoint instead of pathfinding, while crossing a
		/// doorway</param>
		/// <param name="roundsLeaves">Whether its walk goes around an open door's leaf across its path (see
		/// VillageLife.WalkAroundGateLeaf), so it keeps pathfinding to the point before the door while the door's leaf
		/// stands between them (see HeldByLeaf)</param>
		/// <returns>True when its way goes through a door</returns>
		public static bool Steer(Character viking, Vector3 target, out Vector3 waypoint, out bool direct, bool roundsLeaves = false)
		{
			waypoint = target;
			direct = false;
			if (viking == null || viking.IsDead())
			{
				return(false);
			}
			VikingState state = states.GetOrCreateValue(viking);
			Vector3 position = viking.transform.position;
			state.Waiting = false;
			state.SteeredAt = Time.time;
			if (state.CrossDoor != null)
			{
				if (StillCrossing(state, position))
				{
					// From beside the doorway it steps in front of it first, so it walks through rather than into the wall
					// beside it, and opens the door as it comes at it
					DoorInfo crossing = GetInfo(state.CrossDoor);
					// Pushed aside before it got to the doorway, it lines up again, within the time the crossing has left
					if (state.LinedUp && DoorGeometry.DriftedAside(crossing, -state.CrossSide, position, state.CrossLane))
					{
						state.LinedUp = false;
						TestLog.Count("Doorways lined up with again", "drifted aside short of the doorway");
						if (TestLog.On || Player.m_debugMode)
						{
							Plugin.Log.LogInfo("Door: " + TestLog.Name(viking, "F1") + " lines up again with " + DoorName(state.CrossDoor) + ", " + Mathf.Abs(DoorGeometry.Lateral(crossing, position) - state.CrossLane).ToString("F1") + "m to the side of its way through and " + DoorGeometry.Along(crossing, -state.CrossSide, position).ToString("F1") + "m short of it (" + (state.CrossUntil - Time.time).ToString("F0") + "s left)");
						}
					}
					if (!state.LinedUp && !DoorGeometry.LinedUp(DoorGeometry.Lateral(crossing, position), state.CrossLane) && DoorGeometry.Along(crossing, -state.CrossSide, position) > 0f)
					{
						waypoint = DoorGeometry.LanePoint(crossing, -state.CrossSide, state.CrossLane);
						// With the door's leaf swung open between them, it lets the others through while it goes around
						if (roundsLeaves && HeldByLeaf(state, viking, state.CrossDoor, crossing, -state.CrossSide, position, waypoint))
						{
							ReleaseCrossing(state.CrossDoor, viking);
							state.CrossDoor = null;
							state.RouteUntil = 0f;
							return(true);
						}
						direct = true;
						return(true);
					}
					state.LinedUp = true;
					waypoint = state.CrossTo;
					direct = true;
					return(true);
				}
				// Only a crossing that ends with the viking past the door counts toward going back and forth through it, so
				// one held up short of the doorway, whose crossing runs out and starts again, hasn't crossed at all
				if (state.CrossDoor && DoorGeometry.CrossedThrough(GetInfo(state.CrossDoor), state.CrossSide, position))
				{
					NoteCrossing(viking, state, GetInfo(state.CrossDoor), target);
					StepClear(viking, state, target);
				}
				else
				{
					// Held up short of the doorway, it gets the whole of its time to go around the door's leaf again
					state.LeafSince = -1f;
				}
				ReleaseCrossing(state.CrossDoor, viking);
				state.CrossDoor = null;
				state.RouteUntil = 0f;
			}
			if (state.ClearDoor != null)
			{
				if (StillSteppingClear(state, position))
				{
					// Its way no longer goes through the gate, so Update shuts it as soon as it's clear
					state.RouteDoor = null;
					waypoint = state.ClearTo;
					direct = true;
					return(true);
				}
				state.ClearDoor = null;
				state.RouteUntil = 0f;
			}
			if (Time.time >= state.RouteUntil || Vector3.Distance(target, state.RouteTarget) > RouteTargetMove || Vector3.Distance(position, state.RouteFrom) > QuietRouteMove)
			{
				long routeStart = PerfLog.Start();
				Door before = state.RouteDoor;
				int beforeSide = state.RouteSide;
				// On a ladder run's rungs, in a test run or debug mode, the route's reasons are noted for the log
				LadderRuns.Ladder rungs = default(LadderRuns.Ladder);
				bool onRungs = ((TestLog.On || Player.m_debugMode) && LadderLinks.OverLadder(position, out rungs));
				routeNotes = (onRungs ? routeNoteList : null);
				routeNoteList.Clear();
				bool quiet = FindRoute(state, viking, position, target);
				routeNotes = null;
				if (onRungs && (state.RouteDoor != before || (before != null && state.RouteSide != beforeSide)))
				{
					LogLadderRoute(state, viking, rungs, target, before, beforeSide);
				}
				PerfLog.End(PerfLog.LifeGroup, "doors: find route", routeStart);
				state.RouteTarget = target;
				state.RouteFrom = position;
				state.RouteUntil = Time.time + (quiet ? QuietRouteRefresh : RouteRefresh);
			}
			if (!IsUsable(state.RouteDoor))
			{
				state.RouteDoor = null;
				return(false);
			}
			DoorInfo info = GetInfo(state.RouteDoor);
			float body = ((viking.m_collider != null) ? viking.m_collider.radius : BodyRadius);
			float lane = PickLane(state.RouteDoor, info, viking, state.RouteSide, body, position);
			state.RouteLane = lane;
			state.RouteLanes = lanes.Count;
			Vector3 near = DoorGeometry.LanePoint(info, state.RouteSide, lane);
			if (DoorGeometry.ReadyToCross(info, state.RouteSide, position, near))
			{
				// A viking waits by the door while another in its lane hasn't got through it yet, or someone stands in its
				// way through the doorway
				if (DoorwayTaken(state.RouteDoor, info, viking, -state.RouteSide, lane, out Character blocker, out float crossingUntil, out int blockerKey, out state.Standing) && !WaitedEnough(state))
				{
					if (Player.m_debugMode && blockerKey != state.BlockerKey)
					{
						Plugin.Log.LogInfo("Door: " + DebugName(viking) + " waits at " + DoorName(state.RouteDoor) + LaneText(state) + " for " + BlockerText(blocker, crossingUntil));
					}
					state.Blocker = blocker;
					state.BlockerCrossingUntil = crossingUntil;
					state.BlockerKey = blockerKey;
					state.Waiting = true;
					// The lanes of a wide doorway take its whole width, so a viking waits behind its lane there rather than
					// beside the doorway, in the lanes of those coming through
					bool wide = DoorGeometry.WideDoorway(info.ClearHalf, body);
					waypoint = (wide ? DoorGeometry.WaitBehind(info, state.RouteSide, lane) : DoorGeometry.WaitSpot(info, state.RouteSide, position, AwayFromOpenLeaf(state.RouteDoor, info, state.RouteSide)));
					return(true);
				}
				if (roundsLeaves && HeldByLeaf(state, viking, state.RouteDoor, info, state.RouteSide, position, near))
				{
					waypoint = near;
					return(true);
				}
				if (Player.m_debugMode && state.BlockerKey != 0)
				{
					Plugin.Log.LogInfo("Door: " + DebugName(viking) + " goes through " + DoorName(state.RouteDoor) + LaneText(state) + ((blocker != null) ? " after waiting " + WaitMax.ToString("F0") + "s for " + BlockerText(blocker, crossingUntil) : ", now clear"));
				}
				state.Blocker = null;
				state.BlockerKey = 0;
				state.WaitSince = -1f;
				state.LinedUp = false;
				state.CrossDoor = state.RouteDoor;
				state.CrossSide = -state.RouteSide;
				state.CrossLane = lane;
				state.CrossTo = DoorGeometry.LanePoint(info, state.CrossSide, lane);
				state.CrossUntil = Time.time + CrossTimeout;
				int abreast = HoldCrossing(state.CrossDoor, state.CrossSide, viking, lane, state.CrossUntil);
				if (DoorGeometry.WideDoorway(info.ClearHalf, body))
				{
					TestLog.Count("Crossings of wide doorways, by how many going that way at once", abreast + " abreast");
				}
				waypoint = state.CrossTo;
				direct = true;
				return(true);
			}
			waypoint = near;
			return(true);
		}

		/// <summary>
		/// Checks whether a viking is waiting beside a door for its doorway to clear, which doesn't count as being stuck
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>True while it waits</returns>
		public static bool IsWaiting(Character viking)
		{
			return(viking != null && states.TryGetValue(viking, out VikingState state) && state.Waiting);
		}

		/// <summary>
		/// How soon after a viking's going back and forth through a door toward a target cut off from it is noted (see
		/// NoteCrossing) its walk there has to look, for the walk to give up on it (see GivesUpCutOff), in seconds - the
		/// walk looks in the same update, so one noted for another walk, like an envoy's, is let go
		/// </summary>
		private const float CutOffNoticed = 1f;

		/// <summary>
		/// Checks whether a viking's walk to a target gives up on it - the viking has just gone back and forth through a
		/// door toward it (see NoteCrossing), and it was found cut off from where the viking stood, like a spot behind a
		/// pen's shut gate - letting go of what was noted either way
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="target">Where its walk is heading</param>
		/// <param name="door">Set to the door it went back and forth through, for the log, or null</param>
		/// <returns>True when it gives up</returns>
		public static bool GivesUpCutOff(Character viking, Vector3 target, out string door)
		{
			door = null;
			if (viking == null || !states.TryGetValue(viking, out VikingState state) || state.CutOffAt < 0f)
			{
				return(false);
			}
			bool givesUp = (Time.time - state.CutOffAt <= CutOffNoticed && Vector3.Distance(target, state.CutOffTarget) <= LoopTargetMove);
			door = DoorName(state.CutOffDoor);
			state.CutOffAt = -1f;
			state.CutOffDoor = null;
			return(givesUp);
		}

		/// <summary>
		/// Finds who stands in the doorway a viking is waiting at, so it can be asked to make way
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>Who stands there, or null when the viking isn't waiting for someone standing in a doorway</returns>
		public static Character DoorwayBlocker(Character viking)
		{
			if (viking == null || !states.TryGetValue(viking, out VikingState state) || !state.Waiting)
			{
				return(null);
			}
			return(state.Standing);
		}

		/// <summary>
		/// Checks whether a viking is walking straight through a doorway
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>True while it is</returns>
		public static bool IsCrossing(Character viking)
		{
			return(viking != null && states.TryGetValue(viking, out VikingState state) && state.CrossDoor != null);
		}

		/// <summary>
		/// Checks whether a viking's way to a target goes through a door it can use, the way Steer works it out, without
		/// touching what the viking is doing with doors - its route, its crossing or its wait - so a spot can be looked at
		/// without the viking setting off for it
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="target">The spot</param>
		/// <returns>True when its way there goes through a door</returns>
		public static bool WayThroughDoor(Character viking, Vector3 target)
		{
			if (viking == null || viking.IsDead())
			{
				return(false);
			}
			FindRoute(probe, viking, viking.transform.position, target);
			bool through = IsUsable(probe.RouteDoor);
			probe.RouteDoor = null;
			return(through);
		}

		/// <summary>
		/// Checks whether a viking's way through a doorway is taken - another viking crossing in its lane (see
		/// DoorGeometry.InLane) going the same way hasn't got through the doorway yet, or one coming the other way in it
		/// is still crossing, or someone else stands in the doorway in its way through, other than a viking waiting to go
		/// through it, which would leave them all waiting for each other, or an animal in a pen's gateway, which would only
		/// walk out while the gate stood open for the viking waiting. Those crossing in the doorway's other lanes, like one
		/// coming the other way passing on its left, aren't waited for
		/// </summary>
		/// <param name="door">The door</param>
		/// <param name="info">What's either side of it</param>
		/// <param name="viking">The viking that wants to cross</param>
		/// <param name="side">The side the viking crosses toward</param>
		/// <param name="lane">How far to the side of the doorway's middle it goes through (see DoorGeometry.Lateral)
		/// </param>
		/// <param name="blocker">Who it waits for, or null when the doorway is clear</param>
		/// <param name="crossingUntil">When the crossing ahead it waits for runs out, in Time.time seconds, or -1 when
		/// the one it waits for stands in the doorway or the doorway is clear (see BlockerText)</param>
		/// <param name="blockerKey">Who it waits for and why, which changes only when that does, for the log - 0 when the
		/// doorway is clear</param>
		/// <param name="standing">Who stands in the doorway, when that's what it waits for, or null</param>
		/// <returns>True when it has to wait</returns>
		private static bool DoorwayTaken(Door door, DoorInfo info, Character viking, int side, float lane, out Character blocker, out float crossingUntil, out int blockerKey, out Character standing)
		{
			blocker = null;
			crossingUntil = -1f;
			blockerKey = 0;
			standing = null;
			Crossing crossing = CrossingInLane(door, info, viking, side, lane);
			if (crossing != null)
			{
				blocker = crossing.Viking;
				crossingUntil = crossing.Until;
				blockerKey = crossing.Viking.GetInstanceID() * 2;
				return(true);
			}
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character == viking || character.IsDead() || IsWaiting(character) || (info.Gate && AnimalCheck.IsAnimal(character)))
				{
					continue;
				}
				Vector3 position = character.transform.position;
				if (DoorGeometry.InDoorway(info, position) && DoorGeometry.InLane(DoorGeometry.Lateral(info, position), lane) && Mathf.Abs(position.y - info.Floor.y) < 2f)
				{
					blocker = character;
					blockerKey = character.GetInstanceID() * 2 + 1;
					standing = character;
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds another viking crossing a door in a viking's lane that it waits for - one going the same way that hasn't
		/// got DoorwayDepth past the door yet, or one coming the other way that's still crossing, toward the viking
		/// </summary>
		/// <param name="door">The door</param>
		/// <param name="info">What's either side of it</param>
		/// <param name="viking">The viking that wants to cross</param>
		/// <param name="side">The side the viking crosses toward</param>
		/// <param name="lane">How far to the side of the doorway's middle it goes through (see DoorGeometry.Lateral)
		/// </param>
		/// <returns>The crossing, or null when there's none in its lane</returns>
		private static Crossing CrossingInLane(Door door, DoorInfo info, Character viking, int side, float lane)
		{
			for (int way = -1; way <= 1; way += 2)
			{
				if (!crossings[Way(way)].TryGetValue(door, out List<Crossing> held))
				{
					continue;
				}
				foreach (Crossing crossing in held)
				{
					if (!Holds(crossing, viking) || !DoorGeometry.InLane(crossing.Lane, lane))
					{
						continue;
					}
					if (way != side || DoorGeometry.Along(info, side, crossing.Viking.transform.position) < DoorwayDepth)
					{
						return(crossing);
					}
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether another viking, alive, holds a crossing of a door that hasn't run out
		/// </summary>
		/// <param name="door">The door</param>
		/// <param name="viking">The viking left out</param>
		/// <param name="crossing">Given the crossing, or null when there's none</param>
		/// <returns>True when one does</returns>
		private static bool CrossedByOther(Door door, Character viking, out Crossing crossing)
		{
			return(CrossedByOther(door, viking, 1, out crossing) || CrossedByOther(door, viking, -1, out crossing));
		}

		/// <summary>
		/// Checks whether another viking, alive, holds a crossing of a door toward one side that hasn't run out
		/// </summary>
		/// <param name="door">The door</param>
		/// <param name="viking">The viking left out</param>
		/// <param name="side">The side it crosses toward</param>
		/// <param name="crossing">Given the crossing, or null when there's none</param>
		/// <returns>True when one does</returns>
		private static bool CrossedByOther(Door door, Character viking, int side, out Crossing crossing)
		{
			crossing = null;
			if (!crossings[Way(side)].TryGetValue(door, out List<Crossing> held))
			{
				return(false);
			}
			crossing = held.Find((Crossing each) => Holds(each, viking));
			return(crossing != null);
		}

		/// <summary>
		/// Checks whether a crossing is held by a viking other than one left out, alive, and hasn't run out
		/// </summary>
		/// <param name="crossing">The crossing</param>
		/// <param name="viking">The viking left out, or null</param>
		/// <returns>True when it is</returns>
		private static bool Holds(Crossing crossing, Character viking)
		{
			return(crossing.Viking != null && crossing.Viking != viking && !crossing.Viking.IsDead() && Time.time < crossing.Until);
		}

		/// <summary>
		/// Holds a lane through a door for a viking crossing it toward a side, in place of any crossing of the door it
		/// held before, dropping the door's crossings that have run out
		/// </summary>
		/// <param name="door">The door</param>
		/// <param name="side">The side it crosses toward</param>
		/// <param name="viking">The viking</param>
		/// <param name="lane">How far to the side of the doorway's middle it goes through (see DoorGeometry.Lateral)
		/// </param>
		/// <param name="until">Until when it's held, in Time.time seconds</param>
		/// <returns>How many are crossing the door toward that side, the viking included</returns>
		private static int HoldCrossing(Door door, int side, Character viking, float lane, float until)
		{
			ReleaseCrossing(door, viking);
			Dictionary<Door, List<Crossing>> way = crossings[Way(side)];
			if (!way.TryGetValue(door, out List<Crossing> held))
			{
				held = new List<Crossing>();
				way[door] = held;
			}
			held.RemoveAll((Crossing each) => !Holds(each, null));
			held.Add(new Crossing { Viking = viking, Lane = lane, Until = until });
			return(held.Count);
		}

		/// <summary>
		/// Picks the lane a viking goes through a doorway in (see DoorGeometry.DoorLanes) - to the right of its middle
		/// while anyone's around (see Company), and in a doorway wide enough for more than one, any of its lanes while no
		/// one's coming the other way (see OtherWay), so several go through abreast. Within LanePickReach of the doorway,
		/// it's the free lane nearest the viking, with no one crossing it or standing in it in its way (see DoorwayTaken),
		/// or the nearest when none is - and from farther, the nearest. Leaves the lanes it picked from in lanes
		/// </summary>
		/// <param name="door">The door</param>
		/// <param name="info">What's either side of it</param>
		/// <param name="viking">The viking</param>
		/// <param name="fromSide">The side of the door it comes from</param>
		/// <param name="body">The viking's body radius, in meters</param>
		/// <param name="position">Where it stands</param>
		/// <returns>How far to the side of the doorway's middle it goes through (see DoorGeometry.Lateral)</returns>
		private static float PickLane(Door door, DoorInfo info, Character viking, int fromSide, float body, Vector3 position)
		{
			bool company = Company(info, viking);
			bool oneWay = (company && DoorGeometry.WideDoorway(info.ClearHalf, body) && !OtherWay(door, info, viking, -fromSide));
			DoorGeometry.DoorLanes(fromSide, info.ClearHalf, body, company, oneWay, lanes);
			if (lanes.Count == 1)
			{
				return(lanes[0]);
			}
			bool near = (Utils.DistanceXZ(position, info.Floor) <= LanePickReach);
			lanesTaken.Clear();
			foreach (float each in lanes)
			{
				lanesTaken.Add(near && DoorwayTaken(door, info, viking, -fromSide, each, out Character _, out float _, out int _, out Character _));
			}
			return(lanes[DoorGeometry.PickLane(lanes, DoorGeometry.Lateral(info, position), lanesTaken)]);
		}

		/// <summary>
		/// Checks whether anyone's coming through a doorway the other way to a viking - another viking crossing it toward
		/// the viking's side, or one within KeepRightCompany on the far side whose way goes through it from there, or a
		/// player on the far side within KeepRightCompany, whose way can't be told
		/// </summary>
		/// <param name="door">The door</param>
		/// <param name="info">What's either side of it</param>
		/// <param name="viking">The viking</param>
		/// <param name="toSide">The side the viking crosses toward</param>
		/// <returns>True when someone is</returns>
		private static bool OtherWay(Door door, DoorInfo info, Character viking, int toSide)
		{
			if (CrossedByOther(door, viking, -toSide, out Crossing _))
			{
				return(true);
			}
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character == viking || character.IsDead() || AnimalCheck.IsAnimal(character))
				{
					continue;
				}
				Vector3 position = character.transform.position;
				if (Mathf.Abs(position.y - info.Floor.y) >= 3f || Utils.DistanceXZ(position, info.Floor) >= KeepRightCompany || DoorGeometry.Along(info, toSide, position) <= 0f)
				{
					continue;
				}
				if (states.TryGetValue(character, out VikingState other) && DoorGeometry.SteeredLately(other.SteeredAt, Time.time))
				{
					if (other.RouteDoor == door && other.RouteSide == toSide)
					{
						return(true);
					}
					continue;
				}
				if (character.IsPlayer())
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Describes for the log the lane a viking goes through its route's door in, when the doorway had more than one
		/// to pick from
		/// </summary>
		/// <param name="state">The viking's state</param>
		/// <returns>The words, like " in the lane 1.1m to the side of its middle, one of 3", or nothing</returns>
		private static string LaneText(VikingState state)
		{
			if (state.RouteLanes <= 1)
			{
				return("");
			}
			return(" in the lane " + Mathf.Abs(state.RouteLane).ToString("F1") + "m to the side of its middle, one of " + state.RouteLanes);
		}

		/// <summary>
		/// Works out which of a door's crossings is toward a side
		/// </summary>
		/// <param name="side">1 for the side the door faces or -1 for behind it</param>
		/// <returns>Its index in crossings</returns>
		private static int Way(int side)
		{
			return((side > 0) ? 0 : 1);
		}

		/// <summary>
		/// Checks whether someone's near a doorway - within DoorwayRadius of its middle - where the vikings squeeze past
		/// each other (see CrowdPassing)
		/// </summary>
		/// <param name="point">Where they stand</param>
		/// <returns>True when they are</returns>
		public static bool NearDoorway(Vector3 point)
		{
			foreach (Door door in doors)
			{
				if (door != null && Mathf.Abs(door.transform.position.y - point.y) < 2f && Utils.DistanceXZ(DoorwayMiddle(door), point) < DoorwayRadius)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds the middle of a door's doorway, level with the door's position - the position itself for most doors,
		/// but for one whose position stands at an end of its frame, as the ashwood door's does, the point along its
		/// width between its ends (see MiddleOffset)
		/// </summary>
		/// <param name="door">The door</param>
		/// <returns>The middle</returns>
		public static Vector3 DoorwayMiddle(Door door)
		{
			Transform transform = door.transform;
			return(transform.position + transform.right * MiddleOffset(door.gameObject, PrefabHash(door)));
		}

		/// <summary>
		/// Gets how far along its own x a door piece's doorway middle stands from its position, in meters - for a door
		/// in a design, from the prefab it's built from
		/// </summary>
		/// <param name="piece">The door piece or its prefab</param>
		/// <returns>The distance, below 0 toward its own -x</returns>
		internal static float MiddleOffset(GameObject piece)
		{
			return(MiddleOffset(piece, Utils.GetPrefabName(piece).GetStableHashCode()));
		}

		/// <summary>
		/// Gets how far along its own x a door piece's doorway middle stands from its position - the middle between the
		/// snap points at either end of its width (see DoorGeometry.SpanMiddle), worked out once for each prefab
		/// </summary>
		/// <param name="piece">The door piece or its prefab</param>
		/// <param name="prefab">The hash of its prefab's name</param>
		/// <returns>The distance in meters, below 0 toward its own -x</returns>
		private static float MiddleOffset(GameObject piece, int prefab)
		{
			if (middleOffsets.TryGetValue(prefab, out float offset))
			{
				return(offset);
			}
			snapPoints.Clear();
			Piece part = piece.GetComponent<Piece>();
			if (part != null)
			{
				part.GetSnapPoints(snapPoints);
			}
			offset = DoorGeometry.SpanMiddle(snapPoints.ConvertAll((Transform point) => point.localPosition.x));
			middleOffsets[prefab] = offset;
			return(offset);
		}

		/// <summary>
		/// Gets the hash of a door's prefab name - from its ZDO, or from its name when it has none
		/// </summary>
		/// <param name="door">The door</param>
		/// <returns>The hash</returns>
		private static int PrefabHash(Door door)
		{
			ZDO zdo = ((door.m_nview != null && door.m_nview.IsValid()) ? door.m_nview.GetZDO() : null);
			return((zdo != null) ? zdo.GetPrefab() : Utils.GetPrefabName(door.gameObject).GetStableHashCode());
		}

		/// <summary>
		/// Checks whether anyone else is around a doorway - anyone, the vikings, the players or anyone else walking on
		/// two legs - so a viking going through it keeps right
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="viking">The viking going through</param>
		/// <returns>True when someone is</returns>
		private static bool Company(DoorInfo info, Character viking)
		{
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character != null && character != viking && !character.IsDead() && Mathf.Abs(character.transform.position.y - info.Floor.y) < 3f && Utils.DistanceXZ(character.transform.position, info.Floor) < KeepRightCompany && !AnimalCheck.IsAnimal(character))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Names a creature for the debug hover text and the log - its name and where it stands
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>The name</returns>
		private static string DebugName(Character character)
		{
			return(TestLog.Name(character, "F1"));
		}

		/// <summary>
		/// Describes what a viking waits for at a door, for the debug hover text and the log - worked out only when it's
		/// shown, as a viking checks the doorway every update while it waits
		/// </summary>
		/// <param name="blocker">Who it waits for, or null</param>
		/// <param name="crossingUntil">When the crossing ahead it waits for runs out, in Time.time seconds, or -1 when the
		/// one it waits for stands in the doorway</param>
		/// <returns>The description, or "?" when it waits for no one still there</returns>
		private static string BlockerText(Character blocker, float crossingUntil)
		{
			if (blocker == null)
			{
				return("?");
			}
			if (crossingUntil >= 0f)
			{
				return(DebugName(blocker) + " crossing ahead (" + (crossingUntil - Time.time).ToString("F0") + "s left)");
			}
			return(DebugName(blocker) + " standing in the doorway" + (IsCrossing(blocker) ? ", crossing" : ""));
		}

		/// <summary>
		/// Describes what a viking is doing at doors, for the debug hover text - the door its route goes through, and
		/// whether it's walking to it, crossing it - lining up in front of it first, when it is (see Steer) - or waiting
		/// for it, and what for, and where its way leads. A viking that hasn't worked out its way through the doors lately
		/// (see DoorGeometry.SteeredLately) isn't walking anywhere through them, so what's left from its last walk isn't
		/// described
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>The line, ending in a line break, or nothing when it knows of no door, has none on its way or isn't
		/// walking through them now</returns>
		public static string DebugLine(Character viking)
		{
			if (viking == null || !states.TryGetValue(viking, out VikingState state) || !DoorGeometry.SteeredLately(state.SteeredAt, Time.time))
			{
				return("");
			}
			if (state.CrossDoor != null)
			{
				string lineUp = (state.LinedUp ? "" : ", lining up at " + Coords.Of(DoorGeometry.SidePoint(GetInfo(state.CrossDoor), -state.CrossSide), "F1") + " first");
				return("Door: crossing " + DoorName(state.CrossDoor) + " to " + Coords.Of(state.CrossTo, "F1") + lineUp + ", " + (state.CrossUntil - Time.time).ToString("F0") + "s left, on its way to " + Coords.Of(state.RouteTarget, "F1") + "\n");
			}
			if (state.ClearDoor != null)
			{
				return("Door: stepping clear of " + DoorName(state.ClearDoor) + " to " + Coords.Of(state.ClearTo, "F1") + "\n");
			}
			if (state.RouteDoor == null)
			{
				return("");
			}
			if (state.Waiting)
			{
				return("Door: waiting " + (Time.time - state.WaitSince).ToString("F0") + "/" + WaitMax.ToString("F0") + "s at " + DoorName(state.RouteDoor) + " for " + BlockerText(state.Blocker, state.BlockerCrossingUntil) + ", on its way to " + Coords.Of(state.RouteTarget, "F1") + "\n");
			}
			return("Door: heading for " + DoorName(state.RouteDoor) + " from side " + state.RouteSide + ", on its way to " + Coords.Of(state.RouteTarget, "F1") + "\n");
		}

		/// <summary>
		/// Describes for the log a viking's walk to the door its way goes through, when it's heading for one rather than
		/// crossing or waiting at it - the point before the door it walks to (see Steer), how far off it is, and the
		/// navmesh path from the viking to it over any area (see SnappedPath), whole, ending short of it and where, or
		/// not found
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="way">Set to how the path there stands, for the totals - "a whole path", "a path ending short" or
		/// "no path" - or null when it isn't heading for a door</param>
		/// <returns>The description, starting with ", ", or nothing when it isn't heading for a door</returns>
		internal static string DescribeApproach(Character viking, out string way)
		{
			way = null;
			if (viking == null || !states.TryGetValue(viking, out VikingState state) || state.CrossDoor != null || state.Waiting || !IsUsable(state.RouteDoor))
			{
				return("");
			}
			DoorInfo info = GetInfo(state.RouteDoor);
			Vector3 near = DoorGeometry.LanePoint(info, state.RouteSide, state.RouteLane);
			Vector3 position = viking.transform.position;
			string text = ", the point before the door at " + Coords.Of(near, "F1") + ", " + Utils.DistanceXZ(position, near).ToString("F1") + "m off and " + (near.y - position.y).ToString("+0.0;-0.0") + "m up, the path there over any area ";
			if (!SnappedPath(position, near, out NavMeshPathStatus status, out Vector3 reach))
			{
				way = "no path";
				return(text + "not found, with no navmesh within " + UpstairsSnap.ToString("F1") + "m of one of them or no path at all");
			}
			if (status == NavMeshPathStatus.PathComplete)
			{
				way = "a whole path";
				return(text + "whole");
			}
			way = "a path ending short";
			return(text + "ending at " + Coords.Of(reach, "F1") + ", " + Utils.DistanceXZ(reach, near).ToString("F1") + "m off it");
		}

		/// <summary>
		/// Describes for the log the door a viking's way goes through, when it has one - the one it's crossing, or the one
		/// it's heading for and the side it comes from, which tells a viking walking to a door from one held up on its way.
		/// Coming from a house's room, it adds how the viking stands toward each room near it (see DescribeTargetRooms),
		/// so a viking counted as inside a house it stands outside of shows which sight line reached it
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>The words, like ", its way going through the door at (...) from side -1", or nothing when its way goes
		/// through no door</returns>
		public static string RouteNote(Character viking)
		{
			if (viking == null || !states.TryGetValue(viking, out VikingState state))
			{
				return("");
			}
			if (state.CrossDoor != null)
			{
				return(", crossing " + DoorName(state.CrossDoor));
			}
			if (state.RouteDoor == null)
			{
				return("");
			}
			DoorInfo info = GetInfo(state.RouteDoor);
			string note = ", its way going through " + DoorName(state.RouteDoor) + " from side " + state.RouteSide;
			if (IsPenSide(info, state.RouteSide))
			{
				return(note + ", from the pen inside it");
			}
			// A way that sets out from a side that's a room leaves that room, as a way into one comes from the side
			// outside it
			bool fromRoom = ((state.RouteSide > 0) ? info.FrontRoom : info.BackRoom);
			if (!fromRoom)
			{
				return(note);
			}
			return(note + ", out of the room on that side - the viking against the rooms' doors: " + DescribeTargetRooms(viking.transform.position));
		}

		/// <summary>
		/// Describes for the log the usable door nearest a held-up viking, or a drawbridge or piece of a city's gates,
		/// within UnstickReach of it on its floor, the way Unstick picks one - whether it's shut or which side it's swung
		/// open toward, which side the viking stands on and how far out, which side is a pen, and who else stands in its
		/// doorway or is crossing it - so a viking held up by a door's own swung-open leaf, or by another in a gateway, can
		/// be told
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>The words, like "; beside the door at (...), open toward side 1, the pen's side -1, the viking 0.8m
		/// out on side -1 and 0.9m from its doorway, Orvar at (...) in the doorway", or nothing with no door near</returns>
		public static string BesideNote(Character viking)
		{
			if (viking == null)
			{
				return("");
			}
			Vector3 position = viking.transform.position;
			FindDoors(position, UnstickReach);
			Door nearest = null;
			float best = float.MaxValue;
			foreach (Door door in nearby)
			{
				// A drawbridge or a city's gate is described too, though the vikings leave it alone, so the log tells
				// whether it's up or down
				if (!IsUsable(door) && !CityGates.KeptFromVikings(door))
				{
					continue;
				}
				DoorInfo info = GetInfo(door);
				float distance = Utils.DistanceXZ(position, info.Floor);
				if (Mathf.Abs(position.y - info.Floor.y) <= FloorReach && distance <= UnstickReach && distance < best)
				{
					nearest = door;
					best = distance;
				}
			}
			if (nearest == null)
			{
				return("");
			}
			DoorInfo near = GetInfo(nearest);
			// Opened from behind, a door swings away toward the side it faces, and opened from in front, toward behind it
			int open = nearest.m_nview.GetZDO().GetInt(ZDOVars.s_state);
			int side = DoorGeometry.OpenedSide(near, position);
			string note = "; beside " + DoorName(nearest) + ((open == 0) ? ", shut" : ", open toward side " + ((open > 0) ? 1 : -1));
			if (near.FrontPen || near.BackPen)
			{
				note += ", the pen's side " + (near.FrontPen ? 1 : -1);
			}
			note += ", the viking " + DoorGeometry.Along(near, side, position).ToString("F1") + "m out on side " + side + " and " + best.ToString("F1") + "m from its doorway";
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character != null && character != viking && !character.IsDead() && Utils.DistanceXZ(character.transform.position, near.Floor) < DoorwayRadius && Mathf.Abs(character.transform.position.y - near.Floor.y) < 2f)
				{
					note += ", " + DebugName(character) + " in the doorway";
				}
			}
			if (CrossedByOther(nearest, viking, out Crossing crossing))
			{
				note += ", " + DebugName(crossing.Viking) + " crossing it";
			}
			return(note);
		}

		/// <summary>
		/// Describes for the log how a door or gate that touches a viking held up at a ladder stands against the ladder -
		/// whether it's open, shut or swinging, whether its leaf or its frame touches the viking, and for the leaf, which
		/// way it has swung (see DoorGeometry.SwungAlong), how near the middle of the ladder's way it comes (see
		/// DoorGeometry.LeafGap and LeafPlace), where along the way it reaches from and to, and how far from the viking's
		/// middle it is - so a viking held by a wing left open over the ladder can be told from one beside a wing clear of
		/// it
		/// </summary>
		/// <param name="door">The door or wing</param>
		/// <param name="touched">The part of it that touches the viking</param>
		/// <param name="link">The ladder run's link, its foot at the floor below and its head at the floor above</param>
		/// <param name="position">Where the viking stands</param>
		/// <param name="total">Set to how it stands in few words, to count it by</param>
		/// <returns>The words, like "standing open, its leaf touching the viking, swung out toward the ladder's foot, along
		/// the ladder's edge, 0.5m from the middle of its way at its nearest, reaching from 2.0m to 0.4m along it, 0.4m
		/// from the viking's middle"</returns>
		internal static string LadderNote(Door door, Collider touched, LadderRuns.Ladder link, Vector3 position, out string total)
		{
			string stands = "its state not known";
			if (door.m_nview != null && door.m_nview.IsValid())
			{
				bool swinging = (door.m_animator != null && !door.CanInteract());
				stands = (WingOpen(door) ? (swinging ? "swinging open" : "standing open") : (swinging ? "swinging shut" : "shut"));
			}
			string part = ((touched.attachedRigidbody != null) ? "its leaf" : "its frame");
			string note = stands + ", " + part + " touching the viking";
			total = stands + ", " + part + " touching";
			foreach (Collider collider in door.GetComponentsInChildren<Collider>())
			{
				Rigidbody leaf = collider.attachedRigidbody;
				if (collider.isTrigger || leaf == null)
				{
					continue;
				}
				Vector3 hinge = leaf.position;
				Vector3 tip = VillageLife.LeafTip(leaf);
				float gap = DoorGeometry.LeafGap(hinge, tip, link.Foot, link.Head);
				int swung = DoorGeometry.SwungAlong(hinge, tip, LadderRuns.Heading(link));
				string way = ((swung == 0) ? "lying across the ladder's way" : ((swung < 0) ? "swung out toward the ladder's foot" : "swung in past the ladder's head"));
				string place = DoorGeometry.LeafPlace(gap, VillagePaths.LadderWidth / 2f);
				total += ", " + way + ", " + place + ", " + gap.ToString("F1") + "m from its middle";
				return(note + ", " + way + ", " + place + ", " + gap.ToString("F2") + "m from the middle of its way at its nearest, reaching from " + LadderRuns.Along(link, hinge, out _).ToString("F1") + "m to " + LadderRuns.Along(link, tip, out _).ToString("F1") + "m along it, " + DoorGeometry.LeafGap(hinge, tip, position, position).ToString("F2") + "m from the viking's middle");
			}
			total += ", with no leaf that swings";
			return(note + ", with no leaf that swings");
		}

		/// <summary>
		/// Counts a viking's crossing of a door, once it's ended with the viking past the door (see
		/// DoorGeometry.CrossedThrough), among the crossings it's made of that door toward the same side on the way to the
		/// same target, within LoopTargetMove of the first's, those back the other way in between left out (see
		/// DoorGeometry.CountCrossing), and notes in the log the LoopCrossings-th within
		/// LoopWindow - a viking going back and forth through a door, with
		/// where it was heading each time, how its target stands toward the rooms around it, what blocks the sight lines
		/// that tell whether the target is in a room, and the navmesh path from past the door to the target. Going back
		/// and forth through a pen's gate, which stands open all the while, or any door standing open, which joins the
		/// ground the vikings walk on either side of it, its way to that target leaves the door out for LoopWindow (see
		/// FindRoute), following its path instead. A shut door is never left out, since its path may only lead through it
		/// once it's open. A target found cut off from where the viking stands then (see PathSearch.CutOffFrom) is noted,
		/// so its walk there gives up (see GivesUpCutOff) - unless another door, shut now, leads in to it (see
		/// ShutWayIn), when the viking walks on, giving up once it goes back and forth through a door toward the target
		/// again within KeepOnLife
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="state">The viking's state, with the door it has just crossed</param>
		/// <param name="info">What's either side of the door</param>
		/// <param name="target">Where the viking is heading</param>
		private static void NoteCrossing(Character viking, VikingState state, DoorInfo info, Vector3 target)
		{
			bool sameWay = (state.LoopDoor == state.CrossDoor && state.LoopTargets.Count > 0 && Vector3.Distance(target, state.LoopTargets[0]) <= LoopTargetMove);
			state.LoopDoor = state.CrossDoor;
			bool loop = DoorGeometry.CountCrossing(ref state.LoopCount, ref state.LoopSince, ref state.LoopSide, sameWay, state.CrossSide, Time.time, out bool counted);
			if (!counted)
			{
				return;
			}
			if (state.LoopCount == 1)
			{
				state.LoopTargets.Clear();
			}
			if (state.LoopTargets.Count < LoopCrossings)
			{
				state.LoopTargets.Add(target);
			}
			if (!loop)
			{
				return;
			}
			// The walk to a target cut off from where the viking stands gives up rather than going on back and forth. One
			// only behind another shut door, like a forge in a farmhouse, is walked on to once, since the navmesh stops at
			// the door until the viking opens it
			if (PathSearch.CutOffFrom(viking.transform.position, target))
			{
				bool again = DoorGeometry.LoopsAgain(Vector3.Distance(target, state.KeptOnTarget) <= LoopTargetMove, state.KeptOnUntil, Time.time);
				Door wayIn = (again ? null : ShutWayIn(viking.transform.position, target, state.CrossDoor));
				if (again || wayIn != null)
				{
					state.KeptOnTarget = target;
					state.KeptOnUntil = Time.time + KeepOnLife;
				}
				if (wayIn != null)
				{
					LogKeptOn(viking, info, target, wayIn);
				}
				else
				{
					state.CutOffTarget = target;
					state.CutOffDoor = state.CrossDoor;
					state.CutOffAt = Time.time;
					LogCutOff(viking, info, target);
				}
			}
			bool skip = (info.Gate || AnyWingOpen(state.CrossDoor));
			if (skip)
			{
				state.SkipDoor = state.CrossDoor;
				state.SkipTarget = target;
				state.SkipUntil = Time.time + LoopWindow;
				TestLog.Count("Doors left out for going back and forth through them", (info.Gate ? "a pen's gate" : "a door standing open"));
			}
			TestLog.Count("Troubles", "back and forth through a door");
			if (!TestLog.On && !Player.m_debugMode)
			{
				return;
			}
			bool fromRoom = ((-state.CrossSide > 0) ? info.FrontRoom : info.BackRoom);
			bool toRoom = ((state.CrossSide > 0) ? info.FrontRoom : info.BackRoom);
			string way = (fromRoom ? "out of a room" : (toRoom ? "into a room" : "between two open sides"));
			List<string> targets = new List<string>();
			foreach (Vector3 each in state.LoopTargets)
			{
				targets.Add(Coords.Of(each, "F1"));
			}
			Vector3 position = viking.transform.position;
			Plugin.Log.LogInfo("Door: " + DebugName(viking) + " crosses " + DoorName(state.CrossDoor) + " " + way + " for the " + LoopCrossings + "rd time in " + (Time.time - state.LoopSince).ToString("F0") + "s, heading for " + Coords.Of(target, "F1") + " (each time: " + string.Join(", ", targets) + ") - the viking and its target " + DescribeRooms(position, target) + "; the target against the rooms' doors: " + DescribeTargetRooms(target) + "; " + DescribePath(state, info, target) + (skip ? " - so its way there leaves the " + (info.Gate ? "gate" : "door, standing open,") + " out for " + LoopWindow.ToString("F0") + "s" : " - the door shut, so its way there still goes through it"));
		}

		/// <summary>
		/// Finds a shut door or gate a viking can go in by to a target the navmesh cuts off from it - one into a room or
		/// pen the target is in, by sight (see FindRooms) or by its house's outer doors (see FindHouseRooms), with a path
		/// to the target from just inside, whose other side isn't cut off from the viking, or for a door inside a house,
		/// is reached in through one of the house's outer doors that isn't. The door it went back and forth through isn't
		/// one, since going through that didn't get it there
		/// </summary>
		/// <param name="position">Where the viking stands</param>
		/// <param name="target">Where it's heading</param>
		/// <param name="crossed">The door it went back and forth through</param>
		/// <returns>The door, or null when there's none</returns>
		private static Door ShutWayIn(Vector3 position, Vector3 target, Door crossed)
		{
			FindDoors(target, DoorRange);
			FindRooms(target, cutOffRooms);
			cutOffRooms.RemoveAll((Room room) => !WholeWay(DoorGeometry.SidePoint(room.Info, room.Side), target, null));
			FindHouseRooms(target, cutOffRooms, null);
			foreach (Room room in cutOffRooms)
			{
				if (room.Door == crossed || AllWingsOpen(room.Door))
				{
					continue;
				}
				Vector3 before = DoorGeometry.SidePoint(room.Info, -room.Side);
				if (!PathSearch.CutOffFrom(position, before))
				{
					return(room.Door);
				}
				Door inner = room.Door;
				houseRooms.Clear();
				FindHouseRooms(before, houseRooms, null);
				if (houseRooms.Exists((Room outer) => outer.Door != inner && outer.Door != crossed && !PathSearch.CutOffFrom(position, DoorGeometry.SidePoint(outer.Info, -outer.Side))))
				{
					return(room.Door);
				}
			}
			return(null);
		}

		/// <summary>
		/// Writes to the log, and counts, a viking walking on to a target found cut off from it after it went back and
		/// forth through a door toward it, since a shut door leads in to the target (see NoteCrossing)
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="info">What's either side of the door it went back and forth through</param>
		/// <param name="target">Where the viking is heading</param>
		/// <param name="wayIn">The shut door that leads in to the target</param>
		private static void LogKeptOn(Character viking, DoorInfo info, Vector3 target, Door wayIn)
		{
			bool gate = GetInfo(wayIn).Gate;
			TestLog.Count("Targets cut off past a door walked on to, by the shut door that leads in", (gate ? "a gate" : "not a gate"));
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Cut off: " + TestLog.Name(viking, "F1") + " walks on to " + Coords.Of(target, "F1") + ", " + Utils.DistanceXZ(viking.transform.position, target).ToString("F1") + "m off, after going back and forth through " + DoorName(info.Door) + " - it's cut off only by " + DoorName(wayIn) + ", " + (gate ? "a gate" : "not a gate") + ", shut, which leads in to it");
			}
		}

		/// <summary>
		/// Writes to the log, and counts, a target found cut off from a viking that went back and forth through a door
		/// toward it (see NoteCrossing) - whether the door is a gate and stands open, which side of it the viking and its
		/// target are on, how each side was judged as a pen or field (see GateSideNote), so a field's gate taken for a
		/// shut one shows why, and where the navmesh stops short of the target (see CutOffWhere)
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="info">What's either side of the door</param>
		/// <param name="target">Where the viking is heading</param>
		private static void LogCutOff(Character viking, DoorInfo info, Vector3 target)
		{
			bool open = AnyWingOpen(info.Door);
			TestLog.Count("Targets found cut off past a door, by the door", (info.Gate ? "a gate" : "not a gate") + ", " + (open ? "standing open" : "shut"));
			if (!TestLog.On && !Player.m_debugMode)
			{
				return;
			}
			Vector3 position = viking.transform.position;
			string where = CutOffWhere(info, target, out string kind);
			TestLog.Count("Targets found cut off past a door, by where the navmesh stops", kind);
			Plugin.Log.LogInfo("Cut off: " + DebugName(viking) + " finds " + Coords.Of(target, "F1") + " cut off from it after going back and forth through " + DoorName(info.Door) + ", " + (info.Gate ? "a gate" : "not a gate") + (open ? " standing open" : " shut") + " - the viking on " + SideName(info, position) + " and its target on " + SideName(info, target) + (Village.InFarmPlot(target) ? " in a pen or field" : " in no pen or field") + ", " + Utils.DistanceXZ(position, target).ToString("F1") + "m apart; " + GateSideNote(info, 1) + "; " + GateSideNote(info, -1) + "; " + where);
		}

		/// <summary>
		/// Describes for the log where the navmesh stops short of a target found cut off past a door (see LogCutOff) -
		/// whether a whole path joins the points just either side of its doorway, and whether one leads from the point
		/// just inside on the target's side to the target. That tells a door the navmesh around it was built with shut,
		/// though it stands open now, from a pen or room whose own navmesh doesn't reach the target
		/// </summary>
		/// <param name="info">What's either side of the door</param>
		/// <param name="target">The target</param>
		/// <param name="kind">Given the two answers for the totals, like "joined through the doorway, the target not
		/// reached from past it"</param>
		/// <returns>The description, like "the navmesh joining the doorway's sides by a whole path, and no whole path
		/// from just inside on the target's side, at (...), to the target, the navmesh there stopping short of it"</returns>
		private static string CutOffWhere(DoorInfo info, Vector3 target, out string kind)
		{
			int side = ((Vector3.Dot(target - info.Floor, info.Facing) >= 0f) ? 1 : -1);
			Vector3 inside = DoorGeometry.SidePoint(info, side);
			bool through = PathSearch.HavePath(DoorGeometry.SidePoint(info, -side), inside);
			bool reached = PathSearch.HavePath(inside, target);
			kind = (through ? "joined through the doorway" : "not joined through the doorway") + ", " + (reached ? "the target reached from past it" : "the target not reached from past it");
			return("the navmesh " + (through ? "joining the doorway's sides by a whole path" : "with no whole path between the doorway's sides, as if the door was shut when it was built") + ", and " + (reached ? "a whole path" : "no whole path") + " from just inside on the target's side, at " + Coords.Of(inside, "F1") + ", to the target" + (reached ? "" : ", the navmesh there stopping short of it"));
		}

		/// <summary>
		/// Names for the log the side of a door a point is on, the way GateSideNote numbers them
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="point">The point</param>
		/// <returns>"side 1" for the side the door faces, or "side -1" for behind it</returns>
		private static string SideName(DoorInfo info, Vector3 point)
		{
			return(((Vector3.Dot(point - info.Floor, info.Facing) >= 0f) ? "side 1" : "side -1"));
		}

		/// <summary>
		/// Describes for the log how a point stands toward each room beside the usable doors within RoomReach of it, the
		/// way FindRooms tells whether it's in one - how far into the room it is, and whether it can see the point just
		/// inside the door at each of the SightHeights, or the PenSightHeights for a gate's pen, which it has to see it
		/// at every one of, along every line there (see DoorGeometry.PenSightEnds), naming the piece in the way when it
		/// can't
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The description, like "the door at (...) side -1: 2.1m in, at 1.0m blocked by bed at (...), at 1.6m
		/// clear", or that there's no room's door near</returns>
		private static string DescribeTargetRooms(Vector3 point)
		{
			FindDoors(point, DoorRange);
			List<string> parts = new List<string>();
			foreach (Door door in nearby)
			{
				if (!IsUsable(door))
				{
					continue;
				}
				DoorInfo info = GetInfo(door);
				float distance = Utils.DistanceXZ(point, info.Floor);
				if (distance > RoomReach)
				{
					continue;
				}
				for (int side = -1; side <= 1; side += 2)
				{
					bool room = ((side > 0) ? info.FrontRoom : info.BackRoom);
					if (!room)
					{
						continue;
					}
					Vector3 inside = DoorGeometry.SidePoint(info, side);
					bool pen = IsPenSide(info, side);
					string part = DoorName(door) + " side " + side + (pen ? ", a pen" : "") + ": " + DoorGeometry.Along(info, side, point).ToString("F1") + "m in, " + distance.ToString("F1") + "m from the doorway";
					foreach (float height in (pen ? PenSightHeights : SightHeights))
					{
						if (!pen)
						{
							Collider block = FirstBlock(inside + Vector3.up * height, point + Vector3.up * height, door, out Vector3 hit);
							part += ", at " + height.ToString("F1") + "m " + ((block == null) ? "clear" : "blocked by " + BlockName(block) + " at " + Coords.Of(hit, "F1"));
							continue;
						}
						int ends = DoorGeometry.PenSightEnds(inside, point, height, penEnds);
						for (int i = 0; i < ends; i++)
						{
							Collider block = FirstBlock(inside + Vector3.up * height, penEnds[i], door, out Vector3 hit);
							part += ", at " + height.ToString("F2") + "m" + ((i > 0) ? " level with the gate" : "") + " " + ((block == null) ? "clear" : "blocked by " + BlockName(block) + " at " + Coords.Of(hit, "F1"));
						}
					}
					parts.Add(part);
				}
			}
			return((parts.Count > 0) ? string.Join(" | ", parts) : "no room's door within " + RoomReach.ToString("F0") + "m");
		}

		/// <summary>
		/// Describes for the log the navmesh path from the point past a door a viking is crossing to its target - whether
		/// there's one, and whole, how many corners it has, whether it leads back through the doorway into the side the
		/// viking is leaving (see DoorGeometry.BackOutCorner), and how far from the target it ends
		/// </summary>
		/// <param name="state">The viking's state, with the door it's crossing and the point past it</param>
		/// <param name="info">What's either side of the door</param>
		/// <param name="target">Where the viking is heading</param>
		/// <returns>The description</returns>
		private static string DescribePath(VikingState state, DoorInfo info, Vector3 target)
		{
			if (Pathfinding.instance == null)
			{
				return("no pathfinding");
			}
			List<Vector3> path = new List<Vector3>();
			if (!Pathfinding.instance.GetPath(state.CrossTo, target, path, Pathfinding.AgentType.Humanoid) || path.Count == 0)
			{
				return("no path from " + Coords.Of(state.CrossTo, "F1") + " past the door to the target");
			}
			bool whole = Pathfinding.instance.HavePath(state.CrossTo, target, Pathfinding.AgentType.Humanoid);
			int back = DoorGeometry.BackOutCorner(info, state.CrossSide, path);
			Vector3 end = path[path.Count - 1];
			return((whole ? "a whole" : "only part of a") + " path from " + Coords.Of(state.CrossTo, "F1") + " past the door to the target, " + path.Count + " corners, " + ((back >= 0) ? "leading back through the doorway at corner " + (back + 1) + ", " + Coords.Of(path[back], "F1") : "not leading back through the doorway") + ", ending " + Utils.DistanceXZ(end, target).ToString("F1") + "m from the target at " + Coords.Of(end, "F1"));
		}

		/// <summary>
		/// Names what a sight line hit for the log - the piece's prefab and where it stands, or the collider's own name
		/// when it's no piece
		/// </summary>
		/// <param name="block">The collider hit</param>
		/// <returns>The name</returns>
		private static string BlockName(Collider block)
		{
			Piece piece = block.GetComponentInParent<Piece>();
			if (piece != null)
			{
				return(Utils.GetPrefabName(piece.gameObject) + " at " + Coords.Of(piece.transform.position, "F1"));
			}
			return(block.gameObject.name);
		}

		/// <summary>
		/// Names a door for the debug hover text and the log - where it stands
		/// </summary>
		/// <param name="door">The door</param>
		/// <returns>The name</returns>
		private static string DoorName(Door door)
		{
			return((door != null) ? "the door at " + Coords.Of(door.transform.position, "F1") : "a door that's gone");
		}

		/// <summary>
		/// Notes how long a viking has waited at a door, and checks whether it's waited WaitMax, after which it goes
		/// through anyway, in case whoever's in the way isn't moving - a wait starts over at another door, or once it
		/// hasn't waited for WaitGap
		/// </summary>
		/// <param name="state">The viking's state, with the door its route goes through</param>
		/// <returns>True once it's waited long enough</returns>
		private static bool WaitedEnough(VikingState state)
		{
			bool waited = DoorGeometry.WaitedEnough(ref state.WaitSince, ref state.LastWaited, state.WaitDoor == state.RouteDoor, Time.time);
			state.WaitDoor = state.RouteDoor;
			return(waited);
		}

		/// <summary>
		/// Works out which side of a doorway a viking waits on, clear of the door's leaf when it stands open toward the
		/// side the viking comes from (see DoorGeometry.LeafOnSide), as behind the leaf it would be shut off from the
		/// doorway. A double door has a leaf to either side, so neither side of its doorway is away from them
		/// </summary>
		/// <param name="door">The door</param>
		/// <param name="info">What's either side of it</param>
		/// <param name="side">The side of the door the viking comes from</param>
		/// <returns>1 or -1, the way DoorGeometry.Lateral measures it, or 0 when either side is clear of the leaf or at a
		/// double door</returns>
		private static int AwayFromOpenLeaf(Door door, DoorInfo info, int side)
		{
			if (info.HalfWidth > DoorwayHalfWidth || !DoorGeometry.LeafOnSide(door.m_nview.GetZDO().GetInt(ZDOVars.s_state), side))
			{
				return(0);
			}
			return(DoorGeometry.AwayFromLeaf(LeafLateral(door, info)));
		}

		/// <summary>
		/// Checks whether a viking holds off walking straight at the point before a door or gate, as its leaf, or either
		/// wing's of a double door, stands open between them, so its walk takes it around the leaf's end first. It holds
		/// off for WaitMax at most, then starts through anyway, in case it finds no way around
		/// </summary>
		/// <param name="state">The viking's state, given how long it's held off</param>
		/// <param name="viking">The viking</param>
		/// <param name="door">The door</param>
		/// <param name="info">What's either side of it</param>
		/// <param name="side">The side of the door the viking comes from</param>
		/// <param name="position">Where the viking stands</param>
		/// <param name="near">The point before the door on that side</param>
		/// <returns>True while it holds off</returns>
		private static bool HeldByLeaf(VikingState state, Character viking, Door door, DoorInfo info, int side, Vector3 position, Vector3 near)
		{
			float body = viking.GetRadius();
			if (!WingBetween(door, info, side, body, position, near) && !WingBetween(OtherWing(door), info, side, body, position, near))
			{
				return(false);
			}
			float since = state.LeafSince;
			bool waited = DoorGeometry.WaitedEnough(ref state.LeafSince, ref state.LeafLast, state.LeafDoor == door, Time.time);
			state.LeafDoor = door;
			if (state.LeafSince != since)
			{
				TestLog.Count("Crossings held off for a door's open leaf", "started");
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Gate: " + TestLog.Name(viking, "F1") + " has the open leaf of " + DoorName(door) + " between it and the point before the door at " + Coords.Of(near, "F1") + ", so it goes around the leaf before it starts through");
				}
			}
			return(!waited);
		}

		/// <summary>
		/// Checks whether one wing's leaf stands open on a side of its doorway, across the straight way between two points
		/// (see DoorGeometry.LeafBetween)
		/// </summary>
		/// <param name="wing">The door or wing, or null</param>
		/// <param name="info">What's either side of the door</param>
		/// <param name="side">The side of the door the points are on</param>
		/// <param name="body">The radius of the body that has to get past, in meters</param>
		/// <param name="from">Where the way starts</param>
		/// <param name="to">Where it ends</param>
		/// <returns>True when it does, false when there's no wing or it has no leaf that swings</returns>
		private static bool WingBetween(Door wing, DoorInfo info, int side, float body, Vector3 from, Vector3 to)
		{
			if (wing == null)
			{
				return(false);
			}
			// A wing's state opens it toward one side of its own facing, which for a double door's other wing can be the
			// opposite of the door's
			int state = wing.m_nview.GetZDO().GetInt(ZDOVars.s_state);
			bool opposite = (Vector3.Dot(wing.transform.forward, info.Facing) < 0f);
			if (!DoorGeometry.LeafOnSide((opposite ? -state : state), side))
			{
				return(false);
			}
			foreach (Collider collider in wing.GetComponentsInChildren<Collider>())
			{
				Rigidbody leaf = collider.attachedRigidbody;
				if (!collider.isTrigger && leaf != null)
				{
					return(DoorGeometry.LeafBetween(leaf.position, VillageLife.LeafTip(leaf), body, from, to));
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a door, gate or wing of a double door stands open, one the vikings use, whose leaf they go around
		/// </summary>
		/// <param name="door">The door or wing</param>
		/// <returns>True when it does</returns>
		internal static bool HasOpenLeaf(Door door)
		{
			return(IsUsable(door) && WingOpen(door));
		}

		/// <summary>
		/// Finds the doorway a viking is walking straight through, or lining up with first
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="doorway">Given the floor in the middle of the doorway</param>
		/// <returns>False when it isn't crossing one</returns>
		internal static bool CrossingDoorway(Character viking, out Vector3 doorway)
		{
			doorway = Vector3.zero;
			if (viking == null || !states.TryGetValue(viking, out VikingState state) || !state.CrossDoor)
			{
				return(false);
			}
			doorway = GetInfo(state.CrossDoor).Floor;
			return(true);
		}

		/// <summary>
		/// Checks whether a door or gate standing open, whose leaf the vikings go around, is near a point (see HasOpenLeaf)
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="reach">How far from the door counts as near, in meters</param>
		/// <returns>True when one is</returns>
		internal static bool NearOpenLeaf(Vector3 point, float reach)
		{
			foreach (Door door in doors)
			{
				if (door && Vector3.Distance(point, door.transform.position) <= reach && HasOpenLeaf(door))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// How far from a door the start of a way can be for its leaf's swing to be looked at, in meters - farther than
		/// the longest leaf and the way together
		/// </summary>
		private const float SwingLook = 10f;

		/// <summary>
		/// Checks whether the straight way between two spots on the same floor passes where any door's or gate's leaf
		/// swings, however it stands now and whether or not the vikings use it (see DoorGeometry.NearSwing)
		/// </summary>
		/// <param name="from">Where the way starts, on the floor</param>
		/// <param name="to">Where it ends</param>
		/// <param name="body">The radius of the body that has to get past, in meters</param>
		/// <param name="height">How tall that body is, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool InLeafSwing(Vector3 from, Vector3 to, float body, float height)
		{
			foreach (Door door in doors)
			{
				if (!door || Vector3.Distance(from, door.transform.position) > SwingLook)
				{
					continue;
				}
				foreach (Collider collider in door.GetComponentsInChildren<Collider>())
				{
					Rigidbody leaf = collider.attachedRigidbody;
					if (collider.isTrigger || leaf == null || collider.bounds.max.y < from.y || collider.bounds.min.y > from.y + height)
					{
						continue;
					}
					if (DoorGeometry.NearSwing(leaf.position, VillageLife.LeafTip(leaf), body, from, to))
					{
						return(true);
					}
					break;
				}
			}
			return(false);
		}

		/// <summary>
		/// Lets go of the door a viking was crossing, so the next can go through
		/// </summary>
		/// <param name="door">The door</param>
		/// <param name="viking">The viking</param>
		private static void ReleaseCrossing(Door door, Character viking)
		{
			if (door == null)
			{
				return;
			}
			foreach (Dictionary<Door, List<Crossing>> way in crossings)
			{
				if (way.TryGetValue(door, out List<Crossing> held))
				{
					held.RemoveAll((Crossing each) => each.Viking == viking);
					if (held.Count == 0)
					{
						way.Remove(door);
					}
				}
			}
		}

		/// <summary>
		/// Opens a closed door right in front of a viking as it walks into it, and closes each door it opened once it's
		/// through and clear, unless someone stands in the doorway or it leaves them open for those walking in behind it -
		/// called each AI update on the viking's owner
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="leaveOpen">Whether it leaves the doors it opened open for now, closing them once it no longer
		/// does</param>
		public static void Update(Character viking, bool leaveOpen)
		{
			if (viking == null)
			{
				return;
			}
			VikingState state = states.GetOrCreateValue(viking);
			if (viking.IsDead())
			{
				ReleaseCrossing(state.CrossDoor, viking);
				state.CrossDoor = null;
				state.ClearDoor = null;
				state.RouteDoor = null;
				CloseBehind(viking, state, viking.transform.position, true, false);
				state.Opened.Clear();
				return;
			}
			Vector3 position = viking.transform.position;
			Vector3 heading = viking.GetMoveDir();
			heading.y = 0f;
			if (heading.sqrMagnitude > 0.01f)
			{
				heading.Normalize();
				// The doors around it are looked for NearDoorsMove farther than they open from and kept while it moves less,
				// and whether each is shut, closed to the vikings and right in front of it is looked at every update
				if (Time.time >= state.NearUntil || Vector3.Distance(position, state.NearFrom) > NearDoorsMove)
				{
					FindDoors(position, DoorwayRadius + OpenReach + NearDoorsMove);
					state.NearDoors.Clear();
					state.NearDoors.AddRange(nearby);
					state.NearFrom = position;
					state.NearUntil = Time.time + NearDoorsLife;
				}
				foreach (Door door in state.NearDoors)
				{
					if (IsClosed(door) && !ClosedToVikings(door) && DoorGeometry.IsAhead(GetInfo(door), position, heading))
					{
						Open(door, viking, position, state);
					}
				}
			}
			CloseBehind(viking, state, position, false, leaveOpen);
		}

		/// <summary>
		/// Checks whether a viking walking straight through a doorway is still on its way to the point past the door
		/// </summary>
		/// <param name="state">The viking's state, with the door it's crossing</param>
		/// <param name="position">Where the viking stands</param>
		/// <returns>True while it's short of the point and hasn't been at it too long</returns>
		private static bool StillCrossing(VikingState state, Vector3 position)
		{
			if (!state.CrossDoor || Time.time >= state.CrossUntil)
			{
				return(false);
			}
			DoorInfo info = GetInfo(state.CrossDoor);
			return(DoorGeometry.Along(info, state.CrossSide, position) < StepOut - 0.3f && Utils.DistanceXZ(position, state.CrossTo) > 0.4f);
		}

		/// <summary>
		/// Starts a viking that's come through a single pen's or field's gate stepping clear of it, when the gate stands
		/// open toward the side it came out on, where its leaf can bar the way on and sweeps through as it shuts - unless
		/// where it's heading is right by the gate
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="state">The viking's state, with the door it's crossed</param>
		/// <param name="target">Where it's heading</param>
		private static void StepClear(Character viking, VikingState state, Vector3 target)
		{
			Door door = state.CrossDoor;
			DoorInfo info = GetInfo(door);
			if (!DoorGeometry.StepsClear(info, state.CrossSide, door.m_nview.GetZDO().GetInt(ZDOVars.s_state), target))
			{
				return;
			}
			int away = DoorGeometry.AwayFromLeaf(LeafLateral(door, info));
			if (away == 0)
			{
				return;
			}
			Vector3 from = DoorGeometry.SidePoint(info, state.CrossSide);
			Vector3 to = DoorGeometry.StepClearPoint(info, state.CrossSide, away);
			if (PathCorners.LeavesNavmesh(viking.GetBaseAI(), from, to, out float _))
			{
				to = info.Floor + info.Facing * (state.CrossSide * StepClearAhead);
			}
			state.ClearDoor = door;
			state.ClearTo = to;
			state.ClearUntil = Time.time + StepClearTimeout;
		}

		/// <summary>
		/// Checks whether a viking stepping clear of a gate is still at it - until the gate has swung shut, it's reached the
		/// point it steps to or it's been at it too long - counting for the test log how it ended
		/// </summary>
		/// <param name="state">The viking's state, with the gate it's stepping clear of</param>
		/// <param name="position">Where the viking stands</param>
		/// <returns>True while it is</returns>
		private static bool StillSteppingClear(VikingState state, Vector3 position)
		{
			string end = null;
			if (!IsUsable(state.ClearDoor))
			{
				end = "gate gone";
			}
			else if (!AnyWingOpen(state.ClearDoor) && !IsWaiting(state.ClearDoor) && CanSwing(state.ClearDoor))
			{
				end = "gate shut";
			}
			else if (Utils.DistanceXZ(position, state.ClearTo) <= StepClearReach)
			{
				end = "got there with the gate still open or swinging";
			}
			else if (Time.time >= state.ClearUntil)
			{
				end = "ran out of time";
			}
			if (end == null)
			{
				return(true);
			}
			TestLog.Count("Stepping clear of gates, by how it ended", end);
			return(false);
		}

		/// <summary>
		/// Measures how far to the side of a doorway's middle a door's leaf hangs - the part of it with a Rigidbody, which
		/// the game's doors swing
		/// </summary>
		/// <param name="door">The door</param>
		/// <param name="info">The door, with its floor and facing</param>
		/// <returns>The distance in meters (see DoorGeometry.Lateral), or 0 when it has no such part</returns>
		private static float LeafLateral(Door door, DoorInfo info)
		{
			foreach (Collider collider in door.GetComponentsInChildren<Collider>())
			{
				if (!collider.isTrigger && collider.attachedRigidbody != null)
				{
					return(DoorGeometry.Lateral(info, collider.bounds.center));
				}
			}
			return(0f);
		}

		/// <summary>
		/// Works out which door a viking's way to its target goes through next - out of the room it's in when the
		/// target isn't in it, or else into the target's room, as it is for a target in a room upstairs over the
		/// viking's own (see StandsOver), and a point in no room by sight is in its house's rooms when it's walked to
		/// from inside the house's doors (see FindHouseRooms). A viking in no room either way, inside a house, is in the
		/// rooms of the house's doors it's in sight of however far they stand (see FindRoomsPastReach), as at the foot of
		/// a barracks' stairs at the far end of its hall - choosing the door that makes the shortest walk, other
		/// than a gate, or a door still standing open, it went back and forth through on its way to the same target (see
		/// NoteCrossing), or a house's door
		/// into a room the target is only in sight from, whose walk from inside the door leads back out through its
		/// doorway (see PathBackOut), as for a bush under the eaves behind a house, which it walks to around the house
		/// instead. While that door is shut, a target the floor inside doesn't reach and the ground outside does isn't in
		/// the room at all (see ReachedOnlyFromOutside), as for a beehive seen over a farmhouse's low wall - so a viking
		/// in that room leaves it, and one outside doesn't go in. Nor is a viking standing on such a spot in the room (see
		/// SeenIntoOnly), as just outside a house's window. A target on an upper floor isn't in a room below it
		/// that the room's floor has no way up to (see NoWayUpInto), as for the top of a city's tower, which it walks to
		/// up the walls' stairs and along the walls, or a barracks' bed whose stairs stand outside the room under it -
		/// so a viking in that room leaves it, and one outside doesn't go in. The same way, it leaves out a room it
		/// stands over on an upper floor that the room's floor has no way up to (see NoWayDown), as for a viking on a
		/// tower's top, which walks off it along the walls the way its path goes, and a door out of its room whose walk
		/// on from past the door leads back in through its doorway, or for a target it finds no path to, like a chest
		/// behind a farmhouse's shut door, whose walk on to the open ground does (see PathBackIn), so it leaves the room
		/// the way its path goes rather than crossing back and forth, and an open door its own path leaves the room without going
		/// through (see PathLeavesAnotherWay), as from the room under a barracks' bunks, whose passage under the stairs
		/// leads to their foot. Nor does it leave through a gate into a pen its target isn't in (see GoesIntoPen), as for
		/// a viking upstairs or on the landing below heading down past the gate onto a balcony, or through a door into a
		/// dead end its target isn't in (see GoesIntoDeadEnd), as for a tavern's door onto its closed-in balcony.
		/// A room with its own door inside a house, like a bedroom upstairs, is walked to through its door by a viking in
		/// the same house rather than out of the house (see DoorInHouse), and by a viking outside through the house's
		/// outer door first while the house's floors are cut off from the ground outside (see FindHouseRooms). Going in,
		/// it leaves out a door whose point before it stands on another floor the viking has no way to (see NoWayToDoor),
		/// as for a door off an upper landing that's only reached across the target's own floor, keeping that for a few
		/// seconds wherever the viking stands, a gate it would come through from a pen's side it isn't in (see
		/// ComesFromPen), as for the gate onto a house's balcony upstairs, and a door in its own house its own path
		/// reaches the target without (see PathGoesInAnotherWay), as for the door of a barracks' training room for a
		/// viking at the foot of the stairs up to the loft over that room. Going in or leaving, it
		/// leaves out a door standing wholly on another floor than a viking and target that share one (see
		/// DoorOnOtherFloor), as for a door off a tavern's upper landing over a viking crossing the ground floor. Going in
		/// to a target seen only in rooms whose doors were all left out, it goes in by the house's outer doors whose floor
		/// inside reaches the target (see FindHouseRooms), as for a bed on a tavern's top floor just past the line of the
		/// gate at the head of its stairs, seen only through a loft's door across that floor - unless it's inside that
		/// house already (see InsideHouseAlready), when it walks its path
		/// </summary>
		/// <param name="state">The viking's state, given the door and the side it comes from, or no door</param>
		/// <param name="viking">The viking, for the log</param>
		/// <param name="position">Where the viking stands</param>
		/// <param name="target">Where it's heading</param>
		/// <returns>True when neither the viking nor its target is in a room</returns>
		private static bool FindRoute(VikingState state, Character viking, Vector3 position, Vector3 target)
		{
			// Each part is timed for the test log, so a slow route says which part it was
			long part = PerfLog.Start();
			state.RouteDoor = null;
			// The probe stands in for any viking, so what's kept for a viking's own spots is only kept for a viking's own
			// state
			VikingState walker = ((state == probe) ? null : state);
			FindDoors(position, DoorRange);
			part = PerfLog.Next(PerfLog.LifeGroup, "doors: route: doors by the viking", part);
			FindRooms(position, vikingRooms);
			LeaveOutSeenInto(vikingRooms, position, walker, viking);
			FindHouseRooms(position, vikingRooms, walker);
			if (vikingRooms.Count == 0)
			{
				FindRoomsPastReach(position, vikingRooms, walker, viking);
				LeaveOutSeenInto(vikingRooms, position, walker, viking);
			}
			part = PerfLog.Next(PerfLog.LifeGroup, "doors: route: the viking's rooms", part);
			FindDoors(target, DoorRange);
			part = PerfLog.Next(PerfLog.LifeGroup, "doors: route: doors by the target", part);
			FindRooms(target, targetRooms);
			targetRooms.RemoveAll((Room room) => !room.Info.Gate && (LeftOut(room, "the target's floor has no way up into it", NoWayUpInto(room, target)) || LeftOut(room, "the target is only walked to from outside its shut door", ReachedOnlyFromOutside(room, target))));
			int seenIn = targetRooms.Count;
			FindHouseRooms(target, targetRooms, null);
			part = PerfLog.Next(PerfLog.LifeGroup, "doors: route: the target's rooms", part);
			if (routeNotes != null)
			{
				NoteRoute("its rooms: " + DescribeRooms(vikingRooms) + "; the target's rooms: " + DescribeRooms(targetRooms) + ((targetRooms.Count > seenIn) ? ", " + (targetRooms.Count - seenIn) + " of them its house's, by the house's doors" : ""));
			}
			if (vikingRooms.Count == 0 && targetRooms.Count == 0)
			{
				NoteRoute("neither it nor the target in a room");
				return(true);
			}
			bool together = (vikingRooms.Count > 0 && targetRooms.Count > 0 && (SharesRoom() || SeesTarget(position, target)));
			part = PerfLog.Next(PerfLog.LifeGroup, "doors: route: in the same room or sight", part);
			if (together)
			{
				NoteRoute("in the target's room or in sight of it");
				return(false);
			}
			// Between floors, the viking upstairs over the target's room walks down to it, and the viking in the room
			// under the target, which is in a room of its own up there, goes in through that room's door rather than
			// leaving its own
			if (vikingRooms.Count > 0 && targetRooms.Count > 0 && StandsOverAny(position, targetRooms))
			{
				NoteRoute("standing over the target's room");
				return(false);
			}
			bool leaving = DoorGeometry.Leaves(vikingRooms.Count > 0, targetRooms.Count > 0, targetRooms.Count > 0 && StandsOverAny(target, vikingRooms), vikingRooms.Count > 0 && targetRooms.Count > 0 && DoorInHouse(position, targetRooms));
			part = PerfLog.Next(PerfLog.LifeGroup, "doors: route: leaving or going in", part);
			NoteRoute(leaving ? "leaving its rooms" : "going into the target's rooms");
			List<Room> rooms = (leaving ? vikingRooms : targetRooms);
			LeaveOutDoors(rooms, leaving, state, walker, viking, position, target);
			part = PerfLog.Next(PerfLog.LifeGroup, "doors: route: doors with no way through", part);
			// Going in, a target seen only in rooms whose doors were all left out, like a bed upstairs seen through a loft's
			// door that's only reached across its own floor, is walked to through the house's outer doors whose inside
			// reaches it, like the gate at the head of a tavern's stairs with the bed just past the gate's line
			bool houseDoors = DoorGeometry.TriesHouseDoors(leaving, seenIn, rooms.Count);
			if (houseDoors)
			{
				NoteRoute("every door of the target's rooms left out, so going in by its house's outer doors");
				FindHouseRooms(target, rooms, null);
				// A viking already inside the house, in the room an outer door leads to or with its own path reaching the
				// target, as on the ladders up to a bed past a balcony's gate, walks its path rather than out that door
				// to come back in
				if (rooms.Count > 0 && InsideHouseAlready(rooms, position, target, walker))
				{
					NoteRoute("already inside the house the target is reached from, so walking its path");
					part = PerfLog.Next(PerfLog.LifeGroup, "doors: route: the house's outer doors", part);
					return(false);
				}
				LeaveOutDoors(rooms, false, state, walker, viking, position, target);
				part = PerfLog.Next(PerfLog.LifeGroup, "doors: route: the house's outer doors", part);
			}
			int pick = DoorGeometry.PickRoute(rooms, position, target, leaving, out int routeSide);
			part = PerfLog.Next(PerfLog.LifeGroup, "doors: route: picking the door", part);
			if (pick < 0)
			{
				NoteRoute("no door left to go through");
				return(false);
			}
			state.RouteDoor = rooms[pick].Door;
			state.RouteSide = routeSide;
			if (houseDoors)
			{
				NoteHouseDoorTaken(walker, viking, rooms[pick].Door, target);
			}
			if (leaving)
			{
				NoteShutDoorOut(walker, viking, rooms[pick], position, target);
			}
			if (leaving || vikingRooms.Count > 0)
			{
				return(false);
			}
			// The point before a door inside a house with its doors shut is only walked to from inside the house, so a
			// viking outside goes in through the house's outer door first
			Door inner = rooms[pick].Door;
			Vector3 before = DoorGeometry.SidePoint(rooms[pick].Info, routeSide);
			houseRooms.Clear();
			FindHouseRooms(before, houseRooms, null);
			houseRooms.RemoveAll((Room room) => room.Door == inner);
			int outer = DoorGeometry.PickRoute(houseRooms, position, before, false, out int outerSide);
			PerfLog.End(PerfLog.LifeGroup, "doors: route: the house's outer door", part);
			if (outer >= 0)
			{
				NoteRoute("going in by its house's outer door first");
				state.RouteDoor = houseRooms[outer].Door;
				state.RouteSide = outerSide;
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a viking whose target is reached in through its house's outer doors (see FindRoute) is inside the
		/// house already - in the room one of those doors leads to, or with its own navmesh path reaching the target (see
		/// OwnPathTo) or having reached it a moment ago (see KeepsOwnWayIn), as on a ladder's rungs, in no room by sight -
		/// so it walks its path rather than out through that door to come back in. Counts it when it is
		/// </summary>
		/// <param name="rooms">The house's rooms the target is in, by its outer doors</param>
		/// <param name="position">Where the viking stands</param>
		/// <param name="target">Where it's heading</param>
		/// <param name="walker">The viking's state, or null for a spot looked at for no viking of its own</param>
		/// <returns>True when it is</returns>
		private static bool InsideHouseAlready(List<Room> rooms, Vector3 position, Vector3 target, VikingState walker)
		{
			bool inRoom = rooms.Exists((Room theirs) => vikingRooms.Exists((Room own) => own.Door == theirs.Door && own.Side == theirs.Side));
			if (!inRoom && !OwnPathTo(position, target, walker).Reaches && !KeepsOwnWayIn(walker, null, target))
			{
				return(false);
			}
			TestLog.Count("Ways in by a house's outer door, the rooms the target was seen in left out", (inRoom ? "not taken, in the room it leads to already" : "not taken, its own path reaching the target"));
			return(true);
		}

		/// <summary>
		/// Where a viking's route notes why it goes through the door it does (see FindRoute), for the log of a route's
		/// door changing on a ladder run's rungs (see LogLadderRoute) - routeNoteList while it's noted, or null while it
		/// isn't
		/// </summary>
		private static List<string> routeNotes;
		private static readonly List<string> routeNoteList = new List<string>();

		/// <summary>
		/// Notes a step of a viking's route (see routeNotes), while the route is noted
		/// </summary>
		/// <param name="note">The step</param>
		private static void NoteRoute(string note)
		{
			if (routeNotes != null)
			{
				routeNotes.Add(note);
			}
		}

		/// <summary>
		/// Notes a room's door left out of a viking's route and why (see routeNotes), while the route is noted
		/// </summary>
		/// <param name="room">The room</param>
		/// <param name="why">Why its door is left out</param>
		/// <param name="leftOut">Whether it's left out</param>
		/// <returns>Whether it's left out</returns>
		private static bool LeftOut(Room room, string why, bool leftOut)
		{
			if (leftOut && routeNotes != null)
			{
				routeNotes.Add(DoorName(room.Door) + " left out - " + why);
			}
			return(leftOut);
		}

		/// <summary>
		/// Describes rooms for the log, by their doors and the side of each the room is on
		/// </summary>
		/// <param name="rooms">The rooms</param>
		/// <returns>The words, like "the door at (...) side 1", or "none"</returns>
		private static string DescribeRooms(List<Room> rooms)
		{
			if (rooms.Count == 0)
			{
				return("none");
			}
			return(string.Join(", ", rooms.ConvertAll((Room room) => DoorName(room.Door) + " side " + room.Side)));
		}

		/// <summary>
		/// How often a "Door route:" line is written for a viking's route turning to the same door on a ladder run's
		/// rungs, in seconds (see LogLadderRoute)
		/// </summary>
		private const float LadderRouteLogInterval = 5f;

		/// <summary>
		/// Writes to the log a viking's route changing doors while it's on a ladder run's rungs, with why it goes through
		/// the door it does (see routeNotes) - at most every LadderRouteLogInterval seconds for each door it turns to,
		/// telling how many times it changed since the last line - and counts each change
		/// </summary>
		/// <param name="state">The viking's state, with the route it turned to</param>
		/// <param name="viking">The viking</param>
		/// <param name="link">The run's link, its foot at the floor below and its head at the floor above</param>
		/// <param name="target">Where it's heading</param>
		/// <param name="before">The door its route went through before, or null</param>
		/// <param name="beforeSide">The side of that door it came from</param>
		private static void LogLadderRoute(VikingState state, Character viking, LadderRuns.Ladder link, Vector3 target, Door before, int beforeSide)
		{
			TestLog.Count("Route doors changed on a ladder run's rungs", ((state.RouteDoor != null) ? "to a door" : "to no door"));
			state.LadderRouteTurns++;
			string to = ((state.RouteDoor != null) ? DoorName(state.RouteDoor) + " from side " + state.RouteSide : "no door");
			if (state.LadderRouteLogAt.TryGetValue(to, out float at) && Time.time - at < LadderRouteLogInterval)
			{
				return;
			}
			state.LadderRouteLogAt[to] = Time.time;
			string from = ((before != null) ? DoorName(before) + " from side " + beforeSide : "no door");
			string turns = ((state.LadderRouteTurns > 1) ? ", its route's door changing " + state.LadderRouteTurns + " times on the rungs since its last line" : "");
			state.LadderRouteTurns = 0;
			Vector3 feet = viking.transform.position;
			float along = LadderRuns.Along(link, feet, out float side);
			Plugin.Log.LogInfo("Door route: " + TestLog.Name(viking, "F1") + " on the rungs of the run from " + Coords.Of(link.Foot, "F1") + " to " + Coords.Of(link.Head, "F1") + ", " + along.ToString("F1") + "m along its " + LadderRuns.Length(link).ToString("F1") + "m and " + side.ToString("F1") + "m to its side, walking to " + Coords.Of(target, "F1") + ", turns from " + from + " to " + to + turns + " - " + string.Join("; ", routeNoteList));
		}

		/// <summary>
		/// Describes for the log how a viking's way to a target goes through the doors - its route worked out again from
		/// where it stands (see FindRoute), the door that picks and the notes of why (see routeNotes), against the door
		/// its walk holds now (see Steer), which is put back afterward so its walk goes on as it was. That tells a target
		/// whose rooms' doors were never found from one whose door was found and left out, and from one picked and then
		/// dropped by the walk
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="target">Where it's heading</param>
		/// <param name="outcome">Set to what the route came to, for the totals - "through no door", "through the door its
		/// walk holds" or "through a door its walk doesn't hold"</param>
		/// <returns>The words, like "its route worked out again goes through the door at (...) from side 1 - ...; its walk
		/// holding no door"</returns>
		internal static string DescribeRouteFor(Character viking, Vector3 target, out string outcome)
		{
			outcome = "through no door";
			if (viking == null)
			{
				return("no route worked out, with no viking");
			}
			VikingState state = states.GetOrCreateValue(viking);
			Door held = state.RouteDoor;
			int heldSide = state.RouteSide;
			routeNoteList.Clear();
			routeNotes = routeNoteList;
			FindRoute(state, viking, viking.transform.position, target);
			routeNotes = null;
			Door found = state.RouteDoor;
			int foundSide = state.RouteSide;
			state.RouteDoor = held;
			state.RouteSide = heldSide;
			if (found != null)
			{
				outcome = ((found == held && foundSide == heldSide) ? "through the door its walk holds" : "through a door its walk doesn't hold");
			}
			string foundText = ((found != null) ? "goes through " + DoorName(found) + " from side " + foundSide : "goes through no door");
			string heldText = ((held != null) ? DoorName(held) + " from side " + heldSide + (IsUsable(held) ? "" : ", no longer one the vikings use") : "no door");
			return("its route worked out again " + foundText + " - " + string.Join("; ", routeNoteList) + "; its walk holding " + heldText);
		}

		/// <summary>
		/// Takes out of a viking's way the doors of the rooms it would go through that it can't use (see FindRoute) - the
		/// door it went back and forth through on its way to the same target (see NoteCrossing), only while it's a gate or
		/// stands open, joining the ground either side of it; leaving, a gate it would go through into a pen its target
		/// isn't in (see GoesIntoPen), a door other than a gate into a dead end its target isn't in (see GoesIntoDeadEnd),
		/// or a door other than a gate whose room's floor has no way down from the viking (see
		/// NoWayDown), whose walk on leads back in, or with no path to the target found its walk on to the open ground
		/// does (see PathBackIn), or that the viking's own path leaves the room without
		/// going through (see PathLeavesAnotherWay); going in, a gate it would come through
		/// from the pen's side (see ComesFromPen), a door other than a gate whose walk on leads back out (see
		/// PathBackOut), one whose point before it the viking has no way to (see NoWayToDoor), or a door other than a gate
		/// the viking's own path reaches the target without (see PathGoesInAnotherWay); and either way, a door
		/// standing wholly on another floor (see DoorOnOtherFloor)
		/// </summary>
		/// <param name="rooms">The rooms whose doors it would go through, those left out taken out</param>
		/// <param name="leaving">True when it leaves its own rooms, or false when it goes into its target's</param>
		/// <param name="state">The viking's state</param>
		/// <param name="walker">The viking's state, or null for a spot looked at for no viking of its own</param>
		/// <param name="viking">The viking, for the log</param>
		/// <param name="position">Where the viking stands</param>
		/// <param name="target">Where it's heading</param>
		private static void LeaveOutDoors(List<Room> rooms, bool leaving, VikingState state, VikingState walker, Character viking, Vector3 position, Vector3 target)
		{
			if (state.SkipDoor != null && Time.time < state.SkipUntil && Vector3.Distance(target, state.SkipTarget) <= LoopTargetMove && (GetInfo(state.SkipDoor).Gate || AnyWingOpen(state.SkipDoor)))
			{
				Door skip = state.SkipDoor;
				rooms.RemoveAll((Room room) => LeftOut(room, "it went back and forth through it", room.Door == skip));
			}
			if (leaving)
			{
				rooms.RemoveAll((Room room) => LeftOut(room, "it goes through it into a pen its target isn't in", GoesIntoPen(room, walker, viking, target)));
				rooms.RemoveAll((Room room) => !room.Info.Gate && LeftOut(room, "it goes through it into a dead end its target isn't in", GoesIntoDeadEnd(room, walker, viking, target)));
				rooms.RemoveAll((Room room) => !room.Info.Gate && (LeftOut(room, "its room's floor has no way down from it", NoWayDown(room, position, walker)) || LeftOut(room, "its walk on leads back in", PathBackIn(room, target)) || LeftOut(room, "its own path leaves the room another way", PathLeavesAnotherWay(room, position, target, walker, viking))));
			}
			else
			{
				rooms.RemoveAll((Room room) => LeftOut(room, "it comes through it from a pen's side", ComesFromPen(room, walker, viking, target)));
				rooms.RemoveAll((Room room) => !room.Info.Gate && LeftOut(room, "its walk on leads back out", PathBackOut(room, target)));
				rooms.RemoveAll((Room room) => LeftOut(room, "no way to its point before it", NoWayToDoor(room, position, walker)));
				rooms.RemoveAll((Room room) => !room.Info.Gate && LeftOut(room, "its own path goes into the room another way", PathGoesInAnotherWay(room, position, target, walker, viking)));
			}
			rooms.RemoveAll((Room room) => LeftOut(room, "it stands wholly on another floor", DoorOnOtherFloor(room, position, target, walker, viking)));
		}

		/// <summary>
		/// Writes to the log and counts a viking going in by one of a house's outer doors once every door of the rooms its
		/// target was seen in was left out of its way (see FindRoute) - the first time it takes that door, until it takes
		/// another
		/// </summary>
		/// <param name="walker">The viking's state, or null for a spot looked at for no viking of its own</param>
		/// <param name="viking">The viking, for the log</param>
		/// <param name="door">The outer door it goes in by</param>
		/// <param name="target">Where it's heading</param>
		private static void NoteHouseDoorTaken(VikingState walker, Character viking, Door door, Vector3 target)
		{
			if (walker == null || walker.HouseDoorTaken == door)
			{
				return;
			}
			walker.HouseDoorTaken = door;
			TestLog.Count("Ways in by a house's outer door, the rooms the target was seen in left out", "taken");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Door: " + TestLog.Name(viking, "F1") + " walking to " + Coords.Of(target, "F1") + " goes in by " + DoorName(door) + " - the doors of every room the target was seen in were left out of its way, and the floor inside this one reaches it while the ground outside doesn't");
			}
		}

		/// <summary>
		/// Checks whether a room's door is left out of a viking's way for standing wholly on another floor than the viking
		/// and its target, which share one (see DoorGeometry.SidesOnOtherFloor) - as for a door off a tavern's upper
		/// landing, whose room a viking crossing the ground floor under it is taken to be in, which would otherwise send
		/// it up the stairs and out through that door to get across its own floor. Writes to the log and counts it the
		/// first time it's left out of a viking's way, until another door is
		/// </summary>
		/// <param name="room">The room</param>
		/// <param name="position">Where the viking stands</param>
		/// <param name="target">Where it's heading</param>
		/// <param name="walker">The viking's state, or null for a spot looked at for no viking of its own</param>
		/// <param name="viking">The viking, for the log</param>
		/// <returns>True when it's left out</returns>
		private static bool DoorOnOtherFloor(Room room, Vector3 position, Vector3 target, VikingState walker, Character viking)
		{
			Vector3 front = DoorGeometry.SidePoint(room.Info, 1);
			Vector3 back = DoorGeometry.SidePoint(room.Info, -1);
			if (!DoorGeometry.SidesOnOtherFloor(position.y, target.y, front.y, back.y))
			{
				return(false);
			}
			if (walker != null && walker.OtherFloorDoor != room.Door)
			{
				walker.OtherFloorDoor = room.Door;
				TestLog.Count("Doors left out of the way, by why", "both its sides on another floor than the viking and its target");
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Door: " + TestLog.Name(viking, "F1") + " walking to " + Coords.Of(target, "F1") + " on its own floor leaves out " + DoorName(room.Door) + " - the points either side of it, at " + Coords.Of(front, "F1") + " and " + Coords.Of(back, "F1") + ", are " + (front.y - position.y).ToString("+0.0;-0.0") + "m and " + (back.y - position.y).ToString("+0.0;-0.0") + "m up, on another floor, so it goes another way or the way its path goes");
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a gate into one of a viking's target's rooms is left out of its way in for coming through it from
		/// the pen's side, which the viking doesn't stand in (see DoorGeometry.EntersFromPen) - as for the gate onto a
		/// house's balcony upstairs, fenced in and open to the sky, which would have a viking climbing up inside the house
		/// head for the balcony it has no way onto. Writes to the log and counts it the first time it's left out of a
		/// viking's way to each target (see LoggedGates)
		/// </summary>
		/// <param name="room">The target's room</param>
		/// <param name="walker">The viking's state, or null for a spot looked at for no viking of its own</param>
		/// <param name="viking">The viking, for the log</param>
		/// <param name="target">Where it's heading</param>
		/// <returns>True when it's left out</returns>
		private static bool ComesFromPen(Room room, VikingState walker, Character viking, Vector3 target)
		{
			Door door = room.Door;
			int penSide = -room.Side;
			bool inPen = vikingRooms.Exists((Room own) => own.Door == door && own.Side == penSide);
			if (!DoorGeometry.EntersFromPen(room.Info.FrontPen, room.Info.BackPen, room.Side, inPen))
			{
				return(false);
			}
			if (walker != null && walker.PenSideGates.First(door, target))
			{
				TestLog.Count("Doors left out of the way, by why", "going in from a pen's side it isn't in");
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Door: " + TestLog.Name(viking, "F1") + " walking to " + Coords.Of(target, "F1") + " leaves out " + DoorName(door) + " - its way in would come through it from side " + penSide + ", a pen it isn't in, so it goes in another way");
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a gate out of one of a viking's rooms is left out of its way out for going through it into the
		/// pen on its other side, which its target isn't in (see DoorGeometry.LeavesIntoPen) - as for the gate onto a
		/// house's balcony upstairs, fenced in and open to the sky, which would have a viking on the floor inside, or on a
		/// landing in sight of it, head out onto a balcony that leads nowhere rather than down the ladders. Writes to the
		/// log and counts it the first time it's left out of a viking's way to each target (see LoggedGates)
		/// </summary>
		/// <param name="room">The viking's room</param>
		/// <param name="walker">The viking's state, or null for a spot looked at for no viking of its own</param>
		/// <param name="viking">The viking, for the log</param>
		/// <param name="target">Where it's heading</param>
		/// <returns>True when it's left out</returns>
		private static bool GoesIntoPen(Room room, VikingState walker, Character viking, Vector3 target)
		{
			Door door = room.Door;
			int penSide = -room.Side;
			bool targetInPen = targetRooms.Exists((Room theirs) => theirs.Door == door && theirs.Side == penSide);
			if (!DoorGeometry.LeavesIntoPen(room.Info.FrontPen, room.Info.BackPen, room.Side, targetInPen))
			{
				return(false);
			}
			if (walker != null && walker.PenPastGates.First(door, target))
			{
				TestLog.Count("Doors left out of the way, by why", "going out into a pen its target isn't in");
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Door: " + TestLog.Name(viking, "F1") + " walking to " + Coords.Of(target, "F1") + " leaves out " + DoorName(door) + " - its way out would go through it to side " + penSide + ", a pen its target isn't in, so it goes another way");
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a door is left out of a viking's way out of a room for leading into a dead end its target isn't in
		/// (see DoorGeometry.LeavesIntoDeadEnd and FindDeadEnds) - as for a tavern's door onto its closed-in balcony, the
		/// nearest way out by sight for a viking upstairs, which would have it step out, shut the door and come back in
		/// over and over. A target in the room past the door, or one a short walk from past the door reaches without
		/// coming back in through its doorway, is in the dead end. Writes to the log and counts it the first time it's
		/// left out of a viking's way to each target (see LoggedGates). The walk is timed for the test log's PerfLog
		/// </summary>
		/// <param name="room">The viking's room</param>
		/// <param name="walker">The viking's state, or null for a spot looked at for no viking of its own</param>
		/// <param name="viking">The viking, for the log</param>
		/// <param name="target">Where it's heading, with its rooms in targetRooms</param>
		/// <returns>True when it's left out</returns>
		private static bool GoesIntoDeadEnd(Room room, VikingState walker, Character viking, Vector3 target)
		{
			Door door = room.Door;
			DoorInfo info = room.Info;
			int pastSide = -room.Side;
			if (!info.SidesFoundShut || !DoorGeometry.LeavesIntoDeadEnd(info.FrontDeadEnd, info.BackDeadEnd, room.Side) || targetRooms.Exists((Room theirs) => theirs.Door == door && theirs.Side == pastSide))
			{
				return(false);
			}
			long start = PerfLog.Start();
			bool targetPast = (PathSearch.ShortWay(DoorGeometry.SidePoint(info, pastSide), target, deadEndPath) && !DoorGeometry.LeadsBackOut(info, pastSide, deadEndPath));
			PerfLog.End(PerfLog.LifeGroup, "doors: target in a dead end", start);
			if (targetPast)
			{
				return(false);
			}
			if (walker != null && walker.DeadEndDoors.First(door, target))
			{
				TestLog.Count("Doors left out of the way, by why", "going out into a dead end its target isn't in");
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Door: " + TestLog.Name(viking, "F1") + " walking to " + Coords.Of(target, "F1") + " leaves out " + DoorName(door) + " - its way out would go through it to side " + pastSide + ", a dead end its target isn't in, so it goes another way");
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a viking in a house can walk to the door of one of its target's rooms without leaving the house
		/// - the point before the door on the side it comes from is inside the same village house as the viking, under a
		/// roof and not on one, with a navmesh path reaching it (see WholeWay), as for a bedroom upstairs with its own
		/// door
		/// </summary>
		/// <param name="position">Where the viking stands</param>
		/// <param name="rooms">The target's rooms</param>
		/// <returns>True when it can</returns>
		private static bool DoorInHouse(Vector3 position, List<Room> rooms)
		{
			Village village = Village.Find(position);
			if (village == null || !village.HouseAround(position, 0f, out VillagePaths.House house))
			{
				return(false);
			}
			foreach (Room room in rooms)
			{
				Vector3 before = DoorGeometry.SidePoint(room.Info, -room.Side);
				if (!Village.InHouse(house, before, 0f) || NavmeshRoofs.OnRoof(before) || !VikingWeather.UnderRoof(before + Vector3.up * UpperRoofHeight))
				{
					continue;
				}
				if (WholeWay(position, before, null))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a room's door is left out of the way to a target - the navmesh path from just inside the door
		/// leads back out through the doorway (see DoorGeometry.LeadsBackOut), for a target in sight from inside the room
		/// that can only be walked to from outside it - keeping what it found for the door and target while the door
		/// stays as it is (see DoorGeometry.ThroughPathLife), and writing to the log and counting it when it is. It's only
		/// looked at while the door stands open, since a shut door can cut the ground the vikings walk on off at the
		/// doorway, which would hide a path back out through it. A target on an upper floor the room's floor has no way
		/// up to isn't in the room at all (see NoWayUpInto). The path is only searched within PathSearchPolygons (see
		/// BoundedPath) - a search given up there, as for a target that can't be reached, finds nothing, so the door is
		/// left in the way, but that's only kept for NoBackPathLife, and a viking that goes back and forth through the door
		/// leaves it out (see NoteCrossing). Working it out is timed for the test log's PerfLog
		/// </summary>
		/// <param name="room">The room</param>
		/// <param name="target">Where the viking is heading</param>
		/// <returns>True when it's left out</returns>
		private static bool PathBackOut(Room room, Vector3 target)
		{
			if (room.Door.m_nview == null || !room.Door.m_nview.IsValid())
			{
				return(false);
			}
			uint stamp = DoorStamp(room.Door, out float age);
			BackPath known = backPaths.Find((BackPath each) => each.Door == room.Door && each.Stamp == stamp && Time.time < each.Until && Vector3.Distance(each.Target, target) <= LoopTargetMove);
			if (known != null)
			{
				return(known.Back);
			}
			if (!AnyWingOpen(room.Door))
			{
				return(false);
			}
			long start = PerfLog.Start();
			backPaths.RemoveAll((BackPath each) => each.Door == null || Time.time >= each.Until || (each.Door == room.Door && each.Stamp != stamp));
			bool back = false;
			Vector3 inside = DoorGeometry.SidePoint(room.Info, room.Side);
			List<Vector3> path = new List<Vector3>();
			bool found = BoundedPath(inside, target, path, out bool givenUp);
			if (found)
			{
				back = DoorGeometry.LeadsBackOut(room.Info, room.Side, path);
			}
			NoteBackPathOver(room, target, inside, (found ? path : null), back);
			if (back)
			{
				TestLog.Count("Doors left out of the way, by why", "the path leads back out");
				if (Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Door: the way to " + Coords.Of(target, "F1") + " leaves out " + DoorName(room.Door) + " - the path from " + Coords.Of(inside, "F1") + " inside it to there leads back out through its doorway, " + path.Count + " corners, so the vikings walk there around the outside");
				}
			}
			backPaths.Add(new BackPath { Door = room.Door, Target = target, Back = back, Until = Time.time + DoorGeometry.ThroughPathLife(back, givenUp, age), Stamp = stamp });
			PerfLog.End(PerfLog.LifeGroup, "doors: path back out", start);
			return(back);
		}

		/// <summary>
		/// Checks whether a room's door is left out of a viking's way out of the room - the navmesh path from just past
		/// the door, out of the room, to the target leads back in through the doorway (see DoorGeometry.LeadsBackOut), as
		/// for a door between two parts of a barracks when the way to the target goes out another side of the room - so
		/// it walks out the way its path goes. Keeps what it found for the door and target while the door stays as it is
		/// (see DoorGeometry.ThroughPathLife), and writes to the log and counts it when it is. Like PathBackOut, it's only
		/// looked at while the door stands open, since a shut door can cut the ground the vikings walk on off at the
		/// doorway, and the path is only searched within PathSearchPolygons (see BoundedPath). A search given up there,
		/// as for a chest behind a farmhouse's shut door or a field too far to search, for a target that isn't in the
		/// room past the door (see targetRooms), looks along the path from past the door to the village's open ground
		/// instead (see DoorGeometry.ChecksOpenGround) - so a barracks' room whose only other door leads further in, left
		/// only back through this doorway, isn't walked into and back out of over and over. A search given up with no
		/// path to the open ground either leaves the door in the way for only NoBackPathLife. Working it out is timed for
		/// the test log's PerfLog
		/// </summary>
		/// <param name="room">The room the viking is in</param>
		/// <param name="target">Where the viking is heading, with its rooms in targetRooms</param>
		/// <returns>True when it's left out</returns>
		private static bool PathBackIn(Room room, Vector3 target)
		{
			if (room.Door.m_nview == null || !room.Door.m_nview.IsValid())
			{
				return(false);
			}
			uint stamp = DoorStamp(room.Door, out float age);
			BackPath known = inPaths.Find((BackPath each) => each.Door == room.Door && each.Stamp == stamp && Time.time < each.Until && Vector3.Distance(each.Target, target) <= LoopTargetMove);
			if (known != null)
			{
				return(known.Back);
			}
			if (!AnyWingOpen(room.Door))
			{
				return(false);
			}
			long start = PerfLog.Start();
			inPaths.RemoveAll((BackPath each) => each.Door == null || Time.time >= each.Until || (each.Door == room.Door && each.Stamp != stamp));
			bool back = false;
			Vector3 past = DoorGeometry.SidePoint(room.Info, -room.Side);
			List<Vector3> path = new List<Vector3>();
			if (BoundedPath(past, target, path, out bool givenUp))
			{
				back = DoorGeometry.LeadsBackOut(room.Info, -room.Side, path);
			}
			string targetNote = lastPathNote;
			bool byOpenGround = false;
			Vector3 open = Vector3.zero;
			Village village = Village.Find(room.Info.Floor);
			bool targetPast = targetRooms.Exists((Room each) => each.Door == room.Door && each.Side == -room.Side);
			if (village != null && DoorGeometry.ChecksOpenGround(givenUp, targetPast))
			{
				open = village.RallyPoint();
				if (BoundedPath(past, open, path, out bool _))
				{
					byOpenGround = true;
					givenUp = false;
					back = DoorGeometry.LeadsBackOut(room.Info, -room.Side, path);
				}
			}
			if (back)
			{
				TestLog.Count("Doors left out of the way, by why", (byOpenGround ? "the path past it to the open ground leads back in, the target's path given up" : "the path past it leads back in"));
				if (Player.m_debugMode)
				{
					if (byOpenGround)
					{
						Plugin.Log.LogInfo("Door: the way out to " + Coords.Of(target, "F1") + " leaves out " + DoorName(room.Door) + " - the path from " + Coords.Of(past, "F1") + " past it to there was " + targetNote + ", and the path from there to the village's open ground at " + Coords.Of(open, "F1") + " leads back in through its doorway, " + path.Count + " corners, so the vikings walk out the way their path goes");
					}
					else
					{
						Plugin.Log.LogInfo("Door: the way out to " + Coords.Of(target, "F1") + " leaves out " + DoorName(room.Door) + " - the path from " + Coords.Of(past, "F1") + " past it to there leads back in through its doorway, " + path.Count + " corners, so the vikings walk out the way their path goes");
					}
				}
			}
			inPaths.Add(new BackPath { Door = room.Door, Target = target, Back = back, Until = Time.time + DoorGeometry.ThroughPathLife(back, givenUp, age), Stamp = stamp });
			PerfLog.End(PerfLog.LifeGroup, "doors: path back in", start);
			return(back);
		}

		/// <summary>
		/// Checks whether a door of the room a viking is in is left out of its way out because the viking's own path to
		/// the target, which reaches it, leaves the room without going through the doorway (see
		/// DoorGeometry.LeavesThrough) - by an opening with no door, like the passage under a barracks' stairs from the
		/// room under its bunks to the stairs' foot - so the viking walks the way its path goes rather than out a door
		/// the long way round, as the vikings beside it with no door on their way do. It's only looked at while the door
		/// stands open, since a shut door can cut the ground the vikings walk on off at the doorway, which would hide a
		/// path through it. Writes to the log and counts it the first time it's left out of a viking's way, until another
		/// door is
		/// </summary>
		/// <param name="room">The room the viking is in</param>
		/// <param name="position">Where the viking stands</param>
		/// <param name="target">Where it's heading</param>
		/// <param name="walker">The viking's state, or null for a spot looked at for no viking of its own</param>
		/// <param name="viking">The viking, for the log</param>
		/// <returns>True when it's left out</returns>
		private static bool PathLeavesAnotherWay(Room room, Vector3 position, Vector3 target, VikingState walker, Character viking)
		{
			if (room.Door.m_nview == null || !room.Door.m_nview.IsValid() || !AnyWingOpen(room.Door))
			{
				return(false);
			}
			OwnPath own = OwnPathTo(position, target, walker);
			if (!own.Reaches || DoorGeometry.LeavesThrough(room.Info, room.Side, own.Corners))
			{
				return(false);
			}
			if (walker != null && walker.OwnPathDoor != room.Door)
			{
				walker.OwnPathDoor = room.Door;
				TestLog.Count("Doors left out of the way, by why", "its own path leaves the room another way");
				if (TestLog.On || Player.m_debugMode)
				{
					Vector3 next = ((own.Corners.Count > 1) ? own.Corners[1] : target);
					Plugin.Log.LogInfo("Door: " + TestLog.Name(viking, "F1") + " walking to " + Coords.Of(target, "F1") + " leaves out " + DoorName(room.Door) + " - its own path there, " + own.Corners.Count + " corners, the first after its start at " + Coords.Of(next, "F1") + ", leaves the room without going through it, so it walks out the way its path goes");
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a door of its target's room is left out of the way in for a viking inside the same house, whose
		/// own path reaches the target without coming in through the doorway (see DoorGeometry.GoesInAnotherWay) - as at
		/// the foot of a barracks' stairs, in no room by sight with a training dummy in the line to the training room's
		/// door, on its way to a bed in the loft over that room - so it walks the way its path goes rather than around to
		/// the door's far side. A shut door is only left out for a viking on the room's side of it (see
		/// DoorGeometry.CanGoInAnotherWay). Once left out, the door stays so on the way to the same target for NoWayKeep
		/// after its path last reached it, since a path can fail to be found for a moment, as from a stair or in a jump,
		/// but a path found leading in through the doorway puts the door back at once. Writes to the log and counts it the
		/// first time it's left out of a viking's way to each target (see LoggedGates)
		/// </summary>
		/// <param name="room">The target's room</param>
		/// <param name="position">Where the viking stands</param>
		/// <param name="target">Where it's heading</param>
		/// <param name="walker">The viking's state, or null for a spot looked at for no viking of its own</param>
		/// <param name="viking">The viking, for the log</param>
		/// <returns>True when it's left out</returns>
		private static bool PathGoesInAnotherWay(Room room, Vector3 position, Vector3 target, VikingState walker, Character viking)
		{
			if (room.Door.m_nview == null || !room.Door.m_nview.IsValid() || !DoorGeometry.CanGoInAnotherWay(room.Info, room.Side, AnyWingOpen(room.Door), position))
			{
				return(false);
			}
			Village village = Village.Find(position);
			if (village == null || !village.HouseAround(position, 0f, out VillagePaths.House house) || !Village.InHouse(house, room.Info.Floor, HouseDoorPadding))
			{
				return(false);
			}
			if (NavmeshRoofs.OnRoof(position) || !VikingWeather.UnderRoof(position + Vector3.up * UpperRoofHeight))
			{
				return(false);
			}
			OwnPath own = OwnPathTo(position, target, walker);
			if (!own.Reaches)
			{
				return(KeepsOwnWayIn(walker, room.Door, target));
			}
			if (!DoorGeometry.GoesInAnotherWay(room.Info, room.Side, own.Reaches, own.Corners))
			{
				walker?.OwnWayInDoors.Remove(room.Door);
				return(false);
			}
			if (walker == null)
			{
				return(true);
			}
			if (Vector3.Distance(target, walker.OwnWayInTarget) > LoopTargetMove)
			{
				walker.OwnWayInDoors.Clear();
				walker.OwnWayInTarget = target;
			}
			KeepDoor(walker.OwnWayInDoors, room.Door);
			if (walker.OwnWayInLogged.First(room.Door, target))
			{
				TestLog.Count("Doors left out of the way, by why", "its own path goes into the room another way");
				if (TestLog.On || Player.m_debugMode)
				{
					Vector3 next = ((own.Corners.Count > 1) ? own.Corners[1] : target);
					Plugin.Log.LogInfo("Door: " + TestLog.Name(viking, "F1") + " walking to " + Coords.Of(target, "F1") + " leaves out " + DoorName(room.Door) + ", " + (AnyWingOpen(room.Door) ? "open" : "shut") + " - its own path there, " + own.Corners.Count + " corners, the first after its start at " + Coords.Of(next, "F1") + ", reaches it without going in through it, so it walks in the way its path goes");
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a viking still leaves a door out of its way into its target's room for its own path having
		/// reached the target another way within NoWayKeep (see PathGoesInAnotherWay)
		/// </summary>
		/// <param name="walker">The viking's state, or null for a spot looked at for no viking of its own</param>
		/// <param name="door">The door, or null for any door</param>
		/// <param name="target">Where it's heading</param>
		/// <returns>True when it does</returns>
		private static bool KeepsOwnWayIn(VikingState walker, Door door, Vector3 target)
		{
			if (walker == null || Vector3.Distance(target, walker.OwnWayInTarget) > LoopTargetMove)
			{
				return(false);
			}
			foreach (KeyValuePair<Door, float> kept in walker.OwnWayInDoors)
			{
				if ((door == null || kept.Key == door) && Time.time < kept.Value)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Writes to the log and counts, in a test run or debug mode, a viking's route leaving its room through a door
		/// other than a gate while the door stands shut - once for each door and target - with its job and what its own
		/// path to the target does (see OwnPathTo and DoorGeometry.LeavesThrough), which PathLeavesAnotherWay only looks
		/// at while the door stands open. That tells whether leaving out a shut door the viking's own path reaches the
		/// target without would keep Vikings at the foot of a barracks' stairs out of its shut gate into the training
		/// room, were the gate's hall side taken for a room (see NoteThroughOther)
		/// </summary>
		/// <param name="walker">The viking's state, or null for a spot looked at for no viking of its own</param>
		/// <param name="viking">The viking, for the log</param>
		/// <param name="room">The room it leaves, with the door its route goes through</param>
		/// <param name="position">Where the viking stands</param>
		/// <param name="target">Where it's heading</param>
		private static void NoteShutDoorOut(VikingState walker, Character viking, Room room, Vector3 position, Vector3 target)
		{
			if (walker == null || (!TestLog.On && !Player.m_debugMode) || room.Info.Gate || room.Door.m_nview == null || !room.Door.m_nview.IsValid() || AnyWingOpen(room.Door))
			{
				return;
			}
			if (!walker.ShutDoorsOut.First(room.Door, target))
			{
				return;
			}
			long start = PerfLog.Start();
			OwnPath own = OwnPathTo(position, target, walker);
			string how;
			if (!own.Reaches)
			{
				how = "its own path not reaching the target";
			}
			else if (DoorGeometry.LeavesThrough(room.Info, room.Side, own.Corners))
			{
				how = "its own path reaching the target through the doorway";
			}
			else
			{
				how = "its own path reaching the target without going through it";
			}
			PerfLog.End(PerfLog.LifeGroup, "doors: own path past a shut door, for the log", start);
			TestLog.Count("Ways out of a room through a shut door, by the viking's own path", how);
			Vector3 end = ((own.Corners.Count > 0) ? own.Corners[own.Corners.Count - 1] : position);
			VillageLife life = viking.GetComponent<VillageLife>();
			Plugin.Log.LogInfo("Door: " + TestLog.Name(viking, "F1") + ((life != null) ? " (" + life.LogJobName() + ")" : "") + " walking to " + Coords.Of(target, "F1") + " leaves its room on side " + room.Side + " through " + DoorName(room.Door) + ", shut - " + how + ", " + own.Corners.Count + " corners, " + EndNote(end, target));
		}

		/// <summary>
		/// Finds a viking's own navmesh path from where it stands to a target (see BoundedPath) and whether it reaches the
		/// target (see DoorGeometry.EndsNear), keeping it for only NoBackPathLife, since a door along it opening or closing
		/// changes the ground it runs on - used for a target within LoopTargetMove of the one it was worked out for, from a
		/// spot within LoopTargetMove of where it was worked out from, or, for the same viking, a few steps on along the
		/// same floor (see DoorGeometry.SameWalk). Working it out is timed for the test log's PerfLog
		/// </summary>
		/// <param name="position">Where the viking stands</param>
		/// <param name="target">Where it's heading</param>
		/// <param name="walker">The viking's state, or null for a spot looked at for no viking of its own</param>
		/// <returns>The path</returns>
		private static OwnPath OwnPathTo(Vector3 position, Vector3 target, VikingState walker)
		{
			OwnPath known = ownPaths.Find((OwnPath each) => Time.time < each.Until && Vector3.Distance(each.Target, target) <= LoopTargetMove && (Vector3.Distance(each.From, position) <= LoopTargetMove || (walker != null && each.Viking == walker && DoorGeometry.SameWalk(each.From, position))));
			if (known != null)
			{
				return(known);
			}
			long start = PerfLog.Start();
			ownPaths.RemoveAll((OwnPath each) => Time.time >= each.Until || (walker != null && each.Viking == walker));
			OwnPath own = new OwnPath { From = position, Target = target, Viking = walker };
			bool found = BoundedPath(position, target, own.Corners, out bool _);
			own.Reaches = (found && own.Corners.Count > 0 && DoorGeometry.EndsNear(false, own.Corners[own.Corners.Count - 1], target));
			own.Until = Time.time + NoBackPathLife;
			ownPaths.Add(own);
			PerfLog.End(PerfLog.LifeGroup, "doors: own path out of the room", start);
			return(own);
		}

		/// <summary>
		/// Works out the game's path for a humanoid between two points (see Pathfinding.GetPath) once the navmesh's search
		/// between them has ended within PathSearchPolygons (see PathSearch.EndsWithin) - a search still going past them
		/// finds no path, since the game's search through a city's whole navmesh for a point it can't reach takes a few
		/// hundred milliseconds in one frame, and so does a point found cut off from the first (see PathSearch.CutOff),
		/// which is searched back from without the long search once it's known. A point with no navmesh within PathSnap
		/// is left to the game's path alone. The search is timed for the test log's PerfLog, and one given up is counted.
		/// How it came out when it found no path is kept for the log (see lastPathNote)
		/// </summary>
		/// <param name="from">Where the path starts</param>
		/// <param name="to">Where it goes</param>
		/// <param name="path">Given the path's corners</param>
		/// <param name="givenUp">Set to whether the search was given up past PathSearchPolygons</param>
		/// <returns>True when a path is found</returns>
		private static bool BoundedPath(Vector3 from, Vector3 to, List<Vector3> path, out bool givenUp)
		{
			path.Clear();
			givenUp = false;
			lastPathNote = "no path found";
			Pathfinding pathfinding = Pathfinding.instance;
			if (pathfinding == null)
			{
				return(false);
			}
			Pathfinding.AgentSettings settings = pathfinding.GetSettings(Pathfinding.AgentType.Humanoid);
			if (settings != null && Kriona.Ground.NavmeshPoints.FindValidPoint(out Vector3 start, from, PathSnap, Pathfinding.AgentType.Humanoid) && Kriona.Ground.NavmeshPoints.FindValidPoint(out Vector3 end, to, PathSnap, Pathfinding.AgentType.Humanoid))
			{
				long timed = PerfLog.Start();
				bool ends = PathSearch.EndsWithin(start, end, settings.m_build.agentTypeID, settings.m_areaMask, PathSearchPolygons, out PathSearch.CutOff cutOff);
				PerfLog.End(PerfLog.LifeGroup, (ends ? "doors: path through a doorway, search" : ((cutOff == PathSearch.CutOff.Known) ? "doors: path through a doorway, target cut off" : "doors: path through a doorway, given up")), timed);
				if (!ends)
				{
					TestLog.Count("Door paths given up as too long to search", GiveUpWhy("a path through a doorway", cutOff));
					givenUp = true;
					lastPathNote = GiveUpWhy("given up", cutOff);
					return(false);
				}
			}
			bool found = pathfinding.GetPath(from, to, path, Pathfinding.AgentType.Humanoid);
			if (found)
			{
				lastPathNote = null;
			}
			return(found);
		}

		/// <summary>
		/// How the last path search around a door came out when it found no path (see BoundedPath and SnappedPath), like
		/// "given up, the target cut off, known" or "no path found", for the log, or null when it found one
		/// </summary>
		private static string lastPathNote;

		/// <summary>
		/// Says for the totals why a door's path search was given up (see BoundedPath and SnappedPath) - the point it went
		/// to found cut off after the long search, known cut off and searched back from, or only far
		/// </summary>
		/// <param name="search">Which search it was, like "a path through a doorway"</param>
		/// <param name="cutOff">Whether the point it went to was found cut off</param>
		/// <returns>The words, like "a path through a doorway, the target cut off, known"</returns>
		private static string GiveUpWhy(string search, PathSearch.CutOff cutOff)
		{
			if (cutOff == PathSearch.CutOff.Known)
			{
				return(search + ", the target cut off, known");
			}
			if (cutOff == PathSearch.CutOff.Found)
			{
				return(search + ", the target cut off, found after a long search");
			}
			return(search + ", past " + PathSearchPolygons + " polygons");
		}

		/// <summary>
		/// How far from a point the navmesh is looked for before the search for a path from or to it (see BoundedPath),
		/// in meters
		/// </summary>
		private const float PathSnap = 1f;

		/// <summary>
		/// Gets a stamp of a door's state that changes whenever either of its wings opens or closes - the sum of its
		/// wings' ZDO data revisions, which any change to a wing's data raises - and how long it's had that stamp, counted
		/// from when it was first seen with it
		/// </summary>
		/// <param name="door">The door, with a valid ZDO</param>
		/// <param name="age">Set to how long it's had the stamp, in seconds</param>
		/// <returns>The stamp</returns>
		private static uint DoorStamp(Door door, out float age)
		{
			uint stamp = door.m_nview.GetZDO().DataRevision;
			Door other = OtherWing(door);
			if (other != null)
			{
				stamp += other.m_nview.GetZDO().DataRevision;
			}
			if (!stamps.TryGetValue(door, out KeyValuePair<uint, float> seen) || seen.Key != stamp)
			{
				seen = new KeyValuePair<uint, float>(stamp, Time.time);
				stamps[door] = seen;
			}
			age = Time.time - seen.Value;
			return(stamp);
		}

		/// <summary>
		/// Checks whether what was worked out for a door and a viking's spot holds for where it stands - the same door,
		/// still kept, and either within LoopTargetMove of the spot, or worked out for the same viking a few steps back on
		/// the same floor (see DoorGeometry.SameWalk), which it walked from, so the ways to and from both are the same
		/// </summary>
		/// <param name="known">What was worked out</param>
		/// <param name="door">The door</param>
		/// <param name="position">Where the viking stands</param>
		/// <param name="walker">The viking's state, or null for a spot looked at for no viking of its own</param>
		/// <returns>True when it holds</returns>
		private static bool HoldsForSpot(BackPath known, Door door, Vector3 position, VikingState walker)
		{
			if (known.Door != door || Time.time >= known.Until)
			{
				return(false);
			}
			return(Vector3.Distance(known.Target, position) <= LoopTargetMove || (walker != null && known.Viking == walker && DoorGeometry.SameWalk(known.Target, position)));
		}

		/// <summary>
		/// Checks whether a room a viking stands over on an upper floor is left out of its way out - the floor just inside
		/// the room's door has no way up to where it stands (see NoWayUp), as on top of a city's tower, whose doors below
		/// it can't get down to, so it walks off the way its path goes - keeping what it found for the door and the
		/// viking's spot for BackPathLife, or NoBackPathLife when it isn't left out, used for the viking's spots a few
		/// steps on too (see HoldsForSpot), and writing to the log and counting it when it is
		/// </summary>
		/// <param name="room">The room</param>
		/// <param name="position">Where the viking stands</param>
		/// <param name="walker">The viking's state, or null for a spot looked at for no viking of its own</param>
		/// <returns>True when it's left out</returns>
		private static bool NoWayDown(Room room, Vector3 position, VikingState walker)
		{
			if (position.y - room.Info.Floor.y <= UpperFloorRise)
			{
				return(false);
			}
			BackPath known = downPaths.Find((BackPath each) => HoldsForSpot(each, room.Door, position, walker));
			if (known != null)
			{
				return(known.Back);
			}
			downPaths.RemoveAll((BackPath each) => each.Door == null || Time.time >= each.Until);
			Vector3 inside = DoorGeometry.SidePoint(room.Info, room.Side);
			bool cut = NoWayUp(inside, position, out Vector3 reach);
			if (cut)
			{
				TestLog.Count("Doors left out of the way, by why", "no way down to the floor inside");
				if (Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Door: the way out from " + Coords.Of(position, "F1") + " leaves out " + DoorName(room.Door) + " - the floor inside it below has no way up to there, the path from " + Coords.Of(inside, "F1") + " ending at " + Coords.Of(reach, "F1") + ", " + (position.y - reach.y).ToString("F1") + "m below it, so the vikings walk off the way their path goes");
				}
			}
			downPaths.Add(new BackPath { Door = room.Door, Target = position, Back = cut, Until = Time.time + (cut ? BackPathLife : NoBackPathLife), Viking = walker });
			return(cut);
		}

		/// <summary>
		/// Checks whether a room a target stands over on an upper floor is left out of the target's rooms - the floor just
		/// inside the room's door has no way up to it (see NoWayUp), as for the top of a city's tower or a barracks' bed
		/// whose stairs stand outside the room under it - keeping what it found for the door and the target for
		/// BackPathLife, or NoBackPathLife when it isn't left out, and writing to the log and counting it when it is
		/// </summary>
		/// <param name="room">The room</param>
		/// <param name="target">Where the viking is heading</param>
		/// <returns>True when it's left out</returns>
		private static bool NoWayUpInto(Room room, Vector3 target)
		{
			if (target.y - room.Info.Floor.y <= UpperFloorRise)
			{
				return(false);
			}
			BackPath known = upPaths.Find((BackPath each) => each.Door == room.Door && Time.time < each.Until && Vector3.Distance(each.Target, target) <= LoopTargetMove);
			if (known != null)
			{
				return(known.Back);
			}
			long start = PerfLog.Start();
			upPaths.RemoveAll((BackPath each) => each.Door == null || Time.time >= each.Until);
			Vector3 inside = DoorGeometry.SidePoint(room.Info, room.Side);
			bool cut = NoWayUp(inside, target, out Vector3 reach);
			NoteWayUpOver(room, target, inside, reach, cut);
			if (cut)
			{
				TestLog.Count("Doors left out of the way, by why", "no way up from the floor inside");
				if (Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Door: the way to " + Coords.Of(target, "F1") + " leaves out " + DoorName(room.Door) + " - the floor inside it has no way up to there, the path from " + Coords.Of(inside, "F1") + " ending at " + Coords.Of(reach, "F1") + ", " + (target.y - reach.y).ToString("F1") + "m below it, so the vikings walk there the way their path goes, leaving the room when they're in it");
				}
			}
			upPaths.Add(new BackPath { Door = room.Door, Target = target, Back = cut, Until = Time.time + (cut ? BackPathLife : NoBackPathLife) });
			PerfLog.End(PerfLog.LifeGroup, "doors: way up into a room", start);
			return(cut);
		}

		/// <summary>
		/// The doors and targets on an upper floor over their rooms whose paths from inside the door were written to the
		/// log, by PathBackOut (see NoteBackPathOver) and NoWayUpInto (see NoteWayUpOver), so each is written once
		/// </summary>
		private static readonly List<KeyValuePair<Door, Vector3>> loggedBackOver = new List<KeyValuePair<Door, Vector3>>();
		private static readonly List<KeyValuePair<Door, Vector3>> loggedUpOver = new List<KeyValuePair<Door, Vector3>>();

		/// <summary>
		/// Notes a door and a target whose path is written to the log, dropping doors that are gone
		/// </summary>
		/// <param name="logged">The doors and targets written already</param>
		/// <param name="door">The door</param>
		/// <param name="target">The target</param>
		/// <returns>True the first time the door is noted for a target within LoopTargetMove of this one</returns>
		private static bool FirstOver(List<KeyValuePair<Door, Vector3>> logged, Door door, Vector3 target)
		{
			if (logged.Exists((KeyValuePair<Door, Vector3> each) => each.Key == door && Vector3.Distance(each.Value, target) <= LoopTargetMove))
			{
				return(false);
			}
			logged.RemoveAll((KeyValuePair<Door, Vector3> each) => each.Key == null);
			logged.Add(new KeyValuePair<Door, Vector3>(door, target));
			return(true);
		}

		/// <summary>
		/// Describes for the log where a path ends against its target
		/// </summary>
		/// <param name="end">Where the path ends</param>
		/// <param name="target">The target</param>
		/// <returns>The words, like "ending at (...), 1.2m from the target seen from above and 2.4m below it"</returns>
		private static string EndNote(Vector3 end, Vector3 target)
		{
			return("ending at " + Coords.Of(end, "F1") + ", " + Utils.DistanceXZ(end, target).ToString("F1") + "m from the target seen from above and " + (target.y - end.y).ToString("F1") + "m below it");
		}

		/// <summary>
		/// Writes to the log and counts how the path PathBackOut worked out from inside a room's door went, for a target
		/// on an upper floor over the room - the search given up or no path found, or the path's corners, where it ends
		/// against the target and whether it leads back out through the doorway or goes another way - once for each door
		/// and target
		/// </summary>
		/// <param name="room">The room</param>
		/// <param name="target">Where the viking is heading</param>
		/// <param name="inside">The point just inside the door the path starts at</param>
		/// <param name="path">The path's corners, or null when none was found</param>
		/// <param name="back">Whether it leads back out through the doorway</param>
		private static void NoteBackPathOver(Room room, Vector3 target, Vector3 inside, List<Vector3> path, bool back)
		{
			float rise = target.y - room.Info.Floor.y;
			if (rise <= UpperFloorRise || !(TestLog.On || Player.m_debugMode) || !FirstOver(loggedBackOver, room.Door, target))
			{
				return;
			}
			string how;
			string count;
			if (path == null || path.Count == 0)
			{
				how = (lastPathNote ?? "no path found") + ", so it stays in the way in";
				count = (lastPathNote ?? "no path found");
			}
			else
			{
				Vector3 end = path[path.Count - 1];
				Vector3 next = ((path.Count > 1) ? path[1] : end);
				string reach = (DoorGeometry.EndsNear(false, end, target) ? "reaching it" : "short of it");
				how = path.Count + " corners, the first after its start at " + Coords.Of(next, "F1") + ", " + EndNote(end, target) + ", " + reach + ", and " + (back ? "leading back out through its doorway, so it's left out of the way in" : "going another way than back out through its doorway, so it stays in the way in");
				count = (back ? "leads back out through the doorway" : "goes another way") + ", " + reach;
			}
			TestLog.Count("Paths from inside a door to a target over its room", "the path back out: " + count);
			Plugin.Log.LogInfo("Door: the path from " + Coords.Of(inside, "F1") + " inside " + DoorName(room.Door) + " to " + Coords.Of(target, "F1") + ", " + rise.ToString("F1") + "m up over its room - " + how);
		}

		/// <summary>
		/// Writes to the log and counts how the path NoWayUpInto worked out from inside a room's door to a target on an
		/// upper floor over the room went - found, given up or not found, and where it ends against the target - once for
		/// each door and target
		/// </summary>
		/// <param name="room">The room</param>
		/// <param name="target">Where the viking is heading</param>
		/// <param name="inside">The point just inside the door the path starts at</param>
		/// <param name="reach">Where the path ends, or the point inside when none was found</param>
		/// <param name="cut">Whether the room's floor has no way up to the target</param>
		private static void NoteWayUpOver(Room room, Vector3 target, Vector3 inside, Vector3 reach, bool cut)
		{
			if (!(TestLog.On || Player.m_debugMode) || !FirstOver(loggedUpOver, room.Door, target))
			{
				return;
			}
			string how = (lastPathNote ?? "found");
			TestLog.Count("Paths from inside a door to a target over its room", "the way up: " + how + ", " + (cut ? "no way up" : "a way up"));
			Plugin.Log.LogInfo("Door: the way up from " + Coords.Of(inside, "F1") + " inside " + DoorName(room.Door) + " to " + Coords.Of(target, "F1") + ", " + (target.y - room.Info.Floor.y).ToString("F1") + "m up over its room - its path " + how + ", " + EndNote(reach, target) + ", so the room " + (cut ? "is left out of the target's rooms" : "stays one of the target's rooms"));
		}

		/// <summary>
		/// Checks whether a room seen into from its shut door is left out of a target's rooms - the navmesh path from
		/// just inside the door doesn't reach the target and the one from just outside it does (see
		/// DoorGeometry.ReachedOnlyFromOutside), as for a beehive behind a farmhouse's low wall, seen over it from inside
		/// the door. A shut door cuts the floor inside off from the ground outside at the doorway, so a viking sent in
		/// through it would be shut in with the wall between it and the target. An open door is left to PathBackOut.
		/// Keeps what it found for the door and target while the door stays as it is, for BackPathLife when it's left
		/// out or NoBackPathLife when it isn't, and writes to the log and counts it when it is. Each path is only
		/// searched within PathSearchPolygons (see BoundedPath), and one not found leaves the room in. Working it out is
		/// timed for the test log's PerfLog
		/// </summary>
		/// <param name="room">The room</param>
		/// <param name="target">Where the viking is heading</param>
		/// <returns>True when it's left out</returns>
		private static bool ReachedOnlyFromOutside(Room room, Vector3 target)
		{
			if (room.Door.m_nview == null || !room.Door.m_nview.IsValid() || AnyWingOpen(room.Door))
			{
				return(false);
			}
			uint stamp = DoorStamp(room.Door, out float _);
			BackPath known = outsidePaths.Find((BackPath each) => each.Door == room.Door && each.Stamp == stamp && Time.time < each.Until && Vector3.Distance(each.Target, target) <= LoopTargetMove);
			if (known != null)
			{
				return(known.Back);
			}
			long start = PerfLog.Start();
			outsidePaths.RemoveAll((BackPath each) => each.Door == null || Time.time >= each.Until || (each.Door == room.Door && each.Stamp != stamp));
			Vector3 inside = DoorGeometry.SidePoint(room.Info, room.Side);
			Vector3 before = DoorGeometry.SidePoint(room.Info, -room.Side);
			bool outside = WalkedToOnlyFrom(before, inside, target, out Vector3 insideEnd, out Vector3 outsideEnd);
			if (outside)
			{
				TestLog.Count("Doors left out of the way, by why", "the target only walked to from outside the shut door");
				if (Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Door: the way to " + Coords.Of(target, "F1") + " leaves out " + DoorName(room.Door) + ", shut - the room is seen into from inside it, but the path from " + Coords.Of(inside, "F1") + " inside it ends at " + Coords.Of(insideEnd, "F1") + ", " + Utils.DistanceXZ(insideEnd, target).ToString("F1") + "m off, and the one from " + Coords.Of(before, "F1") + " outside it at " + Coords.Of(outsideEnd, "F1") + ", " + Utils.DistanceXZ(outsideEnd, target).ToString("F1") + "m off, so the vikings walk there around the outside, leaving the room when they're in it");
				}
			}
			outsidePaths.Add(new BackPath { Door = room.Door, Target = target, Back = outside, Until = Time.time + (outside ? BackPathLife : NoBackPathLife), Stamp = stamp });
			PerfLog.End(PerfLog.LifeGroup, "doors: target only reached from outside", start);
			return(outside);
		}

		/// <summary>
		/// Checks whether a point is walked to from just outside a door and not from just inside it (see
		/// DoorGeometry.ReachedOnlyFromOutside). Each path is only searched within PathSearchPolygons (see BoundedPath),
		/// and one not found counts as no answer
		/// </summary>
		/// <param name="before">The point just outside the door</param>
		/// <param name="inside">The point just inside the door</param>
		/// <param name="point">The point walked to</param>
		/// <param name="insideEnd">Set to where the path from inside ends, or the point inside when there's none</param>
		/// <param name="outsideEnd">Set to where the path from outside ends, or the point outside when there's none or it
		/// wasn't searched</param>
		/// <returns>True when it is</returns>
		private static bool WalkedToOnlyFrom(Vector3 before, Vector3 inside, Vector3 point, out Vector3 insideEnd, out Vector3 outsideEnd)
		{
			insideEnd = inside;
			outsideEnd = before;
			List<Vector3> path = new List<Vector3>();
			// The path from inside is searched first, and the one from outside only when it falls short, so a point
			// really in the room costs one search
			if (!BoundedPath(inside, point, path, out bool _) || path.Count == 0)
			{
				return(false);
			}
			insideEnd = path[path.Count - 1];
			if (DoorGeometry.EndsNear(false, insideEnd, point) || !BoundedPath(before, point, path, out bool _) || path.Count == 0)
			{
				return(false);
			}
			outsideEnd = path[path.Count - 1];
			return(DoorGeometry.ReachedOnlyFromOutside(insideEnd, outsideEnd, point));
		}

		/// <summary>
		/// Takes out of the rooms a viking is in by sight those it's only seen into from outside (see SeenIntoOnly)
		/// </summary>
		/// <param name="rooms">The rooms, those it isn't in taken out</param>
		/// <param name="position">Where the viking stands</param>
		/// <param name="walker">The viking's state, or null for a spot looked at for no viking of its own</param>
		/// <param name="viking">The viking, for the log</param>
		private static void LeaveOutSeenInto(List<Room> rooms, Vector3 position, VikingState walker, Character viking)
		{
			rooms.RemoveAll((Room room) => !room.Info.Gate && LeftOut(room, "it stands outside the room, seen through an opening", SeenIntoOnly(room, position, walker, viking)));
		}

		/// <summary>
		/// Checks whether a viking seen from inside a door stands in the open past the walls of the village house the
		/// door's room is in (see DoorGeometry.PastHouse), with no roof over it
		/// </summary>
		/// <param name="inside">The point just inside the door</param>
		/// <param name="position">Where the viking stands</param>
		/// <returns>True when it does, false for a room in none of a village's houses</returns>
		private static bool PastItsHouse(Vector3 inside, Vector3 position)
		{
			Village village = Village.Find(inside);
			if (village == null || !village.HouseAround(inside, 0f, out VillagePaths.House house) || !DoorGeometry.PastHouse(house, inside, position, HouseDoorPadding))
			{
				return(false);
			}
			return(!VikingWeather.UnderRoof(position + Vector3.up * UpperRoofHeight));
		}

		/// <summary>
		/// Checks whether a point is walked to from another (see BoundedPath and DoorGeometry.EndsNear)
		/// </summary>
		/// <param name="from">The point walked from</param>
		/// <param name="point">The point walked to</param>
		/// <param name="end">Set to where the path ends, or the point walked from when there's none</param>
		/// <returns>True when it is</returns>
		private static bool WalkedToFrom(Vector3 from, Vector3 point, out Vector3 end)
		{
			end = from;
			List<Vector3> path = new List<Vector3>();
			if (!BoundedPath(from, point, path, out bool _) || path.Count == 0)
			{
				return(false);
			}
			end = path[path.Count - 1];
			return(DoorGeometry.EndsNear(false, end, point));
		}

		/// <summary>
		/// Checks whether a viking seen from inside a room's shut door stands outside the room - the navmesh path from
		/// just inside the door doesn't reach it and the one from just outside does (see WalkedToOnlyFrom), as in the yard
		/// just outside a farmhouse's window. Sent out through the door, it would walk along the wall until it's out of
		/// sight, then back the way its own path goes, over and over. A viking within its house's walls that the floor
		/// inside reaches is in the room, whatever gaps those walls have. One out in the open past them (see
		/// PastItsHouse), seen through a broken wall, is outside whenever the path from just outside the door reaches it,
		/// since the one from inside can reach it too, down a jump link through the gap. An open door is left to
		/// PathLeavesAnotherWay. Keeps what it found for the door and the viking's spot for NoBackPathLife while the door
		/// stays as it is, a viking found in the room staying so a few steps on too (see HoldsForSpot), and counts it and
		/// writes it to the log, once for each viking and door, when it stands outside. Working it out is timed for the
		/// test log's PerfLog
		/// </summary>
		/// <param name="room">The room it's in by sight</param>
		/// <param name="position">Where the viking stands</param>
		/// <param name="walker">The viking's state, or null for a spot looked at for no viking of its own</param>
		/// <param name="viking">The viking, for the log</param>
		/// <returns>True when it stands outside</returns>
		private static bool SeenIntoOnly(Room room, Vector3 position, VikingState walker, Character viking)
		{
			if (room.Door.m_nview == null || !room.Door.m_nview.IsValid() || AnyWingOpen(room.Door))
			{
				return(false);
			}
			uint stamp = DoorStamp(room.Door, out float _);
			BackPath known = seenIntoPaths.Find((BackPath each) => each.Stamp == stamp && HoldsForSpot(each, room.Door, position, (each.Back ? null : walker)));
			if (known != null)
			{
				return(known.Back);
			}
			long start = PerfLog.Start();
			seenIntoPaths.RemoveAll((BackPath each) => each.Door == null || Time.time >= each.Until || (each.Door == room.Door && each.Stamp != stamp));
			Vector3 inside = DoorGeometry.SidePoint(room.Info, room.Side);
			Vector3 before = DoorGeometry.SidePoint(room.Info, -room.Side);
			bool past = PastItsHouse(inside, position);
			Vector3 insideEnd = inside;
			bool outside = (past ? WalkedToFrom(before, position, out Vector3 outsideEnd) : WalkedToOnlyFrom(before, inside, position, out insideEnd, out outsideEnd));
			seenIntoPaths.Add(new BackPath { Door = room.Door, Target = position, Back = outside, Until = Time.time + NoBackPathLife, Stamp = stamp, Viking = walker });
			PerfLog.End(PerfLog.LifeGroup, "doors: viking only reached from outside", start);
			if (!outside || walker == null)
			{
				return(outside);
			}
			TestLog.Count("Vikings seen from inside a shut door but standing outside its room", "times worked out");
			if (past)
			{
				TestLog.Count("Vikings seen from inside a shut door but standing outside its room", "times worked out, in the open past its house's walls");
			}
			if (walker.SeenIntoDoors.Add(room.Door))
			{
				TestLog.Count("Vikings seen from inside a shut door but standing outside its room", "vikings and doors first found");
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Door: " + TestLog.Name(viking, "F1") + " is seen from inside " + DoorName(room.Door) + ", shut, but stands outside its room - " + (past ? "it's in the open past its house's walls" : "the path from " + Coords.Of(inside, "F1") + " inside it ends at " + Coords.Of(insideEnd, "F1") + ", " + Utils.DistanceXZ(insideEnd, position).ToString("F1") + "m off") + ", and the path from " + Coords.Of(before, "F1") + " outside it ends at " + Coords.Of(outsideEnd, "F1") + ", " + Utils.DistanceXZ(outsideEnd, position).ToString("F1") + "m off, so it isn't sent out through it");
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a door into a target's room is left out of a viking's way in - the point before the door on the
		/// viking's side stands on another floor than the viking (see DoorGeometry.OnOtherFloor) and the viking has no way
		/// there (see NoWayUp), as for a door upstairs between a landing and a room off it that's only walked to across the
		/// target's own floor, which a viking on the ground floor below the room can't get to. Keeps what it found for the
		/// door and the viking's spot for BackPathLife, or NoBackPathLife when it isn't left out, used for the viking's
		/// spots a few steps on too (see HoldsForSpot), and writes to the log and counts it when it is. Once a viking is
		/// found to have no way there, the door stays left out of its way for NoWayKeep wherever it stands
		/// </summary>
		/// <param name="room">The target's room</param>
		/// <param name="position">Where the viking stands</param>
		/// <param name="walker">The viking's state, or null for a spot looked at for no viking of its own</param>
		/// <returns>True when it's left out</returns>
		private static bool NoWayToDoor(Room room, Vector3 position, VikingState walker)
		{
			if (walker != null && walker.NoWayDoors.TryGetValue(room.Door, out float keptUntil) && Time.time < keptUntil)
			{
				return(true);
			}
			Vector3 before = DoorGeometry.SidePoint(room.Info, -room.Side);
			if (!DoorGeometry.OnOtherFloor(position.y, before.y))
			{
				return(false);
			}
			BackPath known = doorPaths.Find((BackPath each) => HoldsForSpot(each, room.Door, position, walker));
			if (known != null)
			{
				if (known.Back)
				{
					KeepNoWay(walker, room.Door);
				}
				return(known.Back);
			}
			long start = PerfLog.Start();
			doorPaths.RemoveAll((BackPath each) => each.Door == null || Time.time >= each.Until);
			bool cut = NoWayUp(position, before, out Vector3 reach);
			if (cut)
			{
				KeepNoWay(walker, room.Door);
				TestLog.Count("Doors left out of the way, by why", "no way to the point before it on another floor");
				if (Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Door: the way in from " + Coords.Of(position, "F1") + " leaves out " + DoorName(room.Door) + " - the point before it at " + Coords.Of(before, "F1") + " is " + (before.y - position.y).ToString("+0.0;-0.0") + "m up, and the path there ends at " + Coords.Of(reach, "F1") + ", " + Utils.DistanceXZ(reach, before).ToString("F1") + "m off it, so the vikings go in another way");
				}
			}
			doorPaths.Add(new BackPath { Door = room.Door, Target = position, Back = cut, Until = Time.time + (cut ? BackPathLife : NoBackPathLife), Viking = walker });
			PerfLog.End(PerfLog.LifeGroup, "doors: way to a door on another floor", start);
			return(cut);
		}

		/// <summary>
		/// Keeps a door left out of a viking's way in for NoWayKeep, wherever it stands, once it's found to have no way to
		/// the point before it (see NoWayToDoor), dropping the doors whose time ran out
		/// </summary>
		/// <param name="walker">The viking's state, or null for a spot looked at for no viking of its own</param>
		/// <param name="door">The door</param>
		private static void KeepNoWay(VikingState walker, Door door)
		{
			if (walker != null)
			{
				KeepDoor(walker.NoWayDoors, door);
			}
		}

		/// <summary>
		/// Keeps a door among those a viking leaves out of its way for NoWayKeep, dropping the doors whose time ran out
		/// </summary>
		/// <param name="doorsLeft">The doors it leaves out, and until when, in Time.time seconds</param>
		/// <param name="door">The door</param>
		private static void KeepDoor(Dictionary<Door, float> doorsLeft, Door door)
		{
			float now = Time.time;
			if (doorsLeft.Count > 0)
			{
				keptDoors.Clear();
				foreach (KeyValuePair<Door, float> kept in doorsLeft)
				{
					if (kept.Key == null || now >= kept.Value)
					{
						keptDoors.Add(kept.Key);
					}
				}
				foreach (Door gone in keptDoors)
				{
					doorsLeft.Remove(gone);
				}
			}
			doorsLeft[door] = now + NoWayKeep;
		}

		/// <summary>
		/// The doors KeepDoor drops, gathered before they're taken out
		/// </summary>
		private static readonly List<Door> keptDoors = new List<Door>();

		/// <summary>
		/// Checks whether the floor just inside a room's door has no way up to a target on an upper floor - the navmesh
		/// path between them doesn't reach the target (see ReachesNear). A point with no navmesh near it, or no path found
		/// at all, doesn't count, so a room is never left out on nothing
		/// </summary>
		/// <param name="inside">The point just inside the door</param>
		/// <param name="target">The target</param>
		/// <param name="reach">Set to where the path ends, short of the target when there's no way up, or the point
		/// inside when it isn't worked out</param>
		/// <returns>True when there's no way up</returns>
		private static bool NoWayUp(Vector3 inside, Vector3 target, out Vector3 reach)
		{
			bool reaches = ReachesNear(inside, target, out NavMeshPathStatus status, out reach);
			return(status != NavMeshPathStatus.PathInvalid && !reaches);
		}

		/// <summary>
		/// Checks whether the navmesh path between two points (see SnappedPath) reaches the second - whole, or ending short
		/// of it near it on its floor (see DoorGeometry.EndsNear) and in sight of it (see InSight), as a path to a bed
		/// does, ending on the floor at its foot, since the bed's own spot stands on the bed, off the ground the vikings
		/// walk on
		/// </summary>
		/// <param name="from">Where the path starts, like the point just inside a door</param>
		/// <param name="to">Where it goes</param>
		/// <param name="status">Set to whether the path is whole or ends short of the point, or PathInvalid when it
		/// isn't found (see SnappedPath)</param>
		/// <param name="reach">Set to where the path ends, or the point it starts from when there's none</param>
		/// <returns>True when it reaches it</returns>
		private static bool ReachesNear(Vector3 from, Vector3 to, out NavMeshPathStatus status, out Vector3 reach)
		{
			if (!SnappedPath(from, to, out status, out reach))
			{
				status = NavMeshPathStatus.PathInvalid;
				return(false);
			}
			bool whole = (status == NavMeshPathStatus.PathComplete);
			return(DoorGeometry.EndsNear(whole, reach, to) && (whole || InSight(reach, to, null)));
		}

		/// <summary>
		/// Works out the navmesh path a humanoid walks between two points inside a house, over any area, each moved onto
		/// the navmesh within UpstairsSnap first - near enough that a point on an upper floor isn't moved down onto the
		/// floor below it. A search still going after PathSearchPolygons (see PathSearch) is given up, as a path ending
		/// short where it starts, no nearer the point it goes to than the end of the path the full search would find, and
		/// so is one toward a point found cut off from the first (see PathSearch.CutOff), which is searched back from
		/// without the long search once it's known. Working it out is timed for the test log's PerfLog, and a search
		/// given up is counted. How it came out when it found no path, or gave up, is kept for the log (see lastPathNote)
		/// </summary>
		/// <param name="from">Where the path starts, like the point just inside a door</param>
		/// <param name="to">Where it goes</param>
		/// <param name="status">Set to whether the path is whole or ends short of the point it goes to</param>
		/// <param name="reach">Set to where the path ends, or the point it starts from when there's none</param>
		/// <returns>False when either point has no navmesh that near, or no path is found at all</returns>
		private static bool SnappedPath(Vector3 from, Vector3 to, out NavMeshPathStatus status, out Vector3 reach)
		{
			status = NavMeshPathStatus.PathInvalid;
			reach = from;
			lastPathNote = "no path found";
			Pathfinding.AgentSettings settings = ((Pathfinding.instance != null) ? Pathfinding.instance.GetSettings(Pathfinding.AgentType.Humanoid) : null);
			if (settings == null)
			{
				return(false);
			}
			NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = settings.m_build.agentTypeID, areaMask = NavMesh.AllAreas };
			if (!NavMesh.SamplePosition(from, out NavMeshHit start, UpstairsSnap, filter) || !NavMesh.SamplePosition(to, out NavMeshHit goal, UpstairsSnap, filter))
			{
				lastPathNote = "no navmesh within " + UpstairsSnap.ToString("F1") + "m of an end";
				return(false);
			}
			long timed = PerfLog.Start();
			if (!PathSearch.EndsWithin(start.position, goal.position, filter.agentTypeID, filter.areaMask, PathSearchPolygons, out PathSearch.CutOff cutOff))
			{
				PerfLog.End(PerfLog.LifeGroup, ((cutOff == PathSearch.CutOff.Known) ? "doors: navmesh path, target cut off" : "doors: navmesh path, given up"), timed);
				TestLog.Count("Door paths given up as too long to search", GiveUpWhy("a navmesh path", cutOff));
				lastPathNote = GiveUpWhy("given up", cutOff);
				status = NavMeshPathStatus.PathPartial;
				reach = start.position;
				return(true);
			}
			NavMeshPath path = new NavMeshPath();
			bool found = (NavMesh.CalculatePath(start.position, goal.position, filter, path) && path.corners.Length > 0);
			PerfLog.End(PerfLog.LifeGroup, "doors: navmesh path", timed);
			if (!found)
			{
				return(false);
			}
			lastPathNote = null;
			status = path.status;
			reach = path.corners[path.corners.Length - 1];
			return(true);
		}

		/// <summary>
		/// Checks whether a point in a pen can be reached through the pen's gate - it's in sight of the inside of a gate
		/// the vikings may use (see DoorInfo.Gate)
		/// </summary>
		/// <param name="target">The point</param>
		/// <returns>True when it can</returns>
		public static bool GateInto(Vector3 target)
		{
			FindDoors(target, DoorRange);
			FindRooms(target, targetRooms);
			return(targetRooms.Exists((Room room) => room.Info.Gate));
		}

		/// <summary>
		/// Describes for the log why a point in a pen has no gate to be reached through (see GateInto) - each usable door
		/// within RoomReach of it, whether it's a gate and how each of its sides was judged (see GateSideNote), then how
		/// the point stands toward the doors' rooms (see DescribeTargetRooms)
		/// </summary>
		/// <param name="target">The point</param>
		/// <returns>The description, like "the door at (...), 6.2m off, not a gate - side 1 at (...) in no pen or field,
		/// ...; side -1 ... ; the point against the rooms' doors: ..."</returns>
		internal static string GateNote(Vector3 target)
		{
			FindDoors(target, DoorRange);
			List<string> parts = new List<string>();
			foreach (Door door in nearby)
			{
				if (!IsUsable(door))
				{
					continue;
				}
				DoorInfo info = GetInfo(door);
				float distance = Utils.DistanceXZ(target, info.Floor);
				if (distance > RoomReach)
				{
					continue;
				}
				parts.Add(DoorName(door) + ", " + distance.ToString("F1") + "m off, " + (info.Gate ? "a gate" : "not a gate") + " - " + GateSideNote(info, 1) + "; " + GateSideNote(info, -1));
			}
			string doorsNote = ((parts.Count > 0) ? string.Join(" | ", parts) : "no usable door within " + RoomReach.ToString("F0") + "m");
			return(doorsNote + "; the point against the rooms' doors: " + DescribeTargetRooms(target));
		}

		/// <summary>
		/// Describes for the log how one side of a door was judged for whether the door is a pen's gate (see
		/// DoorGeometry.PenSides) - whether the point just past it lies inside a laid-out pen or field, how many of the
		/// rays that tell whether it's fenced in meet something and how far they reach, whether it's roofed, and whether
		/// the side is a room
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="side">1 for the side the door faces or -1 for behind it</param>
		/// <returns>The description, like "side 1 at (...) in no pen or field, 7 of 8 rays meeting something within 8.0m
		/// (7 needed), open to the sky, no room"</returns>
		private static string GateSideNote(DoorInfo info, int side)
		{
			Vector3 point = DoorGeometry.SidePoint(info, side);
			int hits = Village.EnclosedHits(point, out float reach);
			bool room = ((side > 0) ? info.FrontRoom : info.BackRoom);
			return("side " + side + " at " + Coords.Of(point, "F1") + (Village.InFarmPlot(point) ? " in a pen or field" : " in no pen or field") + ", " + hits + " of " + Village.EnclosureRays + " rays meeting something within " + reach.ToString("F1") + "m (" + Village.EnclosureHits + " needed), " + (Village.Roofed(point) ? "roofed" : "open to the sky") + ", " + (room ? "a room" : "no room"));
		}

		/// <summary>
		/// Checks whether the viking and its target are in one of the same rooms
		/// </summary>
		/// <returns>True when they are</returns>
		private static bool SharesRoom()
		{
			foreach (Room vikingRoom in vikingRooms)
			{
				foreach (Room targetRoom in targetRooms)
				{
					if (vikingRoom.Door == targetRoom.Door && vikingRoom.Side == targetRoom.Side)
					{
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Describes for the log how two points stand toward the houses' rooms, the way FindRoute sees them - how many
		/// rooms each is in, which of them is in its house's rooms only through the house's outer doors (see
		/// FindHouseRooms) or is inside a house in none of its outer doors' rooms, whether they share one, and whether
		/// they can see each other past building pieces (see SeesTarget)
		/// </summary>
		/// <param name="from">One point, like where a viking stands</param>
		/// <param name="to">The other, like where it's heading</param>
		/// <returns>The description, like "in 1 and 0 rooms, sharing none, in sight"</returns>
		internal static string DescribeRooms(Vector3 from, Vector3 to)
		{
			FindDoors(from, DoorRange);
			FindRooms(from, vikingRooms);
			int fromDoors = FindHouseRooms(from, vikingRooms, null);
			FindDoors(to, DoorRange);
			FindRooms(to, targetRooms);
			int toDoors = FindHouseRooms(to, targetRooms, null);
			return("in " + vikingRooms.Count + " and " + targetRooms.Count + " rooms" + HouseRoomsNote("the first", fromDoors, vikingRooms.Count) + HouseRoomsNote("the second", toDoors, targetRooms.Count) + ", " + (SharesRoom() ? "sharing one" : "sharing none") + ", " + (SeesTarget(from, to) ? "in sight" : "out of sight"));
		}

		/// <summary>
		/// Describes for the log how a point inside a house stands toward its house's rooms (see FindHouseRooms) - in them
		/// through the house's outer doors, or in none of them
		/// </summary>
		/// <param name="which">Which point it is, like "the first"</param>
		/// <param name="doors">How many of its house's outer doors it was looked at from, or 0 when it wasn't</param>
		/// <param name="rooms">How many rooms it's in</param>
		/// <returns>The description, starting with a comma, or nothing when it wasn't looked at from its house's doors</returns>
		private static string HouseRoomsNote(string which, int doors, int rooms)
		{
			if (doors == 0)
			{
				return("");
			}
			if (rooms > 0)
			{
				return(", " + which + " through its house's outer doors");
			}
			return(", " + which + " inside a house but in the room of none of its " + doors + " outer doors");
		}

		/// <summary>
		/// Describes for the log how a spot inside a house stands toward the house's doors - each door found around the
		/// house's middle the way FindHouseRooms looks for them, open or shut, and whether it's counted as one of the
		/// house's outer doors or why not and how its rooms were found (see SidesNote), with the path from just inside each outer door to the spot (see
		/// DescribeWayFrom), whole or ending short and where - and the door nearest the spot, open or shut, how far its
		/// doorway stands from the spot against RoomReach, and whether the spot is in its room by sight (see FindRooms),
		/// or what blocks the sight lines from inside it
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="house">The house it's inside</param>
		/// <param name="outer">Set to how many of the house's outer doors were found</param>
		/// <param name="whole">Set to whether the path from inside any of them reaches the spot (see ReachesNear)</param>
		/// <returns>The description, like "the house's doors: ...; the nearest door to the spot: ..."</returns>
		internal static string DescribeHouseDoors(Vector3 spot, VillagePaths.House house, out int outer, out bool whole)
		{
			outer = 0;
			whole = false;
			FindDoors(house.Center, house.HalfSize + HouseDoorReach);
			List<string> parts = new List<string>();
			foreach (Door door in nearby)
			{
				string name = DoorName(door) + ", " + (AnyWingOpen(door) ? "open" : "shut");
				if (!IsUsable(door))
				{
					parts.Add(name + ", not one the vikings use");
					continue;
				}
				DoorInfo info = GetInfo(door);
				string notOuter = DoorGeometry.NotOuterWhy(info.FrontRoom, info.BackRoom, info.FrontPen, info.BackPen);
				if (notOuter != null)
				{
					parts.Add(name + ", not an outer door - " + notOuter + SidesNote(info));
					continue;
				}
				if (!Village.InHouse(house, info.Floor, HouseDoorPadding))
				{
					parts.Add(name + ", not one of the house's - its doorway more than " + HouseDoorPadding.ToString("F0") + "m outside the house's bounds");
					continue;
				}
				Vector3 inside = DoorGeometry.SidePoint(info, DoorGeometry.OuterRoomSide(info.FrontRoom, info.BackRoom, info.FrontPen, info.BackPen));
				outer++;
				parts.Add(name + ", an outer door" + SidesNote(info) + ", " + DescribeWayFrom(inside, spot, out bool fromHere));
				whole = (whole || fromHere);
			}
			string doors = ((parts.Count > 0) ? string.Join(" | ", parts) : "none found");
			return("the house's doors: " + doors + "; the nearest door to the spot: " + DescribeNearestDoor(spot));
		}

		/// <summary>
		/// Lists the points just inside the rooms of a house's doors - on each side of a door the vikings use that's a
		/// room and not a pen, so a room behind a door between two rooms has one too
		/// </summary>
		/// <param name="house">The house</param>
		/// <returns>The points, none for a house with no doors</returns>
		internal static List<Vector3> RoomPoints(VillagePaths.House house)
		{
			List<Vector3> points = new List<Vector3>();
			FindDoors(house.Center, house.HalfSize + HouseDoorReach);
			foreach (Door door in nearby)
			{
				if (!IsUsable(door))
				{
					continue;
				}
				DoorInfo info = GetInfo(door);
				if (!Village.InHouse(house, info.Floor, HouseDoorPadding))
				{
					continue;
				}
				if (info.FrontRoom && !info.FrontPen)
				{
					points.Add(DoorGeometry.SidePoint(info, 1));
				}
				if (info.BackRoom && !info.BackPen)
				{
					points.Add(DoorGeometry.SidePoint(info, -1));
				}
			}
			return(points);
		}

		/// <summary>
		/// Checks whether any of a house's outer doors leads to a spot inside it - the path from just inside the door
		/// reaching it (see ReachesNear), over any area, its ladders included, the way DescribeHouseDoors finds the doors
		/// and their paths. The door being shut doesn't matter, since a viking walking out opens it
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="house">The house it's inside</param>
		/// <returns>True when one does</returns>
		internal static bool OuterDoorReaches(Vector3 spot, VillagePaths.House house)
		{
			FindDoors(house.Center, house.HalfSize + HouseDoorReach);
			foreach (Door door in nearby)
			{
				if (!IsUsable(door))
				{
					continue;
				}
				DoorInfo info = GetInfo(door);
				if (DoorGeometry.NotOuterWhy(info.FrontRoom, info.BackRoom, info.FrontPen, info.BackPen) != null || !Village.InHouse(house, info.Floor, HouseDoorPadding))
				{
					continue;
				}
				Vector3 inside = DoorGeometry.SidePoint(info, DoorGeometry.OuterRoomSide(info.FrontRoom, info.BackRoom, info.FrontPen, info.BackPen));
				if (ReachesNear(inside, spot, out NavMeshPathStatus _, out Vector3 _))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Describes for the log how a door's rooms were found - its sides' scores (see SideScore), and whether the way to
		/// the open ground with it shut made them other than the scores did (see FindRoomSides)
		/// </summary>
		/// <param name="info">The door</param>
		/// <returns>The description, like " (scores 8 in front and 7 behind)"</returns>
		private static string SidesNote(DoorInfo info)
		{
			return(" (scores " + info.FrontScore + " in front and " + info.BackScore + " behind" + (info.ByOpenGround ? ", its rooms found by the way to the open ground" : "") + ")");
		}

		/// <summary>
		/// Describes for the log the path from just inside a door to a spot (see SnappedPath) - whole, or ending short of
		/// it and where, and whether that's near enough to reach it (see ReachesNear), or with no navmesh near one of the
		/// two
		/// </summary>
		/// <param name="inside">The point just inside the door</param>
		/// <param name="spot">The spot</param>
		/// <param name="whole">Set to whether the path reaches the spot (see ReachesNear)</param>
		/// <returns>The description, like "the path from (...) to the spot whole"</returns>
		private static string DescribeWayFrom(Vector3 inside, Vector3 spot, out bool whole)
		{
			whole = ReachesNear(inside, spot, out NavMeshPathStatus status, out Vector3 reach);
			string from = "the path from " + Coords.Of(inside, "F1") + " to the spot ";
			if (status == NavMeshPathStatus.PathInvalid)
			{
				return(from + "not found, with no navmesh within " + UpstairsSnap.ToString("F1") + "m of one of them or no path at all");
			}
			if (status == NavMeshPathStatus.PathComplete)
			{
				return(from + "whole");
			}
			return(from + "ending at " + Coords.Of(reach, "F1") + ", " + Utils.DistanceXZ(reach, spot).ToString("F1") + "m off it and " + (spot.y - reach.y).ToString("F1") + "m below it" + (whole ? ", near enough to reach it" : ""));
		}

		/// <summary>
		/// Describes for the log the door nearest a spot (see DescribeHouseDoors) - open or shut, how far its doorway
		/// stands from the spot against RoomReach, and for each side that's a room and that the spot is on, whether the spot
		/// is in sight from just inside it, or what blocks the sight lines (see DescribeSight)
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>The description, or "none found"</returns>
		private static string DescribeNearestDoor(Vector3 spot)
		{
			FindDoors(spot, DoorRange);
			Door nearest = null;
			float best = float.MaxValue;
			foreach (Door door in nearby)
			{
				float distance = Vector3.Distance(door.transform.position, spot);
				if (distance < best)
				{
					best = distance;
					nearest = door;
				}
			}
			if (nearest == null)
			{
				return("none found");
			}
			DoorInfo info = GetInfo(nearest);
			float reach = Utils.DistanceXZ(spot, info.Floor);
			string text = DoorName(nearest) + ", " + (AnyWingOpen(nearest) ? "open" : "shut") + (IsUsable(nearest) ? "" : ", not one the vikings use") + ", its doorway " + reach.ToString("F1") + "m from the spot" + ((reach > RoomReach) ? ", past" : ", within") + " the " + RoomReach.ToString("F0") + "m a room reaches";
			List<string> sides = new List<string>();
			for (int side = -1; side <= 1; side += 2)
			{
				bool room = ((side > 0) ? info.FrontRoom : info.BackRoom);
				if (!room || DoorGeometry.Along(info, side, spot) <= 0.3f)
				{
					continue;
				}
				Vector3 inside = DoorGeometry.SidePoint(info, side);
				sides.Add((InBodySight(inside, spot, nearest) ? "in its room on side " + side + " by sight" : "on its room's side " + side + " but out of sight (" + DescribeSight(inside, spot) + ")"));
			}
			return(text + ", the spot " + ((sides.Count > 0) ? string.Join(", ", sides) : "on no side of it that's a room"));
		}

		/// <summary>
		/// Describes for the log the sight lines between two points on the floor the way InSight looks along them - at
		/// each of the SightHeights, whether it's clear, or the piece in the way and where the line meets it
		/// </summary>
		/// <param name="from">One point, like the nearest navmesh to a chest</param>
		/// <param name="to">The other, like the chest</param>
		/// <returns>The description, like "at 1.0m blocked by woodwall at (...) at (...), at 1.6m clear"</returns>
		internal static string DescribeSight(Vector3 from, Vector3 to)
		{
			List<string> parts = new List<string>();
			foreach (float height in SightHeights)
			{
				Collider block = FirstBlock(from + Vector3.up * height, to + Vector3.up * height, null, out Vector3 hit);
				parts.Add("at " + height.ToString("F1") + "m " + ((block == null) ? "clear" : "blocked by " + BlockName(block) + " at " + Coords.Of(hit, "F1")));
			}
			return(string.Join(", ", parts));
		}

		/// <summary>
		/// Checks whether two points stand together - in one of the same rooms by sight (see FindRooms), or in sight of
		/// each other past building pieces other than chests (see InSight) - rather than with a wall between them. A
		/// pen's fence is low enough to see over, so two points either side of one stand together too
		/// </summary>
		/// <param name="from">One point, like a spot to stand at</param>
		/// <param name="to">The other, like the chest used from there</param>
		/// <returns>True when they do</returns>
		internal static bool Together(Vector3 from, Vector3 to)
		{
			FindDoors(from, DoorRange);
			FindRooms(from, vikingRooms);
			FindDoors(to, DoorRange);
			FindRooms(to, targetRooms);
			return(SharesRoom() || InSight(from, to, null));
		}

		/// <summary>
		/// Checks whether two points are in one of the same rooms, the way FindRoute sees them
		/// </summary>
		/// <param name="from">One point, like where a viking stands</param>
		/// <param name="to">The other, like the spot it walks to</param>
		/// <returns>True when they are</returns>
		internal static bool InOneRoom(Vector3 from, Vector3 to)
		{
			FindDoors(from, DoorRange);
			FindRooms(from, vikingRooms);
			FindDoors(to, DoorRange);
			FindRooms(to, targetRooms);
			return(SharesRoom());
		}

		/// <summary>
		/// Checks whether a point is in any room, the way FindRoute sees it, its house's rooms included (see
		/// FindHouseRooms) - so a viking walking there from outside is sent in through the room's door
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		internal static bool InRoom(Vector3 point)
		{
			FindDoors(point, DoorRange);
			FindRooms(point, targetRooms);
			FindHouseRooms(point, targetRooms, null);
			return(targetRooms.Count > 0);
		}

		/// <summary>
		/// Finds the rooms a point is in among the doors found near it - each side of a door that's a room, that the
		/// point is on and that a body standing at it can see the point just inside the door from (see InBodySight), so a
		/// thin pole or sign in the line to its middle doesn't take it out of the room. A gate's pen is only seen into
		/// below its fence's top, measured from both floors (see InPenSight), since over it the ground outside the pen's
		/// far and side fences is in sight too. A point in a farm's pen or field is in its pen however far across it the
		/// gate stands (see FindPenRoomsPastReach). A point in no room that way, on an upper floor under a roof and not on
		/// one, is in the rooms it stands over (see StandsOver) - its own floor hides the doorway below, and a house with
		/// its doors shut is walked into through them to reach its upstairs
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="rooms">Given the rooms, cleared first</param>
		private static void FindRooms(Vector3 point, List<Room> rooms)
		{
			rooms.Clear();
			bool upper = false;
			foreach (Door door in nearby)
			{
				if (!IsUsable(door))
				{
					continue;
				}
				DoorInfo info = GetInfo(door);
				if (Utils.DistanceXZ(point, info.Floor) > RoomReach)
				{
					continue;
				}
				if (AddSightRooms(door, info, point, rooms))
				{
					upper = true;
				}
			}
			if (rooms.Count == 0)
			{
				FindPenRoomsPastReach(point, rooms);
			}
			if (rooms.Count > 0 || !upper || NavmeshRoofs.OnRoof(point) || !VikingWeather.UnderRoof(point + Vector3.up * UpperRoofHeight))
			{
				return;
			}
			foreach (Door door in nearby)
			{
				if (!IsUsable(door))
				{
					continue;
				}
				DoorInfo info = GetInfo(door);
				if (Utils.DistanceXZ(point, info.Floor) > RoomReach)
				{
					continue;
				}
				for (int side = -1; side <= 1; side += 2)
				{
					if (StandsOver(point, door, info, side))
					{
						rooms.Add(new Room { Door = door, Info = info, Side = side });
					}
				}
			}
		}

		/// <summary>
		/// Adds the rooms either side of a door that a point is in by sight - each side that's a room, that the point is
		/// on and that a body standing at it can see the point just inside the door from (see InBodySight), or for a
		/// gate's pen, below its fence's top (see InPenSight)
		/// </summary>
		/// <param name="door">The door</param>
		/// <param name="info">What's either side of it</param>
		/// <param name="point">The point</param>
		/// <param name="rooms">Given the rooms it's in by sight</param>
		/// <returns>True when the point is on one of the door's room sides more than UpperFloorRise above its floor,
		/// whether it's in sight or not</returns>
		private static bool AddSightRooms(Door door, DoorInfo info, Vector3 point, List<Room> rooms)
		{
			bool upper = false;
			for (int side = -1; side <= 1; side += 2)
			{
				bool room = ((side > 0) ? info.FrontRoom : info.BackRoom);
				if (!room || DoorGeometry.Along(info, side, point) <= 0.3f)
				{
					continue;
				}
				if (point.y - info.Floor.y > UpperFloorRise)
				{
					upper = true;
				}
				Vector3 inside = DoorGeometry.SidePoint(info, side);
				if (IsPenSide(info, side) ? InPenSight(inside, point, door) : InBodySight(inside, point, door))
				{
					rooms.Add(new Room { Door = door, Info = info, Side = side });
				}
			}
			return(upper);
		}

		/// <summary>
		/// Finds the pens a point in a farm's pen or field, in no room within RoomReach of a door (see FindRooms), is in
		/// past RoomReach - the pen side of each gate it's on and in sight of below the fence's top (see InPenSight),
		/// however far across the pen the gate stands, up to the farthest the pen's fence can be from the point (see
		/// Village.PenReach). A city's field reaches farther from its gate than RoomReach, so a viking just inside the
		/// gate would otherwise leave the field to reach its far corner, and its path would bring it back in through the
		/// gate, over and over. Counts each time a point is found in a pen this way, and writes to the log the first time
		/// for each gate
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="rooms">Given the pens found past RoomReach</param>
		private static void FindPenRoomsPastReach(Vector3 point, List<Room> rooms)
		{
			float reach = Village.PenReach(point);
			if (reach <= RoomReach)
			{
				return;
			}
			foreach (Door door in doors)
			{
				if (!door || ClosedToVikings(door) || !IsUsable(door))
				{
					continue;
				}
				Vector3 position = door.transform.position;
				if (Utils.DistanceXZ(point, position) > reach + PairSpacingMax || Mathf.Abs(point.y - position.y) > reach)
				{
					continue;
				}
				DoorInfo info = GetInfo(door);
				if (info.Door != door || !info.Gate)
				{
					continue;
				}
				float distance = Utils.DistanceXZ(point, info.Floor);
				if (distance <= RoomReach || distance > reach)
				{
					continue;
				}
				for (int side = -1; side <= 1; side += 2)
				{
					if (!IsPenSide(info, side) || DoorGeometry.Along(info, side, point) <= 0.3f || !InPenSight(DoorGeometry.SidePoint(info, side), point, door))
					{
						continue;
					}
					rooms.Add(new Room { Door = door, Info = info, Side = side });
					TestLog.Count("Points in a pen only past the reach of its gate", "found");
					if (penReachLogged.Add(door) && (TestLog.On || Player.m_debugMode))
					{
						Plugin.Log.LogInfo("Door: " + Coords.Of(point, "F1") + " is in the pen on side " + side + " of " + DoorName(door) + " by sight below its fence's top, its doorway " + distance.ToString("F1") + "m away, past the " + RoomReach.ToString("F0") + "m a room reaches and within the " + reach.ToString("F1") + "m its pen's fence can be from it - the first spot found that far across this gate's pen, so vikings there walk as in it");
					}
				}
			}
		}

		/// <summary>
		/// The gates a point has been found in the pen of past RoomReach (see FindPenRoomsPastReach), written to the log
		/// once each
		/// </summary>
		private static readonly HashSet<Door> penReachLogged = new HashSet<Door>();

		/// <summary>
		/// Finds the rooms a viking in no room, by sight within RoomReach of a door (see FindRooms) or as part of its
		/// house (see FindHouseRooms), is in past RoomReach - inside a village house's bounds, under a roof and not on
		/// one, it's in the rooms of the house's doors it's in sight of from just inside them (see AddSightRooms),
		/// however far their doorways stand, as at the foot of a barracks' stairs at the far end of its hall, a step
		/// farther from the hall's front door than RoomReach. Otherwise a step onto the stairs would take it out of the
		/// hall, and its way would send it out through another door to come back in. Counts each route it's found in a
		/// room this way, and writes to the log the first time it's found in each door's room
		/// </summary>
		/// <param name="point">Where the viking stands</param>
		/// <param name="rooms">The rooms found for it already, given those found past RoomReach when there are none</param>
		/// <param name="walker">The viking's state, or null for a spot looked at for no viking of its own</param>
		/// <param name="viking">The viking, for the log</param>
		private static void FindRoomsPastReach(Vector3 point, List<Room> rooms, VikingState walker, Character viking)
		{
			if (rooms.Count > 0)
			{
				return;
			}
			Village village = Village.Find(point);
			if (village == null || !village.HouseAround(point, 0f, out VillagePaths.House house))
			{
				return;
			}
			if (NavmeshRoofs.OnRoof(point) || !VikingWeather.UnderRoof(point + Vector3.up * UpperRoofHeight))
			{
				return;
			}
			FindDoors(house.Center, house.HalfSize + HouseDoorReach);
			foreach (Door door in nearby)
			{
				if (!IsUsable(door))
				{
					continue;
				}
				DoorInfo info = GetInfo(door);
				if (!Village.InHouse(house, info.Floor, HouseDoorPadding) || Utils.DistanceXZ(point, info.Floor) <= RoomReach)
				{
					continue;
				}
				AddSightRooms(door, info, point, rooms);
			}
			if (rooms.Count == 0 || walker == null)
			{
				return;
			}
			TestLog.Count("Vikings in a room only past the reach of its door", "routes worked out");
			foreach (Room room in rooms)
			{
				if (!walker.PastReachDoors.Add(room.Door))
				{
					continue;
				}
				TestLog.Count("Vikings in a room only past the reach of its door", "vikings and doors first found");
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Door: " + TestLog.Name(viking, "F1") + " is in the room on side " + room.Side + " of " + DoorName(room.Door) + " by sight, its doorway " + Utils.DistanceXZ(point, room.Info.Floor).ToString("F1") + "m away, past the " + RoomReach.ToString("F0") + "m a room reaches - inside the house at " + Coords.Of(house.Center) + " with no room's door within reach in sight, so it walks as from that room");
				}
			}
		}

		/// <summary>
		/// Finds the rooms a point in no room by sight (see FindRooms) is in as part of its house - inside a village
		/// house's bounds, under a roof and not on one, it's in the room of each of the house's outer doors (see
		/// DoorGeometry.OuterRoomSide) that has a navmesh path reaching it from just inside and none from just outside (see
		/// WholeWay). That takes in the parts of a house behind a doorway with no door, and its upper floors up stairs on
		/// the navmesh, which can't be seen from inside its doors, while a house with its doors shut is a navmesh island
		/// of its own. A point outside its walls, like under its eaves within its bounds, is walked to from outside, and
		/// so is any point in it once an open door has joined its floors to the ground outside, when the vikings follow
		/// their path in. The house is the one whose bounds hold the point (see Village.HouseAround), and its doors are
		/// looked for around its middle, however far they stand from the point
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="rooms">The rooms found for it by sight, given the house's rooms when there are none</param>
		/// <param name="walker">The state of the viking standing at the point, whose ways from the doors worked out a few
		/// steps back are used for it (see WholeWay), or null for a point looked at for no viking of its own</param>
		/// <returns>How many of the house's outer doors it was looked at from, or 0 when it was in a room already or isn't
		/// inside a house under its roof</returns>
		private static int FindHouseRooms(Vector3 point, List<Room> rooms, VikingState walker)
		{
			if (rooms.Count > 0)
			{
				return(0);
			}
			Village village = Village.Find(point);
			if (village == null || !village.HouseAround(point, 0f, out VillagePaths.House house))
			{
				return(0);
			}
			if (NavmeshRoofs.OnRoof(point) || !VikingWeather.UnderRoof(point + Vector3.up * UpperRoofHeight))
			{
				return(0);
			}
			FindDoors(house.Center, house.HalfSize + HouseDoorReach);
			int looked = 0;
			foreach (Door door in nearby)
			{
				if (!IsUsable(door))
				{
					continue;
				}
				DoorInfo info = GetInfo(door);
				int side = DoorGeometry.OuterRoomSide(info.FrontRoom, info.BackRoom, info.FrontPen, info.BackPen);
				if (side == 0 || !Village.InHouse(house, info.Floor, HouseDoorPadding))
				{
					continue;
				}
				looked++;
				if (WholeWay(DoorGeometry.SidePoint(info, side), point, walker) && !WholeWay(DoorGeometry.SidePoint(info, -side), point, walker))
				{
					rooms.Add(new Room { Door = door, Info = info, Side = side });
				}
			}
			return(looked);
		}

		/// <summary>
		/// Checks whether the navmesh has a path between two points that reaches the second (see ReachesNear), keeping the
		/// answer for HouseWayLife - used for points within HouseWayMove of both, or, when the second is where a viking
		/// stands, for the same viking a few steps on along the same floor (see DoorGeometry.SameWalk), since it walked
		/// there from the spot the answer was worked out for
		/// </summary>
		/// <param name="from">Where the path starts, like the point just inside a door</param>
		/// <param name="to">Where it goes</param>
		/// <param name="walker">The state of the viking standing at the second point, or null for a point looked at for no
		/// viking of its own</param>
		/// <returns>True when it reaches it</returns>
		private static bool WholeWay(Vector3 from, Vector3 to, VikingState walker)
		{
			HouseWay known = houseWays.Find((HouseWay each) => Time.time < each.Until && Vector3.Distance(each.From, from) <= HouseWayMove && (Vector3.Distance(each.To, to) <= HouseWayMove || (walker != null && each.Walker == walker && DoorGeometry.SameWalk(each.To, to))));
			if (known != null)
			{
				return(known.Whole);
			}
			houseWays.RemoveAll((HouseWay each) => Time.time >= each.Until);
			bool whole = ReachesNear(from, to, out _, out _);
			houseWays.Add(new HouseWay { From = from, To = to, Whole = whole, Until = Time.time + HouseWayLife, Walker = walker });
			return(whole);
		}

		/// <summary>
		/// Checks whether a point on an upper floor stands over the room on one side of a door - the side is a room other
		/// than a pen, the point is on that side, and brought down to the door's floor (see DoorGeometry.OverFloor) it's
		/// in sight of the point just inside the door
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="door">The door</param>
		/// <param name="info">What's either side of it</param>
		/// <param name="side">1 for the side the door faces or -1 for behind it</param>
		/// <returns>True when it does</returns>
		private static bool StandsOver(Vector3 point, Door door, DoorInfo info, int side)
		{
			bool room = ((side > 0) ? info.FrontRoom : info.BackRoom);
			if (!room || IsPenSide(info, side) || DoorGeometry.Along(info, side, point) <= 0.3f || !DoorGeometry.OverFloor(point, info.Floor, out Vector3 down))
			{
				return(false);
			}
			return(InSight(DoorGeometry.SidePoint(info, side), down, door));
		}

		/// <summary>
		/// Checks whether a point on an upper floor stands over any of some rooms (see StandsOver)
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="rooms">The rooms</param>
		/// <returns>True when it does</returns>
		private static bool StandsOverAny(Vector3 point, List<Room> rooms)
		{
			foreach (Room room in rooms)
			{
				if (StandsOver(point, room.Door, room.Info, room.Side))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a side of a door is the pen inside a pen's gate
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="side">1 for the side the door faces or -1 for behind it</param>
		/// <returns>True when it is</returns>
		internal static bool IsPenSide(DoorInfo info, int side)
		{
			return((side > 0) ? info.FrontPen : info.BackPen);
		}

		/// <summary>
		/// Checks whether a point stands in the same pen as another, like the point just inside its gate - the lines
		/// between them clear of building pieces other than the gate's own at every one of the PenSightHeights, below the
		/// fence's top, and to each of the ends DoorGeometry.PenSightEnds gives, so the pen's own fence stands in the way
		/// of anywhere outside it, the ground there higher than the pen's floor or lower
		/// </summary>
		/// <param name="inside">The point looked from, like the one just inside the gate</param>
		/// <param name="point">The point</param>
		/// <param name="door">The gate whose pieces don't block the lines, or null</param>
		/// <returns>True when nothing blocks any of the lines at any of the heights</returns>
		private static bool InPenSight(Vector3 inside, Vector3 point, Door door)
		{
			foreach (float height in PenSightHeights)
			{
				int ends = DoorGeometry.PenSightEnds(inside, point, height, penEnds);
				for (int i = 0; i < ends; i++)
				{
					if (!IsClear(inside + Vector3.up * height, penEnds[i], door))
					{
						return(false);
					}
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether two points on the floor can see each other at one of the SightHeights, past building pieces
		/// other than a door's own and chests (see FirstBlock)
		/// </summary>
		/// <param name="from">One point</param>
		/// <param name="to">The other</param>
		/// <param name="door">The door whose pieces don't block the view, or null</param>
		/// <returns>True when nothing blocks the view at some height</returns>
		internal static bool InSight(Vector3 from, Vector3 to, Door door)
		{
			foreach (float height in SightHeights)
			{
				if (IsClear(from + Vector3.up * height, to + Vector3.up * height, door))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a viking and its target, each in a room and sharing none, see each other with nothing between
		/// them it would have to go around (see FindRoute) - with either in a pen, along the low lines a pen's fence blocks
		/// (see InPenSight), since a viking in one field sees a spot in the next over both fences, and only their gates
		/// lead there, or else at one of the SightHeights (see InSight). Their rooms are the ones in vikingRooms and
		/// targetRooms
		/// </summary>
		/// <param name="from">Where the viking stands</param>
		/// <param name="to">Where it's heading</param>
		/// <returns>True when they do</returns>
		private static bool SeesTarget(Vector3 from, Vector3 to)
		{
			return(DoorGeometry.EitherInPen(vikingRooms, targetRooms) ? InPenSight(from, to, null) : InSight(from, to, null));
		}

		/// <summary>
		/// Checks whether a body standing at a point on the floor is in sight of another point on the floor (see
		/// InSight) - its middle or either of its shoulders, BodyRadius to either side (see DoorGeometry.BodySightPoints)
		/// </summary>
		/// <param name="from">The point looked from, like the point just inside a door</param>
		/// <param name="to">Where the body stands</param>
		/// <param name="door">The door whose pieces don't block the view, or null</param>
		/// <returns>True when nothing blocks the view to some part of the body at some height</returns>
		private static bool InBodySight(Vector3 from, Vector3 to, Door door)
		{
			int count = DoorGeometry.BodySightPoints(from, to, BodyRadius, bodyPoints);
			for (int i = 0; i < count; i++)
			{
				if (InSight(from, bodyPoints[i], door))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a line runs clear of building pieces other than a door's own and chests (see FirstBlock)
		/// </summary>
		/// <param name="from">The start of the line</param>
		/// <param name="to">The end of the line</param>
		/// <param name="door">The door whose pieces don't block the line, or null</param>
		/// <returns>True when nothing blocks it</returns>
		private static bool IsClear(Vector3 from, Vector3 to, Door door)
		{
			return(FirstBlock(from, to, door, out Vector3 _) == null);
		}

		/// <summary>
		/// Finds the nearest building piece across a line other than a door's own - both wings' of a double door - or a
		/// chest - a chest is furniture, never a wall, and the lines toward one stacked on another, or under a shelf of
		/// them, end inside or behind the chests around it
		/// </summary>
		/// <param name="from">The start of the line</param>
		/// <param name="to">The end of the line</param>
		/// <param name="door">The door whose pieces don't block the line, or null</param>
		/// <param name="point">Given where the line meets it, or the start of the line when nothing blocks it</param>
		/// <returns>The piece's collider, or null when nothing blocks the line</returns>
		private static Collider FirstBlock(Vector3 from, Vector3 to, Door door, out Vector3 point)
		{
			point = from;
			Vector3 line = to - from;
			float length = line.magnitude;
			if (length < 0.01f)
			{
				return(null);
			}
			int count = Physics.RaycastNonAlloc(from, line / length, hits, length, PieceMask());
			DoorInfo info = ((door != null) ? GetInfo(door) : null);
			Collider block = null;
			float best = float.MaxValue;
			for (int i = 0; i < count; i++)
			{
				Collider collider = hits[i].collider;
				if (hits[i].distance >= best || (info != null && IsWingPart(collider.transform, door, info)) || collider.GetComponentInParent<Container>() != null)
				{
					continue;
				}
				block = collider;
				best = hits[i].distance;
				point = hits[i].point;
			}
			return(block);
		}

		/// <summary>
		/// Asks a door's owner to open it away from a viking, the way the game opens it for a player - both wings of a
		/// double door (see AskDoor) - and remembers it
		/// for closing, with the side the viking opened it from - kept up to date when the door is still remembered, as
		/// it is when a player closed it and the viking opens it again, maybe from the other side - noting for the log
		/// that the viking opened it (see NoteOpener)
		/// </summary>
		/// <param name="door">The door, closed</param>
		/// <param name="viking">The viking</param>
		/// <param name="position">Where the viking stands</param>
		/// <param name="state">The viking's state, given the door</param>
		private static void Open(Door door, Character viking, Vector3 position, VikingState state)
		{
			AskDoor(door, DoorGeometry.OpenState(door.transform.forward, door.transform.position, position));
			NoteOpener(door, DebugName(viking));
			int side = DoorGeometry.OpenedSide(GetInfo(door), position);
			foreach (OpenedDoor opened in state.Opened)
			{
				if (opened.Door == door)
				{
					opened.Side = side;
					opened.Until = Time.time + OpenTimeout;
					opened.Left = false;
					return;
				}
			}
			state.Opened.Add(new OpenedDoor { Door = door, Side = side, Until = Time.time + OpenTimeout });
		}

		/// <summary>
		/// Closes each door a viking opened with nobody in the doorway (see IsOccupied) - once they're on the far side and
		/// CloseClearance from the door, or for a pen's gate clear of it on either side (see DoorGeometry.ClearOfDoorway)
		/// with their way no longer going through it, so the animals don't walk out behind one that steps in and back
		/// out, once the door is past its timeout and their way no longer goes through it, or at once when they're dead -
		/// and forgets doors that are gone or closed already. While they leave doors open, only a dead viking's are
		/// closed, and a city's barracks' doors are left open until a raid is on the city (see KeptOpen), kept in the
		/// list so they're closed then. A wall's gate another viking is on their way through is left to that one to close
		/// instead (see LeaveToNext), who closes it once they're through or no longer on their way. A viking in a fight is
		/// moved by its AI rather than Steer, so its way goes through a pen's gate while its path does (see StillWants)
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="state">The viking's state</param>
		/// <param name="position">Where the viking stands</param>
		/// <param name="dead">Whether the viking is dead, so every door they opened that can be closed is closed now</param>
		/// <param name="leaveOpen">Whether the viking leaves the doors it opened open for those walking in behind it</param>
		private static void CloseBehind(Character viking, VikingState state, Vector3 position, bool dead, bool leaveOpen)
		{
			for (int i = state.Opened.Count - 1; i >= 0; i--)
			{
				OpenedDoor opened = state.Opened[i];
				Door door = opened.Door;
				if (!door || door.m_nview == null || !door.m_nview.IsValid())
				{
					state.Opened.RemoveAt(i);
					continue;
				}
				if (IsWaiting(door))
				{
					continue;
				}
				if (!AnyWingOpen(door))
				{
					state.Opened.RemoveAt(i);
					continue;
				}
				DoorInfo info = GetInfo(door);
				bool ownWay = (OnOwnWay(state, door) || (info.Gate && InFight(viking) && StillWants(viking, opened, info)));
				bool through = (info.Gate ? (!ownWay && DoorGeometry.ClearOfDoorway(info, position)) : DoorGeometry.IsThrough(info, opened.Side, position));
				bool timedOut = (Time.time >= opened.Until && !ownWay);
				bool turnedAway = (!dead && !through && opened.Left && !StillWants(viking, opened, info));
				if (!KeptOpen(info) && (dead || ((through || timedOut || turnedAway) && !leaveOpen)) && CanSwing(door) && !IsOccupied(info))
				{
					// One that turned away passes on only the time it had left, and one out of time closes the gate, so the
					// gate can't be left from one to another for good with no one going through
					bool done = (dead || through);
					float until = (done ? (Time.time + OpenTimeout) : opened.Until);
					if ((timedOut && !done) || !LeaveToNext(viking, door, info, until))
					{
						AskDoor(door, 0);
					}
					state.Opened.RemoveAt(i);
				}
			}
		}

		/// <summary>
		/// Checks whether a viking's way goes through a door, or it's crossing it, as it last worked out its way - only
		/// while it has done so lately (see DoorGeometry.SteeredLately), since the door stays noted after its walk stops,
		/// as when its AI takes over for a fight or it stands at work
		/// </summary>
		/// <param name="state">The viking's state</param>
		/// <param name="door">The door</param>
		/// <returns>True when it does</returns>
		private static bool OnOwnWay(VikingState state, Door door)
		{
			return((door == state.CrossDoor || door == state.RouteDoor) && DoorGeometry.SteeredLately(state.SteeredAt, Time.time));
		}

		/// <summary>
		/// Checks whether a viking is still on its way through a gate it opened or was left, or was within WantedFor
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="opened">The gate as the viking has it to close, noting when its way last went through it</param>
		/// <param name="info">The gate's info</param>
		/// <returns>True when it is</returns>
		private static bool StillWants(Character viking, OpenedDoor opened, DoorInfo info)
		{
			if (WantsThrough(viking, info))
			{
				opened.WantedAt = Time.time;
			}
			return(Time.time - opened.WantedAt <= WantedFor);
		}

		/// <summary>
		/// Leaves a village wall's open gate to the viking nearest it on their way through it (see WantsThrough), who
		/// closes it in place of the one done with it
		/// </summary>
		/// <param name="viking">The viking done with the gate</param>
		/// <param name="door">The gate</param>
		/// <param name="info">The gate's info</param>
		/// <param name="until">When the gate times out for the next viking, in Time.time seconds</param>
		/// <returns>True when it was left to one, false when it's no wall's gate or no one is on their way</returns>
		private static bool LeaveToNext(Character viking, Door door, DoorInfo info, float until)
		{
			if (!VillageStakeWall.IsWallGate(door))
			{
				return(false);
			}
			Character next = null;
			VikingState nextState = null;
			float best = float.MaxValue;
			foreach (Character other in Character.GetAllCharacters())
			{
				// Only a viking's owner closes the doors in its list
				if (other == null || other == viking || other.IsDead() || !other.IsOwner() || !states.TryGetValue(other, out VikingState state))
				{
					continue;
				}
				float distance = Utils.DistanceXZ(other.transform.position, info.Floor);
				if (distance < best && WantsThrough(other, info))
				{
					next = other;
					nextState = state;
					best = distance;
				}
			}
			if (next == null)
			{
				return(false);
			}
			OpenedDoor opened = nextState.Opened.Find((OpenedDoor each) => each.Door == door);
			if (opened == null)
			{
				opened = new OpenedDoor { Door = door };
				nextState.Opened.Add(opened);
			}
			opened.Side = DoorGeometry.OpenedSide(info, next.transform.position);
			opened.Until = until;
			opened.Left = true;
			opened.WantedAt = Time.time;
			TestLog.Count("Wall gates left open for the next viking", (InFight(next) ? "in a fight" : "on a walk"));
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Gate: " + TestLog.Name(viking, "F1") + " leaves " + DoorName(door) + " open for " + TestLog.Name(next, "F1") + ", " + best.ToString("F1") + "m from it on their way through");
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a viking is on its way through a gate - moving along a path that runs through its doorway within
		/// LeaveOpenReach. Outside a fight, a monster nearer the gate than the viking has it not count, so the gate is
		/// shut on the monster
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="info">The gate's info</param>
		/// <returns>True when it is</returns>
		private static bool WantsThrough(Character viking, DoorInfo info)
		{
			Vector3 position = viking.transform.position;
			float distance = Utils.DistanceXZ(position, info.Floor);
			BaseAI ai = viking.GetBaseAI();
			if (ai == null || distance > LeaveOpenReach || viking.GetMoveDir().sqrMagnitude < 0.01f || !DoorGeometry.PathCrosses(info, position, ai.m_path, LeaveOpenReach))
			{
				return(false);
			}
			return(InFight(viking) || !MonsterWithin(viking, info.Floor, distance));
		}

		/// <summary>
		/// Checks whether a viking is after an enemy
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>True when it is</returns>
		private static bool InFight(Character viking)
		{
			MonsterAI ai = viking.GetBaseAI() as MonsterAI;
			return(ai != null && ai.m_targetCreature != null && !ai.m_targetCreature.IsDead());
		}

		/// <summary>
		/// Checks whether a monster that's a viking's enemy is near a point
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="point">The point</param>
		/// <param name="reach">How far from the point counts as near, in meters</param>
		/// <returns>True when one is</returns>
		private static bool MonsterWithin(Character viking, Vector3 point, float reach)
		{
			foreach (Character other in Character.GetAllCharacters())
			{
				if (other != null && !other.IsDead() && other.GetBaseAI() is MonsterAI && Utils.DistanceXZ(other.transform.position, point) < reach && BaseAI.IsEnemy(viking, other))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether the vikings leave a door open behind them - one of a city's barracks' doors while no raid is on
		/// the city, since the Watch go in and out all day
		/// </summary>
		/// <param name="info">The door's info</param>
		/// <returns>True when they do</returns>
		private static bool KeptOpen(DoorInfo info)
		{
			return(info.Barracks != null && !VillageRaids.On(info.Barracks));
		}

		/// <summary>
		/// Finds the city whose barracks a doorway is in
		/// </summary>
		/// <param name="floor">The floor in the middle of the doorway</param>
		/// <returns>The city, or null when the doorway isn't in a city's barracks</returns>
		private static Village BarracksOf(Vector3 floor)
		{
			Village city = Village.Find(floor);
			if (city == null || !city.IsCity())
			{
				return(null);
			}
			string design = CityHomes.DesignAt(CityHomes.Places(city), floor, BarracksPadding);
			return((design != null && CityDesigns.Is(design, CityDesigns.BarracksName)) ? city : null);
		}

		/// <summary>
		/// Opens a shut door, and a double door's other wing with it, away from whoever opens it, the way a viking opens
		/// one in its way - for a creature other than a viking, like a traveler's mount at a stake wall's gate
		/// </summary>
		/// <param name="door">The door</param>
		/// <param name="opener">Where whoever opens it stands</param>
		/// <returns>True when it opened it</returns>
		internal static bool OpenFor(Door door, Vector3 opener)
		{
			if (!IsClosed(door) || !CanSwing(door))
			{
				return(false);
			}
			AskDoor(door, DoorGeometry.OpenState(door.transform.forward, door.transform.position, opener));
			return(true);
		}

		/// <summary>
		/// Shuts a door, and a double door's other wing with it, once no one and no cart stands in its doorway (see
		/// IsOccupied)
		/// </summary>
		/// <param name="door">The door</param>
		/// <returns>True once it's shut or gone, false while it's held open</returns>
		internal static bool ShutWhenClear(Door door)
		{
			if (!IsUsable(door) || !AnyWingOpen(door))
			{
				return(true);
			}
			if (IsWaiting(door) || !CanSwing(door) || IsOccupied(GetInfo(door)))
			{
				return(false);
			}
			AskDoor(door, 0);
			return(true);
		}

		/// <summary>
		/// Gets the middle of a door's doorway on its floor - between a double door's two wings
		/// </summary>
		/// <param name="door">The door</param>
		/// <returns>The middle</returns>
		internal static Vector3 DoorwayFloor(Door door)
		{
			return(GetInfo(door).Floor);
		}

		/// <summary>
		/// Opens or closes a door, and a double door's other wing with it - opened toward the same side as the first, so
		/// both swing away from whoever opened them
		/// </summary>
		/// <param name="door">The door</param>
		/// <param name="state">1 or -1 to open it toward either side, the way the game opens it for a player, or 0 to
		/// close it</param>
		private static void AskDoor(Door door, int state)
		{
			AskWing(door, state);
			Door other = OtherWing(door);
			if (other != null)
			{
				// A door's state opens it toward one side of its own facing, so a wing facing the other way takes the
				// opposite state to swing the same way
				bool opposite = (Vector3.Dot(door.transform.forward, other.transform.forward) < 0f);
				AskWing(other, (opposite ? -state : state));
			}
		}

		/// <summary>
		/// Takes over one door or wing and opens or closes it, and holds off trying it again for SwingWait while it swings
		/// - setting the state on this client works whether or not the door's owner has the mod, and the door's ZDO
		/// carries it to everyone
		/// </summary>
		/// <param name="wing">The door or wing</param>
		/// <param name="state">1 or -1 to open it toward either side, the way the game opens it for a player, or 0 to
		/// close it</param>
		private static void AskWing(Door wing, int state)
		{
			if (!wing.m_nview.IsOwner())
			{
				wing.m_nview.ClaimOwnership();
			}
			SetDoor(wing, state);
			waits[wing] = Time.time + SwingWait;
		}

		/// <summary>
		/// Finds a double door's other wing, when it's still there to move with the door
		/// </summary>
		/// <param name="door">Either wing, or a door of one wing</param>
		/// <returns>The other wing, or null for a door of one wing or when the other is gone</returns>
		private static Door OtherWing(Door door)
		{
			DoorInfo info = GetInfo(door);
			if (info.Partner == null)
			{
				return(null);
			}
			Door other = ((door == info.Door) ? info.Partner : info.Door);
			return((other && other != door && other.m_nview != null && other.m_nview.IsValid()) ? other : null);
		}

		/// <summary>
		/// Checks whether a collider is part of a door - the door itself, or either wing of a double door
		/// </summary>
		/// <param name="part">The collider's transform</param>
		/// <param name="door">The door</param>
		/// <param name="info">What's either side of the door</param>
		/// <returns>True when it is</returns>
		private static bool IsWingPart(Transform part, Door door, DoorInfo info)
		{
			return(part.IsChildOf(door.transform) || (info.Door && part.IsChildOf(info.Door.transform)) || (info.Partner && part.IsChildOf(info.Partner.transform)));
		}

		/// <summary>
		/// Gets whether a door or wing is open
		/// </summary>
		/// <param name="wing">The door or wing</param>
		/// <returns>True when it is</returns>
		private static bool WingOpen(Door wing)
		{
			return(wing.m_nview.GetZDO().GetInt(ZDOVars.s_state) != 0);
		}

		/// <summary>
		/// Checks whether a door stands open - for a double door, either wing, since its doorway is part open then
		/// </summary>
		/// <param name="door">The door</param>
		/// <returns>True when it does</returns>
		private static bool AnyWingOpen(Door door)
		{
			Door other = OtherWing(door);
			return(WingOpen(door) || (other != null && WingOpen(other)));
		}

		/// <summary>
		/// Checks whether a door stands all the way open - for a double door, both wings
		/// </summary>
		/// <param name="door">The door</param>
		/// <returns>True when it does</returns>
		private static bool AllWingsOpen(Door door)
		{
			Door other = OtherWing(door);
			return(WingOpen(door) && (other == null || WingOpen(other)));
		}

		/// <summary>
		/// Checks whether a door can be swung now - it and a double door's other wing each have their animation and aren't
		/// part way through a swing
		/// </summary>
		/// <param name="door">The door</param>
		/// <returns>True when it can</returns>
		private static bool CanSwing(Door door)
		{
			Door other = OtherWing(door);
			return(door.m_animator != null && door.CanInteract() && (other == null || (other.m_animator != null && other.CanInteract())));
		}

		/// <summary>
		/// Opens or closes the usable door nearest a viking that's stood stuck on its way somewhere, within UnstickReach
		/// of it or a wall's gate whose open leaf it stands at (see DoorGeometry.UnstickDistance), at most every
		/// UnstickWait seconds - closing an open one, whose door may be what stands in its way as it walks past, unless
		/// someone else stands in the doorway or is crossing it, its own way goes through it or it's walking into it, or
		/// it's a wall's gate whose leaf would sweep the viking along as it shuts (see SweepsShut), or opening a closed
		/// one - a double door with either wing shut - which may be what it's walking into
		/// </summary>
		/// <param name="viking">The viking, on its owner</param>
		/// <returns>True when it opened or closed one</returns>
		public static bool Unstick(Character viking)
		{
			if (viking == null || viking.IsDead())
			{
				return(false);
			}
			VikingState state = states.GetOrCreateValue(viking);
			if (Time.time < state.UnstickAt)
			{
				return(false);
			}
			Vector3 position = viking.transform.position;
			Vector3 heading = viking.GetMoveDir();
			heading.y = 0f;
			heading = ((heading.sqrMagnitude > 0.01f) ? heading.normalized : Vector3.zero);
			FindDoors(position, UnstickLook);
			Door nearest = null;
			float best = float.MaxValue;
			foreach (Door door in nearby)
			{
				if (!IsUsable(door) || IsWaiting(door) || !CanSwing(door))
				{
					continue;
				}
				// The door its own way goes through, or that it's walking into, stays open - Update would only open the
				// one it's walking into again
				DoorInfo info = GetInfo(door);
				bool ownWay = (OnOwnWay(state, door) || DoorGeometry.IsAhead(info, position, heading));
				if (ownWay && AllWingsOpen(door))
				{
					continue;
				}
				// Past UnstickReach, only a wall's gate that's all the way open can count, by its leaves
				bool byLeaf = (Utils.DistanceXZ(position, info.Floor) > UnstickReach && AllWingsOpen(door) && VillageStakeWall.IsWallGate(door));
				float distance = DoorGeometry.UnstickDistance(position, info.Floor, (byLeaf ? LeavesOf(door) : null), viking.GetRadius());
				if (Mathf.Abs(position.y - info.Floor.y) <= FloorReach && distance <= UnstickReach && distance < best)
				{
					nearest = door;
					best = distance;
				}
			}
			if (nearest == null)
			{
				return(false);
			}
			bool open = AllWingsOpen(nearest);
			if (open && (IsOccupied(GetInfo(nearest), viking) || CrossedByOther(nearest, viking, out Crossing _)))
			{
				return(false);
			}
			// Shut on a viking standing in its leaf's swing, a wall's gate would sweep them back through the gateway
			if (open && VillageStakeWall.IsWallGate(nearest) && SweepsShut(nearest, position, viking.GetRadius()))
			{
				NoteLeftOpen(viking, state, nearest);
				return(false);
			}
			state.UnstickAt = Time.time + UnstickWait;
			if (open)
			{
				AskDoor(nearest, 0);
				state.Opened.RemoveAll((OpenedDoor opened) => opened.Door == nearest);
			}
			else
			{
				Open(nearest, viking, position, state);
			}
			if (Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Door: " + DebugName(viking) + " was stuck, so it " + (open ? "closes " : "opens ") + DoorName(nearest));
			}
			return(true);
		}

		/// <summary>
		/// Writes to the log and counts that a stuck viking leaves a wall's gate open, as it stands in the gate's swing,
		/// once each time it's stuck there
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="state">The viking's state</param>
		/// <param name="gate">The gate</param>
		private static void NoteLeftOpen(Character viking, VikingState state, Door gate)
		{
			bool same = (state.LeftOpen == gate && Time.time - state.LeftOpenAt <= UnstickWait);
			state.LeftOpen = gate;
			state.LeftOpenAt = Time.time;
			if (same)
			{
				return;
			}
			TestLog.Count("Wall gates left open beside a stuck viking", "in the leaf's swing");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Gate: " + TestLog.Name(viking, "F1") + " is stuck beside " + DoorName(gate) + " but leaves it open, standing in its leaf's swing");
			}
		}

		/// <summary>
		/// Finds where a door's leaf hangs, and a double door's other wing's
		/// </summary>
		/// <param name="door">The door</param>
		/// <returns>Each leaf's hinge and free end, none for a door with no leaf that swings</returns>
		private static List<(Vector3 Hinge, Vector3 Tip)> LeavesOf(Door door)
		{
			List<(Vector3 Hinge, Vector3 Tip)> leaves = new List<(Vector3 Hinge, Vector3 Tip)>();
			foreach (Door wing in new Door[] { door, OtherWing(door) })
			{
				if (wing == null)
				{
					continue;
				}
				foreach (Collider collider in wing.GetComponentsInChildren<Collider>())
				{
					Rigidbody leaf = collider.attachedRigidbody;
					if (!collider.isTrigger && leaf != null)
					{
						leaves.Add((leaf.position, VillageLife.LeafTip(leaf)));
						break;
					}
				}
			}
			return(leaves);
		}

		/// <summary>
		/// Finds where a viking standing in the swing of a wall's open gate can step directly to, out of the swing of both
		/// its leaves on the viking's side, without leaving the navmesh (see DoorGeometry.OutOfSwing)
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="door">The gate, or either wing of a double one</param>
		/// <param name="spot">Given the spot, level with the viking</param>
		/// <param name="why">Given why there's none, for the log, or null</param>
		/// <returns>True when there is one</returns>
		internal static bool OutOfSwing(Character viking, Door door, out Vector3 spot, out string why)
		{
			spot = viking.transform.position;
			why = null;
			if (!VillageStakeWall.IsWallGate(door))
			{
				why = "not a wall's gate to shut";
				return(false);
			}
			DoorInfo info = GetInfo(door);
			Vector3 position = viking.transform.position;
			float body = viking.GetRadius();
			if (!SweepsShut(door, position, body))
			{
				why = "not in its swing";
				return(false);
			}
			Vector3 outward = info.Facing * ((DoorGeometry.Along(info, 1, position) >= 0f) ? 1f : -1f);
			if (!DoorGeometry.OutOfSwing(info.Floor, outward, LeavesOf(door), body, out spot))
			{
				why = "its swing reaching too far out";
				return(false);
			}
			spot.y = position.y;
			if (PathCorners.LeavesNavmesh(viking.GetBaseAI(), position, spot, out float _))
			{
				why = "no clear ground out of its swing";
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Shuts an open gate for a viking that has stepped out of its swing, once no one else and no cart stands in the
		/// gateway and no one else is crossing it
		/// </summary>
		/// <param name="viking">The viking, on its owner</param>
		/// <param name="door">The gate, or either wing of a double one</param>
		/// <returns>True once it has swung shut or is gone</returns>
		internal static bool ShutFromOutside(Character viking, Door door)
		{
			if (!IsUsable(door))
			{
				return(true);
			}
			DoorInfo info = GetInfo(door);
			Door first = (info.Door ? info.Door : door);
			if (IsSwinging(first))
			{
				return(false);
			}
			if (!AnyWingOpen(first))
			{
				return(true);
			}
			if (IsOccupied(info, viking) || CrossedByOther(first, viking, out Crossing _) || SweepsShut(first, viking.transform.position, viking.GetRadius()))
			{
				return(false);
			}
			AskDoor(first, 0);
			states.GetOrCreateValue(viking).Opened.RemoveAll((OpenedDoor opened) => opened.Door == first);
			return(false);
		}

		/// <summary>
		/// Checks whether an open door's leaf, or either wing's of a double door, would swing through someone as it shuts
		/// (see DoorGeometry.InSwing)
		/// </summary>
		/// <param name="door">The door</param>
		/// <param name="position">Where they stand</param>
		/// <param name="body">Their body's radius, in meters</param>
		/// <returns>True when one would</returns>
		private static bool SweepsShut(Door door, Vector3 position, float body)
		{
			Vector3 middle = GetInfo(door).Floor;
			return(WingSweeps(door, middle, position, body) || WingSweeps(OtherWing(door), middle, position, body));
		}

		/// <summary>
		/// Checks whether one wing's open leaf would swing through someone as it shuts (see DoorGeometry.InSwing)
		/// </summary>
		/// <param name="wing">The door or wing, or null</param>
		/// <param name="middle">The middle of the doorway, which the leaf swings toward</param>
		/// <param name="position">Where they stand</param>
		/// <param name="body">Their body's radius, in meters</param>
		/// <returns>True when it would, false when there's no wing or it has no leaf that swings</returns>
		private static bool WingSweeps(Door wing, Vector3 middle, Vector3 position, float body)
		{
			if (wing == null)
			{
				return(false);
			}
			foreach (Collider collider in wing.GetComponentsInChildren<Collider>())
			{
				Rigidbody leaf = collider.attachedRigidbody;
				if (!collider.isTrigger && leaf != null)
				{
					return(DoorGeometry.InSwing(leaf.position, VillageLife.LeafTip(leaf), middle, position, body));
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a door is swinging, or was asked to open or close moments ago
		/// </summary>
		/// <param name="door">The door</param>
		/// <returns>True while it is</returns>
		internal static bool IsSwinging(Door door)
		{
			return(IsWaiting(door) || !CanSwing(door));
		}

		/// <summary>
		/// Checks whether a character that's alive stands in a doorway, so the door is left open (see
		/// DoorGeometry.HoldsDoorway)
		/// </summary>
		/// <param name="info">The door</param>
		/// <returns>True when one does</returns>
		private static bool IsOccupied(DoorInfo info)
		{
			return(IsOccupied(info, null));
		}

		/// <summary>
		/// How far from a doorway's middle a cart's middle holds the door open, in meters - its own length past
		/// DoorwayRadius, so a door doesn't swing shut on a cart pulled through it
		/// </summary>
		internal const float CartHold = DoorwayRadius + 2f;

		/// <summary>
		/// Checks whether a character that's alive stands in a doorway, other than one left out, or a cart stands in it,
		/// so the door is left open - anyone near the doorway's middle, or at a pen's gate, a person near it or an animal
		/// in the gateway itself (see DoorGeometry.HoldsDoorway)
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="except">The character left out, or null</param>
		/// <returns>True when one does</returns>
		private static bool IsOccupied(DoorInfo info, Character except)
		{
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character != null && character != except && !character.IsDead())
				{
					Vector3 position = character.transform.position;
					if (DoorGeometry.HoldsDoorway(info, position, AnimalCheck.IsAnimal(character)) && Mathf.Abs(position.y - info.Floor.y) < 2f)
					{
						return(true);
					}
				}
			}
			foreach (Vagon cart in Vagon.m_instances)
			{
				if (cart != null && Utils.DistanceXZ(cart.transform.position, info.Floor) < CartHold && Mathf.Abs(cart.transform.position.y - info.Floor.y) < 2f)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a door is one of a house's outer doors - a room on one side of it only, and not a pen's gate (see
		/// DoorGeometry.OuterRoomSide)
		/// </summary>
		/// <param name="door">The door</param>
		/// <returns>True when it is</returns>
		internal static bool IsOuterDoor(Door door)
		{
			if (!door || door.m_nview == null || !door.m_nview.IsValid())
			{
				return(false);
			}
			DoorInfo info = GetInfo(door);
			return(DoorGeometry.OuterRoomSide(info.FrontRoom, info.BackRoom, info.FrontPen, info.BackPen) != 0);
		}

		/// <summary>
		/// Closes a house's outer doors that stand open (see IsOuterDoor) - each one that can swing now, isn't swinging
		/// already and has nobody in its doorway (see IsOccupied), a double door once for both wings - so the ones hiding
		/// inside it are shut in
		/// </summary>
		/// <param name="house">The house</param>
		/// <returns>How many it closed</returns>
		internal static int CloseOuterDoors(VillagePaths.House house)
		{
			int closed = 0;
			foreach (ZNetView view in Village.DoorPieces(house))
			{
				Door door = view.GetComponent<Door>();
				if (door == null || IsWaiting(door) || !AnyWingOpen(door) || !IsOuterDoor(door))
				{
					continue;
				}
				DoorInfo info = GetInfo(door);
				// A double door is closed through its first wing, which stands for both
				if (info.Door != door || !CanSwing(door) || IsOccupied(info))
				{
					continue;
				}
				AskDoor(door, 0);
				closed++;
			}
			return(closed);
		}

		/// <summary>
		/// Checks whether a viking can use a door - one with no key, that can be closed again, that isn't a drawbridge or
		/// a piece of a city's gates, which only a gate guard working the gates moves (see CityGates.KeptFromVikings), and
		/// that isn't a door a player built inside an active ward
		/// </summary>
		/// <param name="door">The door</param>
		/// <returns>True when it can</returns>
		private static bool IsUsable(Door door)
		{
			if (!door || door.m_nview == null || !door.m_nview.IsValid() || door.m_keyItem != null || door.m_canNotBeClosed || CityGates.KeptFromVikings(door))
			{
				return(false);
			}
			// A ward keeps the vikings out of the doors a player built, but not the village's own, and only for a door the
			// game checks wards for
			bool playerBuilt = (door.m_nview.GetZDO().GetLong(ZDOVars.s_creator, 0L) != 0L);
			return(!(playerBuilt && door.m_checkGuardStone && VillageLife.Warded(door.transform.position)));
		}

		/// <summary>
		/// Checks whether a door a viking can use is closed and ready to open, and isn't waiting on its owner - for a
		/// double door, either wing
		/// </summary>
		/// <param name="door">The door</param>
		/// <returns>True when it is</returns>
		private static bool IsClosed(Door door)
		{
			if (!IsUsable(door) || IsWaiting(door))
			{
				return(false);
			}
			Door other = OtherWing(door);
			return(WingClosed(door) || (other != null && WingClosed(other)));
		}

		/// <summary>
		/// Checks whether a door or wing is closed and ready to open
		/// </summary>
		/// <param name="wing">The door or wing</param>
		/// <returns>True when it is</returns>
		private static bool WingClosed(Door wing)
		{
			return(!WingOpen(wing) && wing.m_animator != null && wing.CanInteract());
		}

		/// <summary>
		/// Checks whether a door was asked to open or close too recently to ask again
		/// </summary>
		/// <param name="door">The door</param>
		/// <returns>True while it was</returns>
		private static bool IsWaiting(Door door)
		{
			return(waits.TryGetValue(door, out float until) && Time.time < until);
		}

		/// <summary>
		/// Finds the doors near a point into the nearby list, dropping doors that are gone from the doors looked through -
		/// a double door once, by its first wing. A look that works out what's either side of any door again is timed
		/// for the test log's PerfLog, by how many doors it worked out (see RefreshSection)
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="range">How far from the point a door can stand, in meters</param>
		private static void FindDoors(Vector3 point, float range)
		{
			long start = PerfLog.Start();
			int refreshesBefore = infoRefreshes;
			nearby.Clear();
			for (int i = doors.Count - 1; i >= 0; i--)
			{
				Door door = doors[i];
				if (!door)
				{
					doors.RemoveAt(i);
					Forget(door);
					continue;
				}
				// A door a player closed to the vikings is a wall to them - they never open it or route through it
				if (ClosedToVikings(door))
				{
					continue;
				}
				Vector3 position = door.transform.position;
				if (Utils.DistanceXZ(point, position) > range + PairSpacingMax || Mathf.Abs(point.y - position.y) > range)
				{
					continue;
				}
				// A double door's first wing stands for both, as far from the point as the middle between them
				DoorInfo info = GetInfo(door);
				if (info.Door != door)
				{
					continue;
				}
				if (info.Partner)
				{
					position = (position + info.Partner.transform.position) * 0.5f;
				}
				if (Utils.DistanceXZ(point, position) <= range)
				{
					nearby.Add(door);
				}
			}
			int refreshed = infoRefreshes - refreshesBefore;
			if (refreshed > 0)
			{
				PerfLog.End(PerfLog.LifeGroup, RefreshSection(refreshed), start);
			}
		}

		/// <summary>
		/// Names the PerfLog section a look for doors is timed in when it worked out what's either side of doors again,
		/// by how many it worked out
		/// </summary>
		/// <param name="refreshed">How many doors it worked out, at least one</param>
		/// <returns>The section's name</returns>
		internal static string RefreshSection(int refreshed)
		{
			if (refreshed <= 1)
			{
				return("doors: finding doors, working out 1 door");
			}
			if (refreshed < 10)
			{
				return("doors: finding doors, working out 2-9 doors");
			}
			if (refreshed < 50)
			{
				return("doors: finding doors, working out 10-49 doors");
			}
			return("doors: finding doors, working out 50 or more doors");
		}

		/// <summary>
		/// On a door, that a player closed it to the vikings (see ToggleVikings)
		/// </summary>
		private static readonly int ClosedKey = "kriona.VikingVillages.doorClosedToVikings".GetStableHashCode();

		/// <summary>
		/// Checks whether a door is closed to the vikings, so they treat it as a wall - only ever one a player built (see
		/// VillageChestUse.PlayerBuilt), or one of a city's Player House, closed to them from the start (see
		/// CityPlayerHouse)
		/// </summary>
		/// <param name="door">The door</param>
		/// <returns>True when it is</returns>
		public static bool ClosedToVikings(Door door)
		{
			return(door != null && (VillageChestUse.PlayerBuilt(door.m_nview) || (door.m_nview != null && door.m_nview.IsValid() && CityPlayerHouse.IsPiece(door.m_nview.GetZDO()))) && door.m_nview.GetZDO().GetBool(ClosedKey));
		}

		/// <summary>
		/// Notes a door just built as closed to the vikings
		/// </summary>
		/// <param name="zdo">The door's ZDO, owned by this client</param>
		public static void MarkClosed(ZDO zdo)
		{
			zdo.Set(ClosedKey, true);
		}

		/// <summary>
		/// Checks whether a door can be closed to the vikings - one a player built, never one a village had generated, in a
		/// city only one of its Player House's, and only in a village that welcomes the local player (see
		/// VillageChestUse.Closable)
		/// </summary>
		/// <param name="door">The door</param>
		/// <returns>True when it can</returns>
		public static bool CanCloseToVikings(Door door)
		{
			return(door != null && VillageChestUse.Closable(door.m_nview));
		}

		/// <summary>
		/// Closes a door to the vikings, shutting it when it's open, or opens it to them again - for a player using it with
		/// the alternate use key (see DoorVikingsInteractPatch) - playing the ward's sounds the way a chest closed to them
		/// does (see VillageChestUse.PlayWardSound)
		/// </summary>
		/// <param name="door">The door</param>
		/// <param name="user">The player</param>
		public static void ToggleVikings(Door door, Humanoid user)
		{
			if (door.m_nview == null || !door.m_nview.IsValid())
			{
				return;
			}
			bool closing = !ClosedToVikings(door);
			door.m_nview.ClaimOwnership();
			door.m_nview.GetZDO().Set(ClosedKey, closing);
			if (closing && door.m_nview.GetZDO().GetInt(ZDOVars.s_state) != 0)
			{
				SetDoor(door, 0);
			}
			VillageChestUse.PlayWardSound(closing, door.transform.position, door.transform.rotation);
			if (user != null)
			{
				user.Message(MessageHud.MessageType.TopLeft, (closing ? "Closed to Vikings" : "Open to Vikings"));
			}
		}

		/// <summary>
		/// Gets what a door's hover text adds about closing it to the vikings, with the key it's done with
		/// </summary>
		/// <param name="door">The door</param>
		/// <returns>The line, starting with a line break</returns>
		public static string VikingsHover(Door door)
		{
			return("\n" + LockKey.Prompt(ClosedToVikings(door) ? "Open for Vikings" : "Close for Vikings"));
		}

		/// <summary>
		/// What's either side of a door, worked out again once it's about DoorRefresh old (see DoorGeometry.InfoLife), in
		/// a frame that hasn't worked out InfoRefreshesPerFrame doors yet - for a double door, one for both wings, worked
		/// out from its first wing, the one with the lower instance ID, with the doorway's middle between the wings, and
		/// its rooms from its sides' scores and the way to the open ground (see FindRoomSides), or for a pen's gate from
		/// its scores and its pen. A door with no info yet is worked out at once. Working it out is timed for the test
		/// log's PerfLog and counted for FindDoors
		/// </summary>
		/// <param name="door">The door, or either wing of a double door</param>
		/// <returns>The door's floor, facing and rooms</returns>
		private static DoorInfo GetInfo(Door door)
		{
			// A second wing's first wing being gone leaves it a door of its own, and info that has run out is used until
			// there's room in a frame to work it out again
			if (infos.TryGetValue(door, out DoorInfo info) && (info.Door == door || info.Door) && (Time.time < info.Until || FrameRefreshes() >= InfoRefreshesPerFrame))
			{
				return(info);
			}
			long start = PerfLog.Start();
			Door partner = FindPartner(door);
			if (partner != null && partner.GetInstanceID() < door.GetInstanceID())
			{
				DoorInfo shared = GetInfo(partner);
				infos[door] = shared;
				return(shared);
			}
			// What's kept for a door that was a double door's second wing is its first wing's, which this leaves be
			if (info == null || info.Door != door)
			{
				info = new DoorInfo();
				infos[door] = info;
			}
			info.Door = door;
			info.Partner = partner;
			info.Until = Time.time + DoorGeometry.InfoLife(Random.value);
			Transform transform = door.transform;
			Vector3 middle = DoorwayMiddle(door);
			info.HalfWidth = DoorwayHalfWidth;
			if (partner != null)
			{
				Vector3 partnerMiddle = DoorwayMiddle(partner);
				info.HalfWidth = DoorwayHalfWidth + Utils.DistanceXZ(middle, partnerMiddle) * 0.5f;
				middle = (middle + partnerMiddle) * 0.5f;
			}
			info.Floor = FindFloor(middle);
			info.Barracks = BarracksOf(info.Floor);
			Vector3 facing = transform.forward;
			bool upright = (Mathf.Abs(facing.y) < 0.5f);
			facing.y = 0f;
			info.Facing = ((facing.sqrMagnitude > 0.0001f) ? facing.normalized : Vector3.forward);
			info.FrontRoom = false;
			info.BackRoom = false;
			info.Gate = false;
			info.FrontPen = false;
			info.BackPen = false;
			info.ClearHalf = ClearReach;
			info.FrontScore = 0;
			info.BackScore = 0;
			if (!upright)
			{
				info.SidesFoundShut = false;
				info.ByOpenGround = false;
			}
			else if (VillageStakeWall.IsWallGate(door))
			{
				// A stake wall's gate leads into no house or pen, so the vikings only open it in passing, their paths
				// running through it shut or not (see WallGatePaths)
				info.ClearHalf = MeasureClearHalf(door, info);
				info.SidesFoundShut = false;
				info.ByOpenGround = false;
			}
			else
			{
				info.ClearHalf = MeasureClearHalf(door, info);
				info.FrontScore = SideScore(info, 1);
				info.BackScore = SideScore(info, -1);
				// A pen's fence is too low to score as walls, so the pen inside a gate is told by the pens and fields the farm
				// was laid out with, or by its being fenced in
				Vector3 front = DoorGeometry.SidePoint(info, 1);
				Vector3 back = DoorGeometry.SidePoint(info, -1);
				bool plotFront = Village.InFarmPlot(front);
				bool plotBack = Village.InFarmPlot(back);
				bool fencedFront = Village.FencedIn(front);
				bool fencedBack = Village.FencedIn(back);
				// The ground between houses standing close together looks fenced in too, so the side told by that alone is
				// checked for being the outside of a house
				int fencedSide = ((plotFront || plotBack || fencedFront == fencedBack) ? 0 : (fencedFront ? 1 : -1));
				bool outside = false;
				string outsideWhy = null;
				if (fencedSide != 0)
				{
					outside = OutsideHouse(info, fencedSide, out outsideWhy);
					fencedFront &= !outside;
					fencedBack &= !outside;
				}
				if (DoorGeometry.PenSides(plotFront, plotBack, fencedFront, fencedBack, out bool frontPen, out bool backPen))
				{
					// A pen is a room by being one, so its gate's sides go by its walls' scores and its pen, never by the way to
					// the open ground - the jump links over its fence come and go, joining the pen to the ground outside one
					// moment and not the next
					DoorGeometry.RoomSides(info.FrontScore, info.BackScore, false, false, out info.FrontRoom, out info.BackRoom);
					info.SidesFoundShut = false;
					info.ByOpenGround = false;
					info.Gate = true;
					info.FrontPen = frontPen;
					info.BackPen = backPen;
					info.FrontRoom |= frontPen;
					info.BackRoom |= backPen;
				}
				else
				{
					FindRoomSides(info);
				}
				if (fencedSide != 0)
				{
					NoteFencedSide(info, fencedSide, outside, outsideWhy);
				}
			}
			infoRefreshes++;
			FrameRefreshes();
			frameRefreshes++;
			PerfLog.End(PerfLog.LifeGroup, "doors: door info", start);
			return(info);
		}

		/// <summary>
		/// Checks whether a door's fenced-in side is the ground outside a house rather than a pen (see
		/// DoorGeometry.OutsideHouse), as for a stilt house's front door with its neighbors' walls all around, and keeps
		/// the side found to be (see DoorInfo.OutsideSide)
		/// </summary>
		/// <param name="info">The door, with its floor and facing</param>
		/// <param name="side">The fenced-in side, 1 for the side the door faces or -1 for behind it</param>
		/// <param name="why">Set to what it was told by, for the log</param>
		/// <returns>True when it's outside a house</returns>
		private static bool OutsideHouse(DoorInfo info, int side, out string why)
		{
			bool roofed = Village.Roofed(DoorGeometry.SidePoint(info, -side));
			bool foundBefore = (info.OutsideSide == side);
			bool outside = false;
			if (roofed)
			{
				OpenWay way = ReachesOpenGround(Village.Find(info.Floor), info, DoorGeometry.SidePoint(info, side));
				outside = DoorGeometry.OutsideHouse(true, way, !AnyWingOpen(info.Door), foundBefore);
				why = "its other side is roofed, and it reaches the open ground by " + OpenWayNote(way) + (foundBefore ? ", found outside a house before" : "");
			}
			else
			{
				why = "its other side has no roof";
			}
			if (outside)
			{
				info.OutsideSide = side;
			}
			else if (foundBefore)
			{
				info.OutsideSide = 0;
			}
			return(outside);
		}

		/// <summary>
		/// Writes to the log, in a test run or debug mode, and counts what a door's side that's fenced in, with no laid-out
		/// pen or field on either side, was taken for - a pen or the outside of a house (see OutsideHouse) - with how each
		/// side was judged. Written once for each door, and again whenever it's taken for the other
		/// </summary>
		/// <param name="info">The door, with its rooms worked out</param>
		/// <param name="side">The fenced-in side, 1 for the side the door faces or -1 for behind it</param>
		/// <param name="outside">Whether it was taken for the outside of a house</param>
		/// <param name="why">What that was told by</param>
		private static void NoteFencedSide(DoorInfo info, int side, bool outside, string why)
		{
			string taken = (outside ? "the outside of a house" : "a pen");
			if (taken == info.FencedSideNote)
			{
				return;
			}
			info.FencedSideNote = taken;
			TestLog.Count("Door sides fenced in with no pen or field laid out there, by what they're taken for", taken);
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Door: " + DoorName(info.Door) + ", " + (AnyWingOpen(info.Door) ? "open" : "shut") + ", has its side " + side + " fenced in with no pen or field laid out there, taken for " + taken + " - " + why + "; " + GateSideNote(info, 1) + "; " + GateSideNote(info, -1));
			}
		}

		/// <summary>
		/// Gets how many doors' info has been worked out this frame, starting the count again in a new frame
		/// </summary>
		/// <returns>How many</returns>
		private static int FrameRefreshes()
		{
			if (refreshFrame != Time.frameCount)
			{
				refreshFrame = Time.frameCount;
				frameRefreshes = 0;
			}
			return(frameRefreshes);
		}

		/// <summary>
		/// Works out which sides of an upright door other than a pen's gate are rooms from its sides' scores and, while
		/// all its wings are shut, the way to the open ground (see DoorGeometry.RoomSides) - so a door set back in a
		/// roofed porch, whose porch scores as walled in as the house, is told by the porch being open to the ground
		/// around the house, while the house reaches it only through its other doors (see ReachesOpenGround), like a
		/// barracks' other front door. While the door stands open it keeps the rooms last settled while it was shut (see
		/// DoorGeometry.ShutRoomSides), or goes by its scores until they have been. A shut door whose rooms aren't settled
		/// is looked at again no sooner than any other, once its info runs out (see GetInfo). The way to the open ground
		/// first making the rooms other than the scores do is written to the log and counted, and so is a door going back
		/// to its scores (see NoteOpenGroundRooms), and one whose navmesh doesn't match its being shut (see
		/// NoteStaleWays). A barracks' door's rooms are written to the
		/// log however they were worked out, whenever that changes (see LogBarracksSides). Its sides that are dead ends are
		/// found while it's shut too (see FindDeadEnds)
		/// </summary>
		/// <param name="info">The door, with its floor, facing and scores, given its rooms and dead ends</param>
		private static void FindRoomSides(DoorInfo info)
		{
			bool shut = !WingOpen(info.Door) && (info.Partner == null || !WingOpen(info.Partner));
			if (!shut)
			{
				if (info.SidesFoundShut)
				{
					info.FrontRoom = info.ShutFrontRoom;
					info.BackRoom = info.ShutBackRoom;
					LogBarracksSides(info, "open, as found shut", "open, keeping the rooms found the last time it was shut");
					return;
				}
				DoorGeometry.RoomSides(info.FrontScore, info.BackScore, false, false, out info.FrontRoom, out info.BackRoom);
				LogBarracksSides(info, "open, by its walls' scores", "open, with no rooms settled while it was shut yet, so by its walls' scores");
				return;
			}
			Village village = Village.Find(info.Floor);
			OpenWay frontWay = ReachesOpenGround(village, info, DoorGeometry.SidePoint(info, 1));
			OpenWay backWay = ReachesOpenGround(village, info, DoorGeometry.SidePoint(info, -1));
			bool settled = DoorGeometry.ShutRoomSides(info.FrontScore, info.BackScore, IsOpen(frontWay), IsOpen(backWay), info.SidesFoundShut, info.ShutFrontRoom, info.ShutBackRoom, out info.FrontRoom, out info.BackRoom);
			NoteStaleWays(info, settled, frontWay, backWay);
			if (settled)
			{
				NoteOpenGroundRooms(info, frontWay, backWay);
				info.SidesFoundShut = true;
				info.ShutFrontRoom = info.FrontRoom;
				info.ShutBackRoom = info.BackRoom;
			}
			NoteThroughOther(info, frontWay, backWay);
			FindDeadEnds(village, info, frontWay != OpenWay.None, backWay != OpenWay.None);
			if (info.Barracks != null && (TestLog.On || Player.m_debugMode))
			{
				string kind = (settled ? "shut, by the way to the open ground" : (info.SidesFoundShut ? "shut, not settled, as found shut before" : "shut, not settled, by its walls' scores"));
				string unsettled = (settled ? "" : (info.SidesFoundShut ? ", which settles nothing, so keeping the rooms found while it was shut before" : ", which settles nothing, so by its walls' scores"));
				LogBarracksSides(info, kind, "shut, the side it faces reaching the open ground by " + OpenWayNote(frontWay) + " and the side behind it by " + OpenWayNote(backWay) + unsettled);
			}
		}

		/// <summary>
		/// Writes to the log, in a test run or debug mode, and counts a shut door whose navmesh doesn't match it (see
		/// ReachesOpenGround) - a side's path to the open ground going through its own doorway, or both sides reaching the
		/// open ground, which settles nothing about its rooms (see DoorGeometry.ShutRoomSides), with the rooms it goes by.
		/// Written once for each door, and again whenever which of these it is changes
		/// </summary>
		/// <param name="info">The door, with its rooms just worked out with it shut, and before they're kept</param>
		/// <param name="settled">Whether its rooms are settled</param>
		/// <param name="frontWay">How the side it faces reached the open ground</param>
		/// <param name="backWay">How the side behind it did</param>
		private static void NoteStaleWays(DoorInfo info, bool settled, OpenWay frontWay, OpenWay backWay)
		{
			string note = null;
			if (!settled)
			{
				note = (info.SidesFoundShut ? "both sides reach it, so it keeps the rooms found while it was shut before" : "both sides reach it with no rooms found while it was shut before, so it goes by its walls' scores");
			}
			else if (frontWay == OpenWay.ThroughOwn || backWay == OpenWay.ThroughOwn)
			{
				note = "a side reaches it only through its own doorway, so that side is taken for cut off";
			}
			if (note == info.StaleWaysNote)
			{
				return;
			}
			info.StaleWaysNote = note;
			if (note == null)
			{
				return;
			}
			TestLog.Count("Shut doors whose navmesh leads to the open ground past them, by what's made of it", note);
			if (TestLog.On || Player.m_debugMode)
			{
				string sides = DoorGeometry.NotOuterWhy(info.FrontRoom, info.BackRoom, false, false) ?? ("its room " + (info.FrontRoom ? "in front" : "behind"));
				Plugin.Log.LogInfo("Door: " + DoorName(info.Door) + " is shut, but the navmesh leads to the open ground from the side it faces by " + OpenWayNote(frontWay) + " and from behind it by " + OpenWayNote(backWay) + " - " + note + ", giving " + sides + ", where its walls' scores are " + info.FrontScore + " in front and " + info.BackScore + " behind");
			}
		}

		/// <summary>
		/// Notes whether a shut door's settled rooms come from the way to the open ground (see DoorInfo.ByOpenGround),
		/// writing to the log and counting when it first makes them other than the scores do, and when the door goes back
		/// to its scores
		/// </summary>
		/// <param name="info">The door, with its scores and the rooms just worked out with it shut</param>
		/// <param name="frontWay">How the side it faces reached the open ground</param>
		/// <param name="backWay">How the side behind it did</param>
		private static void NoteOpenGroundRooms(DoorInfo info, OpenWay frontWay, OpenWay backWay)
		{
			bool byScoreFront = DoorGeometry.IsRoom(info.FrontScore, info.BackScore);
			bool byScoreBack = DoorGeometry.IsRoom(info.BackScore, info.FrontScore);
			bool byOpenGround = (info.FrontRoom != byScoreFront || info.BackRoom != byScoreBack);
			if (byOpenGround && !info.ByOpenGround)
			{
				string scored = DoorGeometry.NotOuterWhy(byScoreFront, byScoreBack, false, false) ?? ("its room " + (byScoreFront ? "in front" : "behind"));
				TestLog.Count("Door sides judged by the way to the open ground, by what the scores said", scored);
				if (TestLog.On || Player.m_debugMode)
				{
					OpenWay cutOff = (IsOpen(frontWay) ? backWay : frontWay);
					string through = ((cutOff == OpenWay.ThroughOther) ? " but through another of its house's doors" : ((cutOff == OpenWay.ThroughOwn) ? " but through its own doorway" : ""));
					Plugin.Log.LogInfo("Door: " + DoorName(info.Door) + " has its room " + (info.FrontRoom ? "in front" : "behind") + ", the side " + (IsOpen(frontWay) ? "it faces" : "behind it") + " having a whole path to the open ground while it's shut and the other none" + through + ", where its walls' scores of " + info.FrontScore + " in front and " + info.BackScore + " behind gave " + scored);
				}
			}
			else if (!byOpenGround && info.ByOpenGround)
			{
				string sides = DoorGeometry.NotOuterWhy(info.FrontRoom, info.BackRoom, false, false) ?? ("its room " + (info.FrontRoom ? "in front" : "behind"));
				TestLog.Count("Door sides back to their scores after the way to the open ground, by how each side reached it", "in front " + OpenWayNote(frontWay) + ", behind " + OpenWayNote(backWay));
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Door: " + DoorName(info.Door) + " goes back to its walls' scores of " + info.FrontScore + " in front and " + info.BackScore + " behind, giving " + sides + ", where the way to the open ground told its sides when it was last shut - shut now, its way to the open ground from the side it faces is " + OpenWayNote(frontWay) + " and from behind it " + OpenWayNote(backWay));
				}
			}
			info.ByOpenGround = byOpenGround;
		}

		/// <summary>
		/// Works out which sides of a shut door are dead ends - a part of its house with no way to the open ground and none
		/// to any other of the house's doors, like a tavern's closed-in balcony, so a viking who goes in can only come
		/// back out through this door. The ways to the other doors are only searched for once, and again when the house or
		/// its doors change, or after DeadEndLife (see CutOffFromDoors). A door shut for less than DeadEndSettle keeps the
		/// dead ends it had and is looked at again once it has been. Finding a dead end, or that a side isn't one anymore,
		/// is written to the log and counted, and working it out is timed for the test log's PerfLog
		/// </summary>
		/// <param name="village">The village the door stands in, or null</param>
		/// <param name="info">The door, shut, with its floor and facing, given its dead ends</param>
		/// <param name="frontReaches">Whether the side it faces has a way to the open ground, through another door or
		/// not</param>
		/// <param name="backReaches">Whether the side behind it has</param>
		private static void FindDeadEnds(Village village, DoorInfo info, bool frontReaches, bool backReaches)
		{
			if ((frontReaches && backReaches) || village == null || !village.HouseAround(info.Floor, HouseDoorPadding, out VillagePaths.House house))
			{
				SetDeadEnds(info, false, false);
				return;
			}
			List<Door> others = new List<Door>();
			foreach (ZNetView view in Village.DoorPieces(house))
			{
				Door other = view.GetComponent<Door>();
				if (other != null && other != info.Door && other != info.Partner)
				{
					others.Add(other);
				}
			}
			if (info.CutOffHouse != house.Center || Time.time >= info.CutOffUntil || !DoorGeometry.SameDoors(info.CutOffDoors, others))
			{
				info.CutOffHouse = house.Center;
				info.CutOffDoors = others;
				info.CutOffUntil = Time.time + DeadEndLife;
				info.FrontCutOff = null;
				info.BackCutOff = null;
			}
			bool searchFront = (!frontReaches && info.FrontCutOff == null);
			bool searchBack = (!backReaches && info.BackCutOff == null);
			if (searchFront || searchBack)
			{
				DoorStamp(info.Door, out float age);
				if (age < DeadEndSettle)
				{
					info.Until = Mathf.Min(info.Until, Time.time + DeadEndSettle);
					return;
				}
				long start = PerfLog.Start();
				if (searchFront)
				{
					info.FrontCutOff = CutOffFromDoors(DoorGeometry.SidePoint(info, 1), others);
				}
				if (searchBack)
				{
					info.BackCutOff = CutOffFromDoors(DoorGeometry.SidePoint(info, -1), others);
				}
				PerfLog.End(PerfLog.LifeGroup, "doors: dead ends", start);
			}
			SetDeadEnds(info, !frontReaches && info.FrontCutOff == true, !backReaches && info.BackCutOff == true);
		}

		/// <summary>
		/// Sets which sides of a door are dead ends, writing to the log and counting each side that changes
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="front">Whether the side it faces is one</param>
		/// <param name="back">Whether the side behind it is</param>
		private static void SetDeadEnds(DoorInfo info, bool front, bool back)
		{
			for (int side = 1; side >= -1; side -= 2)
			{
				bool was = ((side > 0) ? info.FrontDeadEnd : info.BackDeadEnd);
				bool now = ((side > 0) ? front : back);
				if (was == now)
				{
					continue;
				}
				TestLog.Count("Door sides found to be dead ends, or not to be anymore", (now ? "a dead end" : "not a dead end anymore"));
				if (TestLog.On || Player.m_debugMode)
				{
					string found = (now ? "a dead end, with no way to the open ground or to any of its house's " + info.CutOffDoors.Count + " other doors while it's shut" : "not a dead end anymore");
					Plugin.Log.LogInfo("Door: " + DoorName(info.Door) + " has the side " + ((side > 0) ? "it faces" : "behind it") + " at " + Coords.Of(DoorGeometry.SidePoint(info, side), "F1") + " as " + found);
				}
			}
			info.FrontDeadEnd = front;
			info.BackDeadEnd = back;
		}

		/// <summary>
		/// Checks whether a point beside a shut door is cut off from every other door of its house, having no whole path
		/// to either side of any of them - told by their wings alone, like in ReachesOpenGround. A house with no other
		/// doors has nothing to be cut off from. Each path is searched from the point (see PathSearch.HaveWayOut), so a
		/// small part of the house costs little to search
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="others">The house's other doors</param>
		/// <returns>True when it is, or null when it can't be told, with no navmesh at the point or on either side of one of
		/// the doors</returns>
		private static bool? CutOffFromDoors(Vector3 point, List<Door> others)
		{
			if (others.Count == 0)
			{
				return(false);
			}
			if (!NavmeshPoints.FindValidPoint(out Vector3 _, point, PathSnap, Pathfinding.AgentType.Humanoid))
			{
				return(null);
			}
			bool allFound = true;
			foreach (Door other in others)
			{
				Vector3 facing = other.transform.forward;
				facing.y = 0f;
				if (facing.sqrMagnitude < 0.0001f)
				{
					continue;
				}
				wingProbe.Floor = FindFloor(DoorwayMiddle(other));
				wingProbe.Facing = facing.normalized;
				bool found = false;
				for (int side = 1; side >= -1; side -= 2)
				{
					Vector3 beside = DoorGeometry.SidePoint(wingProbe, side);
					if (!NavmeshPoints.FindValidPoint(out Vector3 _, beside, PathSnap, Pathfinding.AgentType.Humanoid))
					{
						continue;
					}
					found = true;
					if (PathSearch.HaveWayOut(point, beside))
					{
						return(false);
					}
				}
				allFound &= found;
			}
			return(allFound ? true : (bool?)null);
		}

		/// <summary>
		/// Writes to the log and counts, in a test run or debug mode, a shut door with a side that reaches the open ground
		/// only through another of its house's doors (see ReachesOpenGround) and still isn't a room, going by its score
		/// (see DoorGeometry.RoomSides) - as for the hall side of a barracks' gate into its training room, whose hall is
		/// too big to score as walled in, so the hall is taken for the outside. Written once for each door and again
		/// whenever its sides or their scores change
		/// </summary>
		/// <param name="info">The door, with its scores and the rooms just worked out with it shut</param>
		/// <param name="frontWay">How the side it faces reached the open ground</param>
		/// <param name="backWay">How the side behind it did</param>
		private static void NoteThroughOther(DoorInfo info, OpenWay frontWay, OpenWay backWay)
		{
			if (!TestLog.On && !Player.m_debugMode)
			{
				return;
			}
			List<string> sides = new List<string>();
			List<string> keys = new List<string>();
			for (int side = 1; side >= -1; side -= 2)
			{
				OpenWay way = ((side > 0) ? frontWay : backWay);
				bool room = ((side > 0) ? info.FrontRoom : info.BackRoom);
				if (way != OpenWay.ThroughOther || room)
				{
					continue;
				}
				OpenWay otherWay = ((side > 0) ? backWay : frontWay);
				bool otherRoom = ((side > 0) ? info.BackRoom : info.FrontRoom);
				int score = ((side > 0) ? info.FrontScore : info.BackScore);
				int otherScore = ((side > 0) ? info.BackScore : info.FrontScore);
				sides.Add("the side " + ((side > 0) ? "it faces" : "behind it") + " at " + Coords.Of(DoorGeometry.SidePoint(info, side), "F1") + " scoring " + score + ", under the " + RoomScore + " a room takes, its other side reaching the open ground by " + OpenWayNote(otherWay) + " and scoring " + otherScore + ", " + (otherRoom ? "a room" : "not a room"));
				keys.Add(otherRoom ? "the other side a room" : "the other side not a room");
			}
			if (sides.Count == 0)
			{
				info.ThroughOtherNote = null;
				return;
			}
			string note = string.Join("; ", sides);
			if (note == info.ThroughOtherNote)
			{
				return;
			}
			info.ThroughOtherNote = note;
			foreach (string key in keys)
			{
				TestLog.Count("Shut door sides reaching the open ground only through another door, not taken for rooms", key);
			}
			Plugin.Log.LogInfo("Door: " + DoorName(info.Door) + " is shut with a side reaching the open ground only through another of its house's doors, which isn't taken for a room - " + note);
		}

		/// <summary>
		/// Writes to the log how a city barracks' door's rooms were worked out (see FindRoomSides) - which sides are rooms,
		/// whether it stood open or shut, and with it shut how each side reached the open ground (see OpenWayNote) - so
		/// the log shows whether a porch in front of a barracks' front door is taken for its room because the door stands
		/// open all day (see KeptOpen) or because a long search took the hall behind it to be out in the open (see
		/// ReachesOpenGround). Written once for each door and again whenever it changes, in a test run or debug mode, and
		/// counted
		/// </summary>
		/// <param name="info">The door, with its rooms just worked out</param>
		/// <param name="kind">How they were worked out, for the totals, like "open, by its walls' scores"</param>
		/// <param name="how">How they were worked out, for the log, like "shut, the side it faces reaching the open
		/// ground by a whole path and the side behind it by no way"</param>
		private static void LogBarracksSides(DoorInfo info, string kind, string how)
		{
			if (info.Barracks == null || (!TestLog.On && !Player.m_debugMode))
			{
				return;
			}
			string sides = DoorGeometry.NotOuterWhy(info.FrontRoom, info.BackRoom, false, false) ?? ("its room " + (info.FrontRoom ? "in front" : "behind"));
			string note = sides + " - " + how + ", where its walls' scores are " + info.FrontScore + " in front and " + info.BackScore + " behind";
			if (note == info.BarracksSides)
			{
				return;
			}
			info.BarracksSides = note;
			TestLog.Count("Barracks door sides worked out, by how", kind);
			Plugin.Log.LogInfo("Door: " + DoorName(info.Door) + " in a city's barracks, facing " + Coords.Of(DoorGeometry.SidePoint(info, 1), "F1") + " and with " + Coords.Of(DoorGeometry.SidePoint(info, -1), "F1") + " behind it, has " + note);
		}

		/// <summary>
		/// How a point beside a shut door reaches its village's open ground (see ReachesOpenGround) - not at all, by a whole
		/// path, by a long search that takes it to be out in the open, only through another of its house's doors, or only
		/// through its own doorway, on navmesh built before it shut
		/// </summary>
		internal enum OpenWay
		{
			None,
			WholePath,
			LongSearch,
			ThroughOther,
			ThroughOwn
		}

		/// <summary>
		/// Finds whether a point beside a shut door has a way of its own to its village's open ground (see
		/// Village.RallyPoint) - a whole navmesh path there that doesn't go through the door's own doorway or that of
		/// another of its house's doors (see DoorGeometry.CrossesDoorway), or more navmesh around it than a house's rooms
		/// hold (see PathSearch.WayOrOpen). A house's hall reaching the open ground only through another door standing
		/// open, like a barracks' other front door, is cut off by this one, so it's still the room and a porch in front of
		/// the door is outside. So is a hall whose path goes through this door, since the navmesh lags behind a door
		/// that has just shut
		/// </summary>
		/// <remarks>
		/// The house's other doors are told by their wings alone, with no info worked out for them, so working out one
		/// door's sides never works out another's
		/// </remarks>
		/// <param name="village">The village the door stands in, or null</param>
		/// <param name="info">The door, shut, with its floor and facing</param>
		/// <param name="point">The point</param>
		/// <returns>How it reaches it, or None outside a village</returns>
		private static OpenWay ReachesOpenGround(Village village, DoorInfo info, Vector3 point)
		{
			if (village == null || !PathSearch.WayOrOpen(point, village.RallyPoint(), openPath))
			{
				return(OpenWay.None);
			}
			// A spot taken to be out in the open by a long search has no path to look along
			if (openPath.Count < 2)
			{
				return(OpenWay.LongSearch);
			}
			if (DoorGeometry.CrossesDoorway(info, openPath))
			{
				return(OpenWay.ThroughOwn);
			}
			if (!village.HouseAround(info.Floor, HouseDoorPadding, out VillagePaths.House house))
			{
				return(OpenWay.WholePath);
			}
			foreach (ZNetView view in Village.DoorPieces(house))
			{
				Door other = view.GetComponent<Door>();
				if (other == null || other == info.Door || other == info.Partner)
				{
					continue;
				}
				Vector3 middle = DoorwayMiddle(other);
				Vector3 facing = other.transform.forward;
				facing.y = 0f;
				if (facing.sqrMagnitude < 0.0001f || !Village.InHouse(house, middle, HouseDoorPadding))
				{
					continue;
				}
				wingProbe.Floor = middle;
				wingProbe.Facing = facing.normalized;
				if (DoorGeometry.CrossesDoorway(wingProbe, openPath))
				{
					return(OpenWay.ThroughOther);
				}
			}
			return(OpenWay.WholePath);
		}

		/// <summary>
		/// Checks whether a way to the open ground is one of the side's own rather than one through a doorway or none
		/// </summary>
		/// <param name="way">The way (see ReachesOpenGround)</param>
		/// <returns>True when it is</returns>
		internal static bool IsOpen(OpenWay way)
		{
			return(way == OpenWay.WholePath || way == OpenWay.LongSearch);
		}

		/// <summary>
		/// Names how a point beside a door reached its village's open ground (see ReachesOpenGround), for the log and the
		/// totals
		/// </summary>
		/// <param name="way">How it reached it</param>
		/// <returns>The name, like "a whole path" or "no way"</returns>
		internal static string OpenWayNote(OpenWay way)
		{
			switch (way)
			{
				case OpenWay.WholePath:
					return("a whole path");
				case OpenWay.LongSearch:
					return("a long search");
				case OpenWay.ThroughOther:
					return("a path only through another door");
				case OpenWay.ThroughOwn:
					return("a path only through its own doorway");
				default:
					return("no way");
			}
		}

		/// <summary>
		/// Finds the other wing of a double door - a door that stands beside this one as its other wing (see
		/// DoorGeometry.PairsWith), with nothing between the two but their leaves (see OnlyLeavesBetween). Neither is a
		/// door a player closed to the vikings, which stays a wall to them
		/// </summary>
		/// <param name="door">The door</param>
		/// <returns>The other wing, or null when the door has none</returns>
		private static Door FindPartner(Door door)
		{
			if (ClosedToVikings(door))
			{
				return(null);
			}
			Vector3 position = door.transform.position;
			Vector3 forward = door.transform.forward;
			foreach (Door other in doors)
			{
				if (!other || other == door || other.m_nview == null || !other.m_nview.IsValid() || ClosedToVikings(other))
				{
					continue;
				}
				if (DoorGeometry.PairsWith(position, forward, other.transform.position, other.transform.forward) && OnlyLeavesBetween(door, other))
				{
					return(other);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether nothing stands between two doors' middles but their leaves, the parts of them the game swings,
		/// which tells the wings of one doorway from two doors with their frames between them
		/// </summary>
		/// <remarks>
		/// The line runs from the door with the lower instance ID to the other, so it's the same line whichever of them
		/// asks, half a meter above their positions, clear of a floor under a door whose position is at its foot
		/// </remarks>
		/// <param name="door">One door</param>
		/// <param name="other">The other</param>
		/// <returns>True when nothing else does</returns>
		private static bool OnlyLeavesBetween(Door door, Door other)
		{
			bool doorFirst = (door.GetInstanceID() < other.GetInstanceID());
			Vector3 from = (doorFirst ? door : other).transform.position + Vector3.up * 0.5f;
			Vector3 to = (doorFirst ? other : door).transform.position + Vector3.up * 0.5f;
			Vector3 line = to - from;
			float length = line.magnitude;
			if (length < 0.01f)
			{
				return(false);
			}
			int count = Physics.RaycastNonAlloc(from, line / length, clearHits, length, PieceMask(), QueryTriggerInteraction.Ignore);
			for (int i = 0; i < count; i++)
			{
				Collider hit = clearHits[i].collider;
				bool leaf = (hit.attachedRigidbody != null && (hit.transform.IsChildOf(door.transform) || hit.transform.IsChildOf(other.transform)));
				if (!leaf)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Finds the floor under the middle of a doorway - the ground or floor piece under the door's doorway middle (see
		/// DoorwayMiddle), or under the point between a double door's wings
		/// </summary>
		/// <remarks>
		/// A wooden door's position is in the middle of its doorway a meter up, inside the closed door's collider,
		/// which a ray cast from inside doesn't hit, so the ray starts just above the point rather than over the top of
		/// the door. A wooden gate's is in the middle of its own wing a meter up, so the point between a pair of them is
		/// where their leaves meet. An ashwood door's position is on its floor at one end of its frame, by its hinge, so
		/// its middle is a meter along its width from there, on the floor
		/// </remarks>
		/// <param name="position">The door's doorway middle, or the point between a double door's wings</param>
		/// <returns>The floor, or the position when nothing is under it</returns>
		private static Vector3 FindFloor(Vector3 position)
		{
			int mask = PieceMask() | LayerMask.GetMask("terrain", "Default", "static_solid");
			if (Physics.Raycast(position + Vector3.up * 0.05f, Vector3.down, out RaycastHit hit, 3f, mask))
			{
				return(hit.point);
			}
			return(position);
		}

		/// <summary>
		/// Measures how far a doorway's frame stands from its middle on its narrower side - the nearest building piece,
		/// rock or ground along the door's plane to either side, at each of the ClearHeights above its floor - leaving out
		/// the door's own leaf, or both of a double door's, which swing, and which a closed one's rays start inside of
		/// anyway
		/// </summary>
		/// <remarks>
		/// A door's leaf is the part of it with a Rigidbody, which the game's doors swing - a wooden door's frame has none
		/// </remarks>
		/// <param name="door">The door</param>
		/// <param name="info">The door, with its wings, floor and facing</param>
		/// <returns>The distance in meters, or ClearReach when nothing is that near</returns>
		private static float MeasureClearHalf(Door door, DoorInfo info)
		{
			int mask = PieceMask() | LayerMask.GetMask("terrain", "Default", "static_solid");
			Vector3 across = Vector3.Cross(Vector3.up, info.Facing);
			float clear = ClearReach;
			foreach (float height in ClearHeights)
			{
				Vector3 origin = info.Floor + Vector3.up * height;
				for (int side = -1; side <= 1; side += 2)
				{
					int count = Physics.RaycastNonAlloc(origin, across * side, clearHits, ClearReach, mask, QueryTriggerInteraction.Ignore);
					for (int i = 0; i < count; i++)
					{
						Collider hit = clearHits[i].collider;
						bool leaf = (hit.attachedRigidbody != null && IsWingPart(hit.transform, door, info));
						if (!leaf && clearHits[i].distance < clear)
						{
							clear = clearHits[i].distance;
						}
					}
				}
			}
			return(clear);
		}

		/// <summary>
		/// Scores how walled in a side of a door is - one for each of WallRays level rays from the point just out
		/// from the door that hits a building piece, and one for a roof overhead
		/// </summary>
		/// <param name="info">The door, with its floor and facing</param>
		/// <param name="side">1 for the side the door faces or -1 for behind it</param>
		/// <returns>The score</returns>
		private static int SideScore(DoorInfo info, int side)
		{
			Vector3 origin = DoorGeometry.SidePoint(info, side) + Vector3.up * WallRayHeight;
			int mask = PieceMask();
			int score = 0;
			for (int i = 0; i < WallRays; i++)
			{
				Vector3 direction = Quaternion.Euler(0f, i * 360f / WallRays, 0f) * info.Facing;
				if (Physics.Raycast(origin, direction, WallReach, mask))
				{
					score++;
				}
			}
			if (Physics.Raycast(origin, Vector3.up, RoofReach, mask))
			{
				score++;
			}
			return(score);
		}

		/// <summary>
		/// The layer mask of building pieces, looked up the first time
		/// </summary>
		/// <returns>The mask</returns>
		private static int PieceMask()
		{
			if (pieceMask == 0)
			{
				pieceMask = LayerMask.GetMask("piece");
			}
			return(pieceMask);
		}
	}

	/// <summary>
	/// The rules VikingDoors works a doorway out by - where a point stands against a door, which side is a room, when a
	/// viking walks through, opens a door or is through it, and how long it waits at one
	/// </summary>
	internal static class DoorGeometry
	{
		/// <summary>
		/// The point on the floor StepOut from a door's middle on one side
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="side">1 for the side the door faces or -1 for behind it</param>
		/// <returns>The point</returns>
		internal static Vector3 SidePoint(VikingDoors.DoorInfo info, int side)
		{
			return(info.Floor + info.Facing * (side * VikingDoors.StepOut));
		}

		/// <summary>
		/// Works out how far a door piece's doorway middle stands from its position along its own x - halfway between
		/// the farthest of its snap points either way along it, which stand at the ends of its width. The middle between
		/// the two ends, rather than the average of every snap point, since a gate has more of them at one end than the
		/// other
		/// </summary>
		/// <param name="across">Where each of its snap points stands along its own x, in meters</param>
		/// <returns>The distance in meters, below 0 toward its own -x, or 0 with no snap points</returns>
		internal static float SpanMiddle(List<float> across)
		{
			if (across.Count == 0)
			{
				return(0f);
			}
			float low = float.MaxValue;
			float high = float.MinValue;
			foreach (float x in across)
			{
				low = Mathf.Min(low, x);
				high = Mathf.Max(high, x);
			}
			return((low + high) * 0.5f);
		}

		/// <summary>
		/// Checks whether a navmesh path ends near enough to the point it goes to to reach it - whole, or ending within
		/// VikingDoors.SpotReach of it seen from above and less than VikingDoors.UpperFloorRise above or below it, on its
		/// floor rather than the one under or over it
		/// </summary>
		/// <param name="whole">Whether the path is whole</param>
		/// <param name="end">Where the path ends</param>
		/// <param name="point">The point it goes to</param>
		/// <returns>True when it does</returns>
		internal static bool EndsNear(bool whole, Vector3 end, Vector3 point)
		{
			if (whole)
			{
				return(true);
			}
			return(Utils.DistanceXZ(end, point) <= VikingDoors.SpotReach && Mathf.Abs(point.y - end.y) < VikingDoors.UpperFloorRise);
		}

		/// <summary>
		/// Checks whether a target seen from inside a room's shut door is only walked to from outside the room - the
		/// path from just inside the door ends short of it and the one from just outside ends near it (see EndsNear), as
		/// for a beehive behind a farmhouse's low wall
		/// </summary>
		/// <param name="insideEnd">Where the path from just inside the door ends</param>
		/// <param name="outsideEnd">Where the path from just outside the door ends</param>
		/// <param name="target">The target</param>
		/// <returns>True when it is</returns>
		internal static bool ReachedOnlyFromOutside(Vector3 insideEnd, Vector3 outsideEnd, Vector3 target)
		{
			return(!EndsNear(false, insideEnd, target) && EndsNear(false, outsideEnd, target));
		}

		/// <summary>
		/// Checks whether a spot seen from inside a door is past the walls of the house the door's room is in, as for a
		/// viking out by a house whose wall is broken. A side of the door that's outside the house isn't a room in it, so
		/// nothing is past it
		/// </summary>
		/// <param name="house">The house</param>
		/// <param name="inside">The point just inside the door</param>
		/// <param name="spot">The spot</param>
		/// <param name="padding">How far past the walls still counts as in the house, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool PastHouse(VillagePaths.House house, Vector3 inside, Vector3 spot, float padding)
		{
			return(Village.InHouse(house, inside, 0f) && !Village.InHouse(house, spot, padding));
		}

		/// <summary>
		/// Gives the ends of the lines a pen is looked across at from just inside its gate toward a point, at one of the
		/// PenSightHeights - always the point that height above its own floor, and for a point higher than the floor
		/// inside the gate, the point that height above the gate's floor too. A line that climbs with the ground outside
		/// the fence passes over its top, which a level one runs into, while one level with the gate's floor runs under
		/// a fence on ground lower than it, which the one following the point runs into - and the building pieces looked
		/// for don't include the ground, so a point in a pen on a slope still sees the gate along both
		/// </summary>
		/// <param name="inside">The point on the floor just inside the gate</param>
		/// <param name="point">The point on its floor</param>
		/// <param name="height">How far above the floor the lines run, in meters</param>
		/// <param name="ends">Given the ends, with room for 2</param>
		/// <returns>How many ends were given</returns>
		internal static int PenSightEnds(Vector3 inside, Vector3 point, float height, Vector3[] ends)
		{
			ends[0] = point + Vector3.up * height;
			if (point.y <= inside.y)
			{
				return(1);
			}
			ends[1] = new Vector3(point.x, inside.y + height, point.z);
			return(2);
		}

		/// <summary>
		/// Gives the points on a body a room is looked into at from a point on the floor - the body's middle, and its
		/// shoulders, a body radius to either side across the line to it seen from above, at its own height. A thin pole
		/// or sign in the line to its middle then doesn't hide a body whose shoulder is in sight. Only the middle is given
		/// for a body at the point looked from, with no line to be across
		/// </summary>
		/// <param name="from">The point looked from, like the point just inside a door</param>
		/// <param name="to">Where the body stands</param>
		/// <param name="radius">The body's radius, in meters</param>
		/// <param name="points">Given the points, with room for 3</param>
		/// <returns>How many points were given</returns>
		internal static int BodySightPoints(Vector3 from, Vector3 to, float radius, Vector3[] points)
		{
			points[0] = to;
			Vector3 line = new Vector3(to.x - from.x, 0f, to.z - from.z);
			float length = line.magnitude;
			if (length < 0.01f)
			{
				return(1);
			}
			Vector3 across = new Vector3(-line.z, 0f, line.x) * (radius / length);
			points[1] = to + across;
			points[2] = to - across;
			return(3);
		}

		/// <summary>
		/// Checks whether two doors stand as the two wings of a double door - facing opposite ways, within PairOffset of
		/// each other's height, and each within PairOffset of the other's plane and PairSpacingMin to PairSpacingMax to
		/// its left as it faces, the side a door's leaf reaches across to from its hinge, the way a wooden gate's does
		/// </summary>
		/// <param name="position">One door's position</param>
		/// <param name="forward">Its forward direction</param>
		/// <param name="otherPosition">The other door's position</param>
		/// <param name="otherForward">The other's forward direction</param>
		/// <returns>True when they do</returns>
		internal static bool PairsWith(Vector3 position, Vector3 forward, Vector3 otherPosition, Vector3 otherForward)
		{
			Vector3 facing = new Vector3(forward.x, 0f, forward.z);
			Vector3 otherFacing = new Vector3(otherForward.x, 0f, otherForward.z);
			if (facing.sqrMagnitude < 0.0001f || otherFacing.sqrMagnitude < 0.0001f)
			{
				return(false);
			}
			facing.Normalize();
			otherFacing.Normalize();
			if (Vector3.Dot(facing, otherFacing) > -VikingDoors.PairFacing || Mathf.Abs(otherPosition.y - position.y) > VikingDoors.PairOffset)
			{
				return(false);
			}
			return(OnLeafSide(position, facing, otherPosition) && OnLeafSide(otherPosition, otherFacing, position));
		}

		/// <summary>
		/// Checks whether a point stands where a double door's other wing would, for one wing - within PairOffset of its
		/// plane and PairSpacingMin to PairSpacingMax to its left as it faces
		/// </summary>
		/// <param name="position">The wing's position</param>
		/// <param name="facing">Its forward direction, level and of length 1</param>
		/// <param name="point">The point</param>
		/// <returns>True when it does</returns>
		private static bool OnLeafSide(Vector3 position, Vector3 facing, Vector3 point)
		{
			Vector3 offset = point - position;
			offset.y = 0f;
			if (Mathf.Abs(Vector3.Dot(offset, facing)) > VikingDoors.PairOffset)
			{
				return(false);
			}
			float left = -Vector3.Dot(offset, Vector3.Cross(Vector3.up, facing));
			return(left >= VikingDoors.PairSpacingMin && left <= VikingDoors.PairSpacingMax);
		}

		/// <summary>
		/// How far out from a door's plane a point is, toward one side
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="side">1 for the side the door faces or -1 for behind it</param>
		/// <param name="point">The point</param>
		/// <returns>The distance in meters, below 0 on the other side</returns>
		internal static float Along(VikingDoors.DoorInfo info, int side, Vector3 point)
		{
			Vector3 offset = point - info.Floor;
			offset.y = 0f;
			return(Vector3.Dot(offset, info.Facing) * side);
		}

		/// <summary>
		/// Brings a point on an upper floor down to a door's floor - the same spot seen from above, at the floor's
		/// height - for a point more than UpperFloorRise above it
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="floor">The door's floor</param>
		/// <param name="down">Given the point brought down, or the point itself when it isn't on an upper floor</param>
		/// <returns>True when it's on an upper floor</returns>
		internal static bool OverFloor(Vector3 point, Vector3 floor, out Vector3 down)
		{
			down = point;
			if (point.y - floor.y <= VikingDoors.UpperFloorRise)
			{
				return(false);
			}
			down = new Vector3(point.x, floor.y, point.z);
			return(true);
		}

		/// <summary>
		/// How far a point is to the side of a doorway's middle, along the door's plane
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="point">The point</param>
		/// <returns>The distance in meters, below 0 on one side</returns>
		internal static float Lateral(VikingDoors.DoorInfo info, Vector3 point)
		{
			Vector3 offset = point - info.Floor;
			offset.y = 0f;
			return(Vector3.Dot(offset, Vector3.Cross(Vector3.up, info.Facing)));
		}

		/// <summary>
		/// Works out how far to the side of a doorway's middle a viking keeps to its right going through it, along the
		/// door's plane the way Lateral measures it - KeepRight, or less when its body would come nearer the doorway's
		/// frame than LeafRoom and FrameMargin, and through the middle when that leaves it less than KeepRightMin. A
		/// wooden door's frame stands 0.7m from its middle, which leaves a viking's body no room to keep right
		/// </summary>
		/// <param name="fromSide">The side of the door it comes from</param>
		/// <param name="clearHalf">How far the doorway's frame stands from its middle on its narrower side, in meters</param>
		/// <param name="bodyRadius">The viking's body radius, in meters</param>
		/// <returns>The distance in meters, below 0 on one side</returns>
		internal static float KeepRightLane(int fromSide, float clearHalf, float bodyRadius)
		{
			float room = Mathf.Min(VikingDoors.KeepRight, clearHalf - bodyRadius - VikingDoors.LeafRoom - VikingDoors.FrameMargin);
			if (room < VikingDoors.KeepRightMin)
			{
				return(0f);
			}
			// Going toward -fromSide, its right is -fromSide times the way Lateral counts up
			return(-fromSide * room);
		}

		/// <summary>
		/// Works out how far to either side of a doorway's middle a viking's middle can go through it - leaving its body
		/// LeafRoom and FrameMargin from the frame
		/// </summary>
		/// <param name="clearHalf">How far the doorway's frame stands from its middle on its narrower side, in meters</param>
		/// <param name="bodyRadius">The viking's body radius, in meters</param>
		/// <returns>The distance in meters, below 0 when its body doesn't fit</returns>
		internal static float LaneReach(float clearHalf, float bodyRadius)
		{
			return(clearHalf - bodyRadius - VikingDoors.LeafRoom - VikingDoors.FrameMargin);
		}

		/// <summary>
		/// Checks whether a doorway is wide enough for more than one lane through it (see DoorLanes) - a lane LaneSpacing
		/// to either side of its middle fits, as through a pair of wooden gates
		/// </summary>
		/// <param name="clearHalf">How far the doorway's frame stands from its middle on its narrower side, in meters</param>
		/// <param name="bodyRadius">The viking's body radius, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool WideDoorway(float clearHalf, float bodyRadius)
		{
			return(LaneReach(clearHalf, bodyRadius) >= VikingDoors.LaneSpacing);
		}

		/// <summary>
		/// Works out the lanes a viking can go through a doorway in, each by how far to the side of its middle it runs,
		/// the way Lateral measures it - through the middle with no one around, to the right of it with anyone around (see
		/// KeepRightLane), and in a wide doorway (see WideDoorway) with no one coming the other way, every LaneSpacing
		/// across its width, so several go through abreast. With someone coming the other way, a wide doorway's lanes
		/// are those on the viking's right, from KeepRightLane out every LaneSpacing, leaving its left to them
		/// </summary>
		/// <param name="fromSide">The side of the door it comes from</param>
		/// <param name="clearHalf">How far the doorway's frame stands from its middle on its narrower side, in meters</param>
		/// <param name="bodyRadius">The viking's body radius, in meters</param>
		/// <param name="company">Whether anyone else is around the doorway</param>
		/// <param name="oneWay">Whether no one's coming the other way</param>
		/// <param name="lanes">Given the lanes, cleared first, nearest its left first</param>
		internal static void DoorLanes(int fromSide, float clearHalf, float bodyRadius, bool company, bool oneWay, List<float> lanes)
		{
			lanes.Clear();
			if (!company)
			{
				lanes.Add(0f);
				return;
			}
			float reach = LaneReach(clearHalf, bodyRadius);
			float keep = KeepRightLane(fromSide, clearHalf, bodyRadius);
			// Going toward -fromSide, its right is -fromSide times the way Lateral counts up
			float right = -fromSide;
			if (!WideDoorway(clearHalf, bodyRadius))
			{
				lanes.Add(keep);
				return;
			}
			if (oneWay)
			{
				int count = Mathf.FloorToInt(reach / VikingDoors.LaneSpacing);
				for (int i = -count; i <= count; i++)
				{
					lanes.Add(right * i * VikingDoors.LaneSpacing);
				}
				return;
			}
			for (float offset = Mathf.Abs(keep); offset <= reach; offset += VikingDoors.LaneSpacing)
			{
				lanes.Add(right * offset);
			}
		}

		/// <summary>
		/// Picks the lane through a doorway a viking goes through - the free one nearest where it stands across the
		/// doorway, or the nearest one when none is free
		/// </summary>
		/// <param name="lanes">The lanes, each by how far to the side of the doorway's middle it runs (see Lateral)</param>
		/// <param name="lateral">How far to the side of the doorway's middle the viking stands</param>
		/// <param name="taken">Whether each lane is taken, by the same index</param>
		/// <returns>The lane's index</returns>
		internal static int PickLane(List<float> lanes, float lateral, List<bool> taken)
		{
			int best = -1;
			int nearest = 0;
			for (int i = 0; i < lanes.Count; i++)
			{
				float distance = Mathf.Abs(lanes[i] - lateral);
				if (distance < Mathf.Abs(lanes[nearest] - lateral))
				{
					nearest = i;
				}
				if (!taken[i] && (best < 0 || distance < Mathf.Abs(lanes[best] - lateral)))
				{
					best = i;
				}
			}
			return((best >= 0) ? best : nearest);
		}

		/// <summary>
		/// Finds where a viking waits for its lane through a wide doorway to clear (see WideDoorway) - behind the lane's
		/// point before the door, WaitBack farther out, since the lanes take the doorway's whole width
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="side">The side of the door the viking comes from</param>
		/// <param name="lane">How far to the side of the doorway's middle its lane runs</param>
		/// <returns>The spot</returns>
		internal static Vector3 WaitBehind(VikingDoors.DoorInfo info, int side, float lane)
		{
			return(LanePoint(info, side, lane) + info.Facing * (side * VikingDoors.WaitBack));
		}

		/// <summary>
		/// Checks whether a path goes through a doorway, either way - crossing the door's plane within BackThroughWidth
		/// of the doorway's middle and FloorReach of its height, the way BackOutCorner tells a path through it
		/// </summary>
		/// <param name="info">The door, with its middle in Floor and its facing</param>
		/// <param name="path">The path's corners</param>
		/// <returns>True when it does</returns>
		internal static bool CrossesDoorway(VikingDoors.DoorInfo info, List<Vector3> path)
		{
			for (int i = 1; i < path.Count; i++)
			{
				float from = Along(info, 1, path[i - 1]);
				float to = Along(info, 1, path[i]);
				if ((from > 0f) == (to > 0f))
				{
					continue;
				}
				Vector3 crossing = Vector3.Lerp(path[i - 1], path[i], from / (from - to));
				if (Mathf.Abs(Lateral(info, crossing)) <= VikingDoors.BackThroughWidth && Mathf.Abs(crossing.y - info.Floor.y) < VikingDoors.FloorReach)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a viking stands in line with its way through a doorway to walk straight through - within
		/// LineUpWidth of it to either side, and no farther from the doorway's middle than LineUpWidth, or LineUpOuter
		/// past its way when that's farther. Kept right, its way runs close enough to the doorway's edge that from wide of
		/// it the viking would walk into the door frame at a slant, its middle clearing it while its body doesn't
		/// </summary>
		/// <param name="lateral">How far to the side of the doorway's middle it stands (see Lateral)</param>
		/// <param name="lane">How far to the side of the doorway's middle its way through runs</param>
		/// <returns>True when it is</returns>
		internal static bool LinedUp(float lateral, float lane)
		{
			float widest = Mathf.Max(VikingDoors.LineUpWidth, Mathf.Abs(lane) + VikingDoors.LineUpOuter);
			return(Mathf.Abs(lateral - lane) <= VikingDoors.LineUpWidth && Mathf.Abs(lateral) <= widest);
		}

		/// <summary>
		/// Checks whether a viking crossing a doorway has drifted aside short of it, where walking on would take it into
		/// the door frame - more than LineUpDrift to the side of its way through, with its body not yet in the doorway
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="side">The side of the door the viking comes from</param>
		/// <param name="position">Where the viking stands</param>
		/// <param name="lane">How far to the side of the doorway's middle its way through runs</param>
		/// <returns>True when it has</returns>
		internal static bool DriftedAside(VikingDoors.DoorInfo info, int side, Vector3 position, float lane)
		{
			return(Along(info, side, position) > VikingDoors.BodyRadius && Mathf.Abs(Lateral(info, position) - lane) > VikingDoors.LineUpDrift);
		}

		/// <summary>
		/// The point StepOut from a door on one side, a distance to the side of its middle
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="side">1 for the side the door faces or -1 for behind it</param>
		/// <param name="lane">How far to the side of the doorway's middle, the way Lateral measures it</param>
		/// <returns>The point</returns>
		internal static Vector3 LanePoint(VikingDoors.DoorInfo info, int side, float lane)
		{
			return(SidePoint(info, side) + Vector3.Cross(Vector3.up, info.Facing) * lane);
		}

		/// <summary>
		/// Checks whether someone standing in a doorway is in a viking's way through it - closer than LaneClear to the
		/// side of the doorway's middle it goes through at
		/// </summary>
		/// <param name="lateral">How far to the side of the doorway's middle they stand (see Lateral)</param>
		/// <param name="lane">How far to the side the viking goes through</param>
		/// <returns>True when they are</returns>
		internal static bool InLane(float lateral, float lane)
		{
			return(Mathf.Abs(lateral - lane) < VikingDoors.LaneClear);
		}

		/// <summary>
		/// Finds where a viking waits for a doorway to clear - beside the point before the door on its side, toward the
		/// side it's on already, or away from the door's leaf when that stands open on its side, out of the way of whoever
		/// comes through
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="side">The side of the door the viking comes from</param>
		/// <param name="position">Where the viking stands</param>
		/// <param name="away">Which way is away from the open leaf (see AwayFromLeaf), or 0 with none on its side</param>
		/// <returns>The spot</returns>
		internal static Vector3 WaitSpot(VikingDoors.DoorInfo info, int side, Vector3 position, int away)
		{
			Vector3 across = Vector3.Cross(Vector3.up, info.Facing);
			float sign = ((away != 0) ? away : ((Lateral(info, position) >= 0f) ? 1f : -1f));
			return(SidePoint(info, side) + across * (sign * VikingDoors.WaitAside));
		}

		/// <summary>
		/// Checks whether a side of a door is a room, from how walled in it and the other side are - RoomScore, or
		/// PartRoomScore when the other side scores no more than OpenScore
		/// </summary>
		/// <param name="score">The side's score</param>
		/// <param name="otherScore">The other side's score</param>
		/// <returns>True when it's a room</returns>
		internal static bool IsRoom(int score, int otherScore)
		{
			return(score >= VikingDoors.RoomScore || (score >= VikingDoors.PartRoomScore && otherScore <= VikingDoors.OpenScore));
		}

		/// <summary>
		/// Works out which sides of a door are rooms - with the door shut, a side with a whole path to the village's open
		/// ground while the other has none is outside, and the other side, cut off by the door, is a room, however walled
		/// in either scores, as for a door set back in a roofed porch. Otherwise each side goes by its score (see IsRoom)
		/// </summary>
		/// <param name="frontScore">The score of the side the door faces</param>
		/// <param name="backScore">The score of the side behind it</param>
		/// <param name="frontReachesOpen">Whether the side it faces has a whole path to the open ground while it's
		/// shut</param>
		/// <param name="backReachesOpen">Whether the side behind it has one</param>
		/// <param name="frontRoom">Set to whether the side it faces is a room</param>
		/// <param name="backRoom">Set to whether the side behind it is a room</param>
		internal static void RoomSides(int frontScore, int backScore, bool frontReachesOpen, bool backReachesOpen, out bool frontRoom, out bool backRoom)
		{
			if (frontReachesOpen != backReachesOpen)
			{
				frontRoom = !frontReachesOpen;
				backRoom = !backReachesOpen;
				return;
			}
			frontRoom = IsRoom(frontScore, backScore);
			backRoom = IsRoom(backScore, frontScore);
		}

		/// <summary>
		/// Works out which sides of a shut door are rooms (see RoomSides), and whether that's settled, to be kept while the
		/// door stands open. A shut door cuts its house off from the ground outside, so both sides reaching the open
		/// ground mostly means the navmesh around it was built before it shut or before its house's walls stood, and
		/// settles nothing - the rooms found while it was shut before still hold, or without any, each side goes by its
		/// score for now
		/// </summary>
		/// <param name="frontScore">The score of the side the door faces</param>
		/// <param name="backScore">The score of the side behind it</param>
		/// <param name="frontReachesOpen">Whether the side it faces has a way to the open ground</param>
		/// <param name="backReachesOpen">Whether the side behind it has one</param>
		/// <param name="foundBefore">Whether its rooms were settled while it was shut before</param>
		/// <param name="frontBefore">Whether the side it faces was a room then</param>
		/// <param name="backBefore">Whether the side behind it was</param>
		/// <param name="frontRoom">Set to whether the side it faces is a room</param>
		/// <param name="backRoom">Set to whether the side behind it is a room</param>
		/// <returns>True when it's settled</returns>
		internal static bool ShutRoomSides(int frontScore, int backScore, bool frontReachesOpen, bool backReachesOpen, bool foundBefore, bool frontBefore, bool backBefore, out bool frontRoom, out bool backRoom)
		{
			bool settled = (!frontReachesOpen || !backReachesOpen);
			if (!settled && foundBefore)
			{
				frontRoom = frontBefore;
				backRoom = backBefore;
				return(false);
			}
			RoomSides(frontScore, backScore, frontReachesOpen, backReachesOpen, out frontRoom, out backRoom);
			return(settled);
		}

		/// <summary>
		/// Works out whether a door is a gate into a pen, and which side the pen is on - by the pens and fields the farm
		/// was laid out with when either side lies inside one, since the ground outside a gate that opens onto a narrow
		/// gap between them can look fenced in too, or else by which side alone is fenced in, for a pen a player built
		/// </summary>
		/// <param name="plotFront">Whether the side the door faces lies inside a laid-out pen or field</param>
		/// <param name="plotBack">Whether the side behind it does</param>
		/// <param name="fencedFront">Whether the side it faces is fenced in (see Village.FencedIn)</param>
		/// <param name="fencedBack">Whether the side behind it is</param>
		/// <param name="frontPen">Set to whether the pen is on the side it faces</param>
		/// <param name="backPen">Set to whether the pen is on the side behind it</param>
		/// <returns>True when it's a gate</returns>
		internal static bool PenSides(bool plotFront, bool plotBack, bool fencedFront, bool fencedBack, out bool frontPen, out bool backPen)
		{
			bool byPlots = (plotFront || plotBack);
			frontPen = (byPlots ? plotFront : fencedFront);
			backPen = (byPlots ? plotBack : fencedBack);
			if (frontPen == backPen)
			{
				frontPen = false;
				backPen = false;
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a door's fenced-in side is the ground outside a house rather than a pen - with a roof over the
		/// door's other side, and its own way to the village's open ground. A balcony's only way there is back through its
		/// door or another of the house's, so it's still a pen
		/// </summary>
		/// <param name="roofedBehind">Whether the door's other side is roofed</param>
		/// <param name="way">How the fenced-in side reaches the open ground</param>
		/// <param name="shut">Whether the door is shut - while it's open, a long search from a balcony can run on through
		/// the house and out of it, so one settles nothing</param>
		/// <param name="foundBefore">Whether the side was found to be outside a house before, which holds while the way
		/// settles nothing, as with the navmesh there being built again</param>
		/// <returns>True when it's outside a house</returns>
		internal static bool OutsideHouse(bool roofedBehind, VikingDoors.OpenWay way, bool shut, bool foundBefore)
		{
			if (!roofedBehind)
			{
				return(false);
			}
			switch (way)
			{
				case VikingDoors.OpenWay.WholePath:
					return(true);
				case VikingDoors.OpenWay.LongSearch:
					return(shut || foundBefore);
				case VikingDoors.OpenWay.None:
					return(foundBefore);
				default:
					return(false);
			}
		}

		/// <summary>
		/// Checks whether a viking's way into a room beside a gate comes through it from the pen side, which it never takes
		/// unless it stands in that pen - as for a gate onto a house's balcony upstairs, fenced in and open to the sky,
		/// whose balcony a viking climbing up inside the house has no way onto
		/// </summary>
		/// <param name="frontPen">Whether the side the door faces is a pen</param>
		/// <param name="backPen">Whether the side behind it is a pen</param>
		/// <param name="roomSide">The side of the door the room is on, 1 for the side it faces or -1 for behind it</param>
		/// <param name="inPen">Whether the viking stands in the pen on the other side</param>
		/// <returns>True when it does</returns>
		internal static bool EntersFromPen(bool frontPen, bool backPen, int roomSide, bool inPen)
		{
			bool penBefore = ((roomSide > 0) ? backPen : frontPen);
			return(penBefore && !inPen);
		}

		/// <summary>
		/// Checks whether a viking's way out of a room beside a gate goes through it into the pen on its other side, which
		/// it never takes unless its target is in that pen - as for a gate out onto a house's balcony upstairs, fenced in
		/// and open to the sky, which leads nowhere else
		/// </summary>
		/// <param name="frontPen">Whether the side the door faces is a pen</param>
		/// <param name="backPen">Whether the side behind it is a pen</param>
		/// <param name="roomSide">The side of the door the viking's room is on, 1 for the side it faces or -1 for behind
		/// it</param>
		/// <param name="targetInPen">Whether the viking's target is in the pen on the other side</param>
		/// <returns>True when it does</returns>
		internal static bool LeavesIntoPen(bool frontPen, bool backPen, int roomSide, bool targetInPen)
		{
			bool penPast = ((roomSide > 0) ? backPen : frontPen);
			return(penPast && !targetInPen);
		}

		/// <summary>
		/// Checks whether a viking's way out of a room beside a door goes through it into a dead end (see
		/// VikingDoors.FindDeadEnds) - unless the room it's in is one too, when the door is its only way out
		/// </summary>
		/// <param name="frontDeadEnd">Whether the side the door faces is a dead end</param>
		/// <param name="backDeadEnd">Whether the side behind it is</param>
		/// <param name="roomSide">The side of the door the viking's room is on, 1 for the side it faces or -1 for behind
		/// it</param>
		/// <returns>True when it does</returns>
		internal static bool LeavesIntoDeadEnd(bool frontDeadEnd, bool backDeadEnd, int roomSide)
		{
			bool here = ((roomSide > 0) ? frontDeadEnd : backDeadEnd);
			bool past = ((roomSide > 0) ? backDeadEnd : frontDeadEnd);
			return(past && !here);
		}

		/// <summary>
		/// Checks whether two lists hold the same doors, in any order, each listed once
		/// </summary>
		/// <typeparam name="T">What stands for a door</typeparam>
		/// <param name="was">The doors before</param>
		/// <param name="now">The doors now</param>
		/// <returns>True when they do</returns>
		internal static bool SameDoors<T>(List<T> was, List<T> now)
		{
			return(was.Count == now.Count && now.TrueForAll((T each) => was.Contains(each)));
		}

		/// <summary>
		/// Gets the side of a house's outer door its house is on - the one side of it that's a room, when that side isn't
		/// a pen. A door with a room on both sides stands between two rooms inside a house, and one with none, or a pen's
		/// gate, leads into no house
		/// </summary>
		/// <param name="frontRoom">Whether the side the door faces is a room</param>
		/// <param name="backRoom">Whether the side behind it is a room</param>
		/// <param name="frontPen">Whether the side it faces is a pen</param>
		/// <param name="backPen">Whether the side behind it is a pen</param>
		/// <returns>1 for the side the door faces, -1 for behind it, or 0 when it isn't a house's outer door</returns>
		internal static int OuterRoomSide(bool frontRoom, bool backRoom, bool frontPen, bool backPen)
		{
			if (frontRoom == backRoom)
			{
				return(0);
			}
			if (frontRoom)
			{
				return(frontPen ? 0 : 1);
			}
			return(backPen ? 0 : -1);
		}

		/// <summary>
		/// Names, for the log, why a door isn't a house's outer door (see OuterRoomSide)
		/// </summary>
		/// <param name="frontRoom">Whether the side the door faces is a room</param>
		/// <param name="backRoom">Whether the side behind it is a room</param>
		/// <param name="frontPen">Whether the side it faces is a pen</param>
		/// <param name="backPen">Whether the side behind it is a pen</param>
		/// <returns>Why it isn't, or null when it is one</returns>
		internal static string NotOuterWhy(bool frontRoom, bool backRoom, bool frontPen, bool backPen)
		{
			if (frontRoom && backRoom)
			{
				return("a room on both sides");
			}
			if (!frontRoom && !backRoom)
			{
				return("a room on neither side");
			}
			if ((frontRoom && frontPen) || (backRoom && backPen))
			{
				return("a pen's gate");
			}
			return(null);
		}

		/// <summary>
		/// Checks whether a viking is close enough to the point before a door, or already in the doorway, to walk
		/// straight through
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="side">The side of the door the viking comes from</param>
		/// <param name="position">Where the viking stands</param>
		/// <param name="near">The point before the door on the viking's side</param>
		/// <returns>True when it is</returns>
		internal static bool ReadyToCross(VikingDoors.DoorInfo info, int side, Vector3 position, Vector3 near)
		{
			if (Mathf.Abs(position.y - info.Floor.y) > VikingDoors.FloorReach)
			{
				return(false);
			}
			float along = Along(info, side, position);
			if (along < -0.3f)
			{
				return(false);
			}
			if (Utils.DistanceXZ(position, near) <= VikingDoors.CrossStart)
			{
				return(true);
			}
			return(along <= VikingDoors.StepOut + 0.3f && Mathf.Abs(Lateral(info, position)) <= info.HalfWidth);
		}

		/// <summary>
		/// Checks whether a door is in front of a viking that's walking into it - near enough, in line with the doorway
		/// and heading through it
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="position">Where the viking stands</param>
		/// <param name="heading">The way the viking walks, level and of length 1</param>
		/// <returns>True when it is</returns>
		internal static bool IsAhead(VikingDoors.DoorInfo info, Vector3 position, Vector3 heading)
		{
			if (Mathf.Abs(position.y - info.Floor.y) > VikingDoors.FloorReach)
			{
				return(false);
			}
			float along = Along(info, 1, position);
			if (Mathf.Abs(along) > VikingDoors.OpenReach || Mathf.Abs(Lateral(info, position)) > info.HalfWidth)
			{
				return(false);
			}
			Vector3 through = info.Facing * ((along >= 0f) ? -1f : 1f);
			return(Vector3.Dot(heading, through) >= VikingDoors.HeadingCosine);
		}

		/// <summary>
		/// Checks whether a path runs through a doorway, from one side of the door to the other, within a distance along
		/// it
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="from">Where the path is walked from</param>
		/// <param name="path">The path's corners, the next first, or null for none</param>
		/// <param name="reach">How far along the path to look across the ground, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool PathCrosses(VikingDoors.DoorInfo info, Vector3 from, IList<Vector3> path, float reach)
		{
			if (path == null)
			{
				return(false);
			}
			float walked = 0f;
			Vector3 last = from;
			foreach (Vector3 corner in path)
			{
				if (walked > reach)
				{
					return(false);
				}
				float length = Utils.DistanceXZ(last, corner);
				float before = Along(info, 1, last);
				float after = Along(info, 1, corner);
				if ((before >= 0f) != (after >= 0f))
				{
					float part = before / (before - after);
					Vector3 through = Vector3.Lerp(last, corner, part);
					if (walked + length * part <= reach && Mathf.Abs(Lateral(info, through)) <= info.HalfWidth && Mathf.Abs(through.y - info.Floor.y) <= VikingDoors.FloorReach)
					{
						return(true);
					}
				}
				walked += length;
				last = corner;
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a viking's way to its target leaves the room it's in, rather than going into the target's room
		/// - it's in a room, and the target is in none, or in rooms it neither stands over nor has a door the viking walks
		/// to without leaving its house
		/// </summary>
		/// <param name="inRoom">Whether the viking is in a room</param>
		/// <param name="targetInRoom">Whether the target is in a room</param>
		/// <param name="targetOver">Whether the target stands over one of the viking's rooms on an upper floor</param>
		/// <param name="doorInHouse">Whether the door of one of the target's rooms is walked to from where the viking
		/// stands without leaving its house</param>
		/// <returns>True when it leaves</returns>
		internal static bool Leaves(bool inRoom, bool targetInRoom, bool targetOver, bool doorInHouse)
		{
			return(inRoom && !(targetInRoom && (targetOver || doorInHouse)));
		}

		/// <summary>
		/// Checks whether a viking or its target is in a pen - whether any of the rooms either is in is the pen inside a
		/// gate (see VikingDoors.IsPenSide), whose fence they see over
		/// </summary>
		/// <param name="rooms">The rooms the viking is in</param>
		/// <param name="targetRooms">The rooms its target is in</param>
		/// <returns>True when one is</returns>
		internal static bool EitherInPen(List<VikingDoors.Room> rooms, List<VikingDoors.Room> targetRooms)
		{
			foreach (VikingDoors.Room room in rooms)
			{
				if (VikingDoors.IsPenSide(room.Info, room.Side))
				{
					return(true);
				}
			}
			foreach (VikingDoors.Room room in targetRooms)
			{
				if (VikingDoors.IsPenSide(room.Info, room.Side))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a viking going into its target's rooms looks to the house's outer doors whose floor inside
		/// reaches the target (see VikingDoors.FindHouseRooms) - when the target was seen in rooms and every one of their
		/// doors was left out of its way
		/// </summary>
		/// <param name="leaving">Whether its way leaves the room it's in</param>
		/// <param name="seenIn">How many rooms the target was seen in, those with no way up into them taken out</param>
		/// <param name="left">How many of the target's rooms are left once the doors it can't use are taken out</param>
		/// <returns>True when it does</returns>
		internal static bool TriesHouseDoors(bool leaving, int seenIn, int left)
		{
			return(!leaving && seenIn > 0 && left == 0);
		}

		/// <summary>
		/// Picks the door a viking's way goes through among the rooms beside doors - out of the room it's in when it's
		/// leaving, or else into its target's - choosing the one that makes the shortest walk through the points either
		/// side of the door, and the first of those that tie
		/// </summary>
		/// <param name="rooms">The rooms the viking is in when it's leaving, or else the rooms its target is in</param>
		/// <param name="position">Where the viking stands</param>
		/// <param name="target">Where it's heading</param>
		/// <param name="leaving">Whether the rooms are the viking's own</param>
		/// <param name="routeSide">Set to the side of the picked door the viking comes from - the room's side when it's
		/// leaving and the other side when it's going in - or 0 when there's no room</param>
		/// <returns>The picked room's index, or -1 when there are none</returns>
		internal static int PickRoute(List<VikingDoors.Room> rooms, Vector3 position, Vector3 target, bool leaving, out int routeSide)
		{
			int pick = -1;
			routeSide = 0;
			float best = float.MaxValue;
			for (int i = 0; i < rooms.Count; i++)
			{
				VikingDoors.Room room = rooms[i];
				Vector3 inside = SidePoint(room.Info, room.Side);
				Vector3 outside = SidePoint(room.Info, -room.Side);
				float cost = (leaving ? Vector3.Distance(position, inside) + Vector3.Distance(outside, target) : Vector3.Distance(position, outside) + Vector3.Distance(inside, target));
				if (cost < best)
				{
					best = cost;
					pick = i;
					routeSide = (leaving ? room.Side : -room.Side);
				}
			}
			return(pick);
		}

		/// <summary>
		/// Checks whether a viking is through a door it opened - on the far side from where it opened it, and
		/// CloseClearance from the doorway's middle
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="side">The side of the door the viking opened it from</param>
		/// <param name="position">Where the viking stands</param>
		/// <returns>True when it's through</returns>
		internal static bool IsThrough(VikingDoors.DoorInfo info, int side, Vector3 position)
		{
			return(Along(info, side, position) < 0f && Utils.DistanceXZ(position, info.Floor) >= VikingDoors.CloseClearance);
		}

		/// <summary>
		/// Checks whether a crossing of a door that's ended took the viking through it - past the door's plane on the side
		/// it was crossing toward, rather than held up short of the doorway until its crossing ran out
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="crossSide">The side of the door the viking was crossing toward</param>
		/// <param name="position">Where the viking stands as its crossing ends</param>
		/// <returns>True when it got through</returns>
		internal static bool CrossedThrough(VikingDoors.DoorInfo info, int crossSide, Vector3 position)
		{
			return(Along(info, crossSide, position) > 0f);
		}

		/// <summary>
		/// Checks whether a viking is clear of a pen's gate - GateClearance from its doorway's middle, on either side, or
		/// CloseClearance for a double gate, whose doorway reaches as far out to the sides as GateClearance - which is
		/// when it closes one it opened, whichever side it ends up on
		/// </summary>
		/// <param name="info">The gate</param>
		/// <param name="position">Where the viking stands</param>
		/// <returns>True when it's clear</returns>
		internal static bool ClearOfDoorway(VikingDoors.DoorInfo info, Vector3 position)
		{
			float clearance = ((info.HalfWidth > VikingDoors.DoorwayHalfWidth) ? VikingDoors.CloseClearance : VikingDoors.GateClearance);
			return(Utils.DistanceXZ(position, info.Floor) >= clearance);
		}

		/// <summary>
		/// Checks whether a viking that's come through a door steps clear of it before going on its way - a single pen's or
		/// field's gate, standing open toward the side the viking came out on, with where it's heading at least
		/// CloseClearance from the gateway's middle
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="crossSide">The side of the door the viking came out on</param>
		/// <param name="doorState">The door's state - above 0 when it's open toward the side it faces, below 0 toward
		/// behind it, or 0 when it's shut</param>
		/// <param name="target">Where the viking is heading</param>
		/// <returns>True when it does</returns>
		internal static bool StepsClear(VikingDoors.DoorInfo info, int crossSide, int doorState, Vector3 target)
		{
			if (!info.Gate || info.HalfWidth > VikingDoors.DoorwayHalfWidth || doorState * crossSide <= 0)
			{
				return(false);
			}
			return(Utils.DistanceXZ(target, info.Floor) >= VikingDoors.CloseClearance);
		}

		/// <summary>
		/// Works out which side of a doorway is away from its door's open leaf, which hangs at its hinge
		/// </summary>
		/// <param name="leafLateral">How far to the side of the doorway's middle the leaf hangs (see Lateral)</param>
		/// <returns>1 or -1, the way Lateral measures it, or 0 when the leaf hangs too near the middle to tell</returns>
		internal static int AwayFromLeaf(float leafLateral)
		{
			if (Mathf.Abs(leafLateral) < VikingDoors.LeafAside)
			{
				return(0);
			}
			return((leafLateral > 0f) ? -1 : 1);
		}

		/// <summary>
		/// Checks whether someone stands where an open door's leaf swings through as it shuts - between the leaf and the
		/// doorway's middle, seen from its hinge, and no farther from the hinge than its free end and their body reach
		/// </summary>
		/// <param name="hinge">Where the leaf swings from</param>
		/// <param name="tip">The open leaf's free end</param>
		/// <param name="middle">The middle of the doorway, which the leaf lies toward once shut</param>
		/// <param name="position">Where they stand</param>
		/// <param name="body">Their body's radius, in meters</param>
		/// <returns>True when they do</returns>
		internal static bool InSwing(Vector3 hinge, Vector3 tip, Vector3 middle, Vector3 position, float body)
		{
			Vector2 open = new Vector2(tip.x - hinge.x, tip.z - hinge.z);
			Vector2 shut = new Vector2(middle.x - hinge.x, middle.z - hinge.z);
			Vector2 stands = new Vector2(position.x - hinge.x, position.z - hinge.z);
			if (stands.magnitude > open.magnitude + body)
			{
				return(false);
			}
			// The leaf swings less than half way around, so what's on its doorway side and short of its shut line is in
			// between
			float turn = Mathf.Sign(open.x * shut.y - open.y * shut.x);
			return((open.x * stands.y - open.y * stands.x) * turn >= 0f && (stands.x * shut.y - stands.y * shut.x) * turn >= 0f);
		}

		/// <summary>
		/// How far out from a doorway's middle a spot clear of its leaves' swing is looked for, from and to, how far apart
		/// the spots looked at are, how much farther than a body's radius it keeps from the swing, and how far past its
		/// body someone stands at a leaf, in meters
		/// </summary>
		private const float SwingOutFrom = 1f;
		private const float SwingOutMost = 3f;
		private const float SwingOutStep = 0.1f;
		private const float SwingOutClearance = 0.1f;
		private const float AtLeafReach = 0.3f;

		/// <summary>
		/// Finds the spot nearest a doorway, directly out from its middle, where none of its open leaves would swing through
		/// someone as they shut (see InSwing)
		/// </summary>
		/// <param name="middle">The middle of the doorway</param>
		/// <param name="outward">The way out from the doorway, level and of length 1</param>
		/// <param name="leaves">Each leaf's hinge and free end</param>
		/// <param name="body">Their body's radius, in meters</param>
		/// <param name="spot">Given the spot, or the middle when there's none</param>
		/// <returns>False when the swing reaches past SwingOutMost</returns>
		internal static bool OutOfSwing(Vector3 middle, Vector3 outward, List<(Vector3 Hinge, Vector3 Tip)> leaves, float body, out Vector3 spot)
		{
			for (float distance = SwingOutFrom; distance <= SwingOutMost; distance += SwingOutStep)
			{
				Vector3 at = middle + outward * distance;
				if (!leaves.Exists(((Vector3 Hinge, Vector3 Tip) leaf) => InSwing(leaf.Hinge, leaf.Tip, middle, at, body + SwingOutClearance)))
				{
					spot = at;
					return(true);
				}
			}
			spot = middle;
			return(false);
		}

		/// <summary>
		/// Checks whether someone stands at a leaf, their body touching it or nearly, on either side or at its end
		/// </summary>
		/// <param name="hinge">Where the leaf swings from</param>
		/// <param name="tip">The leaf's free end</param>
		/// <param name="position">Where they stand</param>
		/// <param name="body">Their body's radius, in meters</param>
		/// <returns>True when they do</returns>
		internal static bool AtLeaf(Vector3 hinge, Vector3 tip, Vector3 position, float body)
		{
			return(LeafGap(hinge, tip, position, position) <= body + AtLeafReach);
		}

		/// <summary>
		/// Works out how far off a door counts as being for a stuck viking - how far its doorway's middle is, or
		/// UnstickReach when the middle is farther but the viking stands at one of its open leaves (see AtLeaf), as behind
		/// a wall gate's, so any door within reach comes before it
		/// </summary>
		/// <param name="position">Where the viking stands</param>
		/// <param name="middle">The middle of the doorway</param>
		/// <param name="leaves">Each open leaf's hinge and free end, or null for none to go by</param>
		/// <param name="body">The viking's radius, in meters</param>
		/// <returns>The distance in meters, past UnstickReach when the door is out of reach</returns>
		internal static float UnstickDistance(Vector3 position, Vector3 middle, List<(Vector3 Hinge, Vector3 Tip)> leaves, float body)
		{
			float distance = Utils.DistanceXZ(position, middle);
			bool atLeaf = (distance > VikingDoors.UnstickReach && leaves != null && leaves.Exists(((Vector3 Hinge, Vector3 Tip) leaf) => AtLeaf(leaf.Hinge, leaf.Tip, position, body)));
			return(atLeaf ? VikingDoors.UnstickReach : distance);
		}

		/// <summary>
		/// Checks whether a door's leaf stands open on one side of it, where it can bar the way of a viking on that side -
		/// swung toward that side, whether that's into a room, a pen or the open
		/// </summary>
		/// <param name="doorState">The door's state - above 0 when it's open toward the side it faces, below 0 toward
		/// behind it, or 0 when it's shut</param>
		/// <param name="side">1 for the side the door faces or -1 for behind it</param>
		/// <returns>True when it does</returns>
		internal static bool LeafOnSide(int doorState, int side)
		{
			return(doorState * side > 0);
		}

		/// <summary>
		/// Checks whether an open door's leaf stands across the straight way between two points, seen from above - the leaf
		/// taken as a line from its hinge to its free end and on by the width a body needs to get past it
		/// </summary>
		/// <param name="hinge">Where the leaf swings from</param>
		/// <param name="tip">The leaf's free end</param>
		/// <param name="body">The body's radius, in meters</param>
		/// <param name="from">Where the way starts</param>
		/// <param name="to">Where it ends</param>
		/// <returns>True when it does</returns>
		internal static bool LeafBetween(Vector3 hinge, Vector3 tip, float body, Vector3 from, Vector3 to)
		{
			Vector2 along = new Vector2(tip.x - hinge.x, tip.z - hinge.z);
			along += along.normalized * body;
			Vector2 way = new Vector2(to.x - from.x, to.z - from.z);
			Vector2 start = new Vector2(from.x - hinge.x, from.z - hinge.z);
			float cross = way.x * along.y - way.y * along.x;
			if (Mathf.Abs(cross) < 0.0001f)
			{
				return(false);
			}
			// How far along the way and along the leaf the two lines meet, from 0 to 1 when it's within them
			float onWay = (start.y * along.x - start.x * along.y) / cross;
			float onLeaf = (start.y * way.x - start.x * way.y) / cross;
			return(onWay >= 0f && onWay <= 1f && onLeaf >= 0f && onLeaf <= 1f);
		}

		/// <summary>
		/// Gets how near a door's leaf comes to the straight way between two points, seen from above
		/// </summary>
		/// <param name="hinge">Where the leaf swings from</param>
		/// <param name="tip">The leaf's free end</param>
		/// <param name="from">Where the way starts</param>
		/// <param name="to">Where it ends</param>
		/// <returns>The distance in meters, or 0 when the leaf stands across the way</returns>
		internal static float LeafGap(Vector3 hinge, Vector3 tip, Vector3 from, Vector3 to)
		{
			if (LeafBetween(hinge, tip, 0f, from, to))
			{
				return(0f);
			}
			return(Mathf.Min(Mathf.Min(OffLine(hinge, from, to), OffLine(tip, from, to)), Mathf.Min(OffLine(from, hinge, tip), OffLine(to, hinge, tip))));
		}

		/// <summary>
		/// Gets how far a point is from the straight line between two others, seen from above
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="from">Where the line starts</param>
		/// <param name="to">Where it ends</param>
		/// <returns>The distance to the nearest point on it, in meters</returns>
		private static float OffLine(Vector3 point, Vector3 from, Vector3 to)
		{
			Vector2 way = new Vector2(to.x - from.x, to.z - from.z);
			Vector2 offset = new Vector2(point.x - from.x, point.z - from.z);
			float along = ((way.sqrMagnitude > 0.0001f) ? Mathf.Clamp01(Vector2.Dot(offset, way) / way.sqrMagnitude) : 0f);
			return((offset - way * along).magnitude);
		}

		/// <summary>
		/// How nearly a leaf has to lie along a heading to have swung that way rather than lie across it, as the cosine of
		/// the angle between them, and how near a ladder's edge a leaf lies along it, in meters (see SwungAlong and
		/// LeafPlace)
		/// </summary>
		internal const float SwungCos = 0.5f;
		internal const float EdgeReach = 0.1f;

		/// <summary>
		/// Works out which way a leaf lies from its hinge against a heading, seen from above
		/// </summary>
		/// <param name="hinge">Where the leaf swings from</param>
		/// <param name="tip">The leaf's free end</param>
		/// <param name="heading">The heading, flat and normalized</param>
		/// <returns>1 when it lies along the heading, -1 against it, or 0 across it</returns>
		internal static int SwungAlong(Vector3 hinge, Vector3 tip, Vector3 heading)
		{
			Vector3 leaf = tip - hinge;
			leaf.y = 0f;
			float along = Vector3.Dot(leaf.normalized, heading);
			return((Mathf.Abs(along) < SwungCos) ? 0 : ((along > 0f) ? 1 : -1));
		}

		/// <summary>
		/// Puts where a leaf stands against a ladder into words for the log, by how near the ladder's middle it comes
		/// </summary>
		/// <param name="gap">How near it comes, in meters (see LeafGap)</param>
		/// <param name="halfWidth">How far the ladder reaches to either side of its middle, in meters</param>
		/// <returns>The words</returns>
		internal static string LeafPlace(float gap, float halfWidth)
		{
			if (Mathf.Abs(gap - halfWidth) <= EdgeReach)
			{
				return("along the ladder's edge");
			}
			return((gap < halfWidth) ? "over the ladder" : "clear of the ladder");
		}

		/// <summary>
		/// Checks whether the straight way between two points, seen from above, comes within reach of a door's leaf
		/// however far it's swung - no farther from its hinge than the leaf's length and the width a body needs past it
		/// </summary>
		/// <param name="hinge">Where the leaf swings from</param>
		/// <param name="tip">The leaf's free end, wherever it stands now</param>
		/// <param name="body">The body's radius, in meters</param>
		/// <param name="from">Where the way starts</param>
		/// <param name="to">Where it ends</param>
		/// <returns>True when it does</returns>
		internal static bool NearSwing(Vector3 hinge, Vector3 tip, float body, Vector3 from, Vector3 to)
		{
			Vector2 way = new Vector2(to.x - from.x, to.z - from.z);
			Vector2 toHinge = new Vector2(hinge.x - from.x, hinge.z - from.z);
			float along = ((way.sqrMagnitude > 0.0001f) ? Mathf.Clamp01(Vector2.Dot(toHinge, way) / way.sqrMagnitude) : 0f);
			float length = new Vector2(tip.x - hinge.x, tip.z - hinge.z).magnitude;
			return((toHinge - way * along).magnitude <= length + body);
		}

		/// <summary>
		/// The point a viking that's come through a gate steps to, clear of the leaf's swing - StepClearOut from the gate
		/// and StepClearAside to the side of its middle
		/// </summary>
		/// <param name="info">The gate</param>
		/// <param name="side">The side of the gate the viking came out on</param>
		/// <param name="away">Which way is away from the hinge (see AwayFromLeaf)</param>
		/// <returns>The point</returns>
		internal static Vector3 StepClearPoint(VikingDoors.DoorInfo info, int side, int away)
		{
			return(info.Floor + info.Facing * (side * VikingDoors.StepClearOut) + Vector3.Cross(Vector3.up, info.Facing) * (away * VikingDoors.StepClearAside));
		}

		/// <summary>
		/// Checks whether a point stands in a doorway itself - within DoorwayDepth of the door's plane and the doorway's
		/// HalfWidth of its middle
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="point">The point</param>
		/// <returns>True when it does</returns>
		internal static bool InDoorway(VikingDoors.DoorInfo info, Vector3 point)
		{
			return(Mathf.Abs(Along(info, 1, point)) < VikingDoors.DoorwayDepth && Mathf.Abs(Lateral(info, point)) <= info.HalfWidth);
		}

		/// <summary>
		/// Checks whether a path from inside a room leads back out through the room's doorway - crossing the door's plane
		/// from the room's side within BackThroughWidth of the doorway's middle and FloorReach of its floor, and going on
		/// to more than 0.3m out the other side before it comes back in. A path crossing the plane farther along it
		/// passes another part of the house, like a room that reaches past its door's wall, rather than the doorway
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="roomSide">The side of the door the room is on</param>
		/// <param name="path">The path's corners, from inside the room</param>
		/// <returns>True when it does</returns>
		internal static bool LeadsBackOut(VikingDoors.DoorInfo info, int roomSide, List<Vector3> path)
		{
			return(BackOutCorner(info, roomSide, path) >= 0);
		}

		/// <summary>
		/// Finds where a path from one side of a door leads back out through the doorway the way LeadsBackOut tells it -
		/// the first corner more than 0.3m out the other side, reached through the doorway
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="roomSide">The side of the door the path starts on</param>
		/// <param name="path">The path's corners</param>
		/// <returns>The corner's index, or -1 when the path doesn't lead back out through the doorway</returns>
		internal static int BackOutCorner(VikingDoors.DoorInfo info, int roomSide, List<Vector3> path)
		{
			return(BackOutCorner(info, roomSide, path, VikingDoors.BackThroughWidth));
		}

		/// <summary>
		/// Checks whether a path from inside a room goes out through the room's doorway, anywhere across it - crossing the
		/// door's plane from the room's side within BackThroughWidth of the doorway's middle, or within the doorway's
		/// HalfWidth for one wider than that, like a pair of wooden gates, and FloorReach of its floor, and going on to
		/// more than 0.3m out the other side
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="roomSide">The side of the door the room is on</param>
		/// <param name="path">The path's corners, from inside the room</param>
		/// <returns>True when it does</returns>
		internal static bool LeavesThrough(VikingDoors.DoorInfo info, int roomSide, List<Vector3> path)
		{
			return(BackOutCorner(info, roomSide, path, Mathf.Max(VikingDoors.BackThroughWidth, info.HalfWidth)) >= 0);
		}

		/// <summary>
		/// Checks whether a viking could go into its target's room without its door - while the door stands open, joining
		/// the ground either side of it, or with the viking already on the room's side of the door's plane, which would
		/// have to go out around to the door's far side to come in through it. A viking on the far side of a shut door goes
		/// in through it, since a path found while it's shut can only lead the long way round
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="roomSide">The side of the door the target's room is on</param>
		/// <param name="open">Whether the door stands open</param>
		/// <param name="position">Where the viking stands</param>
		/// <returns>True when it could</returns>
		internal static bool CanGoInAnotherWay(VikingDoors.DoorInfo info, int roomSide, bool open, Vector3 position)
		{
			return(open || Along(info, roomSide, position) > 0f);
		}

		/// <summary>
		/// Checks whether a viking's path to a target reaches it without coming into the target's room through the room's
		/// doorway (see LeavesThrough)
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="roomSide">The side of the door the target's room is on</param>
		/// <param name="reaches">Whether the path reaches the target</param>
		/// <param name="path">The path's corners, from where the viking stands</param>
		/// <returns>True when it does</returns>
		internal static bool GoesInAnotherWay(VikingDoors.DoorInfo info, int roomSide, bool reaches, List<Vector3> path)
		{
			return(reaches && !LeavesThrough(info, -roomSide, path));
		}

		/// <summary>
		/// Finds where a path from one side of a door leads out through the doorway - the first corner more than 0.3m out
		/// the other side, reached across the door's plane within a width of the doorway's middle and FloorReach of its
		/// floor
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="roomSide">The side of the door the path starts on</param>
		/// <param name="path">The path's corners</param>
		/// <param name="width">How far to the side of the doorway's middle the path can cross and still go through the
		/// doorway, in meters</param>
		/// <returns>The corner's index, or -1 when the path doesn't lead out through the doorway</returns>
		private static int BackOutCorner(VikingDoors.DoorInfo info, int roomSide, List<Vector3> path, float width)
		{
			bool throughDoorway = false;
			for (int i = 1; i < path.Count; i++)
			{
				float from = Along(info, roomSide, path[i - 1]);
				float to = Along(info, roomSide, path[i]);
				if (from > 0f && to <= 0f)
				{
					Vector3 crossing = Vector3.Lerp(path[i - 1], path[i], from / (from - to));
					throughDoorway = (Mathf.Abs(Lateral(info, crossing)) <= width && Mathf.Abs(crossing.y - info.Floor.y) < VikingDoors.FloorReach);
				}
				else if (to > 0f)
				{
					throughDoorway = false;
				}
				if (throughDoorway && to < -0.3f)
				{
					return(i);
				}
			}
			return(-1);
		}

		/// <summary>
		/// Checks whether someone standing at a point holds a door open - within DoorwayRadius of the doorway's middle,
		/// or for an animal at a pen's gate, only in the gateway itself (see InDoorway). One beside a gate would only
		/// walk out while it stood open, and one in the gateway is left be, since the gate swinging shut could shove it
		/// either way
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="point">Where they stand</param>
		/// <param name="animal">Whether they're an animal rather than a person</param>
		/// <returns>True when they hold it open</returns>
		internal static bool HoldsDoorway(VikingDoors.DoorInfo info, Vector3 point, bool animal)
		{
			if (animal && info.Gate)
			{
				return(InDoorway(info, point));
			}
			return(Utils.DistanceXZ(point, info.Floor) < VikingDoors.DoorwayRadius);
		}

		/// <summary>
		/// Works out which way a door opens away from someone, the way the game's Door.Open does for a player
		/// </summary>
		/// <param name="forward">The door's forward direction</param>
		/// <param name="door">The door's position</param>
		/// <param name="user">Where whoever opens it stands</param>
		/// <returns>The door's state once open - 1 when they stand behind it, or -1 in front of it or level with
		/// it</returns>
		internal static int OpenState(Vector3 forward, Vector3 door, Vector3 user)
		{
			Vector3 direction = (user - door).normalized;
			return((Vector3.Dot(forward, direction) < 0f) ? 1 : -1);
		}

		/// <summary>
		/// Works out the side of a door a viking opens it from
		/// </summary>
		/// <param name="info">The door</param>
		/// <param name="position">Where the viking stands</param>
		/// <returns>1 for the side the door faces, including its plane, or -1 for behind it</returns>
		internal static int OpenedSide(VikingDoors.DoorInfo info, Vector3 position)
		{
			return((Along(info, 1, position) >= 0f) ? 1 : -1);
		}

		/// <summary>
		/// Checks whether a viking has worked out its way through the doors lately - within WaitGap, the break after which
		/// a wait at a door starts over too - so what it's doing at doors is still going on rather than left from a walk
		/// it stopped, like one standing to talk
		/// </summary>
		/// <param name="steeredAt">When it last worked out its way, or a negative number when it never has</param>
		/// <param name="now">The time, in seconds</param>
		/// <returns>True when it has</returns>
		internal static bool SteeredLately(float steeredAt, float now)
		{
			return(steeredAt >= 0f && now - steeredAt <= VikingDoors.WaitGap);
		}

		/// <summary>
		/// Notes a viking waiting at a door, and checks whether it's waited WaitMax, after which it goes through anyway, in
		/// case whoever's in the way isn't moving - a wait starts over at another door, or once it hasn't waited for
		/// longer than WaitGap
		/// </summary>
		/// <param name="waitSince">When its wait started, or a negative number while it hasn't one, set to now when the
		/// wait starts over</param>
		/// <param name="lastWaited">When it last waited, set to now</param>
		/// <param name="sameDoor">Whether the door it waits at is the one its wait started at</param>
		/// <param name="now">The time, in seconds</param>
		/// <returns>True once it's waited long enough</returns>
		internal static bool WaitedEnough(ref float waitSince, ref float lastWaited, bool sameDoor, float now)
		{
			if (waitSince < 0f || !sameDoor || now - lastWaited > VikingDoors.WaitGap)
			{
				waitSince = now;
			}
			lastWaited = now;
			return(now - waitSince >= VikingDoors.WaitMax);
		}

		/// <summary>
		/// Counts a viking's crossing of a door among the crossings it's made of that door toward the same side on the way
		/// to the same target, starting the count over toward this crossing's side at another door or target, or once
		/// LoopWindow has passed since it started. A crossing of the same door back the other way to the same target
		/// within LoopWindow isn't counted and doesn't start the count over, so a viking going straight back and forth
		/// through the door is counted on each crossing toward the first side, while one going in for one thing and out
		/// for another starts over each time
		/// </summary>
		/// <param name="count">How many crossings are counted, 0 before the first, counted up or started over at 1</param>
		/// <param name="since">When the count started, in seconds, set to now when it starts over</param>
		/// <param name="side">The side the count is for, set to this crossing's side when it starts over</param>
		/// <param name="sameWay">Whether this crossing is of the door the count is for, on the way to the same target</param>
		/// <param name="crossSide">The side this crossing is toward</param>
		/// <param name="now">The time, in seconds</param>
		/// <param name="counted">Set to whether this crossing was counted, rather than left out as one back the other
		/// way</param>
		/// <returns>True when this is the LoopCrossings-th crossing of the count, which the log notes</returns>
		internal static bool CountCrossing(ref int count, ref float since, ref int side, bool sameWay, int crossSide, float now, out bool counted)
		{
			bool going = (count > 0 && sameWay && now - since <= VikingDoors.LoopWindow);
			if (going && crossSide != side)
			{
				counted = false;
				return(false);
			}
			if (!going)
			{
				count = 0;
				since = now;
				side = crossSide;
			}
			count++;
			counted = true;
			return(count == VikingDoors.LoopCrossings);
		}

		/// <summary>
		/// Checks whether a viking noted going back and forth through a door toward a target cut off from it has been
		/// before, and walked on since a shut door leads in to the target (see VikingDoors.NoteCrossing) - so that door
		/// didn't get it there, and its walk gives up
		/// </summary>
		/// <param name="sameTarget">Whether it's the target it walked on to</param>
		/// <param name="until">Until when going back and forth again counts, in seconds (see VikingDoors.KeepOnLife)
		/// </param>
		/// <param name="now">The time, in seconds</param>
		/// <returns>True when it has</returns>
		internal static bool LoopsAgain(bool sameTarget, float until, float now)
		{
			return(sameTarget && now < until);
		}

		/// <summary>
		/// Checks whether a point stands on another floor than a viking - more than VikingDoors.UpperFloorRise above or
		/// below it
		/// </summary>
		/// <param name="from">The height the viking stands at</param>
		/// <param name="to">The point's height</param>
		/// <returns>True when it does</returns>
		internal static bool OnOtherFloor(float from, float to)
		{
			return(Mathf.Abs(to - from) > VikingDoors.UpperFloorRise);
		}

		/// <summary>
		/// Checks whether a door stands wholly on another floor than a viking walking to a target on its own floor - the
		/// target isn't on another floor than the viking, and the points either side of the door both are (see
		/// OnOtherFloor), as for a door off a tavern's upper landing over a viking walking across the ground floor
		/// </summary>
		/// <param name="viking">The height the viking stands at</param>
		/// <param name="target">The target's height</param>
		/// <param name="front">The height of the point in front of the door</param>
		/// <param name="back">The height of the point behind it</param>
		/// <returns>True when it does</returns>
		internal static bool SidesOnOtherFloor(float viking, float target, float front, float back)
		{
			return(!OnOtherFloor(viking, target) && OnOtherFloor(viking, front) && OnOtherFloor(viking, back));
		}

		/// <summary>
		/// Works out how long what's either side of a door is kept - VikingDoors.DoorRefresh, give or take
		/// VikingDoors.DoorRefreshSpread of it by a roll, so doors worked out together run out apart
		/// </summary>
		/// <param name="roll">A roll from 0 to 1</param>
		/// <returns>How long it's kept, in seconds</returns>
		internal static float InfoLife(float roll)
		{
			float spread = Mathf.Clamp01(roll) * 2f - 1f;
			return(VikingDoors.DoorRefresh * (1f + VikingDoors.DoorRefreshSpread * spread));
		}

		/// <summary>
		/// Works out how long whether a path through a doorway leads back out or back in is kept while the door stays as
		/// it is - VikingDoors.BackPathLife, but VikingDoors.NoBackPathLife for a path that doesn't, worked out within
		/// NoBackPathLife of the door opening or closing, since the ground the vikings walk on can take a moment to open
		/// up through a door that was just opened
		/// </summary>
		/// <param name="back">Whether the path leads back</param>
		/// <param name="doorAge">How long the door has stood as it is, as far as it's been seen, in seconds</param>
		/// <returns>How long it's kept, in seconds</returns>
		internal static float ThroughPathLife(bool back, float doorAge)
		{
			return((back || doorAge >= VikingDoors.NoBackPathLife) ? VikingDoors.BackPathLife : VikingDoors.NoBackPathLife);
		}

		/// <summary>
		/// Works out how long whether a path through a doorway leads back is kept, the way ThroughPathLife(back, doorAge)
		/// does, but only VikingDoors.NoBackPathLife when its search was given up past VikingDoors.PathSearchPolygons -
		/// as for a target behind a pen's shut gate, which can't be reached - since that found no path at all rather
		/// than one that doesn't lead back, so it's looked at again soon, once the target may be reached, without
		/// searching again every time a viking's route is worked out
		/// </summary>
		/// <param name="back">Whether the path leads back</param>
		/// <param name="givenUp">Whether the search for the path was given up</param>
		/// <param name="doorAge">How long the door has stood as it is, as far as it's been seen, in seconds</param>
		/// <returns>How long it's kept, in seconds</returns>
		internal static float ThroughPathLife(bool back, bool givenUp, float doorAge)
		{
			return(givenUp ? VikingDoors.NoBackPathLife : ThroughPathLife(back, doorAge));
		}

		/// <summary>
		/// Checks whether a door out of a viking's room is judged by the path from just past it to the village's open
		/// ground in place of the path to the target (see VikingDoors.PathBackIn) - when the search for the target's path
		/// was given up, as for a chest behind a farmhouse's shut door or a field too far to search, and the target isn't
		/// in the room past the door. A room past the door that's only left back through its doorway then leads nowhere
		/// the target is
		/// </summary>
		/// <param name="givenUp">Whether the search for the path to the target was given up</param>
		/// <param name="targetPast">Whether the target is in the room past the door</param>
		/// <returns>True when it is</returns>
		internal static bool ChecksOpenGround(bool givenUp, bool targetPast)
		{
			return(givenUp && !targetPast);
		}

		/// <summary>
		/// Checks whether a viking's spot is a few steps on from one it stood at before on the same floor - within
		/// VikingDoors.WalkReuse seen from above and VikingDoors.FloorReach up or down - so what has a way to or from the
		/// one it walked from has a way to or from the other too
		/// </summary>
		/// <param name="before">Where it stood before</param>
		/// <param name="now">Where it stands now</param>
		/// <returns>True when it is</returns>
		internal static bool SameWalk(Vector3 before, Vector3 now)
		{
			if (Mathf.Abs(now.y - before.y) > VikingDoors.FloorReach)
			{
				return(false);
			}
			Vector2 across = new Vector2(now.x - before.x, now.z - before.z);
			return(across.magnitude <= VikingDoors.WalkReuse);
		}
	}
}
