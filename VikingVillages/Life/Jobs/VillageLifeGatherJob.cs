using System.Collections.Generic;
using Kriona.Ground;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Gathering around the village's fire at dusk (see GatherJob) - picking the fire and the viking's spot in its ring
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Picks the gathering fire the viking goes to - the one nearest its home with room for it, outside the pens, or
		/// else the one with the most room for its size (see FireRoom)
		/// </summary>
		/// <returns>The fire, or null when the village has none to gather at</returns>
		private Fireplace ChooseGatherFire()
		{
			List<Fireplace> fires = village.GatherFires().FindAll((Fireplace fire) => fire != null && !Village.FencedIn(fire.transform.position));
			if (fires.Count == 0)
			{
				return(null);
			}
			Vector3 from = (Home(out VillagePaths.House house) ? house.Center : transform.position);
			fires.Sort((Fireplace a, Fireplace b) => Utils.DistanceXZ(a.transform.position, from).CompareTo(Utils.DistanceXZ(b.transform.position, from)));
			Fireplace roomiest = null;
			float lightest = float.MaxValue;
			foreach (Fireplace fire in fires)
			{
				int gathered = Gatherers(fire);
				int room = FireRoom(fire);
				if (gathered < room)
				{
					return(fire);
				}
				float load = (float)gathered / room;
				if (load < lightest)
				{
					roomiest = fire;
					lightest = load;
				}
			}
			return(roomiest);
		}

		/// <summary>
		/// Picks a spot on a house's floor (see FloorSpot)
		/// </summary>
		/// <param name="house">The house</param>
		/// <returns>The spot</returns>
		internal static Vector3 FloorSpot(VillagePaths.House house)
		{
			return(FloorSpot(house, out bool _));
		}

		/// <summary>
		/// Picks a spot on a house's floor, on the navmesh at least a meter inside its bounds, within FloorSpotHeight of
		/// the floor's height (see Village.FloorHeight), not on the roof, clear of any fire, lit or not (see
		/// FireSafety.ByFire), as a city hearth's top is flush with the floor, indoors (see Indoors), DoorClearance from
		/// its doors, so the viking isn't in the way of anyone coming in or out, and FloorEdgeRoom from the navmesh's edge
		/// (see RoomAround), so it isn't standing against a table or a post - or, when it finds none in twice
		/// RestFloorSamples tries, the first of the others it found in the order FloorSpotRank gives them, taking the
		/// middle of the house, at its floor's height, when that's indoors and clear of any fire before any spot outdoors.
		/// A house's bounds can reach well past its walls, so a spot outside them is only taken when nothing in the house
		/// is indoors - like a house whose doors don't close off a room
		/// </summary>
		/// <param name="house">The house</param>
		/// <param name="indoors">Given whether the spot is indoors</param>
		/// <returns>The spot</returns>
		private static Vector3 FloorSpot(VillagePaths.House house, out bool indoors)
		{
			return(FloorSpot(house, out indoors, null));
		}

		/// <summary>
		/// Picks a spot on a house's floor (see FloorSpot), noting for the log why it passed over the spots it tried and
		/// which it took
		/// </summary>
		/// <param name="house">The house</param>
		/// <param name="indoors">Given whether the spot is indoors</param>
		/// <param name="misses">What it notes, or null to note nothing</param>
		/// <returns>The spot</returns>
		internal static Vector3 FloorSpot(VillagePaths.House house, out bool indoors, FloorSpotMisses misses)
		{
			List<Vector3> doors = Village.Doors(house);
			bool hasDoors = Village.HasDownstairsDoor(house, doors);
			float floor = Village.FloorHeight(house, doors);
			misses?.Floor(floor, house.Center.y);
			Vector3 middle = new Vector3(house.Center.x, floor, house.Center.z);
			Vector3 best = middle;
			int bestRank = int.MaxValue;
			for (int i = 0; i < RestFloorSamples * 2; i++)
			{
				Vector3 point = FloorSample(house, floor);
				Vector3 valid = point;
				if (Pathfinding.instance != null && !OnFloorOf(house, floor, point, out valid, misses))
				{
					continue;
				}
				if (FireSafety.ByFire(valid))
				{
					misses?.Miss(FloorSpotMisses.Why.ByFire);
					continue;
				}
				bool inside = Indoors(valid, hasDoors);
				bool clear = !doors.Exists((Vector3 door) => Utils.DistanceXZ(door, valid) < DoorClearance);
				int rank = FloorSpotRank(inside, clear, (inside && clear && RoomAround(valid)));
				misses?.Rank(rank);
				if (rank == 0)
				{
					misses?.Took("the first spot indoors with room around it");
					indoors = true;
					return(valid);
				}
				if (rank < bestRank)
				{
					best = valid;
					bestRank = rank;
				}
			}
			if (bestRank < FloorSpotIndoorRanks)
			{
				misses?.Took("the best spot indoors, of rank " + bestRank);
				indoors = true;
				return(best);
			}
			if (Indoors(middle, hasDoors) && !FireSafety.ByFire(middle))
			{
				misses?.Took("the house's middle, which is indoors");
				indoors = true;
				return(middle);
			}
			misses?.Took((bestRank == int.MaxValue) ? "the house's middle, outdoors, with no spot found on its floor" : "the best spot outdoors, of rank " + bestRank);
			indoors = false;
			return(best);
		}

		/// <summary>
		/// Picks a point at random within a house's walls, FloorSpotInset in from them, at a height - to try as a spot on
		/// one of its floors (see FloorSampleLocal)
		/// </summary>
		/// <param name="house">The house</param>
		/// <param name="height">The point's height</param>
		/// <returns>The point</returns>
		private static Vector3 FloorSample(VillagePaths.House house, float height)
		{
			Vector3 point = VillageBarrels.HouseWorld(house, FloorSampleLocal(Village.HouseHalf(house), Random.Range(-1f, 1f), Random.Range(-1f, 1f)));
			point.y = height;
			return(point);
		}

		/// <summary>
		/// Works out where a point tried on a house's floor lies across and along it - within its walls, FloorSpotInset in
		/// from them, at its middle across or along a house too narrow for that
		/// </summary>
		/// <param name="half">Half the house's width and depth, in meters (see Village.HouseHalf)</param>
		/// <param name="across">How far across it, from -1 to 1</param>
		/// <param name="along">How far along it, from -1 to 1</param>
		/// <returns>How far the point is across the house (x) and along it (y), in meters</returns>
		internal static Vector2 FloorSampleLocal(Vector2 half, float across, float along)
		{
			return(new Vector2(across * Mathf.Max(0f, half.x - FloorSpotInset), along * Mathf.Max(0f, half.y - FloorSpotInset)));
		}

		/// <summary>
		/// Finds the navmesh by a spot tried for FloorSpot and checks it's on the house's floor - inside its bounds by a
		/// meter, on its ground floor's height (see OnHouseFloor) and not on its roof - noting why it isn't
		/// </summary>
		/// <param name="house">The house</param>
		/// <param name="floor">The floor's height (see Village.FloorHeight)</param>
		/// <param name="point">The spot tried</param>
		/// <param name="valid">Given the navmesh's point by it</param>
		/// <param name="misses">What's noted, or null to note nothing</param>
		/// <returns>True when it's on the floor</returns>
		private static bool OnFloorOf(VillagePaths.House house, float floor, Vector3 point, out Vector3 valid, FloorSpotMisses misses)
		{
			if (!NavmeshPoints.FindValidPoint(out valid, point, house.HalfSize, Pathfinding.AgentType.Humanoid))
			{
				misses?.Miss(FloorSpotMisses.Why.OffNavmesh);
				return(false);
			}
			if (!Village.InHouse(house, valid, -1f))
			{
				misses?.Miss(FloorSpotMisses.Why.OutsideHouse);
				return(false);
			}
			if (!OnHouseFloor(valid.y, floor))
			{
				misses?.Miss(FloorSpotMisses.Why.OffFloor);
				misses?.OffFloor(valid.y - floor);
				return(false);
			}
			if (NavmeshRoofs.OnRoof(valid))
			{
				misses?.Miss(FloorSpotMisses.Why.OnRoof);
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// What FloorSpot noted for the log about a spot it picked - how many of the spots it tried were off the house's
		/// floor or by a fire and why, the ranks of the others (see FloorSpotRank), and which it took
		/// </summary>
		internal class FloorSpotMisses
		{
			/// <summary>
			/// Why a spot tried was passed over - off the house's floor, or on it by a fire
			/// </summary>
			internal enum Why
			{
				OffNavmesh,
				OutsideHouse,
				OffFloor,
				OnRoof,
				ByFire
			}

			private readonly int[] misses = new int[5];
			private readonly int[] ranks = new int[5];
			private readonly List<float> rises = new List<float>();
			private string took = "";
			private string floor = "";

			/// <summary>
			/// Notes a spot passed over
			/// </summary>
			/// <param name="why">Why it was</param>
			public void Miss(Why why)
			{
				misses[(int)why]++;
			}

			/// <summary>
			/// Notes how far above or below the floor's height a spot off it stood
			/// </summary>
			/// <param name="rise">How far above it, in meters, below it as a negative</param>
			public void OffFloor(float rise)
			{
				rises.Add(rise);
			}

			/// <summary>
			/// Notes the height the floor was taken at, and the height of the house's middle
			/// </summary>
			/// <param name="height">The floor's height</param>
			/// <param name="middle">The height of the house's middle</param>
			public void Floor(float height, float middle)
			{
				floor = "its floor taken at " + height.ToString("F1") + ((Mathf.Abs(height - middle) < 0.05f) ? ", its middle's height" : ", from its lowest door, " + (height - middle).ToString("+0.0;-0.0") + "m from its middle") + "; ";
			}

			/// <summary>
			/// Notes the rank of a spot on the house's floor
			/// </summary>
			/// <param name="rank">Its rank (see FloorSpotRank)</param>
			public void Rank(int rank)
			{
				ranks[rank]++;
			}

			/// <summary>
			/// Notes which spot was taken
			/// </summary>
			/// <param name="what">What it was</param>
			public void Took(string what)
			{
				took = what;
			}

			/// <summary>
			/// Describes what was noted, for the log
			/// </summary>
			/// <returns>The description</returns>
			public string Describe()
			{
				return(floor + DescribeFloorSpotMisses(misses, ranks, rises, took));
			}
		}

		/// <summary>
		/// Describes for the log the spots FloorSpot tried - how many were off the house's floor and why, how many on it
		/// were by a fire, how many of the rest were of each rank (see FloorSpotRank), and which it took
		/// </summary>
		/// <param name="misses">How many were off the navmesh, outside the house's bounds, off the floor's height and on
		/// its roof, and how many on its floor were by a fire</param>
		/// <param name="ranks">How many on the floor clear of fires were of each rank, from 0</param>
		/// <param name="rises">How far above the floor's height each spot off it stood, in meters, below it as a
		/// negative</param>
		/// <param name="took">Which it took</param>
		/// <returns>The description</returns>
		internal static string DescribeFloorSpotMisses(int[] misses, int[] ranks, List<float> rises, string took)
		{
			int byFire = (int)FloorSpotMisses.Why.ByFire;
			int tried = 0;
			for (int i = 0; i < byFire; i++)
			{
				tried += misses[i];
			}
			int onFloor = misses[byFire];
			foreach (int count in ranks)
			{
				onFloor += count;
			}
			tried += onFloor;
			string heights = ((rises.Count > 0) ? " (" + string.Join(", ", rises.ConvertAll((float rise) => rise.ToString("+0.0;-0.0") + "m")) + ")" : "");
			return(tried + " spots tried: " + misses[0] + " off the navmesh, " + misses[1] + " outside the house's bounds, " + misses[2] + " off its floor's height" + heights + ", " + misses[3] + " on its roof; of the " + onFloor + " on its floor, " + misses[byFire] + " by a fire, " + ranks[0] + " indoors with room around, " + ranks[1] + " indoors by the navmesh's edge, " + ranks[2] + " indoors by a door, " + ranks[3] + " outdoors and " + ranks[4] + " outdoors by a door; took " + took);
		}

		/// <summary>
		/// How many of FloorSpotRank's ranks, from the first, are spots indoors
		/// </summary>
		internal const int FloorSpotIndoorRanks = 3;

		/// <summary>
		/// Ranks a spot on a house's floor for FloorSpot, the lowest taken first - indoors, clear of the doors and with
		/// room around it; then indoors and clear of the doors by the navmesh's edge, like beside a table; then indoors near
		/// a door; then outdoors clear of the doors; then outdoors near them
		/// </summary>
		/// <param name="inside">Whether the spot is indoors</param>
		/// <param name="clear">Whether it's DoorClearance from the house's doors</param>
		/// <param name="roomy">Whether it's FloorEdgeRoom from the navmesh's edge, which only counts for a spot indoors
		/// and clear of the doors</param>
		/// <returns>The rank, from 0</returns>
		internal static int FloorSpotRank(bool inside, bool clear, bool roomy)
		{
			if (inside)
			{
				if (clear)
				{
					return(roomy ? 0 : 1);
				}
				return(2);
			}
			return(clear ? 3 : 4);
		}

		/// <summary>
		/// Checks whether a spot on the navmesh stands FloorEdgeRoom or more from its edge, the way the navmesh runs round
		/// a table, a post or a wall - or when there's no navmesh to check against
		/// </summary>
		/// <param name="point">The spot</param>
		/// <returns>True when it does</returns>
		private static bool RoomAround(Vector3 point)
		{
			if (Pathfinding.instance == null)
			{
				return(true);
			}
			Pathfinding.AgentSettings settings = Pathfinding.instance.GetSettings(Pathfinding.AgentType.Humanoid);
			if (settings == null)
			{
				return(true);
			}
			NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = settings.m_build.agentTypeID, areaMask = settings.m_areaMask };
			if (!NavMesh.FindClosestEdge(point, out NavMeshHit edge, filter))
			{
				return(true);
			}
			return(edge.distance >= FloorEdgeRoom);
		}

		/// <summary>
		/// Picks a spot on an upper floor of a house - on the navmesh, inside its bounds, at least UpstairsRise above its
		/// ground floor (see Village.FloorHeight) and up to UpstairsReach, under a roof and not on it
		/// </summary>
		/// <param name="house">The house</param>
		/// <param name="spot">The spot</param>
		/// <returns>False when none of RestFloorSamples times 2 tries finds one, as for a house with no upstairs</returns>
		private static bool UpstairsSpot(VillagePaths.House house, out Vector3 spot)
		{
			spot = house.Center;
			if (Pathfinding.instance == null)
			{
				return(false);
			}
			float floor = Village.FloorHeight(house, Village.Doors(house));
			for (int i = 0; i < RestFloorSamples * 2; i++)
			{
				Vector3 point = FloorSample(house, floor + Random.Range(UpstairsRise, UpstairsReach));
				if (!NavmeshPoints.FindValidPoint(out Vector3 valid, point, UpstairsProbe, Pathfinding.AgentType.Humanoid) || valid.y < floor + UpstairsRise || !Village.InHouse(house, valid, -1f) || NavmeshRoofs.OnRoof(valid) || !Indoors(valid, false))
				{
					continue;
				}
				spot = valid;
				return(true);
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a spot on a house's floor is indoors - under a roof and, for a house with doors downstairs, in
		/// the room inside one of them - rather than only within the house's bounds
		/// </summary>
		/// <param name="point">The spot, at its feet</param>
		/// <param name="hasDoors">Whether the house has doors downstairs (see Village.HasDownstairsDoor)</param>
		/// <returns>True when it is</returns>
		private static bool Indoors(Vector3 point, bool hasDoors)
		{
			return(VikingWeather.UnderRoof(point + Vector3.up * IndoorRoofHeight) && (!hasDoors || VikingDoors.InRoom(point)));
		}

		/// <summary>
		/// Checks whether a spot's height is on a house's ground floor - from FloorSpotHeight below the floor's height up
		/// to where its upper floors start, UpstairsRise above it (see UpstairsSpot) - so a floor raised above the ground
		/// the house's middle stands on, as a city building's often is, counts when the floor is taken at the middle's
		/// height, with no door to take it from
		/// </summary>
		/// <param name="height">The spot's height</param>
		/// <param name="floor">The floor's height (see Village.FloorHeight)</param>
		/// <returns>True when it is</returns>
		internal static bool OnHouseFloor(float height, float floor)
		{
			return(height >= floor - FloorSpotHeight && height < floor + UpstairsRise);
		}

		/// <summary>
		/// Counts the other loaded vikings of the village gathered or gathering at a fire
		/// </summary>
		/// <param name="fire">The fire</param>
		/// <returns>How many</returns>
		private int Gatherers(Fireplace fire)
		{
			int count = 0;
			foreach (VillageLife other in All)
			{
				if (other != this && other != null && other.village == village && other.job is GatherJob gather && gather.Fire() == fire)
				{
					count++;
				}
			}
			return(count);
		}

		/// <summary>
		/// Works out how many vikings a fire has room for in the ring around it, GatherSpacing apart
		/// </summary>
		/// <param name="fire">The fire</param>
		/// <returns>How many, at least 1</returns>
		private static int FireRoom(Fireplace fire)
		{
			return(RingRoom(FireRing(fire, 0.5f)));
		}

		/// <summary>
		/// Works out how many vikings a circle around a fire has room for, GatherSpacing apart
		/// </summary>
		/// <param name="radius">The circle's radius, in meters</param>
		/// <returns>How many, at least 1</returns>
		internal static int RingRoom(float radius)
		{
			return(Mathf.Max(1, Mathf.FloorToInt(2f * Mathf.PI * radius / GatherSpacing)));
		}

		/// <summary>
		/// Widens the ring the vikings gather in around a fire when more gather than it has room for, keeping its inside
		/// and growing its area in step with how many more there are
		/// </summary>
		/// <param name="min">The ring's inside, in meters from the fire</param>
		/// <param name="max">The ring's outside</param>
		/// <param name="crowd">How many vikings gather there</param>
		/// <param name="room">How many the fire has room for (see FireRoom)</param>
		/// <returns>The ring's outside, unchanged while there's room for them all</returns>
		internal static float WidenRing(float min, float max, int crowd, int room)
		{
			if (crowd <= room)
			{
				return(max);
			}
			return(Mathf.Sqrt(min * min + (max * max - min * min) * crowd / room));
		}

		/// <summary>
		/// Works out how far a point is from the nearest of some places, across the ground
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="places">The places</param>
		/// <returns>The distance, in meters, or float.MaxValue when there are none</returns>
		internal static float Clearance(Vector3 point, List<Vector3> places)
		{
			float nearest = float.MaxValue;
			foreach (Vector3 place in places)
			{
				nearest = Mathf.Min(nearest, Utils.DistanceXZ(point, place));
			}
			return(nearest);
		}

		/// <summary>
		/// Gets the places the other loaded vikings of the village have taken in the ring around a fire (see
		/// GatherJob.Place)
		/// </summary>
		/// <param name="fire">The fire</param>
		/// <param name="standingOnly">True for only those not on a seat</param>
		/// <returns>The places</returns>
		private List<Vector3> GatherPlaces(Fireplace fire, bool standingOnly)
		{
			List<Vector3> places = new List<Vector3>();
			foreach (VillageLife other in All)
			{
				if (other != this && other != null && other.village == village && other.job is GatherJob gather && gather.Fire() == fire && gather.Place(out Vector3 place, out bool onSeat) && !(standingOnly && onSeat))
				{
					places.Add(place);
				}
			}
			return(places);
		}

		/// <summary>
		/// Narrows a ring around a fire to within its warmth, less WarmthMargin, and clear of its flames by
		/// WarmthMargin, keeping the ring at least a meter deep where the warmth leaves room and its inside never past
		/// its outside
		/// </summary>
		/// <param name="warmth">How far the fire's warmth reaches, in meters, or 0 when it has none</param>
		/// <param name="flames">How far its flames reach, in meters, or 0 when it has none</param>
		/// <param name="min">The ring's inside, in meters from the fire</param>
		/// <param name="max">The ring's outside</param>
		internal static void WarmRingWithin(float warmth, float flames, ref float min, ref float max)
		{
			if (warmth > 0f)
			{
				max = Mathf.Min(max, warmth - WarmthMargin);
			}
			min = Mathf.Min(min, max - 1f);
			min = Mathf.Max(min, flames + WarmthMargin);
			max = Mathf.Max(max, min);
		}

		/// <summary>
		/// Works out how far around to turn the next of several vikings spread out on either side of a line - none for
		/// the first, then a step one way, a step the other, two steps the first way, and so on
		/// </summary>
		/// <param name="i">Which of them it is, from 0</param>
		/// <param name="step">How far apart they stand, in degrees</param>
		/// <returns>The turn, in degrees</returns>
		internal static float Fan(int i, float step)
		{
			return(((i + 1) / 2) * step * ((i % 2 == 1) ? -1f : 1f));
		}

		/// <summary>
		/// Gathering around the village's fire at dusk, standing in a ring facing it, with some sitting down once the
		/// torches are out and facing whoever sits next to them - and a wounded viking sitting by it straight away, in
		/// its warmth, to rest, which by day a wounded viking or one getting rested again does until it's rested. By day
		/// in freezing weather, a viking sits in a lit fire's warmth the same way to keep from freezing until the weather
		/// clears, or stands inside its house when there's no fire burning. In the rain a wounded viking whose place by the
		/// fire isn't under a roof sits on its house's floor instead, dry, until it's no longer badly hurt or the rain
		/// stops, and in a thunderstorm the village gathers inside its houses. A city viking's free time goes on into the
		/// dark, and its resting and keeping warm with it. A traveler always sits, on a seat when there's one free, sitting
		/// down at once at night, and stays there the whole night, storm or not. A city viking spends its evening at the
		/// tavern in a tavern, on a free chair downstairs or else standing on its floor, talking now and then with those
		/// gathered near it, and in its home when it can get into none - never at a fire outside
		/// </summary>
		private class GatherJob : Job
		{
			private readonly bool healing;
			private readonly bool warming;

			/// <summary>
			/// How long a traveler sits by the fire by day, in seconds, or 0 when it isn't sitting there a while, and until
			/// when, by the game's time, once it's got there
			/// </summary>
			private readonly float lingerTime;
			private float lingerUntil = -1f;

			/// <summary>
			/// Whether the viking sits by the fire the whole night rather than going to bed - a traveler, which has no bed in
			/// the village
			/// </summary>
			private readonly bool allNight;
			private Fireplace fire;
			private System.Random rolls;
			private Vector3 spot;
			private float reach = 0.75f;
			private float ringMin;
			private float ringMax;
			private bool hasSpot;
			private bool towardFire;
			private int tries;
			private bool sits;
			private float sitAt;
			private bool sitting;
			private float satAt;
			private bool settled;
			private Vector3 settledAt;
			private float settledTime;
			private bool goingBack;

			/// <summary>
			/// Whether the viking went inside its house instead of to the fire (see GoInside), and when it next checks
			/// whether the rain has it go inside
			/// </summary>
			private bool indoors;
			private float nextRainCheck;

			/// <summary>
			/// Whether the viking gathers in a city's tavern for its evening there (see PickTavern), and the tavern's
			/// middle, and how often, in seconds, and when one gathered elsewhere next checks whether it's time for the
			/// tavern
			/// </summary>
			private bool inTavern;
			private VillagePaths.House tavern;
			private Vector3 tavernAt;
			private const float TavernCheckInterval = 5f;
			private float nextTavernCheck;

			/// <summary>
			/// The seat by the fire it sits on, the piece it's part of, whether it's on it yet, and when its claim on it is
			/// renewed
			/// </summary>
			private Chair seat;
			private ZNetView seatView;
			private bool seated;
			private float nextRenew;

			/// <summary>
			/// In the tavern, the talk it's having with another viking gathered there (see UpdateTavernTalk), how its head
			/// moves with it, and when it next looks for someone to talk with
			/// </summary>
			private TalkSession talk;
			private VikingPoses.TalkMode talkMode = VikingPoses.TalkMode.None;
			private float nextTalkLook;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="rest">True for resting by the fire by day until it's rested, sitting at once in its warmth</param>
			/// <param name="warm">True for keeping warm by day while the weather is freezing, sitting at once in a lit
			/// fire's warmth</param>
			/// <param name="linger">How long a traveler sits by the fire by day, sitting at once in its warmth, in seconds -
			/// or 0 for any other gathering</param>
			public GatherJob(VillageLife owner, bool rest, bool warm = false, float linger = 0f) : base(owner)
			{
				healing = rest;
				warming = warm;
				lingerTime = linger;
				allNight = (!rest && !warm && linger <= 0f && owner.IsTraveler() && !owner.CityGuest());
			}

			/// <summary>
			/// Checks whether it's a traveler sitting by the fire a while by day
			/// </summary>
			/// <returns>True when it is</returns>
			private bool Lingering()
			{
				return(lingerTime > 0f);
			}

			/// <summary>
			/// Gets the fire the viking gathers at
			/// </summary>
			/// <returns>The fire, or null when it gathers at its doorstep</returns>
			public Fireplace Fire()
			{
				return(fire);
			}

			/// <summary>
			/// Gets the viking's place in the ring around the fire - its seat, where it settled, or the place it's on its
			/// way to
			/// </summary>
			/// <param name="place">The place</param>
			/// <param name="onSeat">Whether it's a seat</param>
			/// <returns>False when it has none - inside, or heading for the fire itself with no place found</returns>
			public bool Place(out Vector3 place, out bool onSeat)
			{
				onSeat = (seat != null && seat.m_attachPoint != null);
				place = Vector3.zero;
				if (onSeat)
				{
					place = seat.m_attachPoint.position;
					return(true);
				}
				if (indoors || fire == null)
				{
					return(false);
				}
				if (settled)
				{
					place = settledAt;
					return(true);
				}
				if (hasSpot && !towardFire)
				{
					place = spot;
					return(true);
				}
				return(false);
			}

			/// <summary>
			/// Checks whether this is the village's gathering at the end of the day, rather than resting or keeping warm
			/// </summary>
			/// <returns>True when it is</returns>
			public bool Evening()
			{
				return(!healing && !warming && !Lingering());
			}

			/// <summary>
			/// Checks whether the viking gathers in a tavern
			/// </summary>
			/// <param name="tavern">The tavern</param>
			/// <returns>True when it does</returns>
			public bool InTavern(VillagePaths.House tavern)
			{
				return(inTavern && Utils.DistanceXZ(tavernAt, tavern.Center) <= CityHomes.Match);
			}

			/// <summary>
			/// Picks the fire it gathers at (see ChooseGatherFire), whether and when the viking sits - a wounded or cold one
			/// at once - and its place in the ring, a free seat by the fire for one that sits when there is one, each viking
			/// keeping its own side of the fire and a wounded or cold one keeping within the fire's warmth, or its doorstep
			/// when there's no fire. The ring widens past the fire's room for as many as gather there, keeping as much
			/// ground for each. It goes inside its house instead (see GoInside) to keep warm when the fire isn't burning, to
			/// gather in a thunderstorm, and to rest in the rain when its place by the fire isn't under a roof, since a wet
			/// viking can't rest. A city viking gathers in a tavern instead for its evening at the tavern (see PickTavern)
			/// </summary>
			public override void Begin()
			{
				if (Evening() && !allNight && life.TavernEvening())
				{
					rolls = new System.Random(life.nview.GetZDO().m_uid.GetHashCode());
					PickTavern();
					return;
				}
				// The whole village doesn't crowd into a pen around a fire that stands in one, so it gathers at home
				fire = life.ChooseGatherFire();
				rolls = new System.Random(life.nview.GetZDO().m_uid.GetHashCode());
				if (warming && (fire == null || !fire.IsBurning() || Time.time < life.warmInsideUntil))
				{
					GoInside();
					return;
				}
				// A traveler has no house to go inside, so it sits out the storm by the fire
				if (!healing && !warming && !allNight && !Lingering() && VikingWeather.Storming() && VikingWeather.RainsOn(life.transform.position))
				{
					GoInside();
					return;
				}
				bool wounded = (healing || warming || Lingering() || life.Wounded());
				sits = (fire != null && (allNight || rolls.NextDouble() < GatherSitChance || wounded));
				sitAt = (wounded ? 0f : Mathf.Lerp(GatherSitStart, GatherSitEnd, (float)rolls.NextDouble()));
				if (fire != null)
				{
					ringMin = FireRing(fire, 0f);
					ringMax = FireRing(fire, 1f);
					ringMax = WidenRing(ringMin, ringMax, life.Gatherers(fire) + 1, FireRoom(fire));
					if (wounded)
					{
						WarmRing(fire, ref ringMin, ref ringMax);
					}
					if (sits && FindSeat())
					{
						spot = seat.m_attachPoint.position;
						reach = GatherSeatReach;
						hasSpot = true;
					}
					else
					{
						hasSpot = PickSpot();
					}
					if (healing && hasSpot && Exposed(spot + Vector3.up))
					{
						LeaveSeat();
						GoInside();
					}
					return;
				}
				if (life.Home(out VillagePaths.House house))
				{
					List<Vector3> steps = Village.Doorsteps(house);
					spot = ((steps.Count > 0) ? steps[0] : house.Center);
					hasSpot = true;
				}
			}

			/// <summary>
			/// Picks the tavern a city viking spends its evening in and its place there - a free chair downstairs in the
			/// tavern it would rather be in (see EveningTaverns), then one in the other, or with none free a spot on the
			/// floor of the first. With no tavern it can gather in, it goes to its home instead (see EveningHouse), or stays
			/// where it is when no house stands
			/// </summary>
			private void PickTavern()
			{
				fire = null;
				indoors = true;
				nextTalkLook = Time.time + Random.Range(TavernTalkLookMin, TavernTalkLookMax);
				List<VillagePaths.House> taverns = life.EveningTaverns(out bool keepsTo);
				inTavern = (taverns.Count > 0);
				int seatsIn = ((keepsTo && inTavern) ? 1 : taverns.Count);
				for (int i = 0; i < seatsIn; i++)
				{
					if (FindTavernSeat(taverns[i]))
					{
						SetTavern(taverns[i]);
						spot = seat.m_attachPoint.position;
						reach = GatherSeatReach;
						hasSpot = true;
						return;
					}
				}
				reach = 0.75f;
				if (inTavern)
				{
					SetTavern(taverns[0]);
					spot = FloorSpot(tavern);
					hasSpot = true;
					return;
				}
				hasSpot = life.EveningHouse(out VillagePaths.House house);
				if (hasSpot)
				{
					spot = FloorSpot(house);
				}
			}

			/// <summary>
			/// Notes the tavern the viking gathers in
			/// </summary>
			/// <param name="chosen">The tavern</param>
			private void SetTavern(VillagePaths.House chosen)
			{
				tavern = chosen;
				tavernAt = chosen.Center;
			}

			/// <summary>
			/// Checks whether the viking stands inside the tavern it gathers in, rather than out by its walls
			/// </summary>
			/// <returns>True when it does</returns>
			private bool InsideTavern()
			{
				Vector3 at = life.transform.position;
				return(Village.InHouse(tavern, at, 0f) && Indoors(at, Village.HasDownstairsDoor(tavern, Village.Doors(tavern))));
			}

			/// <summary>
			/// Has the viking go inside its house instead of to the fire - to a spot on its floor clear of the doors (see
			/// FloorSpot), or nowhere when it has no house standing
			/// </summary>
			private void GoInside()
			{
				fire = null;
				indoors = true;
				reach = 0.75f;
				hasSpot = false;
				if (life.Home(out VillagePaths.House shelter))
				{
					spot = FloorSpot(shelter);
					hasSpot = true;
				}
			}

			/// <summary>
			/// Checks whether a spot is out in the rain - raining on it, and not under a roof
			/// </summary>
			/// <param name="point">The spot, at about a body's middle</param>
			/// <returns>True when it is</returns>
			private static bool Exposed(Vector3 point)
			{
				return(VikingWeather.RainsOn(point) && !VikingWeather.UnderRoof(point));
			}

			/// <summary>
			/// Picks the next place in the ring that's on the navmesh, outside the houses and GatherClearance from the
			/// other vikings' places - or, once GatherTries places have failed, the one of them on the navmesh and outside
			/// the houses farthest from the others', or else the fire itself to get as near to as it can
			/// </summary>
			/// <returns>False when there's nowhere left to try</returns>
			private bool PickSpot()
			{
				List<Vector3> others = life.GatherPlaces(fire, false);
				Vector3 roomiest = Vector3.zero;
				float mostRoom = -1f;
				while (tries < GatherTries)
				{
					tries++;
					float angle = (float)(rolls.NextDouble() * 360.0);
					float distance = Mathf.Lerp(ringMin, ringMax, (float)rolls.NextDouble());
					Vector3 point = fire.transform.position + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * distance;
					if (Pathfinding.instance == null)
					{
						spot = point;
						return(true);
					}
					if (!NavmeshPoints.FindValidPoint(out Vector3 valid, point, GatherSnap, Pathfinding.AgentType.Humanoid))
					{
						continue;
					}
					float fromFire = Utils.DistanceXZ(valid, fire.transform.position);
					if (fromFire < ringMin - 0.5f || fromFire > ringMax + 1f || life.village.InHouse(valid, 0.5f))
					{
						continue;
					}
					float room = Clearance(valid, others);
					if (room < GatherClearance)
					{
						if (room > mostRoom)
						{
							roomiest = valid;
							mostRoom = room;
						}
						continue;
					}
					spot = valid;
					return(true);
				}
				if (mostRoom >= 0f)
				{
					spot = roomiest;
					return(true);
				}
				if (towardFire)
				{
					return(false);
				}
				towardFire = true;
				spot = fire.transform.position;
				reach = ringMax;
				return(true);
			}

			/// <summary>
			/// Finds the free seat by the fire nearest the viking and claims it - a sitting log, bench or chair outside the
			/// houses, its seat clear of the flames, no farther from the fire than the ring and GatherClearance from where
			/// the vikings standing in the ring stand, with no player on it - looked for among the loaded seats (see
			/// LoadedObjects.Chairs)
			/// </summary>
			/// <returns>False when there's none</returns>
			private bool FindSeat()
			{
				Vector3 middle = fire.transform.position;
				float flames = FireSafety.AreaReach(fire, EffectArea.Type.Burning);
				List<Vector3> standing = life.GatherPlaces(fire, true);
				Chair best = null;
				ZNetView bestView = null;
				float bestDistance = float.MaxValue;
				List<Chair> seats = LoadedObjects.Chairs.Loaded();
				List<ZNetView> views = LoadedObjects.Chairs.Views();
				for (int i = 0; i < seats.Count; i++)
				{
					ZNetView view = views[i];
					if (Utils.DistanceXZ(view.transform.position, middle) > ringMax + GatherSeatSearch)
					{
						continue;
					}
					Chair candidate = seats[i];
					if (candidate.m_attachPoint == null || candidate.m_inShip)
					{
						continue;
					}
					Vector3 point = candidate.m_attachPoint.position;
					float fromFire = Utils.DistanceXZ(point, middle);
					if (fromFire > ringMax + GatherSeatSlack || fromFire < flames || life.village.InHouse(point, 0.5f) || PlayerOn(candidate) || Clearance(point, standing) < GatherClearance || !life.IsFree(view))
					{
						continue;
					}
					float distance = Utils.DistanceXZ(point, life.transform.position);
					if (distance < bestDistance)
					{
						best = candidate;
						bestView = view;
						bestDistance = distance;
					}
				}
				if (best == null || !life.ClaimObject(bestView))
				{
					return(false);
				}
				seat = best;
				seatView = bestView;
				nextRenew = Time.time + ClaimRenew;
				return(true);
			}

			/// <summary>
			/// Finds a free chair on a tavern's ground floor and claims it - one no other viking holds and no player sits
			/// on - looked for among the loaded seats (see LoadedObjects.Chairs). It takes one across a table from a viking
			/// already seated there first, then one beside one, and the nearest of those (see SeatTalk.Score)
			/// </summary>
			/// <param name="tavern">The tavern</param>
			/// <returns>False when there's none</returns>
			private bool FindTavernSeat(VillagePaths.House tavern)
			{
				float floor = Village.FloorHeight(tavern, Village.Doors(tavern));
				List<Vector3> taken = new List<Vector3>();
				List<Vector3> takenForward = new List<Vector3>();
				foreach (VillageLife other in All)
				{
					if (other == life || other == null || !(other.job is GatherJob gather) || gather.seat == null || gather.seat.m_attachPoint == null || !gather.InTavern(tavern))
					{
						continue;
					}
					taken.Add(gather.seat.m_attachPoint.position);
					takenForward.Add(gather.seat.m_attachPoint.forward);
				}
				Chair best = null;
				ZNetView bestView = null;
				float bestDistance = float.MaxValue;
				int bestScore = -1;
				List<Chair> seats = LoadedObjects.Chairs.Loaded();
				List<ZNetView> views = LoadedObjects.Chairs.Views();
				for (int i = 0; i < seats.Count; i++)
				{
					ZNetView view = views[i];
					Vector3 at = view.transform.position;
					if (!Village.InHouse(tavern, at, 0.5f) || !OnHouseFloor(at.y, floor))
					{
						continue;
					}
					Chair candidate = seats[i];
					if (candidate.m_attachPoint == null || candidate.m_inShip || PlayerOn(candidate) || !life.IsFree(view))
					{
						continue;
					}
					float distance = Utils.DistanceXZ(candidate.m_attachPoint.position, life.transform.position);
					int score = SeatTalk.Score(candidate.m_attachPoint.position, candidate.m_attachPoint.forward, taken, takenForward);
					if (score > bestScore || (score == bestScore && distance < bestDistance))
					{
						best = candidate;
						bestView = view;
						bestDistance = distance;
						bestScore = score;
					}
				}
				if (best == null || !life.ClaimObject(bestView))
				{
					return(false);
				}
				seat = best;
				seatView = bestView;
				nextRenew = Time.time + ClaimRenew;
				return(true);
			}

			/// <summary>
			/// Checks whether a player sits on a seat
			/// </summary>
			/// <param name="chair">The seat</param>
			/// <returns>True when one does</returns>
			private static bool PlayerOn(Chair chair)
			{
				return(Player.IsPlayerInRange(chair.m_attachPoint.position, GatherSeatTaken));
			}

			/// <summary>
			/// Lets go of its seat, getting off it first when it's on it
			/// </summary>
			private void LeaveSeat()
			{
				if (seated)
				{
					VikingPoses.SetChair(life.humanoid, false);
					life.Detach();
					seated = false;
					sitting = false;
				}
				if (seatView != null)
				{
					life.ReleaseObject(seatView);
				}
				seat = null;
				seatView = null;
			}

			/// <summary>
			/// Narrows the ring to within the fire's warmth, where a viking rests, and clear of its flames
			/// </summary>
			/// <param name="fire">The fire</param>
			/// <param name="min">The ring's inside, in meters from the fire</param>
			/// <param name="max">The ring's outside</param>
			public static void WarmRing(Fireplace fire, ref float min, ref float max)
			{
				WarmRingWithin(FireSafety.AreaReach(fire, EffectArea.Type.Heat), FireSafety.AreaReach(fire, EffectArea.Type.Burning), ref min, ref max);
			}

			/// <summary>
			/// Checks whether the viking sits by the fire
			/// </summary>
			/// <returns>True while it does</returns>
			public override bool Sitting()
			{
				return(sitting);
			}

			/// <summary>
			/// Checks whether the viking rests by the fire by day, rather than gathering at dusk
			/// </summary>
			/// <returns>True when it does</returns>
			public bool Heals()
			{
				return(healing);
			}

			/// <summary>
			/// Checks whether the viking keeps warm in freezing weather by day, rather than gathering at dusk
			/// </summary>
			/// <returns>True when it does</returns>
			public bool Warms()
			{
				return(warming);
			}

			/// <summary>
			/// Describes the job for the debug hover text - gathering at the fire at dusk, resting by it by day or, for a
			/// traveler up all night, at night, or keeping warm by it or inside in freezing weather
			/// </summary>
			/// <returns>What it's doing, and whether it's sitting yet</returns>
			public override string Describe()
			{
				// A traveler up all night by the fire has no one gathered with it once the village is in bed
				string name = (warming ? "Warm up" : (healing ? "Rest" : (Lingering() ? "Sit" : ((allNight && IsNight()) ? "Rest the night" : "Gather")))) + (inTavern ? " inside the tavern" : (indoors ? " inside" : " by fire"));
				return(name + (seated ? ", on a seat" : (sitting ? ", sitting" : (settled ? ", standing" : ", on the way"))) + ((talk != null) ? ", talking" : ""));
			}

			/// <summary>
			/// Walks to its place and faces the fire, sitting down at its time if it's one that sits - on its seat, or
			/// else on the ground, turning to the nearest viking sitting next to it - until night falls, or by day until
			/// it's rested. It sits in the ring when it finds no way to its seat or a player takes it, tries another place
			/// when it finds no way to its own, stands where it got to when it finds none, and goes back to its place
			/// when it's pushed off it
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's the viking's bedtime (see NightBedtime) or day - for a traveler, only once it's day, or time to go
			/// home through the village's portal (see PortalGuestLeaves) - or for a wounded viking by day, once it's
			/// rested or it's dusk - or for a city viking gathered outside the taverns, once it can spend its evening in one (see
			/// TavernTime) - or resting inside, once it's no longer wounded (see Wounded) or the rain stops - and for a cold
			/// one, once the weather clears, it's dusk or its fire goes out. A traveler sitting by the fire a while by day is
			/// done once it's sat there that long, or it's dusk. In a city, dusk ends resting, keeping warm or sitting a
			/// while only once the viking's free time is over (see FiresideDayOver). Out in the rain where it would be better
			/// off inside (see GoInside), or a traveler sitting a while out in the rain, it's done too, so it's picked
			/// again</returns>
			public override bool Tick(float dt)
			{
				if (warming)
				{
					if (life.FiresideDayOver() || !VikingWeather.FreezingFor(life.humanoid) || (fire != null && !fire.IsBurning()))
					{
						return(true);
					}
				}
				else if (Lingering())
				{
					if (life.FiresideDayOver() || (lingerUntil >= 0f && Time.time >= lingerUntil))
					{
						return(true);
					}
				}
				else if (healing ? (life.FiresideDayOver() || life.RestDone() || (indoors && (!life.Wounded() || !VikingWeather.RainsOn(life.transform.position)))) : (!IsDusk() && (!IsNight() || (!allNight && life.NightBedtime()))))
				{
					// The evening's gathering ends at night only for bed - or the watch, which goes on its rounds instead - and
					// one that made it to the fire says goodnight to it
					if (!healing && IsNight() && fire != null && settled && !indoors && !life.IsWatch())
					{
						FiresideSpeech.Goodnight(life.humanoid, life.village);
					}
					return(true);
				}
				// A traveler visiting for the day gets up from the evening's gathering to go home
				if (allNight && life.PortalGuestLeaves())
				{
					return(true);
				}
				// A city viking gathered elsewhere leaves for a tavern once its evening at the tavern begins or a tavern it
				// couldn't get into is worth another try, and one at the tavern leaves it a while to fetch its gear for a
				// celebration
				if (Evening() && !allNight && Time.time >= nextTavernCheck)
				{
					nextTavernCheck = Time.time + TavernCheckInterval;
					if ((!inTavern && life.TavernTime()) || life.CelebrationGearDue())
					{
						return(true);
					}
				}
				if (settled && !indoors && !warming && Time.time >= nextRainCheck)
				{
					nextRainCheck = Time.time + RainCheckInterval;
					if ((healing || Lingering() || VikingWeather.Storming()) && Exposed(life.humanoid.GetCenterPoint()))
					{
						return(true);
					}
				}
				if (!hasSpot)
				{
					life.ai.StopMoving();
					return(false);
				}
				if (!settled)
				{
					if (!life.Go(dt, ((seat != null) ? life.SeatFloor(seat) : spot), reach, false))
					{
						return(false);
					}
					if (life.moveFailed)
					{
						life.moveFailed = false;
						if (Utils.DistanceXZ(life.transform.position, spot) > reach + 1f)
						{
							if (inTavern && !InsideTavern())
							{
								// It found no way into the tavern, so it tries the other, or goes home when there's none left
								LeaveSeat();
								life.PassOverTavern(tavern);
								goingBack = false;
								PickTavern();
								return(false);
							}
							if (seat != null)
							{
								// It found no way to its seat, so it sits in the ring instead, or stands on the tavern's floor
								LeaveSeat();
								reach = 0.75f;
								if (inTavern)
								{
									spot = FloorSpot(tavern);
									return(false);
								}
							}
							if (!goingBack && fire != null && PickSpot())
							{
								return(false);
							}
							sits = false;
						}
					}
					settled = true;
					goingBack = false;
					settledAt = life.transform.position;
					settledTime = Time.time;
					if ((healing || Lingering()) && !sits && !indoors)
					{
						// It found no way to a seat by the fire
						life.restAgainAt = Time.time + RestRetryTime;
						return(true);
					}
					if (Lingering() && lingerUntil < 0f)
					{
						lingerUntil = Time.time + lingerTime;
					}
				}
				if (warming && fire != null && Time.time - settledTime > WarmFireTimeout && VikingWeather.IsFreezing(life.humanoid))
				{
					// It couldn't get into the fire's warmth, so it goes inside instead
					life.warmInsideUntil = Time.time + WarmInsideTime;
					return(true);
				}
				if (healing && sitting && !indoors && Time.time - satAt > RestRetryTime && !life.body.Rest.IsResting())
				{
					// Its seat isn't warm enough to rest at
					life.restAgainAt = Time.time + RestRetryTime;
					return(true);
				}
				// Resting inside, it sits down on the floor
				if (healing && indoors && !sitting)
				{
					VikingPoses.SetSitting(life.humanoid, true);
					sitting = true;
					satAt = Time.time;
				}
				life.ai.StopMoving();
				// Its seat was broken - a seat destroyed whole takes its view and attach point with it
				if ((seated && life.attachPoint == null) || (seatView != null && (seat == null || !seatView.IsValid())))
				{
					LeaveSeat();
				}
				if (seatView != null && Time.time >= nextRenew)
				{
					nextRenew = Time.time + ClaimRenew;
					if (!life.ClaimObject(seatView))
					{
						LeaveSeat();
					}
				}
				if (!seated && Utils.DistanceXZ(life.transform.position, settledAt) > PushedDistance)
				{
					if (sitting)
					{
						VikingPoses.SetSitting(life.humanoid, false);
						sitting = false;
					}
					settled = false;
					goingBack = true;
					spot = settledAt;
					reach = 0.75f;
					return(false);
				}
				if (inTavern)
				{
					TavernTick();
					return(false);
				}
				if (fire == null)
				{
					return(false);
				}
				if (sits && !sitting && (EnvMan.instance.GetDayFraction() >= sitAt || (allNight && IsNight())))
				{
					if (seat != null && PlayerOn(seat))
					{
						LeaveSeat();
					}
					if (seat != null)
					{
						life.Attach(seat.m_attachPoint, seatView.gameObject);
						VikingPoses.SetChair(life.humanoid, true);
						seated = true;
					}
					else
					{
						VikingPoses.SetSitting(life.humanoid, true);
					}
					sitting = true;
					satAt = Time.time;
				}
				// A seat faces the way it was built
				if (seated)
				{
					return(false);
				}
				VillageLife talker = (sitting ? life.SeatedTalker() : null);
				VillageLife neighbor = ((sitting && talker == null) ? SittingNeighbor() : null);
				life.Face((talker != null) ? talker.transform.position : ((neighbor != null) ? neighbor.transform.position : fire.transform.position));
				return(false);
			}

			/// <summary>
			/// Sits the viking on its tavern chair once it's there, or leaves it standing when a player took the chair
			/// first, and has it talk with the others gathered near it (see UpdateTavernTalk), facing the one it talks with
			/// while it stands
			/// </summary>
			private void TavernTick()
			{
				if (seat != null && !seated)
				{
					if (PlayerOn(seat))
					{
						LeaveSeat();
					}
					else
					{
						life.Attach(seat.m_attachPoint, seatView.gameObject);
						VikingPoses.SetChair(life.humanoid, true);
						seated = true;
						sitting = true;
						satAt = Time.time;
					}
				}
				UpdateTavernTalk();
				if (!seated && talk != null)
				{
					life.Face(talk.Other(life).transform.position);
				}
			}

			/// <summary>
			/// Talks with another viking gathered in the same tavern - starting a talk now and then while it isn't in one
			/// (see TavernPartner), each staying on its seat or where it stands and taking turns to speak the way a talk
			/// does (see TalkJob), until the talk's time is up, either leaves the gathering, or a traveler or the Jarl
			/// comes up to talk with it
			/// </summary>
			private void UpdateTavernTalk()
			{
				if (talk != null && !KeepsTavernTalk())
				{
					EndTavernTalk();
				}
				if (talk == null)
				{
					if (Time.time < nextTalkLook || life.SeatedTalker() != null || life.ai.m_targetCreature != null)
					{
						return;
					}
					nextTalkLook = Time.time + Random.Range(TavernTalkLookMin, TavernTalkLookMax);
					GatherJob partner = ((Random.value < TavernTalkChance) ? TavernPartner() : null);
					if (partner == null)
					{
						return;
					}
					talk = new TalkSession(life, partner.life, Random.Range(TalkTimeMin, TalkTimeMax), true);
					partner.talk = talk;
					talk.Started = true;
					talk.NextTurn = Time.time + Random.Range(TurnTimeMin, TurnTimeMax);
					talk.SpeakTurn();
				}
				if (talk.Leader == life && Time.time >= talk.NextTurn)
				{
					talk.Speaker = talk.Other(talk.Speaker);
					talk.NextTurn = Time.time + Random.Range(TurnTimeMin, TurnTimeMax);
					if (Random.value < GestureChance)
					{
						VikingPoses.Gesture(talk.Speaker.humanoid);
					}
					talk.SpeakTurn();
				}
				SetTalkMode((talk.Speaker == life) ? VikingPoses.TalkMode.Speaking : VikingPoses.TalkMode.Listening);
			}

			/// <summary>
			/// Checks whether the viking's talk in the tavern goes on - its time isn't up, the other is still gathered
			/// with it in the same talk, and neither a fight nor a traveler or the Jarl coming up to talk has taken it
			/// </summary>
			/// <returns>True while it goes on</returns>
			private bool KeepsTavernTalk()
			{
				VillageLife other = talk.Other(life);
				if (talk.Over || Time.time >= talk.Until || other == null || !other.active || life.SeatedTalker() != null || life.ai.m_targetCreature != null)
				{
					return(false);
				}
				return(other.job is GatherJob gather && gather.talk == talk);
			}

			/// <summary>
			/// Finds another viking gathered in the same tavern within TavernTalkReach to talk with - settled there, not
			/// talking, fighting or talking with a traveler or the Jarl, and in front of or beside whichever of them is
			/// seated (see FacesToTalk) - its spouse or betrothed CoupleSpeech.PickChance of the time when they're one of
			/// them, or else one at random
			/// </summary>
			/// <returns>The other's gathering, or null when there's none</returns>
			private GatherJob TavernPartner()
			{
				List<GatherJob> near = new List<GatherJob>();
				GatherJob couple = null;
				foreach (VillageLife other in All)
				{
					if (other == life || other == null || !other.active || other.village != life.village || other.ai.m_targetCreature != null || other.SeatedTalker() != null)
					{
						continue;
					}
					if (!(other.job is GatherJob gather) || !gather.settled || gather.talk != null || !gather.InTavern(tavern))
					{
						continue;
					}
					if (Vector3.Distance(other.transform.position, life.transform.position) > TavernTalkReach || !FacesToTalk(other, gather))
					{
						continue;
					}
					near.Add(gather);
					if (life.CoupleOf(other))
					{
						couple = gather;
					}
				}
				if (near.Count == 0)
				{
					return(null);
				}
				return(((couple != null && Random.value < CoupleSpeech.PickChance) ? couple : near[Random.Range(0, near.Count)]));
			}

			/// <summary>
			/// Checks whether the viking and another gathered in the tavern sit where they can talk - each one seated has
			/// the other in front of it or right beside it (see SeatTalk.CanTalkTo), while one standing turns to face the
			/// other
			/// </summary>
			/// <param name="other">The other viking</param>
			/// <param name="gather">Its gathering</param>
			/// <returns>True when they can talk</returns>
			private bool FacesToTalk(VillageLife other, GatherJob gather)
			{
				Vector3 at = life.transform.position;
				Vector3 otherAt = other.transform.position;
				if (seated && seat != null && seat.m_attachPoint != null && !SeatTalk.CanTalkTo(at, seat.m_attachPoint.forward, otherAt))
				{
					return(false);
				}
				return(!gather.seated || gather.seat == null || gather.seat.m_attachPoint == null || SeatTalk.CanTalkTo(otherAt, gather.seat.m_attachPoint.forward, at));
			}

			/// <summary>
			/// Ends the viking's talk in the tavern for both of them, when it has one
			/// </summary>
			private void EndTavernTalk()
			{
				if (talk != null)
				{
					talk.Over = true;
					talk = null;
				}
				SetTalkMode(VikingPoses.TalkMode.None);
			}

			/// <summary>
			/// Sets how the viking's head moves as it talks in the tavern, when it has changed, and where the one it talks
			/// with is, for a seated viking to turn toward them
			/// </summary>
			/// <param name="next">Speaking, listening or neither</param>
			private void SetTalkMode(VikingPoses.TalkMode next)
			{
				if (next != talkMode)
				{
					talkMode = next;
					VillageLife other = ((talk != null && next != VikingPoses.TalkMode.None) ? talk.Other(life) : null);
					VikingPoses.SetTalk(life.humanoid, talkMode, ((other != null) ? other.transform.position : Vector3.zero));
				}
			}

			/// <summary>
			/// Finds the nearest other viking sitting at the fire within GatherNeighbor of this one
			/// </summary>
			/// <returns>The viking's life, or null</returns>
			private VillageLife SittingNeighbor()
			{
				VillageLife nearest = null;
				float nearestDistance = GatherNeighbor;
				foreach (VillageLife other in All)
				{
					if (other == life || !(other.job is GatherJob gather) || !gather.sitting)
					{
						continue;
					}
					float distance = Utils.DistanceXZ(other.transform.position, life.transform.position);
					if (distance <= nearestDistance)
					{
						nearest = other;
						nearestDistance = distance;
					}
				}
				return(nearest);
			}

			/// <summary>
			/// Ends its talk in the tavern, gets up, and lets go of its seat
			/// </summary>
			public override void End()
			{
				EndTavernTalk();
				if (sitting && !seated)
				{
					VikingPoses.SetSitting(life.humanoid, false);
				}
				LeaveSeat();
			}
		}
	}
}
