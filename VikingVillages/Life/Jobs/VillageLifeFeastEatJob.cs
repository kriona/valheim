using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Eating a serving of a city's feasts (see FeastEatJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// When the viking next looks for a feast to eat from after finding none or not getting a serving, by Time.time
		/// </summary>
		private float nextFeastEat;

		/// <summary>
		/// Whether the game that owns the feast the viking asked a serving of has answered (see CityFeasts.Ask)
		/// </summary>
		private bool feastAnswered;

		/// <summary>
		/// How far a building's middle is from the one a viking calls home for them to be the same one, in meters
		/// </summary>
		private const float FeastHomeMatch = 1f;

		/// <summary>
		/// How long a viking waits for the answer, in seconds
		/// </summary>
		private const float FeastAnswerTime = 3f;

		/// <summary>
		/// Finds a feast for one of a city's vikings whose diet has it to eat a serving of (see CityFood.EatsFeast) - as it
		/// gets up once half of the last serving has worn off, so it eats one each morning, and later in the day only once
		/// that's 60% worn off, like its other food
		/// </summary>
		/// <param name="wakingUp">Whether the viking is getting up</param>
		/// <returns>The job, or null when it doesn't eat one now or none has a serving left for it</returns>
		private Job FindFeastEatWork(bool wakingUp)
		{
			if (IsDvergr() || Time.time < nextFeastEat || body == null || village == null || !village.IsCity() || nview == null || !nview.IsValid() || !CityFolk.IsTownsfolk(nview.GetZDO()))
			{
				return(null);
			}
			string served = CityFeasts.Of(village).Served;
			if (!CityFood.EatsFeast(served, NPCDiet(), CityFood.Of(village), CityFood.PCFoodLeft(village), CityFood.DietOf(village)))
			{
				return(null);
			}
			ItemDrop.ItemData serving = RoomSample(served);
			if (serving == null || !(wakingUp ? body.Food.CanEat(serving) : body.Food.CanTopUp(serving)))
			{
				return(null);
			}
			Feast feast = FindFeast();
			if (feast == null)
			{
				nextFeastEat = Time.time + EatRetryTime;
				TestLog.Count("City", "Looks for a feast that found none with a serving left");
				return(null);
			}
			return(new FeastEatJob(this, feast));
		}

		/// <summary>
		/// Finds the feast the viking eats from (see CityFeasts.Pick), a serving left out of each for every other viking
		/// on its way to it
		/// </summary>
		/// <returns>The feast, or null when none it can get to has a serving left</returns>
		private Feast FindFeast()
		{
			List<Feast> feasts = CityFeasts.SetOut(village).FindAll((Feast feast) => feast.GetStack() > 0 && !Avoided(feast.m_nview.GetZDO().m_uid) && CityReaches(feast.transform.position));
			if (feasts.Count == 0)
			{
				return(null);
			}
			List<CityFeasts.Spot> spots = CityFeasts.Spots(village);
			Vector3 home = nview.GetZDO().GetVec3(Village.HomeKey, Vector3.zero);
			List<CityFeasts.Stand> stands = feasts.ConvertAll((Feast feast) =>
			{
				Vector3 at = feast.transform.position;
				int spot = spots.FindIndex((CityFeasts.Spot place) => Vector3.Distance(place.Position, at) <= CityFeasts.SpotReach);
				int building = ((spot >= 0) ? spots[spot].Building : -1);
				return(new CityFeasts.Stand { Left = feast.GetStack() - OthersEatingFrom(feast), Building = building, Home = (village.HouseAround(at, 0f, out VillagePaths.House house) && Utils.DistanceXZ(house.Center, home) <= FeastHomeMatch), Distance = Vector3.Distance(at, transform.position) });
			});
			int pick = CityFeasts.Pick(stands);
			return((pick >= 0) ? feasts[pick] : null);
		}

		/// <summary>
		/// Counts the other vikings this game runs that are on their way to eat from a feast
		/// </summary>
		/// <param name="feast">The feast</param>
		/// <returns>How many</returns>
		private int OthersEatingFrom(Feast feast)
		{
			int count = 0;
			foreach (VillageLife other in All)
			{
				if (other != null && other != this && other.job is FeastEatJob eating && eating.Waits(feast))
				{
					count++;
				}
			}
			return(count);
		}

		/// <summary>
		/// Has a viking this game runs eat the serving it asked for, now that the game owning the feast has answered (see
		/// CityFeasts.Ask)
		/// </summary>
		/// <param name="viking">The viking's ZDO</param>
		/// <param name="served">Whether the feast had a serving left for it</param>
		internal static void FeastAnswered(ZDOID viking, bool served)
		{
			foreach (VillageLife life in All)
			{
				if (life == null || life.nview == null || !life.nview.IsValid() || life.nview.GetZDO().m_uid != viking)
				{
					continue;
				}
				life.feastAnswered = true;
				ItemDrop.ItemData serving = RoomSample(CityFeasts.Of(life.village).Served);
				if (!served || serving == null || life.body == null || !life.body.Food.Eat(serving))
				{
					return;
				}
				TestLog.Count("Eaten", TestLog.ItemName(serving));
				FoodLedger.Out(life.village, "eaten", serving, 1);
				life.humanoid.m_consumeItemEffects.Create(life.transform.position, Quaternion.identity);
				life.humanoid.m_zanim.SetTrigger("eat");
				return;
			}
		}

		/// <summary>
		/// Eating a serving of one of the city's feasts - walking to the feast (see FindFeast) and asking the game that
		/// owns it for a serving, going on to another when it's gone or empty by then
		/// </summary>
		private class FeastEatJob : Job
		{
			private Feast feast;
			private float actAt = -1f;
			private float askedAt = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="from">The feast it eats from</param>
			public FeastEatJob(VillageLife owner, Feast from) : base(owner)
			{
				feast = from;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name</returns>
			public override string Describe()
			{
				return("Eating from a feast");
			}

			/// <summary>
			/// Checks whether the viking still waits for its serving of a feast
			/// </summary>
			/// <param name="from">The feast</param>
			/// <returns>True when it does</returns>
			public bool Waits(Feast from)
			{
				return(feast == from && askedAt < 0f);
			}

			/// <summary>
			/// Walks to the feast and eats a serving
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has its answer, or there's no feast with a serving left for it</returns>
			public override bool Tick(float dt)
			{
				if (askedAt >= 0f)
				{
					if (!life.feastAnswered && Time.time < askedAt + FeastAnswerTime)
					{
						return(false);
					}
					// One that got no serving finds another feast on its next look
					life.nextFeastEat = Time.time + (life.feastAnswered ? 1f : EatRetryTime);
					return(true);
				}
				if (feast == null || !CityFeasts.IsCitys(feast.m_nview) || feast.GetStack() <= 0)
				{
					feast = life.FindFeast();
					actAt = -1f;
					if (feast == null)
					{
						life.nextFeastEat = Time.time + EatRetryTime;
						return(true);
					}
				}
				if (actAt < 0f)
				{
					int reached = life.WalkToFeast(dt, feast.gameObject, feast.transform.position);
					if (reached < 0)
					{
						life.Avoid(feast.m_nview);
						feast = null;
					}
					if (reached > 0)
					{
						life.Face(feast.transform.position);
						VikingPoses.Interact(life.humanoid);
						actAt = Time.time + ReachTime;
					}
					return(false);
				}
				if (Time.time < actAt)
				{
					return(false);
				}
				life.feastAnswered = false;
				askedAt = Time.time;
				CityFeasts.Ask(feast, life.nview.GetZDO().m_uid);
				return(false);
			}
		}
	}
}
