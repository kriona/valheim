using System.Collections.Generic;
using Kriona.Ground;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Where a new city's vikings start as they all move in at once - where their schedule has them at that hour (see
	/// CitySchedule): the Watch on watch at their posts or on their rounds, a shopkeeper at work or minding its shop in
	/// its shop, a Tavernkeeper at work in its tavern, anyone with an evening at the tavern in a tavern, and anyone
	/// asleep or getting up in their home. The rest stay where they came, beside the city's buildings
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
			Tavern
		}

		/// <summary>
		/// How far from a watch post the navmesh is looked for, in meters
		/// </summary>
		private const float PostReach = 3f;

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
		/// Moves a new city's vikings, all moved in together, to where their schedule has them (see PlaceFor) before
		/// their first update, writing to the log how many went where, and how many start beside the buildings for want
		/// of a spot where their schedule has them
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
			List<CityHomes.Place> taverns = CityHomes.Places(village).FindAll((CityHomes.Place place) => CityDesigns.Is(place.Design, CityDesigns.TavernName));
			int[] tavernCounts = new int[taverns.Count];
			bool preparing = CityCelebration.Preparing(village);
			List<Vector3> taken = new List<Vector3>();
			Dictionary<Place, int> counts = new Dictionary<Place, int>();
			int missed = 0;
			foreach (ZDO zdo in newcomers)
			{
				if (!CitySchedule.Now(zdo, out CitySchedule.Activity activity))
				{
					continue;
				}
				CityProfessions.Profession profession = CityProfessions.Of(zdo);
				Place place = PlaceFor(profession, activity, CitySchedule.MindsShopNow(zdo, preparing));
				if (place == Place.Arrival || !SpotFor(village, plan, zdo, profession, place, taverns, tavernCounts, taken, out Vector3 spot))
				{
					if (place != Place.Arrival)
					{
						missed++;
					}
					place = Place.Arrival;
				}
				else
				{
					Move(zdo, spot);
					taken.Add(spot);
				}
				counts[place] = (counts.TryGetValue(place, out int count) ? count : 0) + 1;
			}
			Plugin.Log.LogInfo("City: the " + newcomers.Count + " vikings moving into the city at " + village.Farm.ToString("F0") + " start where their schedule has them at " + (EnvMan.instance.GetDayFraction() * 24f).ToString("F1") + " - " + Counted(counts, Place.Post) + " at their watch posts, " + Counted(counts, Place.Shop) + " in their shops and taverns at work, " + Counted(counts, Place.Tavern) + " in a tavern for the evening, " + Counted(counts, Place.Home) + " at home, and " + Counted(counts, Place.Arrival) + " beside the buildings, " + missed + " of them with no spot found where their schedule has them");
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
		/// Finds the spot a viking starts at in its place - a spot on the floor of its home, its own shop or tavern, or a
		/// tavern for the evening, or the ground of its watch post or the first corner of its round
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="plan">The city's plan</param>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="profession">Its profession</param>
		/// <param name="place">Where it starts</param>
		/// <param name="taverns">The city's taverns</param>
		/// <param name="tavernCounts">How many vikings start in each tavern, added to</param>
		/// <param name="taken">The spots other vikings start at</param>
		/// <param name="spot">The spot</param>
		/// <returns>False when there's none, like a shopkeeper whose city doesn't have its shop</returns>
		private static bool SpotFor(Village village, CityPlan plan, ZDO zdo, CityProfessions.Profession profession, Place place, List<CityHomes.Place> taverns, int[] tavernCounts, List<Vector3> taken, out Vector3 spot)
		{
			spot = Vector3.zero;
			Vector3 homeCenter = zdo.GetVec3(Village.HomeKey, Vector3.zero);
			VillagePaths.House home = default(VillagePaths.House);
			bool hasHome = (homeCenter != Vector3.zero && village.NearestHouse(homeCenter, out home));
			switch (place)
			{
				case Place.Home:
					return(hasHome && FloorSpot(home, taken, out spot));
				case Place.Shop:
					return(hasHome && CityHomes.IsOwnBuilding(village, home, profession) && FloorSpot(home, taken, out spot));
				case Place.Tavern:
					{
						int tavern = PickTavern(taverns, tavernCounts, homeCenter);
						if (tavern < 0)
						{
							return(false);
						}
						tavernCounts[tavern]++;
						return(FloorSpot(taverns[tavern].House, taken, out spot));
					}
				case Place.Post:
					return(PostSpot(village, plan, zdo, out spot));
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
		/// VillageLife.FloorSpotHeight of it, and clear of any fire, lit or not (see FireSafety.ByFire), at least Apart
		/// from the spots other vikings start at, or the last such spot tried when none is that far apart. With the
		/// navmesh not built there yet, VillageLife.FloorSpot gives the building's middle at its floor's height (see
		/// Village.FloorHeight), which isn't on the navmesh either
		/// </summary>
		/// <param name="house">The building</param>
		/// <param name="taken">The spots other vikings start at</param>
		/// <param name="spot">The spot</param>
		/// <returns>False when no spot tried is on the navmesh and clear of the fires, so the viking starts beside the
		/// buildings</returns>
		private static bool FloorSpot(VillagePaths.House house, List<Vector3> taken, out Vector3 spot)
		{
			spot = house.Center;
			bool found = false;
			for (int i = 0; i < FloorTries; i++)
			{
				if (!NavmeshPoints.FindValidPoint(out Vector3 valid, VillageLife.FloorSpot(house), VillageLife.FloorSpotHeight, Pathfinding.AgentType.Humanoid) || FireSafety.ByFire(valid))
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
		/// Finds the ground of a Watch viking's post, or the first corner of its round (see CityWatch.PointsFor), on the
		/// navmesh - below the walls for one that keeps watch up on them, which it climbs from there
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="plan">The city's plan</param>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="spot">The spot</param>
		/// <returns>False when the city has no plan, or the post's ground isn't on the navmesh</returns>
		private static bool PostSpot(Village village, CityPlan plan, ZDO zdo, out Vector3 spot)
		{
			spot = Vector3.zero;
			if (plan == null || !CityWatch.RoleOf(village, zdo, out CityWatch.Role role))
			{
				return(false);
			}
			List<Vector2> points = CityWatch.PointsFor(plan, role);
			if (points.Count == 0)
			{
				return(false);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			Vector3 ground = new Vector3(anchor.x + points[0].x, level, anchor.z + points[0].y);
			return(NavmeshPoints.FindValidPoint(out spot, ground, PostReach, Pathfinding.AgentType.Humanoid));
		}

		/// <summary>
		/// Moves a viking spawned this frame to a spot, with its body, its ZDO and the point its AI keeps to
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="spot">The spot</param>
		private static void Move(ZDO zdo, Vector3 spot)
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
			BaseAI ai = instance.GetComponent<BaseAI>();
			if (ai != null)
			{
				ai.SetPatrolPoint();
			}
		}
	}
}
