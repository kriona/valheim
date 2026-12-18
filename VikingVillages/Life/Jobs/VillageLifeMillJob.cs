using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The Plains' stations of a village - grinding its barley into flour at its windmill and spinning its flax into
	/// linen thread at its spinning wheel, the way a smelter is filled (see SmeltJob), and keeping its oven fueled (see
	/// OvenFuelJob), which bakes like a cooking station (see CookJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The spinning wheel a village from the Plains on spins its flax at
		/// </summary>
		internal const string SpinningWheelPrefab = "piece_spinningwheel";

		/// <summary>
		/// How many of what its windmill and spinning wheel make a village keeps in its chests before it stops making more,
		/// and how often a viking looks at them, in seconds
		/// </summary>
		internal const int MillKeep = 20;
		private const float MillCheckInterval = 20f;

		/// <summary>
		/// The flour a city grinds for its Baker, and the Bakery's chest that keeps it, by its role's name (see
		/// CityChests.RoleName) - a city grinds until that chest is full rather than up to MillKeep
		/// </summary>
		private const string CityFlour = "BarleyFlour";
		private const string CityFlourChest = "Bakery:1";

		/// <summary>
		/// When the viking next looks at the village's windmill, spinning wheel and oven, by Time.time
		/// </summary>
		private float nextMillCheck;

		/// <summary>
		/// The share of a windmill or spinning wheel a trip to it fills at the least, unless that's more than the chests
		/// want or have to spare (see MillLoadWorth)
		/// </summary>
		private const float MillLeastShare = 0.5f;

		/// <summary>
		/// Finds work at the village's Plains stations by day, one viking at each station - fuel for an oven running low,
		/// then barley to grind or flax to spin while the chests want more of what they make (see MillWanted) than the
		/// village's stations of the kind already have queued, and hold more of it than the fields hold back for planting
		/// (see FieldHeld) - at the free station with room for the most, the nearest of those alike, when a trip is worth
		/// it (see MillLoadWorth)
		/// </summary>
		/// <returns>The job, or null when there's nothing to do at them</returns>
		private Job FindMillWork()
		{
			if (Time.time < nextMillCheck || IsNight() || IsDusk())
			{
				return(null);
			}
			nextMillCheck = Time.time + MillCheckInterval;
			Job fuel = FindOvenFuelWork();
			if (fuel != null)
			{
				return(fuel);
			}
			List<Container> chests = UsableChests();
			List<Smelter> mills = VillageSmelters(CropUse.WindmillPrefab);
			mills.AddRange(VillageSmelters(SpinningWheelPrefab));
			Smelter best = null;
			string bestFrom = null;
			int bestLoad = 0;
			float bestDistance = 0f;
			foreach (Smelter mill in mills)
			{
				foreach (Smelter.ItemConversion conversion in mill.m_conversion)
				{
					if (conversion.m_from == null || conversion.m_to == null)
					{
						continue;
					}
					string from = conversion.m_from.gameObject.name;
					int spare = Stored(from, chests) - FieldHeld(village, from);
					int needed = MillLoad(MillWanted(conversion.m_to.gameObject.name, chests), QueuedFor(mills, from), spare, int.MaxValue);
					int load = Mathf.Min(needed, mill.m_maxOre - mill.GetQueueSize());
					int least = Mathf.Max(1, Mathf.CeilToInt(mill.m_maxOre * MillLeastShare));
					if (!MillLoadWorth(load, needed, least) || !IsFree(mill.m_nview))
					{
						continue;
					}
					float distance = Vector3.Distance(mill.transform.position, transform.position);
					if (best == null || load > bestLoad || (load == bestLoad && distance < bestDistance))
					{
						best = mill;
						bestFrom = from;
						bestLoad = load;
						bestDistance = distance;
					}
				}
			}
			if (best != null && ClaimObject(best.m_nview))
			{
				return(new SmeltJob(this, best, bestFrom, bestLoad, null, 0));
			}
			return(null);
		}

		/// <summary>
		/// Counts what the village's windmills and spinning wheels that take an item have queued between them, so the
		/// vikings filling several at once grind or spin no more than the chests want
		/// </summary>
		/// <param name="mills">The village's windmills and spinning wheels</param>
		/// <param name="from">The prefab name of what goes in</param>
		/// <returns>How many</returns>
		private static int QueuedFor(List<Smelter> mills, string from)
		{
			int queued = 0;
			foreach (Smelter mill in mills)
			{
				if (mill.m_conversion.Exists((Smelter.ItemConversion conversion) => conversion.m_from != null && conversion.m_from.gameObject.name == from))
				{
					queued += mill.GetQueueSize();
				}
			}
			return(queued);
		}

		/// <summary>
		/// Checks whether a load is worth a trip to a windmill or spinning wheel - at least the least a trip fills, or else
		/// all the chests want or have to spare, so the vikings don't walk out to a station that's nearly full with a few
		/// barley while another stands empty
		/// </summary>
		/// <param name="load">How many it would put in</param>
		/// <param name="needed">How many the chests want ground or spun and have to spare (see MillLoad)</param>
		/// <param name="least">The least a trip fills</param>
		/// <returns>True when it's worth it</returns>
		internal static bool MillLoadWorth(int load, int needed, int least)
		{
			return(load > 0 && (load >= least || load >= needed));
		}

		/// <summary>
		/// Works out how many more of what a windmill or spinning wheel makes the village wants in its chests - in a city,
		/// as much flour as the Bakery's barley flour chest has room for, so the Baker has enough to bake with, and
		/// otherwise, or while that chest isn't loaded, up to MillKeep
		/// </summary>
		/// <param name="made">The prefab name of what the station makes</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>How many, which may be 0 or less</returns>
		private int MillWanted(string made, List<Container> chests)
		{
			if (village.IsCity() && made == CityFlour)
			{
				int room = RoleRoom(CityFlourChest, made, chests);
				if (room != int.MaxValue)
				{
					return(room);
				}
			}
			return(MillKeep - Stored(made, chests));
		}

		/// <summary>
		/// Works out how much a viking puts in a windmill or spinning wheel - what the chests want more of past what the
		/// village's stations of the kind already have queued, no more than the chests hold beyond what the fields hold
		/// back, and no more than the station has room for
		/// </summary>
		/// <param name="wanted">How many more of what it makes the chests want (see MillWanted)</param>
		/// <param name="queued">How many the village's stations of the kind already have queued between them</param>
		/// <param name="spare">How many of what it takes the chests hold beyond what the fields hold back</param>
		/// <param name="stationRoom">How many more the station holds</param>
		/// <returns>How many, or 0</returns>
		internal static int MillLoad(int wanted, int queued, int spare, int stationRoom)
		{
			return(Mathf.Max(0, Mathf.Min(Mathf.Min(wanted - queued, spare), stationRoom)));
		}

		/// <summary>
		/// Finds work at the village's Plains stations for the vv_job console command, without waiting out
		/// MillCheckInterval
		/// </summary>
		/// <returns>The job, or null when there's nothing to do at them</returns>
		private Job ForcedMill()
		{
			nextMillCheck = 0f;
			return(FindMillWork());
		}

		/// <summary>
		/// Finds the village's oven to fuel - one with less than half its fuel left, when the chests hold its fuel
		/// </summary>
		/// <returns>The job, or null when no oven needs fuel the village has</returns>
		private Job FindOvenFuelWork()
		{
			CookingStation oven = VillageOven();
			if (oven == null || !oven.m_useFuel || oven.m_fuelItem == null || oven.GetFuel() > oven.m_maxFuel / 2f)
			{
				return(null);
			}
			string fuel = oven.m_fuelItem.gameObject.name;
			int adding = Mathf.Min(Mathf.FloorToInt(oven.m_maxFuel - oven.GetFuel()), CraftStock(fuel, UsableChests()));
			if (adding <= 0 || !ClaimObject(oven.m_nview))
			{
				return(null);
			}
			return(new OvenFuelJob(this, oven, fuel, adding));
		}

		/// <summary>
		/// Fueling the village's oven by day - taking its fuel from the chests, walking to the oven, which it has claimed,
		/// and putting it in a piece at a time, the way a player does. What it doesn't put in goes back in a chest
		/// </summary>
		private class OvenFuelJob : Job
		{
			private readonly CookingStation oven;
			private readonly string fuel;
			private readonly int fuelCount;
			private Container chest;
			private bool fetching = true;
			private int added;
			private float actAt = -1f;
			private float feedAt;
			private float nextRenew;

			/// <summary>
			/// Makes the job, with the oven already claimed
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="target">The oven</param>
			/// <param name="fuelPrefab">The fuel it puts in</param>
			/// <param name="count">How much</param>
			public OvenFuelJob(VillageLife owner, CookingStation target, string fuelPrefab, int count) : base(owner)
			{
				oven = target;
				fuel = fuelPrefab;
				fuelCount = count;
			}

			/// <summary>
			/// Sets when the viking next renews its claim on the oven
			/// </summary>
			public override void Begin()
			{
				nextRenew = Time.time + ClaimRenew;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name, and how much it has put in</returns>
			public override string Describe()
			{
				return("Fueling the oven (" + added + "/" + fuelCount + " " + fuel + ")");
			}

			/// <summary>
			/// Fetches the fuel, then walks to the oven and puts it in
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has put in all it carries, can't get to the oven, or it's dusk</returns>
			public override bool Tick(float dt)
			{
				if (IsNight() || IsDusk() || oven == null || oven.m_nview == null || !oven.m_nview.IsValid())
				{
					return(true);
				}
				if (Time.time >= nextRenew)
				{
					nextRenew = Time.time + ClaimRenew;
					life.ClaimObject(oven.m_nview);
				}
				if (fetching)
				{
					int needed = fuelCount - life.CarriedCraft(fuel);
					if (needed > 0)
					{
						Fetch(dt, needed);
						return(false);
					}
					fetching = false;
				}
				if (added >= fuelCount || life.CarriedCraft(fuel) <= 0 || oven.GetFuel() >= oven.m_maxFuel - 0.5f)
				{
					return(true);
				}
				Vector3 spot = ((oven.m_addFuelSwitch != null) ? oven.m_addFuelSwitch.transform.position : oven.transform.position);
				if (Utils.DistanceXZ(spot, life.transform.position) > SmelterReach)
				{
					life.Go(dt, spot, SmelterReach, false);
					return(life.moveFailed);
				}
				life.Face(spot);
				if (Time.time < feedAt)
				{
					return(false);
				}
				feedAt = Time.time + FeedInterval;
				VikingPoses.Interact(life.humanoid);
				if (life.UseOneCraft(fuel))
				{
					oven.m_nview.InvokeRPC("RPC_AddFuel");
					added++;
				}
				return(false);
			}

			/// <summary>
			/// Walks to the nearest chest holding the fuel and takes what it needs - fueling with what it has once no chest
			/// holds any more, or it can carry no more
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="needed">How many more it needs</param>
			private void Fetch(float dt, int needed)
			{
				if (chest == null || !life.Usable(chest))
				{
					chest = life.ChestWithCraft(fuel);
					actAt = -1f;
					if (chest == null)
					{
						fetching = false;
						return;
					}
				}
				if (!life.AtChest(chest))
				{
					life.GoToChest(dt, chest);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(chest.m_nview);
						chest = null;
					}
					return;
				}
				if (actAt < 0f)
				{
					life.Face(chest.transform.position);
					VikingPoses.Interact(life.humanoid);
					life.ShowChestOpen(chest);
					actAt = Time.time + ReachTime;
					return;
				}
				if (Time.time < actAt)
				{
					return;
				}
				actAt = -1f;
				if (life.TakeCraft(chest, fuel, needed) <= 0)
				{
					fetching = false;
				}
				chest = null;
			}

			/// <summary>
			/// Lets go of the oven and carries what it didn't put in back to a chest
			/// </summary>
			public override void End()
			{
				if (oven != null && oven.m_nview != null)
				{
					life.ReleaseObject(oven.m_nview);
				}
				life.ReturnCraft();
			}
		}
	}
}
