using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Where a new city's vikings start as they move in, a few at a time - where their schedule has them at that hour (see
	/// CitySchedule): the Watch on watch at their posts or on their rounds, a shopkeeper at work or minding its shop in
	/// its shop, a Tavernkeeper at work in its tavern, anyone with an evening at the tavern in a tavern, and anyone
	/// asleep or getting up in their home. The rest stay where they came, beside the city's buildings. A city's vikings
	/// start the same way when it runs again after no one was near it for a while (see CityCatchUp), but the rest start
	/// at home or at the plaza in their free time, and at the plaza otherwise
	/// </summary>
	internal static class CityStartSpots
	{
		/// <summary>
		/// Where a viking starts
		/// </summary>
		internal enum Place
		{
			Arrival,
			Home,
			Shop,
			Post,
			Tavern,
			Plaza
		}

		/// <summary>
		/// How far from the plaza's open ground a viking caught up there starts at most, in meters
		/// </summary>
		private const float PlazaSpread = 6f;

		/// <summary>
		/// How long a spot a viking was caught up to is kept from the next, in seconds - a city's vikings load over a
		/// few seconds as its ground does, and are caught up one at a time
		/// </summary>
		private const float CaughtUpKeep = 60f;

		/// <summary>
		/// The spots vikings were lately caught up to, and when, in Time.time seconds
		/// </summary>
		private static readonly List<KeyValuePair<Vector3, float>> caughtUp = new List<KeyValuePair<Vector3, float>>();

		/// <summary>
		/// How far from a watch post the navmesh is looked for, in meters
		/// </summary>
		private const float PostReach = 3f;

		/// <summary>
		/// The room a viking needs to stand at a spot up on the walls - a body StandRoomRadius wide, from StandRoomFrom over
		/// its feet, so the floor it stands on isn't counted, up to StandRoomHeight, in meters (see HasStandRoom)
		/// </summary>
		private const float StandRoomFrom = 0.1f;
		private const float StandRoomHeight = 1.8f;
		private const float StandRoomRadius = 0.3f;

		/// <summary>
		/// The layers looked across for a piece where a viking would stand (see HasStandRoom)
		/// </summary>
		private static int standRoomMask;

		/// <summary>
		/// How many spots on a building's floor are tried for one on the navmesh, clear of the fires and at least Apart
		/// from those already taken, and how far apart that is, in meters
		/// </summary>
		private const int FloorTries = 6;
		private const float Apart = 1f;

		/// <summary>
		/// Works out where a city viking starts, by its profession and what its schedule has it doing
		/// </summary>
		/// <param name="profession">Its profession</param>
		/// <param name="activity">What its schedule has it doing</param>
		/// <param name="mindsShop">Whether it minds its shop in its free time now (see CitySchedule.MindsShopNow)</param>
		/// <returns>Where it starts</returns>
		internal static Place PlaceFor(CityProfessions.Profession profession, CitySchedule.Activity activity, bool mindsShop)
		{
			switch (activity)
			{
				case CitySchedule.Activity.Sleep:
				case CitySchedule.Activity.WakeUp:
					return(Place.Home);
				case CitySchedule.Activity.Tavern:
					return(Place.Tavern);
				case CitySchedule.Activity.Work:
					if (profession == CityProfessions.Profession.Watch)
					{
						return(Place.Post);
					}
					return((profession == CityProfessions.Profession.Tavernkeeper || CityProfessions.KeepsShop(profession)) ? Place.Shop : Place.Arrival);
				case CitySchedule.Activity.Free:
					return(mindsShop ? Place.Shop : Place.Arrival);
				default:
					return(Place.Arrival);
			}
		}

		/// <summary>
		/// Works out where a city viking starts once its city is caught up (see CityCatchUp) - where a new city's viking
		/// would (see PlaceFor), but in its free time at home or at the plaza, half of them each by their seed, and at the
		/// plaza at work with no post or shop to be at, or celebrating
		/// </summary>
		/// <param name="profession">Its profession</param>
		/// <param name="activity">What its schedule has it doing</param>
		/// <param name="mindsShop">Whether it minds its shop in its free time now (see CitySchedule.MindsShopNow)</param>
		/// <param name="seed">A number of the viking's own</param>
		/// <returns>Where it starts</returns>
		internal static Place CatchUpPlaceFor(CityProfessions.Profession profession, CitySchedule.Activity activity, bool mindsShop, int seed)
		{
			Place place = PlaceFor(profession, activity, mindsShop);
			if (place != Place.Arrival)
			{
				return(place);
			}
			return((activity == CitySchedule.Activity.Free && (seed & 1) == 0) ? Place.Home : Place.Plaza);
		}

		/// <summary>
		/// Finds where a city viking starts once its city is caught up (see CatchUpPlaceFor) - at the plaza, once it may
		/// fall back on it, when its place has no spot, like a shopkeeper whose city doesn't have its shop or a home
		/// whose navmesh isn't built yet - kept apart from those lately caught up
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="fallBack">Whether it starts at the plaza when its place has no spot</param>
		/// <param name="spot">The spot</param>
		/// <param name="place">Set to where it starts</param>
		/// <returns>False with no spot on the navmesh found, when it isn't built there yet, or for a viking with no
		/// profession</returns>
		internal static bool CatchUpSpot(Village village, ZDO zdo, bool fallBack, out Vector3 spot, out Place place)
		{
			spot = Vector3.zero;
			place = Place.Arrival;
			if (village == null || !village.IsCity() || !CitySchedule.Now(zdo, out CitySchedule.Activity activity))
			{
				return(false);
			}
			caughtUp.RemoveAll((KeyValuePair<Vector3, float> kept) => Time.time - kept.Value > CaughtUpKeep);
			List<Vector3> taken = caughtUp.ConvertAll((KeyValuePair<Vector3, float> kept) => kept.Key);
			CityProfessions.Profession profession = CityProfessions.Of(zdo);
			place = CatchUpPlaceFor(profession, activity, CitySchedule.MindsShopNow(zdo, CityCelebration.Preparing(village)), zdo.m_uid.GetHashCode());
			Vector3 open = village.RallyPoint();
			if (place != Place.Plaza)
			{
				List<CityHomes.Place> taverns = CityHomes.Places(village).FindAll((CityHomes.Place found) => CityDesigns.Is(found.Design, CityDesigns.TavernName));
				if (SpotFor(village, CityBuilder.PlanOf(village.Zdo), zdo, profession, place, taverns, new int[taverns.Count], taken, open, out spot, out string _))
				{
					caughtUp.Add(new KeyValuePair<Vector3, float>(spot, Time.time));
					return(true);
				}
				if (!fallBack)
				{
					return(false);
				}
				place = Place.Plaza;
			}
			if (!PlazaSpot(open, taken, out spot))
			{
				return(false);
			}
			caughtUp.Add(new KeyValuePair<Vector3, float>(spot, Time.time));
			return(true);
		}

		/// <summary>
		/// Picks a spot on the navmesh within PlazaSpread of the plaza's open ground, clear of any fire, lit or not (see
		/// FireSafety.ByFire), with a whole path to the open ground, so a patch of navmesh cut off from it, like the top
		/// of a fire's path blocker, isn't taken - at least Apart from the spots other vikings start at, or the last such
		/// spot tried when none is that far apart
		/// </summary>
		/// <param name="open">The spot on the city's open ground (see Village.RallyPoint)</param>
		/// <param name="taken">The spots other vikings start at</param>
		/// <param name="spot">The spot</param>
		/// <returns>False when no spot tried is on the navmesh, clear of the fires and with a way to the open
		/// ground</returns>
		private static bool PlazaSpot(Vector3 open, List<Vector3> taken, out Vector3 spot)
		{
			spot = open;
			bool found = false;
			for (int i = 0; i < FloorTries; i++)
			{
				Vector2 offset = Random.insideUnitCircle * PlazaSpread;
				Vector3 tried = open + new Vector3(offset.x, 0f, offset.y);
				if (!NavmeshPoints.FindValidPoint(out Vector3 valid, tried, PostReach, Pathfinding.AgentType.Humanoid) || FireSafety.ByFire(valid) || !Pathfinding.instance.HavePath(valid, open, Pathfinding.AgentType.Humanoid))
				{
					continue;
				}
				spot = valid;
				found = true;
				if (!taken.Exists((Vector3 other) => Vector3.Distance(other, valid) < Apart))
				{
					break;
				}
			}
			return(found);
		}

		/// <summary>
		/// A new city's vikings moving in so far, whose spots are kept from those coming after them, with how many went
		/// where, for the log once they all have
		/// </summary>
		private class Arrivals
		{
			public int[] TavernCounts;
			public readonly List<Vector3> Taken = new List<Vector3>();
			public readonly Dictionary<Place, int> Counts = new Dictionary<Place, int>();
			public readonly List<ZDO> Vikings = new List<ZDO>();
			public int Missed;
		}

		/// <summary>
		/// The vikings moving into each new city so far, by the city's ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, Arrivals> arrivals = new Dictionary<ZDOID, Arrivals>();

		/// <summary>
		/// Forgets the spots vikings were lately caught up to and the cities being moved into, as the world is left
		/// </summary>
		internal static void Forget()
		{
			caughtUp.Clear();
			arrivals.Clear();
		}

		/// <summary>
		/// Moves some of a new city's vikings, which move in a few at a time, to where their schedule has them (see
		/// PlaceFor) before their first update, keeping the spots taken from those that come after them - writing to the
		/// test log the spot each one moved starts at, where it came from and what's under it (see
		/// VillageLife.DescribeUnder). MovedIn sums them up once they all have
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="newcomers">The vikings that moved in, all of them spawned this frame</param>
		public static void MoveIn(Village village, List<ZDO> newcomers)
		{
			if (village == null || !village.IsCity() || newcomers.Count == 0 || ZNetScene.instance == null || EnvMan.instance == null)
			{
				return;
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			List<CityHomes.Place> places = CityHomes.Places(village);
			List<CityHomes.Place> taverns = places.FindAll((CityHomes.Place place) => CityDesigns.Is(place.Design, CityDesigns.TavernName));
			if (!arrivals.TryGetValue(village.Zdo.m_uid, out Arrivals so))
			{
				so = new Arrivals { TavernCounts = new int[taverns.Count] };
				arrivals[village.Zdo.m_uid] = so;
			}
			int[] tavernCounts = so.TavernCounts;
			bool preparing = CityCelebration.Preparing(village);
			List<Vector3> taken = so.Taken;
			Vector3 open = village.RallyPoint();
			Dictionary<Place, int> counts = so.Counts;
			so.Vikings.AddRange(newcomers);
			foreach (ZDO zdo in newcomers)
			{
				if (!CitySchedule.Now(zdo, out CitySchedule.Activity activity))
				{
					continue;
				}
				CityProfessions.Profession profession = CityProfessions.Of(zdo);
				Place place = PlaceFor(profession, activity, CitySchedule.MindsShopNow(zdo, preparing));
				if (place == Place.Arrival || !SpotFor(village, plan, zdo, profession, place, taverns, tavernCounts, taken, open, out Vector3 spot, out string from))
				{
					if (place != Place.Arrival)
					{
						so.Missed++;
					}
					place = Place.Arrival;
				}
				else
				{
					Move(zdo, spot);
					taken.Add(spot);
					if (TestLog.On || Player.m_debugMode)
					{
						Plugin.Log.LogInfo("City start: " + TestLog.Name(zdo) + " starts " + DescribePlace(place) + " at " + Coords.Of(spot, "F2") + " - " + from + " - " + VillageLife.DescribeUnder(spot));
					}
				}
				counts[place] = (counts.TryGetValue(place, out int count) ? count : 0) + 1;
			}
		}

		/// <summary>
		/// Writes to the log, once all of a new city's vikings have moved in (see MoveIn), how many went where, how many
		/// start beside the buildings for want of a spot where their schedule has them, and how many call each building
		/// home - and forgets them
		/// </summary>
		/// <param name="village">The city</param>
		public static void MovedIn(Village village)
		{
			if (village == null || !arrivals.TryGetValue(village.Zdo.m_uid, out Arrivals so))
			{
				return;
			}
			arrivals.Remove(village.Zdo.m_uid);
			if (EnvMan.instance == null)
			{
				return;
			}
			Dictionary<Place, int> counts = so.Counts;
			Plugin.Log.LogInfo("City: the " + so.Vikings.Count + " vikings moving into the city at " + Coords.Of(village.Farm) + " start where their schedule has them at " + (EnvMan.instance.GetDayFraction() * 24f).ToString("F1") + " - " + Counted(counts, Place.Post) + " at their watch posts, " + Counted(counts, Place.Shop) + " in their shops and taverns at work, " + Counted(counts, Place.Tavern) + " in a tavern for the evening, " + Counted(counts, Place.Home) + " at home, and " + Counted(counts, Place.Arrival) + " beside the buildings, " + so.Missed + " of them with no spot found where their schedule has them - calling home " + DescribeHomes(CityHomes.Places(village), so.Vikings));
		}

		/// <summary>
		/// Describes for the log how many of a new city's vikings call each of its buildings home, like "the Barracks at
		/// (...) 42, the Tavern at (...) 4", leaving out the buildings no one does, and how many call another house home
		/// </summary>
		/// <param name="places">The city's buildings (see CityHomes.Places)</param>
		/// <param name="newcomers">The vikings that moved in</param>
		/// <returns>The description</returns>
		private static string DescribeHomes(List<CityHomes.Place> places, List<ZDO> newcomers)
		{
			List<Vector3> centers = places.ConvertAll((CityHomes.Place place) => place.House.Center);
			List<Vector3> homes = newcomers.ConvertAll((ZDO zdo) => zdo.GetVec3(Village.HomeKey, Vector3.zero));
			int[] counts = HomeCounts(centers, homes, out int elsewhere);
			List<string> parts = new List<string>();
			for (int i = 0; i < places.Count; i++)
			{
				if (counts[i] > 0)
				{
					parts.Add("the " + places[i].Design + " at " + Coords.Of(places[i].House.Center) + " " + counts[i]);
				}
			}
			if (elsewhere > 0)
			{
				parts.Add(elsewhere + " another house");
			}
			return((parts.Count > 0) ? string.Join(", ", parts) : "no building");
		}

		/// <summary>
		/// Counts how many homes are each of a city's buildings - a home within CityHomes.Match of a building's middle,
		/// seen from above, is that building
		/// </summary>
		/// <param name="centers">The middles of the city's buildings</param>
		/// <param name="homes">The middles of the houses the vikings call home</param>
		/// <param name="elsewhere">Set to how many homes are none of the buildings</param>
		/// <returns>How many homes are each building, in the order of centers</returns>
		internal static int[] HomeCounts(List<Vector3> centers, List<Vector3> homes, out int elsewhere)
		{
			int[] counts = new int[centers.Count];
			elsewhere = 0;
			foreach (Vector3 home in homes)
			{
				int found = centers.FindIndex((Vector3 center) => Utils.DistanceXZ(home, center) <= CityHomes.Match);
				if (found >= 0)
				{
					counts[found]++;
				}
				else
				{
					elsewhere++;
				}
			}
			return(counts);
		}

		/// <summary>
		/// Gets how many vikings went to a place
		/// </summary>
		/// <param name="counts">How many went to each</param>
		/// <param name="place">The place</param>
		/// <returns>How many</returns>
		private static int Counted(Dictionary<Place, int> counts, Place place)
		{
			return(counts.TryGetValue(place, out int count) ? count : 0);
		}

		/// <summary>
		/// Describes where a viking starts, for the log, like "at home" or "in its shop"
		/// </summary>
		/// <param name="place">Where it starts</param>
		/// <returns>The description</returns>
		internal static string DescribePlace(Place place)
		{
			switch (place)
			{
				case Place.Home:
					return("at home");
				case Place.Shop:
					return("in its shop or tavern at work");
				case Place.Tavern:
					return("in a tavern for the evening");
				case Place.Post:
					return("at its watch post");
				case Place.Plaza:
					return("at the plaza");
				default:
					return("beside the buildings");
			}
		}

		/// <summary>
		/// Finds the spot a viking starts at in its place - a spot on the floor of its home, its own shop or tavern, or a
		/// tavern for the evening, or where it keeps watch (see PostSpot)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="plan">The city's plan</param>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="profession">Its profession</param>
		/// <param name="place">Where it starts</param>
		/// <param name="taverns">The city's taverns</param>
		/// <param name="tavernCounts">How many vikings start in each tavern, added to</param>
		/// <param name="taken">The spots other vikings start at</param>
		/// <param name="open">The spot on the city's open ground (see Village.RallyPoint)</param>
		/// <param name="spot">The spot</param>
		/// <param name="from">Given where the spot came from, for the log, or "" when the test log is off</param>
		/// <returns>False when there's none, like a shopkeeper whose city doesn't have its shop</returns>
		private static bool SpotFor(Village village, CityPlan plan, ZDO zdo, CityProfessions.Profession profession, Place place, List<CityHomes.Place> taverns, int[] tavernCounts, List<Vector3> taken, Vector3 open, out Vector3 spot, out string from)
		{
			spot = Vector3.zero;
			from = "";
			Vector3 homeCenter = zdo.GetVec3(Village.HomeKey, Vector3.zero);
			VillagePaths.House home = default(VillagePaths.House);
			bool hasHome = (homeCenter != Vector3.zero && village.NearestHouse(homeCenter, out home));
			switch (place)
			{
				case Place.Home:
					return(hasHome && FloorSpot(home, taken, open, out spot, out from));
				case Place.Shop:
					return(hasHome && CityHomes.IsOwnBuilding(village, home, profession) && FloorSpot(home, taken, open, out spot, out from));
				case Place.Tavern:
					{
						int tavern = PickTavern(taverns, tavernCounts, homeCenter);
						if (tavern < 0)
						{
							return(false);
						}
						tavernCounts[tavern]++;
						return(FloorSpot(taverns[tavern].House, taken, open, out spot, out from));
					}
				case Place.Post:
					return(PostSpot(village, plan, zdo, out spot, out from));
				default:
					return(false);
			}
		}

		/// <summary>
		/// Picks the tavern a viking starts its evening in - the one it lives in, or else the one the fewest start in,
		/// the nearest its home of those, as ChooseTavern spreads them
		/// </summary>
		/// <param name="taverns">The city's taverns</param>
		/// <param name="counts">How many vikings start in each</param>
		/// <param name="home">The middle of the viking's home, or zero when it has none</param>
		/// <returns>The tavern's index, or -1 when the city has none</returns>
		internal static int PickTavern(List<CityHomes.Place> taverns, int[] counts, Vector3 home)
		{
			int best = -1;
			float nearest = float.MaxValue;
			for (int i = 0; i < taverns.Count; i++)
			{
				float distance = Utils.DistanceXZ(home, taverns[i].House.Center);
				if (home != Vector3.zero && distance <= CityHomes.Match)
				{
					return(i);
				}
				if (best < 0 || counts[i] < counts[best] || (counts[i] == counts[best] && distance < nearest))
				{
					best = i;
					nearest = distance;
				}
			}
			return(best);
		}

		/// <summary>
		/// Picks a spot on a building's floor (see VillageLife.FloorSpot) on the navmesh, within
		/// VillageLife.FloorSpotHeight of it, clear of any fire, lit or not (see FireSafety.ByFire), and with a whole
		/// path out to the city's open ground, so a spot on a bed's top or an upper floor the navmesh cuts off isn't
		/// taken - at least Apart from the spots other vikings start at, or the last such spot tried when none is that
		/// far apart. With the navmesh not built there yet, VillageLife.FloorSpot gives the building's middle at its
		/// floor's height (see Village.FloorHeight), which isn't on the navmesh either
		/// </summary>
		/// <param name="house">The building</param>
		/// <param name="taken">The spots other vikings start at</param>
		/// <param name="open">The spot on the city's open ground (see Village.RallyPoint)</param>
		/// <param name="spot">The spot</param>
		/// <param name="from">Given where the spot came from, for the log - the spot VillageLife.FloorSpot picked, which
		/// try it was, how many tries before it had no way out, and what that noted (see VillageLife.FloorSpotMisses) -
		/// or "" when the test log is off</param>
		/// <returns>False when no spot tried is on the navmesh, clear of the fires and with a way out, so the viking
		/// starts beside the buildings</returns>
		private static bool FloorSpot(VillagePaths.House house, List<Vector3> taken, Vector3 open, out Vector3 spot, out string from)
		{
			spot = house.Center;
			from = "";
			bool logging = (TestLog.On || Player.m_debugMode);
			bool found = false;
			int shutIn = 0;
			for (int i = 0; i < FloorTries; i++)
			{
				VillageLife.FloorSpotMisses misses = (logging ? new VillageLife.FloorSpotMisses() : null);
				Vector3 tried = VillageLife.FloorSpot(house, out bool _, misses);
				if (!NavmeshPoints.FindValidPoint(out Vector3 valid, tried, VillageLife.FloorSpotHeight, Pathfinding.AgentType.Humanoid) || FireSafety.ByFire(valid))
				{
					continue;
				}
				if (!Pathfinding.instance.HavePath(valid, open, Pathfinding.AgentType.Humanoid))
				{
					shutIn++;
					continue;
				}
				spot = valid;
				found = true;
				if (logging)
				{
					from = "the navmesh " + Vector3.Distance(tried, valid).ToString("F2") + "m from " + Coords.Of(tried, "F2") + ", picked on the floor of the house at " + Coords.Of(house.Center) + " on try " + (i + 1) + " of " + FloorTries + ", " + shutIn + " before it with no whole path to the open ground at " + Coords.Of(open, "F1") + " - " + misses.Describe();
				}
				if (!taken.Exists((Vector3 other) => Vector3.Distance(other, valid) < Apart))
				{
					break;
				}
			}
			return(found);
		}

		/// <summary>
		/// Finds where a Watch viking keeps watch, the spot its watch job takes it to (see VillageLife.FindWatchPost) - one
		/// of the spots its tower or gate marks for its role to stand idle at, picked at random, which it keeps (see
		/// VillageLife.WatchIdleSpot), or else for a role that keeps watch up on the walls its post up there, or the first
		/// corner of its round along the walkway (see CityWatch.TopPointsFor), and otherwise the ground of its post or
		/// the first corner of its round (see CityWatch.PointsFor) on the navmesh - below the walls when no spot up there
		/// is found, as while the walkway's navmesh isn't built yet, which it climbs from there. A spot found up there is
		/// passed over for the one below when it has no room to stand (see HasStandRoom) or is by a fire (see
		/// FireSafety.ByFire) - as the city loads, a navmesh that hasn't caught up with the walls' pieces can lie under a
		/// floor or reach into a fire's flames
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="plan">The city's plan</param>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="spot">The spot</param>
		/// <param name="from">Given where the spot came from, for the log</param>
		/// <returns>False when the city has no plan, or the post's ground isn't on the navmesh</returns>
		private static bool PostSpot(Village village, CityPlan plan, ZDO zdo, out Vector3 spot, out string from)
		{
			spot = Vector3.zero;
			from = "";
			if (plan == null || !CityWatch.RoleOf(village, zdo, out CityWatch.Role role))
			{
				return(false);
			}
			List<Vector2> points = CityWatch.PointsFor(plan, role);
			if (points.Count == 0)
			{
				return(false);
			}
			List<CityMarks.Spot> idle = CityMarks.IdleFor(village, plan, role);
			if (idle.Count > 0)
			{
				spot = idle[Random.Range(0, idle.Count)].Position;
				from = "one of the " + idle.Count + " spots its post marks to stand idle at" + (CityWatch.UpTop(role) ? ", up on the walls" : "");
				return(true);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			List<Vector2> top = CityWatch.TopPointsFor(plan, role);
			string passedOver = "";
			if (top.Count > 0 && CityWallTops.Find(new Vector3(anchor.x + top[0].x, level, anchor.z + top[0].y), level, Pathfinding.AgentType.Humanoid, out Vector3 up))
			{
				passedOver = PassOverWhy(HasStandRoom(up), FireSafety.ByFire(up));
				if (passedOver.Length == 0)
				{
					spot = up;
					from = "the walkway at its post up on the walls";
					return(true);
				}
				TestLog.Count("City start posts up top passed over, by why", passedOver);
				passedOver = ", passing over the spot found for it up on the walls at " + Coords.Of(up, "F2") + ", " + passedOver;
			}
			else if (top.Count > 0)
			{
				passedOver = ", with no spot found for it up on the walls";
			}
			from = "the navmesh by the ground of its post" + passedOver;
			Vector3 ground = new Vector3(anchor.x + points[0].x, level, anchor.z + points[0].y);
			return(NavmeshPoints.FindValidPoint(out spot, ground, PostReach, Pathfinding.AgentType.Humanoid));
		}

		/// <summary>
		/// Names why a Watch viking's spot found up on the walls is passed over for the one below as its city starts, for
		/// the log and its count (see PostSpot)
		/// </summary>
		/// <param name="room">Whether there's room to stand there (see HasStandRoom)</param>
		/// <param name="byFire">Whether it's by a fire (see FireSafety.ByFire)</param>
		/// <returns>The why, or "" when it's taken</returns>
		internal static string PassOverWhy(bool room, bool byFire)
		{
			if (!room)
			{
				return("no room to stand there");
			}
			return((byFire ? "by a fire" : ""));
		}

		/// <summary>
		/// Checks whether a viking has room to stand at a spot - no piece across a body's width from just over its feet
		/// to its head, like the floor over a navmesh that hasn't caught up with it. A body's check rather than a ray up
		/// from its feet, since a ray starting inside a floor doesn't find it
		/// </summary>
		/// <param name="feet">The spot, at its feet</param>
		/// <returns>True when it has</returns>
		private static bool HasStandRoom(Vector3 feet)
		{
			if (standRoomMask == 0)
			{
				standRoomMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece");
			}
			Vector3 bottom = feet + Vector3.up * (StandRoomFrom + StandRoomRadius);
			Vector3 top = feet + Vector3.up * (StandRoomHeight - StandRoomRadius);
			return(!Physics.CheckCapsule(bottom, top, StandRoomRadius, standRoomMask, QueryTriggerInteraction.Ignore));
		}

		/// <summary>
		/// Moves a viking to a spot, with its body, its ZDO, the height a fall of its is measured from and the point its
		/// AI keeps to, noting the spot for the test log as where it loaded (see VillageLife.LogLoaded)
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="spot">The spot</param>
		internal static void Move(ZDO zdo, Vector3 spot)
		{
			zdo.SetPosition(spot);
			GameObject instance = ZNetScene.instance.FindInstance(zdo.m_uid);
			if (instance == null)
			{
				return;
			}
			instance.transform.position = spot;
			Rigidbody body = instance.GetComponent<Rigidbody>();
			if (body != null)
			{
				body.position = spot;
			}
			Character character = instance.GetComponent<Character>();
			if (character != null)
			{
				character.m_maxAirAltitude = spot.y;
			}
			BaseAI ai = instance.GetComponent<BaseAI>();
			if (ai != null)
			{
				ai.SetPatrolPoint();
			}
			VillageLife life = instance.GetComponent<VillageLife>();
			if (life != null)
			{
				life.LogLoaded();
			}
		}
	}
}
