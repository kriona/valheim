using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The spots a city's designs mark with signs on poles, found in the world (see CityPlan.IdleSpots and BedMarks) -
	/// where its shopkeepers and Tavernkeepers stand minding their buildings and its lookouts keep watch, the bed of the
	/// viking who works in each building, where its training dummies stand (see CityPlan.DummySpots), and where a
	/// Tavernkeeper plays music (see CityPlan.MusicianSpots)
	/// </summary>
	internal static class CityMarks
	{
		/// <summary>
		/// How near a spot has to be to another to be the same one, in meters
		/// </summary>
		internal const float SameSpot = 0.1f;

		/// <summary>
		/// A spot to stand idle at, or a training dummy's - where it is in the world, and which way a viking or dummy
		/// standing there faces, in degrees about the vertical, the way Unity measures it
		/// </summary>
		internal struct Spot
		{
			public Vector3 Position;
			public float Yaw;
		}

		/// <summary>
		/// A bed a sign marks as the bed of the viking who works in its building, with the building
		/// </summary>
		internal struct WorkBed
		{
			public Bed Bed;
			public CityHomes.Place Place;
		}

		/// <summary>
		/// Gets a city's plan, when the village is a city
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The plan, or null</returns>
		private static CityPlan PlanOf(Village village)
		{
			return((village != null && village.IsCity()) ? CityBuilder.PlanOf(village.Zdo) : null);
		}

		/// <summary>
		/// Works out where a spot in a city's coordinates stands in the world
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="local">The spot, up from the height its ground is leveled to</param>
		/// <returns>The spot in the world</returns>
		private static Vector3 World(Village village, Vector3 local)
		{
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			return(new Vector3(anchor.x + local.x, level + local.y, anchor.z + local.z));
		}

		/// <summary>
		/// Turns a spot a design marks into a spot to stand at in the world
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="mark">The spot</param>
		/// <returns>The spot to stand at</returns>
		private static Spot ToSpot(Village village, CityPlan.Mark mark)
		{
			return(new Spot { Position = World(village, mark.Position), Yaw = mark.Yaw });
		}

		/// <summary>
		/// Lists the spots a city's designs mark for its training dummies, like the barracks' four
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The spots, each facing the way its dummy does, none for a village that isn't a city</returns>
		internal static List<Spot> Dummies(Village village)
		{
			CityPlan plan = PlanOf(village);
			return((plan != null) ? plan.DummySpots.ConvertAll((CityPlan.Mark mark) => ToSpot(village, mark)) : new List<Spot>());
		}

		/// <summary>
		/// Finds the building of a city's plan a house of the village is
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="house">The house</param>
		/// <returns>The building, an index into the plan's Buildings, or -1</returns>
		private static int BuildingOf(CityPlan plan, Vector3 anchor, VillagePaths.House house)
		{
			for (int building = 0; building < plan.Buildings.Count; building++)
			{
				Vector2 center = plan.Buildings[building].Placed.Center;
				if (Utils.DistanceXZ(anchor + new Vector3(center.x, 0f, center.y), house.Center) <= CityHomes.Match)
				{
					return(building);
				}
			}
			return(-1);
		}

		/// <summary>
		/// Lists the spots a city's building marks for its shopkeeper or Tavernkeeper to stand idle at, minding it
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="house">The building's house</param>
		/// <returns>The spots, none for a building that marks none or a village that isn't a city</returns>
		internal static List<Spot> IdleIn(Village village, VillagePaths.House house)
		{
			CityPlan plan = PlanOf(village);
			return(SpotsIn(village, house, plan, plan?.IdleSpots));
		}

		/// <summary>
		/// Lists the spots a city's building marks for a viking to stand at and play its music (see
		/// CityPlan.MusicianSpots)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="house">The building's house</param>
		/// <returns>The spots, none for a building that marks none or a village that isn't a city</returns>
		internal static List<Spot> MusicianIn(Village village, VillagePaths.House house)
		{
			CityPlan plan = PlanOf(village);
			return(SpotsIn(village, house, plan, plan?.MusicianSpots));
		}

		/// <summary>
		/// Lists those of a city's marked spots that are in one of its buildings
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="house">The building's house</param>
		/// <param name="plan">The city's plan, or null for a village that isn't a city</param>
		/// <param name="marks">The plan's spots to look through, or null without a plan</param>
		/// <returns>The spots in the building</returns>
		private static List<Spot> SpotsIn(Village village, VillagePaths.House house, CityPlan plan, List<CityPlan.Mark> marks)
		{
			List<Spot> spots = new List<Spot>();
			if (plan == null || marks.Count == 0)
			{
				return(spots);
			}
			int building = BuildingOf(plan, village.Zdo.GetPosition(), house);
			foreach (CityPlan.Mark mark in marks)
			{
				if (building >= 0 && mark.Building == building)
				{
					spots.Add(ToSpot(village, mark));
				}
			}
			return(spots);
		}

		/// <summary>
		/// Lists the spots a lookout's tower or gate marks for it to stand idle at, keeping watch (see
		/// CityWatch.IdleMarksFor)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="plan">The city's plan</param>
		/// <param name="role">The lookout's role</param>
		/// <returns>The spots, none for a patrol or a tower or gate that marks none</returns>
		internal static List<Spot> IdleFor(Village village, CityPlan plan, CityWatch.Role role)
		{
			return(CityWatch.IdleMarksFor(plan, role).ConvertAll((CityPlan.Mark mark) => ToSpot(village, mark)));
		}

		/// <summary>
		/// Finds a spot among others - the first within SameSpot of it
		/// </summary>
		/// <param name="spots">The spots</param>
		/// <param name="position">Where the spot is</param>
		/// <returns>Its index, or -1 when it isn't among them</returns>
		internal static int IndexOf(List<Spot> spots, Vector3 position)
		{
			return(spots.FindIndex((Spot spot) => Vector3.Distance(spot.Position, position) <= SameSpot));
		}

		/// <summary>
		/// Lists the spots no one else stands at - none within a clearance, across, of a spot another viking keeps, or of
		/// a spot to stay away from
		/// </summary>
		/// <param name="spots">The spots</param>
		/// <param name="taken">The spots other vikings keep</param>
		/// <param name="avoid">Spots to stay away from, like one the viking couldn't get to</param>
		/// <param name="clearance">How far from a taken spot or one to avoid a free one has to be, in meters</param>
		/// <returns>The free spots</returns>
		internal static List<Spot> Free(List<Spot> spots, List<Vector3> taken, List<Vector3> avoid, float clearance)
		{
			return(spots.FindAll((Spot spot) => !taken.Exists((Vector3 other) => Across(other, spot.Position) < clearance) && !avoid.Exists((Vector3 other) => Across(other, spot.Position) < clearance)));
		}

		/// <summary>
		/// How long a viking keeps one spot before it moves on to another its building, tower or gate marks, in seconds -
		/// it moves as it next starts minding its shop or keeping watch after that
		/// </summary>
		private const float KeepTimeMin = 90f;
		private const float KeepTimeMax = 150f;

		/// <summary>
		/// Picks until when a viking keeps a spot it just took (see MovesOn)
		/// </summary>
		/// <returns>The time, in Time.time seconds</returns>
		internal static float KeepUntil()
		{
			return(Time.time + Random.Range(KeepTimeMin, KeepTimeMax));
		}

		/// <summary>
		/// How far from a spot to stand idle at a seat can be for a viking there to sit on it, across, and up or down, in
		/// meters
		/// </summary>
		private const float SeatReach = 1.5f;
		private const float SeatRise = 1f;

		/// <summary>
		/// Checks whether a seat is near enough a spot to stand idle at for a viking there to sit on it instead
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="seat">Where the seat holds whoever sits on it, at their feet</param>
		/// <returns>True when it is</returns>
		internal static bool SeatNear(Vector3 spot, Vector3 seat)
		{
			return(Across(spot, seat) <= SeatReach && Mathf.Abs(spot.y - seat.y) <= SeatRise);
		}

		/// <summary>
		/// Lists the spots a viking can move on to from the one it keeps - those at least a clearance from it, up or down
		/// counting too, so one on the floor above is another spot
		/// </summary>
		/// <param name="spots">The spots it can take</param>
		/// <param name="kept">The spot it keeps</param>
		/// <param name="clearance">How far from it another has to be, in meters</param>
		/// <returns>The other spots</returns>
		internal static List<Spot> Elsewhere(List<Spot> spots, Vector3 kept, float clearance)
		{
			return(spots.FindAll((Spot spot) => Vector3.Distance(spot.Position, kept) >= clearance));
		}

		/// <summary>
		/// Checks whether a viking moves on from the spot it keeps - once it has kept it long enough, with another to go to
		/// </summary>
		/// <param name="elsewhere">How many other spots it can take (see Elsewhere)</param>
		/// <param name="keepUntil">Until when it keeps its spot, in Time.time seconds (see KeepUntil)</param>
		/// <param name="now">The time now, in Time.time seconds</param>
		/// <returns>True when it does</returns>
		internal static bool MovesOn(int elsewhere, float keepUntil, float now)
		{
			return(elsewhere > 0 && now >= keepUntil);
		}

		/// <summary>
		/// Works out how far apart two points are across, leaving out the height
		/// </summary>
		/// <param name="a">One point</param>
		/// <param name="b">The other</param>
		/// <returns>The distance, in meters</returns>
		private static float Across(Vector3 a, Vector3 b)
		{
			return(new Vector2(a.x - b.x, a.z - b.z).magnitude);
		}

		/// <summary>
		/// Finds the beds a city's designs mark as the beds of the vikings who work in their buildings (see
		/// CityPlan.BedSign) - for each sign, the loaded bed nearest its pole's foot in the same building, in a building
		/// some profession works in (see CityHomes.HasWorker)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The beds, none for a village that isn't a city</returns>
		internal static List<WorkBed> WorkBeds(Village village)
		{
			List<WorkBed> beds = new List<WorkBed>();
			CityPlan plan = PlanOf(village);
			if (plan == null || plan.BedMarks.Count == 0)
			{
				return(beds);
			}
			List<CityHomes.Place> places = CityHomes.Places(village);
			Vector3 anchor = village.Zdo.GetPosition();
			foreach (CityPlan.Mark mark in plan.BedMarks)
			{
				if (mark.Building < 0)
				{
					continue;
				}
				int place = places.FindIndex((CityHomes.Place each) => BuildingOf(plan, anchor, each.House) == mark.Building);
				if (place < 0 || !CityHomes.HasWorker(places[place].Design))
				{
					continue;
				}
				Vector3 spot = World(village, mark.Position);
				Bed nearest = null;
				float nearestDistance = float.MaxValue;
				foreach (Bed bed in VillageBeds.Loaded())
				{
					if (!bed || bed.m_nview == null || !bed.m_nview.IsValid() || !Village.InHouse(places[place].House, bed.transform.position, 0.5f))
					{
						continue;
					}
					float distance = Vector3.Distance(bed.transform.position, spot);
					if (distance < nearestDistance)
					{
						nearest = bed;
						nearestDistance = distance;
					}
				}
				if (nearest != null)
				{
					beds.Add(new WorkBed { Bed = nearest, Place = places[place] });
				}
			}
			return(beds);
		}

		/// <summary>
		/// Finds whether a bed is one a sign marks as the bed of the viking who works in its building
		/// </summary>
		/// <param name="beds">The city's marked beds (see WorkBeds)</param>
		/// <param name="bed">The bed's ZDO</param>
		/// <param name="place">Set to its building</param>
		/// <returns>True when it is</returns>
		internal static bool IsWorkBed(List<WorkBed> beds, ZDO bed, out CityHomes.Place place)
		{
			foreach (WorkBed each in beds)
			{
				if (each.Bed && each.Bed.m_nview != null && each.Bed.m_nview.GetZDO() == bed)
				{
					place = each.Place;
					return(true);
				}
			}
			place = default(CityHomes.Place);
			return(false);
		}
	}
}
