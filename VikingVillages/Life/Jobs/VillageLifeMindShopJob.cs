using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's shopkeepers minding their shops, and its Tavernkeepers their taverns (see MindShopJob and CITIES.md's
	/// Free Time)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How long a shopkeeper minds its shop before it picks its next job, in seconds
		/// </summary>
		private const float MindShopTimeMin = 60f;
		private const float MindShopTimeMax = 120f;

		/// <summary>
		/// The viking's own spot in its shop, which it stands at each time it minds it, and the middle of the shop it's in
		/// </summary>
		private Vector3 shopSpot;
		private Vector3 shopSpotIn;

		/// <summary>
		/// Whether the viking's spot in its shop is indoors, when it was picked, and for the log, how FloorSpot picked it
		/// </summary>
		private bool shopSpotIndoors;
		private float shopSpotPicked;
		private string shopSpotHow = "";

		/// <summary>
		/// Finds a city viking's shop to mind, when its schedule has it there - a Tavernkeeper's tavern all through its
		/// work, unless there's a Tankard or the Horn of Celebration to craft (see FindCityCraftWork), a shopkeeper's shop in its work time when there's no work for it (see FindWork), and for a while in
		/// its free time after work (see CitySchedule.MindsShopNow) - only ever in the building of its own profession
		/// </summary>
		/// <returns>The job - work found in a shopkeeper's work time, or minding the shop - or null when it doesn't mind
		/// one now</returns>
		private Job FindShopWork()
		{
			CitySchedule.Activity? city = CityActivity();
			if (!city.HasValue || city.Value == CitySchedule.Activity.Sleep || !Home(out VillagePaths.House house))
			{
				return(null);
			}
			ZDO zdo = nview.GetZDO();
			CityProfessions.Profession profession = CityProfessions.Of(zdo);
			bool tavernkeeper = (profession == CityProfessions.Profession.Tavernkeeper);
			if ((!tavernkeeper && !CityProfessions.KeepsShop(profession)) || !CityHomes.IsOwnBuilding(village, house, profession))
			{
				return(null);
			}
			if (city.Value == CitySchedule.Activity.Work)
			{
				if (tavernkeeper)
				{
					return(FindCityCraftWork() ?? new MindShopJob(this, house, true));
				}
				if (IsNight())
				{
					return(null);
				}
				return(FindWork() ?? new MindShopJob(this, house, false));
			}
			return(CitySchedule.MindsShopNow(zdo, CityCelebration.Preparing(village)) ? new MindShopJob(this, house, false) : null);
		}

		/// <summary>
		/// Picks the viking's own spot in its shop - kept for each time it minds it, and picked again in another shop or
		/// once someone else stands on it (see FloorSpot)
		/// </summary>
		/// <param name="shop">The shop</param>
		/// <returns>The spot</returns>
		private Vector3 ShopSpot(VillagePaths.House shop)
		{
			bool taken = false;
			foreach (VillageLife other in All)
			{
				if (other != this && other != null && other.active && other.job is MindShopJob && Utils.DistanceXZ(other.shopSpot, shopSpot) < GatherClearance)
				{
					taken = true;
				}
			}
			if (taken || shopSpotIn == Vector3.zero || Utils.DistanceXZ(shopSpotIn, shop.Center) > CityHomes.Match)
			{
				FloorSpotMisses misses = ((TestLog.On || Player.m_debugMode) ? new FloorSpotMisses() : null);
				shopSpot = FloorSpot(shop, out shopSpotIndoors, misses);
				shopSpotIn = shop.Center;
				shopSpotPicked = Time.time;
				shopSpotHow = ((misses != null) ? misses.Describe() : "");
			}
			return(shopSpot);
		}

		/// <summary>
		/// Minding the viking's shop or tavern - walking to its own spot on the floor and standing there, looking around
		/// now and then, for MindShopTimeMin to MindShopTimeMax seconds
		/// </summary>
		private class MindShopJob : Job
		{
			private readonly VillagePaths.House shop;
			private readonly bool tavern;

			/// <summary>
			/// Gets whether it's a Tavernkeeper minding its tavern, rather than a shopkeeper its shop
			/// </summary>
			public bool Tavern => tavern;

			private Vector3 spot;
			private bool there;
			private float until = -1f;
			private float nextLook;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="shop">Its shop or tavern</param>
			/// <param name="tavern">True for a Tavernkeeper's tavern</param>
			public MindShopJob(VillageLife owner, VillagePaths.House shop, bool tavern) : base(owner)
			{
				this.shop = shop;
				this.tavern = tavern;
			}

			/// <summary>
			/// Picks the viking's spot in its shop
			/// </summary>
			public override void Begin()
			{
				spot = life.ShopSpot(shop);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name, and whether it's on the way</returns>
			public override string Describe()
			{
				return((tavern ? "Mind the Tavern" : "Mind the Shop") + (there ? "" : ", on the way"));
			}

			/// <summary>
			/// Walks to its spot, then stands there, turning to look somewhere else every few seconds
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has stood there long enough, or when it finds no way to its spot</returns>
			public override bool Tick(float dt)
			{
				if (!there)
				{
					if (!life.Go(dt, spot, 0.75f, false))
					{
						return(false);
					}
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.LogShopMiss(shop, spot, true);
						return(true);
					}
					there = true;
					life.LogShopMiss(shop, spot, false);
					until = Time.time + Random.Range(MindShopTimeMin, MindShopTimeMax);
				}
				life.ai.StopMoving();
				// Standing at its spot is the job's work, so a Tavernkeeper minding its tavern job after job isn't taken for
				// being stuck
				Worked();
				if (Time.time >= nextLook)
				{
					nextLook = Time.time + Random.Range(3f, 6f);
					Vector2 look = Random.insideUnitCircle.normalized;
					life.ai.LookTowards(new Vector3(look.x, 0f, look.y));
				}
				return(Time.time >= until);
			}
		}
	}
}
