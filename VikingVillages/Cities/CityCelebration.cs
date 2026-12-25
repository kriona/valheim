using System.Collections.Generic;
using UnityEngine;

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
		public static readonly ZdoLink CoupleFirst = new ZdoLink("kriona.VikingVillages.cityWeddingFirst");
		public static readonly ZdoLink CoupleSecond = new ZdoLink("kriona.VikingVillages.cityWeddingSecond");

		/// <summary>
		/// How many days a new city waits before its first Harvest Festival can be prepared, and how many days two of its
		/// vikings are engaged before their wedding can be
		/// </summary>
		internal const int NewCityDays = 6;
		internal const int EngagedDays = 3;

		/// <summary>
		/// How often the city looks for a couple to wed while no celebration is on, in seconds
		/// </summary>
		private const float WeddingLook = 30f;

		/// <summary>
		/// When each city next looks for a couple to wed, by its generator
		/// </summary>
		private static readonly Dictionary<ZDOID, float> nextWeddingLook = new Dictionary<ZDOID, float>();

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
		/// The fireworks a Harvest Festival's show sets off before its finale, one when the city is low on food, and a
		/// wedding's - each finale setting off CityFireworks.FinaleColored more and a thunderstone or surtling core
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
		/// Works out the most a show can cost - every one of its fireworks, the finale's among them, of a color, and a
		/// thunderstone for its finale
		/// </summary>
		/// <param name="count">How many fireworks it sets off before its finale</param>
		/// <returns>The coins</returns>
		internal static int MostCost(int count)
		{
			return((count + CityFireworks.FinaleColored) * CityFireworks.ColorPrice + CityFireworks.ThunderstonePrice);
		}

		/// <summary>
		/// Notes the show a city's celebration wants - its fireworks, the finale's among them, and what its finale sets off
		/// besides them (see CityFireworks.PickFinale)
		/// </summary>
		/// <param name="village">The city, run by this client</param>
		/// <param name="count">How many fireworks it sets off before its finale</param>
		private static void SetShow(Village village, int count)
		{
			bool hasCore = (CityFireworks.Held(village, (string prefab) => prefab == CityFireworks.SurtlingCore) > 0);
			string finale = CityFireworks.PickFinale(hasCore, (int range) => Random.Range(0, range));
			village.Zdo.Set(FireworksKey, count + CityFireworks.FinaleColored);
			village.Zdo.Set(CityFireworks.FinaleKey, finale);
			Plugin.Log.LogInfo("City: " + VillageNames.Get(village) + " wants " + count + " fireworks and a finale of " + CityFireworks.FinaleColored + " more and a " + finale + (hasCore ? "" : ", having no surtling core"));
		}

		/// <summary>
		/// Checks whether a city can prepare for a Harvest Festival - it has waited NewCityDays since it was new, no
		/// celebration is on or waiting, it has the food for its vikings to skip a day's chores, and the coins for its show
		/// </summary>
		/// <param name="stage">The stage noted on the city</param>
		/// <param name="settled">Whether it has waited NewCityDays (see Settled)</param>
		/// <param name="hasFood">Whether it has the food (see CityFestival.HasFood)</param>
		/// <param name="lowOnFood">Whether it's low on food, so its show is smaller (see ShowSize)</param>
		/// <param name="coins">The coins in its chests past those kept for spice (see CitySpice.PastReserve)</param>
		/// <returns>True when it can</returns>
		internal static bool CanPrepareHarvest(Stage stage, bool settled, bool hasFood, bool lowOnFood, int coins)
		{
			return(stage == Stage.None && settled && hasFood && coins >= MostCost(ShowSize(lowOnFood)));
		}

		/// <summary>
		/// Checks whether a city can prepare for a wedding - no celebration is on or waiting, none ended or was called off
		/// today, the couple have been engaged EngagedDays, and it has the coins for the wedding's show
		/// </summary>
		/// <param name="stage">The stage noted on the city</param>
		/// <param name="day">The day noted with it - the day the last celebration ended, for none</param>
		/// <param name="today">The day</param>
		/// <param name="engagedDay">The day the couple were engaged</param>
		/// <param name="coins">The coins in its chests past those kept for spice (see CitySpice.PastReserve)</param>
		/// <returns>True when it can</returns>
		internal static bool CanPrepareWedding(Stage stage, long day, long today, long engagedDay, int coins)
		{
			return(stage == Stage.None && day < today && today - engagedDay >= EngagedDays && coins >= MostCost(WeddingShow));
		}

		/// <summary>
		/// Finds a couple of a city to wed - the two engaged the longest, or with anyMarried and none engaged, any married
		/// couple, for the console's wedding
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="anyMarried">Whether a married couple will do</param>
		/// <param name="first">One of the couple</param>
		/// <param name="second">The other</param>
		/// <returns>False when it has none</returns>
		internal static bool FindCouple(Village village, bool anyMarried, out ZDO first, out ZDO second)
		{
			first = null;
			second = null;
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(village.Middle, village.Radius + VillagePortals.FarmMatch, zdos);
			List<ZDO> folk = zdos.FindAll((ZDO zdo) => CityFolk.IsTownsfolk(zdo) && CityMarriage.IsWed(zdo));
			long earliest = long.MaxValue;
			foreach (ZDO zdo in folk)
			{
				ZDO spouse = CityMarriage.SpouseOf(zdo, folk);
				if (spouse == null || !CityMarriage.IsSpouse(spouse, zdo) || !zdo.GetBool(CitySuccession.EngagedKey))
				{
					continue;
				}
				long engaged = zdo.GetLong(CitySuccession.EngagedDayKey, 0L);
				if (engaged < earliest)
				{
					earliest = engaged;
					first = zdo;
					second = spouse;
				}
			}
			if (first == null && anyMarried)
			{
				foreach (ZDO zdo in folk)
				{
					ZDO spouse = CityMarriage.SpouseOf(zdo, folk);
					if (spouse != null && CityMarriage.IsSpouse(spouse, zdo))
					{
						first = zdo;
						second = spouse;
						break;
					}
				}
			}
			return(first != null);
		}

		/// <summary>
		/// Starts a city preparing for a couple's wedding today, wanting WeddingShow fireworks and a finale (see SetShow)
		/// </summary>
		/// <param name="village">The city, run by this client</param>
		/// <param name="first">One of the couple</param>
		/// <param name="second">The other</param>
		internal static void PrepareWedding(Village village, ZDO first, ZDO second)
		{
			CoupleFirst.Set(village.Zdo, first);
			CoupleSecond.Set(village.Zdo, second);
			SetShow(village, WeddingShow);
			Plugin.Log.LogInfo("City: " + VillageNames.Get(village) + " prepares for the wedding of " + TestLog.Name(first) + " and " + TestLog.Name(second));
			Set(village, new Step(Stage.PrepareWedding, EnvMan.instance.GetDay()));
		}

		/// <summary>
		/// Starts a wedding for the city's couple engaged the longest when it can (see CanPrepareWedding), looking every
		/// WeddingLook seconds
		/// </summary>
		/// <param name="village">The city, run by this client</param>
		/// <param name="noted">The stage noted on it</param>
		/// <param name="today">The day</param>
		private static void LookForWedding(Village village, Step noted, long today)
		{
			if (noted.Day >= today || (nextWeddingLook.TryGetValue(village.Zdo.m_uid, out float at) && Time.time < at))
			{
				return;
			}
			nextWeddingLook[village.Zdo.m_uid] = Time.time + WeddingLook;
			if (!FindCouple(village, false, out ZDO first, out ZDO second))
			{
				return;
			}
			long engaged = System.Math.Max(first.GetLong(CitySuccession.EngagedDayKey, 0L), second.GetLong(CitySuccession.EngagedDayKey, 0L));
			if (CanPrepareWedding(noted.Stage, noted.Day, today, engaged, CitySpice.PastReserve(CoinsOf(village))))
			{
				PrepareWedding(village, first, second);
			}
		}

		/// <summary>
		/// Finds the couple of a city's wedding, among the city's vikings this client has, loaded or not - only while
		/// one is being prepared or held, since the links stay noted after it, and one to a viking that has since died
		/// would look through the city's vikings on every call
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="first">One of the couple, or null when it isn't known here or there's no wedding</param>
		/// <param name="second">The other, or null when it isn't known here or there's no wedding</param>
		internal static void CoupleOf(Village village, out ZDO first, out ZDO second)
		{
			first = null;
			second = null;
			Stage stage = Of(village);
			if (stage != Stage.PrepareWedding && stage != Stage.Wedding)
			{
				return;
			}
			float reach = village.Radius + VillagePortals.FarmMatch;
			first = CoupleFirst.FindNear(village.Zdo, village.Middle, reach);
			second = CoupleSecond.FindNear(village.Zdo, village.Middle, reach);
		}

		/// <summary>
		/// Checks whether a viking is one of the couple of a city's wedding
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>True when it is</returns>
		internal static bool InCouple(Village village, ZDO zdo)
		{
			return(CoupleFirst.Points(village.Zdo, zdo) || CoupleSecond.Points(village.Zdo, zdo));
		}

		/// <summary>
		/// Checks whether a wedding's couple are still to wed each other - neither has died, leaving the other without a
		/// spouse
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>False once one of them has, as far as this client knows</returns>
		private static bool CoupleHolds(Village village)
		{
			CoupleOf(village, out ZDO first, out ZDO second);
			if (first != null && !CityMarriage.Spouse.PointsLike(first, CoupleSecond, village.Zdo))
			{
				return(false);
			}
			return(second == null || CityMarriage.Spouse.PointsLike(second, CoupleFirst, village.Zdo));
		}

		/// <summary>
		/// Calls off a city's wedding when a dead viking is one of its couple, whether or not the other has heard yet (see
		/// CityDeaths.Settle)
		/// </summary>
		/// <param name="village">The city, run by this client</param>
		/// <param name="tag">The dead viking's tag (see ZdoLink.TagOf)</param>
		internal static void CallOffWeddingOf(Village village, long tag)
		{
			Step noted = Noted(village);
			if (noted.Stage != Stage.PrepareWedding && noted.Stage != Stage.Wedding)
			{
				return;
			}
			if (CoupleFirst.PointsAt(village.Zdo, tag) || CoupleSecond.PointsAt(village.Zdo, tag))
			{
				CallOffWedding(village, noted.Stage, EnvMan.instance.GetDay());
			}
		}

		/// <summary>
		/// Calls off a city's wedding, as one of its couple died
		/// </summary>
		/// <param name="village">The city, run by this client</param>
		/// <param name="stage">The stage it's at</param>
		/// <param name="today">Today, by the world's clock</param>
		private static void CallOffWedding(Village village, Stage stage, long today)
		{
			Plugin.Log.LogInfo("City: " + VillageNames.Get(village) + " calls off " + Describe(stage) + ", as one of the couple died");
			Set(village, new Step(Stage.None, today));
		}

		/// <summary>
		/// Marries a wedding's couple - engaged no longer
		/// </summary>
		/// <param name="village">The city</param>
		internal static void Marry(Village village)
		{
			CoupleOf(village, out ZDO first, out ZDO second);
			foreach (ZDO zdo in new[] { first, second })
			{
				if (zdo != null && zdo.GetBool(CitySuccession.EngagedKey))
				{
					zdo.Set(CitySuccession.EngagedKey, false);
					CityMarriage.Send(zdo);
					Plugin.Log.LogInfo("City: " + TestLog.Name(zdo) + " is married");
				}
			}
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
		/// Works out what a city's guest does at an hour (see CitySchedule.GuestAt), with the plaza from 21:00 on the
		/// Harvest Festival's evening and from 17:00 for a wedding, and the tavern early after it - a guest is up at both
		/// hours
		/// </summary>
		/// <param name="stage">The city's celebration's stage today</param>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <param name="alone">Whether it's a guest alone rather than one of a group</param>
		/// <returns>What it does</returns>
		internal static CitySchedule.Activity GuestAt(Stage stage, float hour, bool alone)
		{
			CitySchedule.Activity scheduled = CitySchedule.GuestAt(hour, alone);
			if (stage == Stage.Harvest)
			{
				return(CityFestival.ActivityAt(CityProfessions.Profession.None, scheduled, hour, false, true, false));
			}
			if (stage == Stage.Wedding)
			{
				return(CityWedding.ActivityAt(CityProfessions.Profession.None, scheduled, hour, false, true));
			}
			return(scheduled);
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
			return(CityProfessions.Of(zdo) == CityProfessions.Profession.Jarl || InCouple(village, zdo));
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
			CityLedger ledger = CityLedger.Of(village);
			CityFood.CountDiets(village.Zdo.GetInt(CityAnchor.NPCsKey, CityBuilder.NPCs) > CityBuilder.NPCs, out int pcs, out int npcs);
			bool hasFood = (ledger != null && CityFestival.HasFood(ledger, pcs, npcs, EnvMan.instance.m_dayLengthSec, CityFood.BurnTime));
			return(CanPrepareHarvest(noted.Stage, settled, hasFood, LowOnFood(village), CitySpice.PastReserve(CoinsOf(village))));
		}

		/// <summary>
		/// Checks whether a city is low on food, or very low, for the size of its Harvest Festival's show (see ShowSize)
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>True when it is</returns>
		private static bool LowOnFood(Village village)
		{
			return(CityFood.Of(village) != CityFood.Level.Enough);
		}

		/// <summary>
		/// Starts a city preparing for a Harvest Festival today, wanting a show of fireworks by its food (see ShowSize) and
		/// a finale (see SetShow)
		/// </summary>
		/// <param name="village">The city, run by this client</param>
		/// <returns>True, as it always starts</returns>
		internal static bool PrepareHarvest(Village village)
		{
			SetShow(village, ShowSize(LowOnFood(village)));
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
		/// Notes the first day a city's events are checked, and moves its celebration on (see Next) - starting a wedding
		/// while none is on (see LookForWedding), calling one off once one of its couple has died, and marrying the couple
		/// as its day ends - call it from the city's event checks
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
				LookForWedding(village, noted, today);
				return;
			}
			bool wedding = (noted.Stage == Stage.PrepareWedding || noted.Stage == Stage.Wedding);
			if (wedding && !CoupleHolds(village))
			{
				CallOffWedding(village, noted.Stage, today);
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
				// A wedding's day over, its couple are married
				if (noted.Stage == Stage.Wedding && next.Stage == Stage.CleanUp)
				{
					Marry(village);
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
			return("Celebration: " + Describe(noted.Stage) + (waiting ? " from day " + noted.Day : " since day " + noted.Day) + ", " + village.Zdo.GetInt(DeathsKey, 0) + " died since, " + village.Zdo.GetInt(FireworksKey, 0) + " fireworks wanted, a finale of " + CityFireworks.FinaleOf(village) + "\n");
		}
	}
}
