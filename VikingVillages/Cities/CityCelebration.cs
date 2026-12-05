using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// Where a city's celebrations stand - preparing for the Harvest Festival, the festival, preparing for a wedding,
	/// the wedding, and cleaning up after them (see CITIES.md's Events) - kept on the city's generator as the stage and
	/// the day it starts, so a stage can wait for a later day, like the Clean Up Celebration the day after a festival
	/// </summary>
	/// <remarks>
	/// The client that runs the city moves it from stage to stage (see Update), as it checks the city's events. A
	/// festival or wedding comes the day after its preparation began, once every viking is home from its quests and
	/// before StartsBy - and 2 or more of the city's vikings dying while one is being prepared or held calls it off, the
	/// festival with the Clean Up Celebration the next day, a wedding until the next day
	/// </remarks>
	internal static class CityCelebration
	{
		/// <summary>
		/// Where a city's celebrations stand
		/// </summary>
		internal enum Stage
		{
			None,
			PrepareHarvest,
			Harvest,
			CleanUp,
			PrepareWedding,
			Wedding
		}

		/// <summary>
		/// On a city's generator, its celebration's stage and the day it starts, the city's vikings that have died since
		/// it started, and the day the city's events were first checked, which its first festival waits NewCityDays from
		/// </summary>
		public static readonly int StageKey = "kriona.VikingVillages.cityCelebration".GetStableHashCode();
		public static readonly int DayKey = "kriona.VikingVillages.cityCelebrationDay".GetStableHashCode();
		public static readonly int DeathsKey = "kriona.VikingVillages.cityCelebrationDeaths".GetStableHashCode();
		public static readonly int FirstDayKey = "kriona.VikingVillages.cityFirstDay".GetStableHashCode();

		/// <summary>
		/// On a city's generator, how many fireworks its celebration's show wants (see ShowSize)
		/// </summary>
		public static readonly int FireworksKey = "kriona.VikingVillages.cityFireworks".GetStableHashCode();

		/// <summary>
		/// On a city's generator, the two vikings marrying at its wedding
		/// </summary>
		public static readonly KeyValuePair<int, int> CoupleFirstKey = ZDO.GetHashZDOID("kriona.VikingVillages.cityWeddingFirst");
		public static readonly KeyValuePair<int, int> CoupleSecondKey = ZDO.GetHashZDOID("kriona.VikingVillages.cityWeddingSecond");

		/// <summary>
		/// How many days a new city waits before its first Harvest Festival can be prepared
		/// </summary>
		internal const int NewCityDays = 14;

		/// <summary>
		/// How many of a city's vikings dying calls its celebration off
		/// </summary>
		internal const int CallOffDeaths = 2;

		/// <summary>
		/// The hour of the day by which a festival or wedding has to start, or it waits for the next day
		/// </summary>
		internal const float StartsBy = 12f;

		/// <summary>
		/// The hour a city gathers in the plaza for a wedding
		/// </summary>
		internal const float WeddingGathers = 17f;

		/// <summary>
		/// The fireworks a Harvest Festival's show sets off, one when the city is low on food, and a wedding's
		/// </summary>
		internal const int HarvestShow = 10;
		internal const int LowFoodShow = 5;
		internal const int WeddingShow = 5;

		/// <summary>
		/// Gets a city's celebration's stage on a day - none while a stage waits for a later day
		/// </summary>
		/// <param name="stage">The stage noted on the city</param>
		/// <param name="day">The day it starts</param>
		/// <param name="today">The day</param>
		/// <returns>The stage on that day</returns>
		internal static Stage Current(Stage stage, long day, long today)
		{
			return((today >= day) ? stage : Stage.None);
		}

		/// <summary>
		/// A city's celebration's stage and the day it starts
		/// </summary>
		internal struct Step
		{
			public Stage Stage;
			public long Day;

			/// <summary>
			/// Makes a step
			/// </summary>
			/// <param name="stage">The stage</param>
			/// <param name="day">The day it starts</param>
			public Step(Stage stage, long day)
			{
				Stage = stage;
				Day = day;
			}
		}

		/// <summary>
		/// Works out where a city's celebration goes from a stage - a preparation called off by CallOffDeaths deaths, or
		/// moving on to its festival or wedding on a later day once every viking is home and before StartsBy, a festival
		/// or wedding called off or over, and a Clean Up Celebration over once its day has passed
		/// </summary>
		/// <param name="stage">The stage noted on the city</param>
		/// <param name="day">The day it starts</param>
		/// <param name="today">The day</param>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <param name="deaths">How many of the city's vikings have died since it started</param>
		/// <param name="allHome">Whether every viking is home from the city's quests</param>
		/// <returns>The stage it goes to, which is the same when it stays</returns>
		internal static Step Next(Stage stage, long day, long today, float hour, int deaths, bool allHome)
		{
			bool calledOff = (deaths >= CallOffDeaths && today >= day);
			bool comes = (today > day && allHome && hour < StartsBy);
			switch (stage)
			{
				case Stage.PrepareHarvest:
					if (calledOff)
					{
						return(new Step(Stage.CleanUp, today + 1));
					}
					if (comes)
					{
						return(new Step(Stage.Harvest, today));
					}
					break;
				case Stage.Harvest:
					if (calledOff || today > day)
					{
						return(new Step(Stage.CleanUp, day + 1));
					}
					break;
				case Stage.PrepareWedding:
					if (calledOff)
					{
						return(new Step(Stage.None, today));
					}
					if (comes)
					{
						return(new Step(Stage.Wedding, today));
					}
					break;
				case Stage.Wedding:
					if (calledOff)
					{
						return(new Step(Stage.None, today));
					}
					if (today > day)
					{
						return(new Step(Stage.CleanUp, day + 1));
					}
					break;
				case Stage.CleanUp:
					if (today > day)
					{
						return(new Step(Stage.None, today));
					}
					break;
			}
			return(new Step(stage, day));
		}

		/// <summary>
		/// Checks whether a new city has waited long enough for its first Harvest Festival
		/// </summary>
		/// <param name="firstDay">The day the city's events were first checked, or -1 before they have</param>
		/// <param name="today">The day</param>
		/// <returns>True when it has</returns>
		internal static bool Settled(long firstDay, long today)
		{
			return(firstDay >= 0L && today - firstDay >= NewCityDays);
		}

		/// <summary>
		/// Works out how many fireworks a Harvest Festival's show wants - fewer when the city is low on food
		/// </summary>
		/// <param name="lowOnFood">Whether the city is low on food</param>
		/// <returns>How many</returns>
		internal static int ShowSize(bool lowOnFood)
		{
			return((lowOnFood ? LowFoodShow : HarvestShow));
		}

		/// <summary>
		/// Works out the most a show's fireworks can cost - every one of them of a color
		/// </summary>
		/// <param name="count">How many fireworks</param>
		/// <returns>The coins</returns>
		internal static int MostCost(int count)
		{
			return(count * CityFireworks.ColorPrice);
		}

		/// <summary>
		/// Checks whether a city can prepare for a Harvest Festival - it has waited NewCityDays since it was new, no
		/// celebration is on or waiting, it has the food for its vikings to skip a day's chores (anything above very
		/// low, which is 2 days of meals), and the coins for its show
		/// </summary>
		/// <param name="stage">The stage noted on the city</param>
		/// <param name="settled">Whether it has waited NewCityDays (see Settled)</param>
		/// <param name="food">Its food level</param>
		/// <param name="coins">The coins in its chests</param>
		/// <returns>True when it can</returns>
		internal static bool CanPrepareHarvest(Stage stage, bool settled, CityFood.Level food, int coins)
		{
			return(stage == Stage.None && settled && food != CityFood.Level.VeryLow && coins >= MostCost(ShowSize(food == CityFood.Level.Low)));
		}

		/// <summary>
		/// Reads the stage noted on a city and the day it starts
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The stage and its day</returns>
		internal static Step Noted(Village village)
		{
			return(new Step((Stage)village.Zdo.GetInt(StageKey, (int)Stage.None), village.Zdo.GetLong(DayKey, 0L)));
		}

		/// <summary>
		/// Gets a city's celebration's stage today - none for a village or before the game's clock is there
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The stage</returns>
		internal static Stage Of(Village village)
		{
			if (village == null || !village.IsCity() || village.Zdo == null || EnvMan.instance == null)
			{
				return(Stage.None);
			}
			Step noted = Noted(village);
			return(Current(noted.Stage, noted.Day, EnvMan.instance.GetDay()));
		}

		/// <summary>
		/// Checks whether a stage is a day of celebrating - the Harvest Festival or a wedding - when no Dvergr envoy comes
		/// and no raid reaches the city
		/// </summary>
		/// <param name="stage">The stage</param>
		/// <returns>True when it is</returns>
		internal static bool Holiday(Stage stage)
		{
			return(stage == Stage.Harvest || stage == Stage.Wedding);
		}

		/// <summary>
		/// Checks whether a city celebrates today, by its anchor, loaded or not (see Holiday)
		/// </summary>
		/// <param name="anchor">The city's anchor</param>
		/// <returns>True when it does</returns>
		internal static bool HolidayAt(ZDO anchor)
		{
			if (anchor == null || EnvMan.instance == null)
			{
				return(false);
			}
			Stage stage = Current((Stage)anchor.GetInt(StageKey, (int)Stage.None), anchor.GetLong(DayKey, 0L), EnvMan.instance.GetDay());
			return(Holiday(stage));
		}

		/// <summary>
		/// Checks whether a city is preparing for a Harvest Festival or a wedding today
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when it is</returns>
		internal static bool Preparing(Village village)
		{
			Stage stage = Of(village);
			return(stage == Stage.PrepareHarvest || stage == Stage.PrepareWedding);
		}

		/// <summary>
		/// Checks whether a city's quests only set out when they'll be home before night - while it prepares for or holds
		/// a Harvest Festival or a wedding, so every viking is there for it
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when they do</returns>
		internal static bool HomeByNightOnly(Village village)
		{
			Stage stage = Of(village);
			return(stage == Stage.PrepareHarvest || stage == Stage.Harvest || stage == Stage.PrepareWedding || stage == Stage.Wedding);
		}

		/// <summary>
		/// Checks whether a viking is in a city's wedding party - the Jarl and the two marrying - while a wedding is being
		/// prepared or held
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>True when it is</returns>
		internal static bool InWeddingParty(Village village, ZDO zdo)
		{
			Stage stage = Of(village);
			if (stage != Stage.PrepareWedding && stage != Stage.Wedding)
			{
				return(false);
			}
			return(CityProfessions.Of(zdo) == CityProfessions.Profession.Jarl || zdo.m_uid == village.Zdo.GetZDOID(CoupleFirstKey) || zdo.m_uid == village.Zdo.GetZDOID(CoupleSecondKey));
		}

		/// <summary>
		/// Counts the coins in a city's chests
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>How many</returns>
		private static int CoinsOf(Village village)
		{
			int coins = 0;
			foreach (Container chest in VillageLife.VillageChests(village))
			{
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					if (item.m_dropPrefab != null && item.m_dropPrefab.name == ResourceBook.Coins)
					{
						coins += item.m_stack;
					}
				}
			}
			return(coins);
		}

		/// <summary>
		/// Checks whether a city can prepare for a Harvest Festival now (see CanPrepareHarvest), as the event's roll
		/// lands on it
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>True when it can</returns>
		internal static bool CanPrepareHarvest(Village village)
		{
			if (!village.IsCity() || EnvMan.instance == null)
			{
				return(false);
			}
			long today = EnvMan.instance.GetDay();
			Step noted = Noted(village);
			bool settled = Settled(village.Zdo.GetLong(FirstDayKey, -1L), today);
			CityFood.Level food = CityFood.Of(village, VillageLife.VillageChests(village));
			return(CanPrepareHarvest(noted.Stage, settled, food, CoinsOf(village)));
		}

		/// <summary>
		/// Starts a city preparing for a Harvest Festival today, wanting a show of fireworks by its food (see ShowSize)
		/// </summary>
		/// <param name="village">The city, run by this client</param>
		/// <returns>True, as it always starts</returns>
		internal static bool PrepareHarvest(Village village)
		{
			bool low = (CityFood.Of(village, VillageLife.VillageChests(village)) != CityFood.Level.Enough);
			village.Zdo.Set(FireworksKey, ShowSize(low));
			Set(village, new Step(Stage.PrepareHarvest, EnvMan.instance.GetDay()));
			return(true);
		}

		/// <summary>
		/// Notes a city's celebration at a stage, counting its deaths again from none
		/// </summary>
		/// <param name="village">The city, run by this client</param>
		/// <param name="step">The stage and the day it starts</param>
		private static void Set(Village village, Step step)
		{
			village.Zdo.Set(StageKey, (int)step.Stage);
			village.Zdo.Set(DayKey, step.Day);
			village.Zdo.Set(DeathsKey, 0);
			Plugin.Log.LogInfo("City: " + VillageNames.Get(village) + " - " + Describe(step.Stage) + ((step.Stage != Stage.None) ? " on day " + step.Day : ""));
		}

		/// <summary>
		/// Notes the first day a city's events are checked, and moves its celebration on (see Next) - call it from the
		/// city's event checks
		/// </summary>
		/// <param name="village">The city, run by this client</param>
		/// <param name="today">Today, by the world's clock</param>
		/// <param name="now">The time of day, from 0 at midnight to 1</param>
		public static void Update(Village village, long today, float now)
		{
			if (village.Zdo.GetLong(FirstDayKey, -1L) < 0L)
			{
				village.Zdo.Set(FirstDayKey, today);
			}
			Step noted = Noted(village);
			if (noted.Stage == Stage.None)
			{
				return;
			}
			int deaths = village.Zdo.GetInt(DeathsKey, 0);
			Step next = Next(noted.Stage, noted.Day, today, now * 24f, deaths, !VillageQuests.AnyOut(village));
			if (next.Stage != noted.Stage || next.Day != noted.Day)
			{
				if (deaths >= CallOffDeaths)
				{
					Plugin.Log.LogInfo("City: " + VillageNames.Get(village) + " calls off " + Describe(noted.Stage) + ", as " + deaths + " of its Vikings died");
				}
				Set(village, next);
			}
		}

		/// <summary>
		/// Counts a death among a city's vikings toward calling its celebration off, while one is being prepared or held
		/// </summary>
		/// <param name="generator">The city's generator, owned by this client</param>
		public static void OnDeath(ZDO generator)
		{
			if (EnvMan.instance == null)
			{
				return;
			}
			Stage stage = Current((Stage)generator.GetInt(StageKey, (int)Stage.None), generator.GetLong(DayKey, 0L), EnvMan.instance.GetDay());
			if (stage == Stage.PrepareHarvest || stage == Stage.Harvest || stage == Stage.PrepareWedding || stage == Stage.Wedding)
			{
				generator.Set(DeathsKey, generator.GetInt(DeathsKey, 0) + 1);
			}
		}

		/// <summary>
		/// Names a stage for the log and debug text
		/// </summary>
		/// <param name="stage">The stage</param>
		/// <returns>Its name</returns>
		internal static string Describe(Stage stage)
		{
			switch (stage)
			{
				case Stage.PrepareHarvest:
					return("Prepare for Harvest Festival");
				case Stage.Harvest:
					return("Harvest Festival");
				case Stage.CleanUp:
					return("Clean Up Celebration");
				case Stage.PrepareWedding:
					return("Prepare for Wedding");
				case Stage.Wedding:
					return("Wedding");
				default:
					return("no celebration");
			}
		}

		/// <summary>
		/// Describes a city's celebration for the debug text of its fire
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The line, ending in a line break, or "" when none is on or waiting</returns>
		internal static string DescribeFor(Village village)
		{
			Step noted = Noted(village);
			if (noted.Stage == Stage.None || EnvMan.instance == null)
			{
				return("");
			}
			bool waiting = (Current(noted.Stage, noted.Day, EnvMan.instance.GetDay()) == Stage.None);
			return("Celebration: " + Describe(noted.Stage) + (waiting ? " from day " + noted.Day : " since day " + noted.Day) + ", " + village.Zdo.GetInt(DeathsKey, 0) + " died since, " + village.Zdo.GetInt(FireworksKey, 0) + " fireworks wanted\n");
		}
	}
}
