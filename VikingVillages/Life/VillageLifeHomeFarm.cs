using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The farm a city's Farmer or Farm Guard works first - harvesting, planting and taking what it plants with from its
	/// own farm, and going over to the other farm only once its own has nothing left for it
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How far past a farm's ground a spot still counts as on it, in meters - enough for its Farmhouse's chests
		/// </summary>
		private const float HomeFarmReach = 10f;

		/// <summary>
		/// Finds the farm a city's Farmer or Farm Guard works first - by its place among the city's vikings of its
		/// profession, taking turns over the farms the way the Farmers do at the gates in the morning (see
		/// CityGateWait.FarmerGate) - two Farmers and a Farm Guard to each - so a Farmer's is the one outside the gate it
		/// waits at
		/// </summary>
		/// <returns>The farm's index, or -1 for any other viking, outside a city, or when the city's plan can't be
		/// made</returns>
		private int HomeFarm()
		{
			if (village == null || !village.IsCity() || AtOutpost())
			{
				return(-1);
			}
			CityProfessions.Profession profession = CityProfessions.Of(nview.GetZDO());
			if (profession != CityProfessions.Profession.Farmer && profession != CityProfessions.Profession.FarmGuard)
			{
				return(-1);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			if (plan == null)
			{
				return(-1);
			}
			int rank = ((profession == CityProfessions.Profession.FarmGuard) ? FarmGuardRank() : ProfessionRank(profession));
			return(CityGateWait.FarmerGate(rank, Mathf.Min(plan.Farms.Count, plan.Walls.Gates.Length)));
		}

		/// <summary>
		/// Finds a Farm Guard's place among its city's Farm Guards loaded here - an Adventurer standing in for one shares
		/// theirs, so each keeps its farm while one is away (see CityGuardRelief.InOrder)
		/// </summary>
		/// <returns>Its place, from 0, or -1 when it isn't among them</returns>
		private int FarmGuardRank()
		{
			List<string> places = new List<string>();
			foreach (Character other in village.Vikings())
			{
				if (other != null && other.m_nview != null && other.m_nview.IsValid() && !other.IsDead() && CityProfessions.Of(other.m_nview.GetZDO()) == CityProfessions.Profession.FarmGuard)
				{
					places.Add(CityStandIns.PlaceOf(other.m_nview.GetZDO()));
				}
			}
			return(CityGuardRelief.InOrder(places).IndexOf(CityStandIns.PlaceOf(nview.GetZDO())));
		}

		/// <summary>
		/// Lists the city's Farmers loaded here whose home farm is a farm (see HomeFarm) and who are working late, in the
		/// order HomeFarm gives them their farms
		/// </summary>
		/// <param name="farm">The farm's index</param>
		/// <param name="farmers">Set to how many Farmers loaded here have it as their home farm</param>
		/// <returns>Those of them working late</returns>
		private List<Character> LateFarmersOfFarm(int farm, out int farmers)
		{
			farmers = 0;
			List<Character> late = new List<Character>();
			CityPlan plan = ((village != null && village.IsCity()) ? CityBuilder.PlanOf(village.Zdo) : null);
			if (farm < 0 || plan == null)
			{
				return(late);
			}
			int farms = Mathf.Min(plan.Farms.Count, plan.Walls.Gates.Length);
			List<Character> all = village.Vikings().FindAll((Character other) => other != null && other.m_nview != null && other.m_nview.IsValid() && !other.IsDead() && CityProfessions.Of(other.m_nview.GetZDO()) == CityProfessions.Profession.Farmer);
			all.Sort(CompareByZDO);
			for (int i = 0; i < all.Count; i++)
			{
				if (CityGateWait.FarmerGate(i, farms) != farm)
				{
					continue;
				}
				farmers++;
				if (all[i].m_nview.GetZDO().GetBool(CityLateWork.WorkingLateKey))
				{
					late.Add(all[i]);
				}
			}
			return(late);
		}

		/// <summary>
		/// Finds the Farmers a city's Farm Guard working late guards - those of its home farm working late outside the
		/// city's walls
		/// </summary>
		/// <returns>The Farmers, none for any other viking or one not working late</returns>
		private List<Character> GuardedFarmers()
		{
			List<Character> guarded = new List<Character>();
			if (!workingLate || village == null || !village.IsCity() || CityProfessions.Of(nview.GetZDO()) != CityProfessions.Profession.FarmGuard)
			{
				return(guarded);
			}
			foreach (Character farmer in LateFarmersOfFarm(HomeFarm(), out int _))
			{
				if (!CityBounds.Inside(village, farmer.transform.position))
				{
					guarded.Add(farmer);
				}
			}
			return(guarded);
		}

		/// <summary>
		/// Whether a Farm Guard working late last waited for the Farmers of its farm to go back out, and the frame it was
		/// found on (see GuardWaitsInside)
		/// </summary>
		private bool guardWaits;
		private int guardWaitsFrame = -1;

		/// <summary>
		/// Checks whether a Farm Guard working late takes on no work in the fields - after dark, while the Farmers of its
		/// farm working late are all inside the walls (see CityLateWork.GuardWaitsInside) - once a frame, since each
		/// chore it looks at asks, writing when it starts waiting
		/// </summary>
		/// <returns>True when it waits, never for any other viking or one not working late</returns>
		private bool GuardWaitsInside()
		{
			if (!workingLate || village == null || !village.IsCity() || CityProfessions.Of(nview.GetZDO()) != CityProfessions.Profession.FarmGuard)
			{
				guardWaits = false;
				return(false);
			}
			if (guardWaitsFrame == Time.frameCount)
			{
				return(guardWaits);
			}
			guardWaitsFrame = Time.frameCount;
			bool farmersLate = (LateFarmersOfFarm(HomeFarm(), out int _).Count > 0);
			bool waits = CityLateWork.GuardWaitsInside(IsNight() || IsDusk(), farmersLate, GuardedPoints().Count > 0);
			if (waits && !guardWaits)
			{
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Farm: " + TestLog.Name(humanoid, "F1") + ", a Farm Guard working late, takes on no work in the fields while the Farmers of its farm working late are all inside the walls");
				}
				TestLog.Count("Farm Guards working late waiting for their Farmers to go back out", (CityBounds.Inside(village, transform.position) ? "inside the walls" : "outside the walls"));
			}
			guardWaits = waits;
			return(waits);
		}

		/// <summary>
		/// Where the Farmers a Farm Guard working late guards stood, and the frame it was found on (see GuardedPoints)
		/// </summary>
		private List<Vector3> guardedPoints = new List<Vector3>();
		private int guardedPointsFrame = -1;

		/// <summary>
		/// Finds where the Farmers a Farm Guard working late guards stand (see GuardedFarmers), so its work in the fields
		/// keeps within CityLateWork.GuardWorkReach of them - once a frame, since every enemy it looks at asks
		/// </summary>
		/// <returns>Where they stand, none when it guards none - not to be changed</returns>
		private List<Vector3> GuardedPoints()
		{
			if (guardedPointsFrame != Time.frameCount)
			{
				guardedPointsFrame = Time.frameCount;
				guardedPoints = GuardedFarmers().ConvertAll((Character farmer) => farmer.transform.position);
			}
			return(guardedPoints);
		}

		/// <summary>
		/// Checks whether a spot of the fields is near enough the Farmers a Farm Guard working late guards for it to work
		/// there (see CityLateWork.GuardWorkReach) - any spot when it guards none
		/// </summary>
		/// <param name="point">The spot</param>
		/// <param name="guarded">Where the Farmers it guards stand (see GuardedPoints)</param>
		/// <returns>True when it is</returns>
		private static bool NearGuarded(Vector3 point, List<Vector3> guarded)
		{
			return(guarded.Count == 0 || CityLateWork.NearAny(point, guarded, CityLateWork.GuardWorkReach));
		}

		/// <summary>
		/// Checks whether a point is near enough the Farmers a Farm Guard working late guards for it to fight there (see
		/// CityLateWork.GuardFightReach)
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is, never for a viking guarding none</returns>
		private bool NearGuardedFight(Vector3 point)
		{
			return(workingLate && CityLateWork.NearAny(point, GuardedPoints(), CityLateWork.GuardFightReach));
		}

		/// <summary>
		/// Finds the enemies a Farm Guard working late would fight (see WouldFight) within CityLateWork.GuardFightReach of
		/// the Farmers it guards, for it to go after ahead of its work in the fields (see UpdateClearWay)
		/// </summary>
		/// <returns>The enemies, none when it guards no Farmer</returns>
		private List<Character> GuardedFarmersThreats()
		{
			List<Character> enemies = new List<Character>();
			List<Vector3> guarded = GuardedPoints();
			if (guarded.Count == 0)
			{
				return(enemies);
			}
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character == humanoid || !CityLateWork.NearAny(character.transform.position, guarded, CityLateWork.GuardFightReach) || !WouldFight(character, false))
				{
					continue;
				}
				enemies.Add(character);
			}
			return(enemies);
		}

		/// <summary>
		/// Finds a guard by the nearest Farmer a Farm Guard working late guards, for when it has no work in the fields near
		/// them - for FarmCheckInterval, so it looks for work again as they move on
		/// </summary>
		/// <returns>The job, or null when it guards no Farmer</returns>
		private Job FindGuardEscort()
		{
			Character nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Character farmer in GuardedFarmers())
			{
				float distance = Utils.DistanceXZ(farmer.transform.position, transform.position);
				if (distance < nearestDistance)
				{
					nearest = farmer;
					nearestDistance = distance;
				}
			}
			// A gate's first guard going out with a Farmer keeps to place 0's side, so the Farm Guard keeps to the other
			return((nearest != null) ? new EscortJob(this, nearest, 1, FarmCheckInterval, null) : null);
		}

		/// <summary>
		/// Finds which of the city's farms a spot is on, its Farmhouse included (see CityRange.FarmAt)
		/// </summary>
		/// <param name="point">The spot</param>
		/// <returns>The farm's index, or -1 when it's on none</returns>
		private int FarmOf(Vector3 point)
		{
			return(CityRange.FarmAt(village, point, HomeFarmReach));
		}

		/// <summary>
		/// Checks whether a spot is on a farm - any spot on the viking's side of the portal to its city's farm in the
		/// Meadows (see AcrossPortal) when there's no farm to keep to
		/// </summary>
		/// <param name="point">The spot</param>
		/// <param name="farm">The farm's index, or -1 for any spot</param>
		/// <returns>True when it is</returns>
		private bool OnFarm(Vector3 point, int farm)
		{
			return(!AcrossPortal(point) && (farm < 0 || FarmOf(point) == farm));
		}

		/// <summary>
		/// Finds the nearest chest on a farm holding an item, or else the nearest of the village's chests holding it (see
		/// ChestWithCraft) - so a viking working a farm takes what it plants and works with from that farm's Farmhouse
		/// before going anywhere else
		/// </summary>
		/// <param name="name">The item's prefab name</param>
		/// <param name="farm">The farm's index, or -1 for the nearest chest anywhere</param>
		/// <returns>The chest, or null when none holds any</returns>
		private Container FarmChestWithCraft(string name, int farm)
		{
			if (farm >= 0)
			{
				Container local = ChestWithCraft(name, UsableChests().FindAll((Container chest) => FarmOf(chest.transform.position) == farm));
				if (local != null)
				{
					return(local);
				}
			}
			return(ChestWithCraft(name));
		}

		/// <summary>
		/// Counts how many of the village's loaded vikings share planting a farm's spots with something, so each takes only
		/// its share of it from the chests (see SeedShare) - the viking itself, the others tending the fields there who
		/// plant (see FarmJob.Plants), and the farm's own Farmers and Farm Guards in their work time, who come to it soon.
		/// It looks at every viking, so it's only asked as a viking plans what it takes or takes it from a chest
		/// </summary>
		/// <param name="item">The prefab name of what the spots are planted with</param>
		/// <param name="farm">The farm's index, or -1 for every spot of the fields</param>
		/// <returns>How many, at least 1</returns>
		private int SharesPlanting(string item, int farm)
		{
			int sharing = 1;
			long now = NetTime.Now();
			foreach (VillageLife life in All)
			{
				if (life == null || life == this || life.village == null || life.nview == null || !life.nview.IsValid() || life.humanoid == null || life.humanoid.IsDead() || life.village.Zdo.m_uid != village.Zdo.m_uid)
				{
					continue;
				}
				ZDO zdo = life.nview.GetZDO();
				FarmJob farming = (life.job as FarmJob);
				if ((farming != null) ? !farming.Plants() : (zdo.GetLong(FarmingKey) <= now && !AtFarmWork(zdo)))
				{
					continue;
				}
				if (!CityFieldWork.Takes(life.FieldWork(), item))
				{
					continue;
				}
				int theirs = ((farming != null) ? farming.FetchFarm() : life.HomeFarm());
				if (farm < 0 || theirs < 0 || theirs == farm)
				{
					sharing++;
				}
			}
			return(sharing);
		}

		/// <summary>
		/// Checks whether a viking is a city's Farmer or Farm Guard in its work time (see CitySchedule.Now)
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>True when it is</returns>
		private static bool AtFarmWork(ZDO zdo)
		{
			CityProfessions.Profession profession = CityProfessions.Of(zdo);
			if (profession != CityProfessions.Profession.Farmer && profession != CityProfessions.Profession.FarmGuard)
			{
				return(false);
			}
			return(CitySchedule.Now(zdo, out CitySchedule.Activity activity) && activity == CitySchedule.Activity.Work);
		}
	}
}
