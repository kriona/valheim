using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests who goes on each of a city's quests (see CityQuests)
	/// </summary>
	public class CityQuestsTests
	{
		/// <summary>
		/// Checks that the Hunters hunt, the Woodcutters chop trees and the Foragers forage and find bees, each alone
		/// </summary>
		[Fact]
		public void ProfessionsGoOnTheirOwnQuests()
		{
			Assert.True(CityQuests.Goes(QuestKind.Hunt, CityProfessions.Profession.Hunter));
			Assert.False(CityQuests.Goes(QuestKind.Hunt, CityProfessions.Profession.Adventurer));
			Assert.True(CityQuests.Goes(QuestKind.ChopTrees, CityProfessions.Profession.Woodcutter));
			Assert.False(CityQuests.Goes(QuestKind.ChopTrees, CityProfessions.Profession.Hunter));
			Assert.True(CityQuests.Goes(QuestKind.Forage, CityProfessions.Profession.Forager));
			Assert.True(CityQuests.Goes(QuestKind.FindBees, CityProfessions.Profession.Forager));
			Assert.False(CityQuests.Goes(QuestKind.Forage, CityProfessions.Profession.Farmer));
		}

		/// <summary>
		/// Checks that a harbor's sap goes with 2 Vikings - its Foragers first, then those who took up Forager for the
		/// day, then the Adventurers, and no other profession - and never an NPC Viking
		/// </summary>
		[Fact]
		public void ForagersCollectSapBeforeAdventurers()
		{
			CityProfessions.Profession[] professions = { CityProfessions.Profession.Adventurer, CityProfessions.Profession.Hunter, CityProfessions.Profession.Forager, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Forager };
			List<int> order = CityQuests.SapOrder(new List<int> { 0, 1, 2, 3, 4 }, (int viking) => professions[viking], (int viking) => ((viking == 1) ? CityProfessions.Profession.Forager : CityProfessions.Profession.None));
			Assert.Equal(new List<int> { 2, 4, 1, 0, 3 }, order);
			Assert.True(CityQuests.Goes(QuestKind.CollectSap, CityProfessions.Profession.Forager));
			Assert.True(CityQuests.Goes(QuestKind.CollectSap, CityProfessions.Profession.Adventurer));
			Assert.False(CityQuests.Goes(QuestKind.CollectSap, CityProfessions.Profession.Hunter));
			Assert.False(NPCQuests.Allows(QuestKind.CollectSap));
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			QuestRule rule = book.RuleOf(QuestKind.CollectSap);
			int staffed = CityQuests.Staffed(CityKind.Mistlands, QuestKind.CollectSap);
			Assert.Equal(2, QuestRules.GroupSize(rule, ResourceBook.Mistlands, 0, 9, 40, true, staffed));
			Assert.Equal(0, QuestRules.GroupSize(rule, ResourceBook.Mistlands, 0, 1, 40, true, staffed));
		}

		/// <summary>
		/// Lists what some Vikings' schedules have them doing at an hour
		/// </summary>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <param name="vikings">Each Viking's profession and how late they got up, in hours</param>
		/// <returns>What each does</returns>
		private static List<CitySchedule.Activity> At(float hour, params (CityProfessions.Profession Profession, float Late)[] vikings)
		{
			return(new List<(CityProfessions.Profession Profession, float Late)>(vikings).ConvertAll(((CityProfessions.Profession Profession, float Late) viking) => CitySchedule.At(viking.Profession, CityProfessions.Shift.Morning, hour, viking.Late)));
		}

		/// <summary>
		/// Checks that a quest through a portal of those up at 5:00 sets out from then until StartCutoff, never earlier
		/// </summary>
		/// <param name="hour">The hour of the day</param>
		/// <param name="expected">Whether it sets out</param>
		[Theory]
		[InlineData(4.95f, false)]
		[InlineData(5f, true)]
		[InlineData(5.9f, true)]
		[InlineData(12f, true)]
		[InlineData(14.3f, true)]
		[InlineData(14.5f, false)]
		[InlineData(23f, false)]
		public void PortalQuestsSetOutFromFive(float hour, bool expected)
		{
			Assert.Equal(expected, CityQuests.SetsOutByPortal(hour / 24f, new List<CitySchedule.Activity> { CitySchedule.Activity.WakeUp }));
		}

		/// <summary>
		/// Checks that a quest through a portal waits for the last of those going to get up by their own schedule, and
		/// isn't held back by early risers going along
		/// </summary>
		/// <param name="hour">The hour of the day</param>
		/// <param name="expected">Whether it sets out</param>
		[Theory]
		[InlineData(5.1f, false)]
		[InlineData(6.1f, false)]
		[InlineData(6.3f, false)]
		[InlineData(6.45f, true)]
		[InlineData(8f, true)]
		public void PortalQuestsWaitForTheLastToGetUp(float hour, bool expected)
		{
			Assert.Equal(expected, CityQuests.SetsOutByPortal(hour / 24f, At(hour, (CityProfessions.Profession.Farmer, 0f), (CityProfessions.Profession.Hunter, 0f), (CityProfessions.Profession.Forager, 0.4f))));
			Assert.True(CityQuests.SetsOutByPortal(hour / 24f, At(hour, (CityProfessions.Profession.Farmer, 0f))));
		}

		/// <summary>
		/// Checks that the daylight a quest setting out at 5:00 counts on is no more than there is until night falls,
		/// though the clock runs faster before 6:00 than by day
		/// </summary>
		[Fact]
		public void PortalQuestsCountNoMoreDaylightThanThereIs()
		{
			float counted = QuestRules.SecondsToNight(QuestRules.PortalEarliest, 1800f);
			Assert.True(counted > QuestRules.SecondsToNight(QuestRules.StartEarliest, 1800f));
			Assert.True(counted <= DayClock.SecondsUntil(5f, 13f, 1800f));
		}

		/// <summary>
		/// Checks that the Merchant trades with an Adventurer along, and that the Jarl goes only for wider pockets
		/// </summary>
		[Fact]
		public void MerchantTradesAndJarlBuysPockets()
		{
			Assert.True(CityQuests.Goes(QuestKind.SellTreasure, CityProfessions.Profession.Merchant));
			Assert.True(CityQuests.Goes(QuestKind.SellTreasure, CityProfessions.Profession.Adventurer));
			Assert.True(CityQuests.Goes(QuestKind.TradeFood, CityProfessions.Profession.Merchant));
			Assert.False(CityQuests.Goes(QuestKind.SellTreasure, CityProfessions.Profession.Jarl));
			Assert.True(CityQuests.Goes(QuestKind.BuyWiderPockets, CityProfessions.Profession.Jarl));
			Assert.True(CityQuests.Goes(QuestKind.BuyWiderPockets, CityProfessions.Profession.Forager));
			Assert.False(CityQuests.Goes(QuestKind.BuyDeeperPockets, CityProfessions.Profession.Jarl));
			Assert.False(CityQuests.Goes(QuestKind.RaidCrypts, CityProfessions.Profession.Jarl));
		}

		/// <summary>
		/// Checks that every PC Viking buys their own pockets, the Watch and the Farm Guards included, and the professions
		/// kept at home don't
		/// </summary>
		[Fact]
		public void QuestersBuyTheirOwnPockets()
		{
			foreach (QuestKind kind in new[] { QuestKind.BuyWiderPockets, QuestKind.BuyDeeperPockets })
			{
				Assert.True(CityQuests.Goes(kind, CityProfessions.Profession.Adventurer));
				Assert.True(CityQuests.Goes(kind, CityProfessions.Profession.Hunter));
				Assert.True(CityQuests.Goes(kind, CityProfessions.Profession.Woodcutter));
				Assert.True(CityQuests.Goes(kind, CityProfessions.Profession.Watch));
				Assert.True(CityQuests.Goes(kind, CityProfessions.Profession.FarmGuard));
				Assert.False(CityQuests.Goes(kind, CityProfessions.Profession.Baker));
			}
		}

		/// <summary>
		/// Checks that the Merchant and an Adventurer buy barley, taking no Hunter or Forager from the lox meat hunts and
		/// forages, and that it goes while food is low
		/// </summary>
		[Fact]
		public void MerchantBuysBarley()
		{
			Assert.True(CityQuests.Goes(QuestKind.BuyBarley, CityProfessions.Profession.Merchant));
			Assert.True(CityQuests.Goes(QuestKind.BuyBarley, CityProfessions.Profession.Adventurer));
			Assert.False(CityQuests.Goes(QuestKind.BuyBarley, CityProfessions.Profession.Hunter));
			Assert.False(CityQuests.Goes(QuestKind.BuyBarley, CityProfessions.Profession.Forager));
			Assert.False(CityQuests.WaitsForFood(QuestKind.BuyBarley));
		}

		/// <summary>
		/// Checks that the Merchant and an Adventurer buy spice, low food or not
		/// </summary>
		[Fact]
		public void MerchantBuysSpice()
		{
			Assert.True(CityQuests.Goes(QuestKind.BuySpice, CityProfessions.Profession.Merchant));
			Assert.True(CityQuests.Goes(QuestKind.BuySpice, CityProfessions.Profession.Adventurer));
			Assert.False(CityQuests.Goes(QuestKind.BuySpice, CityProfessions.Profession.Hunter));
			Assert.False(CityQuests.Goes(QuestKind.BuySpice, CityProfessions.Profession.Baker));
			Assert.False(CityQuests.WaitsForFood(QuestKind.BuySpice));
		}

		/// <summary>
		/// Checks that the Adventurers go on the rest, and that the professions kept at home never go
		/// </summary>
		[Fact]
		public void AdventurersGoOnTheRest()
		{
			Assert.True(CityQuests.Goes(QuestKind.RaidCrypts, CityProfessions.Profession.Adventurer));
			Assert.True(CityQuests.Goes(QuestKind.MineSilver, CityProfessions.Profession.Adventurer));
			Assert.True(CityQuests.Goes(QuestKind.HuntGoblins, CityProfessions.Profession.Adventurer));
			Assert.False(CityQuests.Goes(QuestKind.MineSilver, CityProfessions.Profession.Watch));
			Assert.False(CityQuests.Goes(QuestKind.Hunt, CityProfessions.Profession.Watch));
			Assert.False(CityQuests.Goes(QuestKind.TradeFood, CityProfessions.Profession.Smith));
			Assert.False(CityQuests.Goes(QuestKind.Forage, CityProfessions.Profession.None));
		}

		/// <summary>
		/// Checks how many of a city's Vikings have a profession that goes on each quest
		/// </summary>
		[Fact]
		public void CountsWhoGoesOnEachQuest()
		{
			Assert.Equal(1, CityQuests.Staffed(CityKind.Plains, QuestKind.ChopTrees));
			Assert.Equal(10, CityQuests.Staffed(CityKind.Plains, QuestKind.Hunt));
			Assert.Equal(3, CityQuests.Staffed(CityKind.Plains, QuestKind.Forage));
			Assert.Equal(7, CityQuests.Staffed(CityKind.Plains, QuestKind.MineSilver));
		}

		/// <summary>
		/// Checks that only the quests that spend a city's coins on something other than food or fireworks wait while
		/// its food is low
		/// </summary>
		[Fact]
		public void HoldsCoinSpendingQuestsWhileFoodIsLow()
		{
			Assert.True(CityQuests.WaitsForFood(QuestKind.BuyWiderPockets));
			Assert.True(CityQuests.WaitsForFood(QuestKind.BuyDeeperPockets));
			Assert.True(CityQuests.WaitsForFood(QuestKind.BuyCirclet));
			Assert.True(CityQuests.WaitsForFood(QuestKind.BuyBelt));
			Assert.True(CityQuests.WaitsForFood(QuestKind.BuyBarrelHoops));
			Assert.True(CityQuests.WaitsForFood(QuestKind.BuyYmirFlesh));
			Assert.False(CityQuests.WaitsForFood(QuestKind.BuyFireworks));
			Assert.False(CityQuests.WaitsForFood(QuestKind.RaidBurialChambers));
			Assert.False(CityQuests.WaitsForFood(QuestKind.Forage));
			Assert.False(CityQuests.WaitsForFood(QuestKind.GatherTar));
		}

		/// <summary>
		/// Checks that while a city's food is very low, a Viking who took up Hunter or Farmer for the day goes only on
		/// that profession's quests, and otherwise on their own profession's too
		/// </summary>
		[Fact]
		public void KeepsFoodWorkersOnFoodWhileFoodIsVeryLow()
		{
			Assert.False(CityQuests.Goes(QuestKind.RaidCrypts, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Hunter, true));
			Assert.True(CityQuests.Goes(QuestKind.Hunt, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Hunter, true));
			Assert.False(CityQuests.Goes(QuestKind.Forage, CityProfessions.Profession.Forager, CityProfessions.Profession.Farmer, true));
			Assert.True(CityQuests.Goes(QuestKind.RaidCrypts, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Hunter, false));
			Assert.True(CityQuests.Goes(QuestKind.RaidCrypts, CityProfessions.Profession.Adventurer, CityProfessions.Profession.MaintenanceWorker, true));
			Assert.True(CityQuests.Goes(QuestKind.RaidCrypts, CityProfessions.Profession.Adventurer, CityProfessions.Profession.None, true));
		}

		/// <summary>
		/// Checks that an Adventurer who took up Hunter while a city's food is very low still goes along for barley and
		/// meals, and one who took up Farmer doesn't
		/// </summary>
		[Fact]
		public void BuysFoodAsAHunterWhileFoodIsVeryLow()
		{
			Assert.True(CityQuests.Goes(QuestKind.TradeFood, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Hunter, true));
			Assert.False(CityQuests.Goes(QuestKind.TradeFood, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Farmer, true));
			Assert.True(CityQuests.Goes(QuestKind.BuyBarley, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Hunter, true));
			Assert.False(CityQuests.Goes(QuestKind.BuyBarley, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Farmer, true));
			Assert.False(CityQuests.Goes(QuestKind.BuyBarley, CityProfessions.Profession.Woodcutter, CityProfessions.Profession.Hunter, true));
		}

		/// <summary>
		/// Checks that every quest for coins takes Adventurers who took up Hunter or Farmer while a city's food is very low
		/// when it's for the spice's coins, and only then, and never takes anyone else off the food work
		/// </summary>
		[Fact]
		public void GoesForTheSpicesCoinsWhileFoodIsVeryLow()
		{
			foreach (QuestKind kind in ResourceBook.CoinQuests)
			{
				foreach (CityProfessions.Profession day in new[] { CityProfessions.Profession.Hunter, CityProfessions.Profession.Farmer })
				{
					Assert.True(CityQuests.Goes(kind, CityProfessions.Profession.Adventurer, day, true, true));
					Assert.False(CityQuests.Goes(kind, CityProfessions.Profession.Adventurer, day, true));
					Assert.False(CityQuests.Goes(kind, CityProfessions.Profession.Woodcutter, day, true, true));
				}
			}
		}

		/// <summary>
		/// Checks that a hunt leaves the last Adventurers in line home for a quest for the spice's coins, as many as it
		/// takes, and never a Hunter
		/// </summary>
		[Fact]
		public void KeepsAPartyForTheSpicesCoins()
		{
			System.Func<Candidate, CityProfessions.Profession> professionOf = (Candidate c) => c.Profession;
			Candidate alice = Fit("Alice", CityProfessions.Profession.Adventurer);
			Candidate jane = Fit("Jane", CityProfessions.Profession.Adventurer);
			Candidate bjorn = Fit("Bjorn", CityProfessions.Profession.Adventurer);
			Candidate hunter = Fit("Hunter", CityProfessions.Profession.Hunter);
			Assert.Equal(new List<Candidate> { jane, bjorn }, CityQuests.KeptForCoins(new List<Candidate> { alice, jane, hunter, bjorn }, 2, professionOf));
			Assert.Equal(new List<Candidate> { alice }, CityQuests.KeptForCoins(new List<Candidate> { hunter, alice }, 2, professionOf));
			Assert.Empty(CityQuests.KeptForCoins(new List<Candidate> { hunter }, 2, professionOf));
		}

		/// <summary>
		/// Checks that only an Adventurer with nothing taken up that day joins a hunt for lox meat, and only while the
		/// city's food is very low and it isn't shorter of what the fields grow
		/// </summary>
		[Fact]
		public void JoinsHuntsForFoodWhileFoodIsVeryLow()
		{
			Assert.True(CityQuests.JoinsFoodHunt(CityProfessions.Profession.Adventurer, CityProfessions.Profession.None, true, false));
			Assert.False(CityQuests.JoinsFoodHunt(CityProfessions.Profession.Adventurer, CityProfessions.Profession.None, false, false));
			Assert.False(CityQuests.JoinsFoodHunt(CityProfessions.Profession.Adventurer, CityProfessions.Profession.None, true, true));
			Assert.False(CityQuests.JoinsFoodHunt(CityProfessions.Profession.Adventurer, CityProfessions.Profession.Farmer, true, false));
			Assert.False(CityQuests.JoinsFoodHunt(CityProfessions.Profession.Watch, CityProfessions.Profession.None, true, false));
		}

		/// <summary>
		/// Checks how the Vikings a city can spare split between two hunts - by how short it is of each, at least a party
		/// of 3 to each, and what one has no use for to the other
		/// </summary>
		/// <param name="spare">How many it can spare</param>
		/// <param name="lacking">The share it lacks of what the hunt is for</param>
		/// <param name="otherLacking">The share it lacks of what the other is for</param>
		/// <param name="most">The most the hunt has use for</param>
		/// <param name="otherMost">The most the other has use for</param>
		/// <param name="expected">How many go</param>
		[Theory]
		[InlineData(12, 0.5f, 0.5f, 100, 100, 6)]
		[InlineData(12, 0.75f, 0.25f, 100, 100, 9)]
		[InlineData(12, 1f, 0.01f, 100, 100, 9)]
		[InlineData(12, 0.01f, 1f, 100, 100, 3)]
		[InlineData(12, 0.5f, 0.5f, 4, 100, 4)]
		[InlineData(12, 0.5f, 0.5f, 100, 4, 8)]
		[InlineData(12, 0.5f, 0f, 100, 100, 12)]
		[InlineData(12, 0.5f, 0f, 5, 100, 5)]
		[InlineData(6, 0.9f, 0.1f, 100, 100, 3)]
		[InlineData(5, 0.5f, 0.5f, 100, 100, 5)]
		[InlineData(5, 0.5f, 0.5f, 4, 100, 4)]
		[InlineData(2, 0.5f, 0.5f, 100, 100, 2)]
		public void SplitsHuntersByWhatsShort(int spare, float lacking, float otherLacking, int most, int otherMost, int expected)
		{
			Assert.Equal(expected, CityQuests.SplitHunters(3, spare, lacking, otherLacking, most, otherMost));
		}

		/// <summary>
		/// Checks that a city's hunts for lox and for deer share all its Hunters whichever is picked first, that the one
		/// picked once the other is out takes those left, that a hunt for something else leaves Hunters for the deer, and
		/// that one for neck tails takes only a party
		/// </summary>
		[Fact]
		public void HuntsLoxAndDeerTogether()
		{
			List<string> none = new List<string>();
			CityLedger ledger = new CityLedger { LoxMeatShort = 800 };
			ledger.Stored[CityFood.LoxMeat] = 800;
			ledger.Kept[CityFood.DeerMeat] = 200;
			ledger.Stored[CityFood.DeerMeat] = 70;
			int deer = CityQuests.HuntParty(CityFood.DeerMeat, ledger, 3, 12, none);
			Assert.Equal(6, deer);
			Assert.Equal(6, CityQuests.HuntParty("", ledger, 3, 12, none));
			Assert.Equal(6, CityQuests.HuntParty("", ledger, 3, 12 - deer, new List<string> { CityFood.DeerMeat }));
			// 130 deer meat takes 6 Hunters, so the lox hunt has the rest of a full 17
			Assert.Equal(6, CityQuests.HuntParty(CityFood.DeerMeat, ledger, 3, 17, none));
			Assert.Equal(11, CityQuests.HuntParty("", ledger, 3, 17, none));
			Assert.Equal(11, CityQuests.HuntParty("LoxPelt", ledger, 3, 17, none));
			ledger.Stored[CityFood.DeerMeat] = 200;
			Assert.Equal(17, CityQuests.HuntParty("", ledger, 3, 17, none));
			Assert.Equal(17, CityQuests.HuntParty("LoxPelt", ledger, 3, 17, none));
			Assert.Equal(17, CityQuests.HuntParty("", null, 3, 17, none));
			Assert.Equal(3, CityQuests.HuntParty(ResourceBook.NeckTail, ledger, 3, 17, none));
			Assert.Equal(2, CityQuests.HuntParty(ResourceBook.NeckTail, ledger, 3, 2, none));
		}

		/// <summary>
		/// A Viking fit to go on a quest - their name, profession and spouse's name, or "" for none
		/// </summary>
		private class Candidate
		{
			public string Name;
			public CityProfessions.Profession Profession;
			public string Spouse;
		}

		/// <summary>
		/// Makes a Viking fit to go on a quest
		/// </summary>
		/// <param name="name">Their name</param>
		/// <param name="profession">Their profession</param>
		/// <param name="spouse">Their spouse's name, or "" for none</param>
		/// <returns>The Viking</returns>
		private static Candidate Fit(string name, CityProfessions.Profession profession, string spouse = "")
		{
			return(new Candidate { Name = name, Profession = profession, Spouse = spouse });
		}

		/// <summary>
		/// Lists who goes on a quest of two, by name, the Merchant being the only NPC Viking
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="fit">Those fit to go, in the order they'd go</param>
		/// <returns>The names of those who go, sorted</returns>
		private static List<string> Going(QuestKind kind, List<Candidate> fit)
		{
			CityQuests.SpouseFirst(fit, (Candidate c) => c.Profession, (Candidate one, Candidate other) => one.Spouse == other.Name);
			List<string> names = NPCQuests.Pick(kind, fit, (Candidate c) => c.Profession == CityProfessions.Profession.Merchant, (Candidate c) => false, 2).ConvertAll((Candidate c) => c.Name);
			names.Sort();
			return(names);
		}

		/// <summary>
		/// Checks that the Merchant's spouse goes along on every quest the Merchant goes on when they're an Adventurer fit
		/// to go, and otherwise the first Adventurer in line
		/// </summary>
		[Fact]
		public void MerchantTakesTheirSpouse()
		{
			Candidate merchant = Fit("Merchant", CityProfessions.Profession.Merchant, "Jane");
			Candidate alice = Fit("Alice", CityProfessions.Profession.Adventurer);
			Candidate jane = Fit("Jane", CityProfessions.Profession.Adventurer, "Merchant");
			foreach (QuestKind kind in System.Enum.GetValues(typeof(QuestKind)))
			{
				if (CityQuests.Goes(kind, CityProfessions.Profession.Merchant))
				{
					Assert.Equal(new List<string> { "Jane", "Merchant" }, Going(kind, new List<Candidate> { alice, merchant, jane }));
					Assert.Equal(new List<string> { "Alice", "Merchant" }, Going(kind, new List<Candidate> { alice, merchant }));
				}
			}
		}

		/// <summary>
		/// Checks that the order stays as it is on a quest the Merchant isn't fit to go on
		/// </summary>
		[Fact]
		public void KeepsTheOrderWithoutTheMerchant()
		{
			List<Candidate> fit = new List<Candidate> { Fit("Alice", CityProfessions.Profession.Adventurer), Fit("Jane", CityProfessions.Profession.Adventurer, "Merchant") };
			CityQuests.SpouseFirst(fit, (Candidate c) => c.Profession, (Candidate one, Candidate other) => one.Spouse == other.Name);
			Assert.Equal("Alice", fit[0].Name);
		}

		/// <summary>
		/// Checks that a hunt leaves the Merchant's spouse home for the trip for barley or meals when they're an
		/// Adventurer fit to go, and otherwise the last Adventurer in line
		/// </summary>
		[Fact]
		public void KeepsTheMerchantsSpouseForTheMerchant()
		{
			System.Func<Candidate, CityProfessions.Profession> professionOf = (Candidate c) => c.Profession;
			System.Func<Candidate, Candidate, bool> married = (Candidate one, Candidate other) => one.Spouse == other.Name;
			Candidate merchant = Fit("Merchant", CityProfessions.Profession.Merchant, "Jane");
			Candidate jane = Fit("Jane", CityProfessions.Profession.Adventurer, "Merchant");
			Candidate alice = Fit("Alice", CityProfessions.Profession.Adventurer);
			Candidate hunter = Fit("Hunter", CityProfessions.Profession.Hunter);
			Assert.Same(jane, CityQuests.KeptForMerchant(merchant, new List<Candidate> { jane, alice, hunter }, professionOf, married));
			Assert.Same(alice, CityQuests.KeptForMerchant(null, new List<Candidate> { jane, alice, hunter }, professionOf, married));
			Assert.Same(alice, CityQuests.KeptForMerchant(merchant, new List<Candidate> { alice, hunter }, professionOf, married));
			Assert.Null(CityQuests.KeptForMerchant(merchant, new List<Candidate> { hunter }, professionOf, married));
			Candidate wedToHunter = Fit("Merchant", CityProfessions.Profession.Merchant, "Hunter");
			Assert.Same(alice, CityQuests.KeptForMerchant(wedToHunter, new List<Candidate> { hunter, alice }, professionOf, married));
		}

		/// <summary>
		/// Lists who goes on a city's forage of two, by name, those whose names start with "NPC" being the NPC Vikings
		/// </summary>
		/// <param name="item">What it's for</param>
		/// <param name="fit">Those fit to go, in the order they'd go</param>
		/// <returns>The names of those who go, in order</returns>
		private static List<string> Foraging(string item, params Candidate[] fit)
		{
			System.Predicate<Candidate> npc = (Candidate c) => c.Name.StartsWith("NPC");
			List<Candidate> order = CityQuests.ForageOrder(new List<Candidate>(fit), item, (Candidate c) => c.Profession, npc);
			Assert.Equal(fit.Length, order.Count);
			return(NPCQuests.Pick(QuestKind.Forage, order, npc, (Candidate c) => false, System.Math.Min(2, fit.Length), true).ConvertAll((Candidate c) => c.Name));
		}

		/// <summary>
		/// Checks that the PC Forager goes for a city's cloudberries and mushrooms first and the NPC Foragers for the rest, with
		/// a PC Viking who took up Forager for the day ahead of whoever the plant isn't for, and that anyone fit to go
		/// fills in for those who aren't
		/// </summary>
		[Fact]
		public void ForagersGoForTheirOwnPlantsFirst()
		{
			Candidate npc1 = Fit("NPC1", CityProfessions.Profession.Forager);
			Candidate npc2 = Fit("NPC2", CityProfessions.Profession.Forager);
			Candidate alice = Fit("Alice", CityProfessions.Profession.Forager);
			Candidate jane = Fit("Jane", CityProfessions.Profession.Adventurer);
			Assert.Equal(new List<string> { "Alice", "NPC1" }, Foraging("Cloudberry", npc1, npc2, alice));
			Assert.Equal(new List<string> { "Alice", "Jane" }, Foraging("Cloudberry", npc1, jane, npc2, alice));
			Assert.Equal(new List<string> { "NPC1", "NPC2" }, Foraging("Cloudberry", npc1, npc2));
			Assert.Equal(new List<string> { "Alice", "Jane" }, Foraging(QuestLoot.JotunPuffs, npc1, jane, alice));
			Assert.Equal(new List<string> { "Alice", "NPC1" }, Foraging(QuestLoot.Magecap, npc1, npc2, alice));
			foreach (string plant in new[] { "Raspberry", "Dandelion" })
			{
				Assert.Equal(new List<string> { "NPC1", "NPC2" }, Foraging(plant, alice, jane, npc1, npc2));
				Assert.Equal(new List<string> { "NPC1", "Jane" }, Foraging(plant, alice, jane, npc1));
				Assert.Equal(new List<string> { "NPC1", "Alice" }, Foraging(plant, alice, npc1));
				Assert.Equal(new List<string> { "Alice" }, Foraging(plant, alice));
			}
		}

		/// <summary>
		/// Checks how many go on a city's forage by who's fit to go - one alone or two to the Meadows, with two left home
		/// for a cloudberry trip that has yet to go where there are more, always two to the Plains and the biomes between,
		/// and always one to the Mistlands - and that two always stay home
		/// </summary>
		/// <param name="biome">The biome it forages in</param>
		/// <param name="available">How many are fit to go</param>
		/// <param name="village">How many Vikings are home</param>
		/// <param name="cloudberriesWait">Whether the cloudberry trip has yet to go</param>
		/// <param name="expected">How many go</param>
		[Theory]
		[InlineData(ResourceBook.Meadows, 1, 60, false, 1)]
		[InlineData(ResourceBook.Meadows, 2, 60, false, 2)]
		[InlineData(ResourceBook.Meadows, 4, 60, false, 2)]
		[InlineData(ResourceBook.Meadows, 0, 60, false, 0)]
		[InlineData(ResourceBook.Meadows, 1, 60, true, 1)]
		[InlineData(ResourceBook.Meadows, 2, 60, true, 1)]
		[InlineData(ResourceBook.Meadows, 3, 60, true, 1)]
		[InlineData(ResourceBook.Meadows, 4, 60, true, 2)]
		[InlineData(ResourceBook.Meadows, 3, 3, false, 1)]
		[InlineData(ResourceBook.Meadows, 3, 2, false, 0)]
		[InlineData(ResourceBook.BlackForest, 1, 60, false, 0)]
		[InlineData(ResourceBook.Plains, 1, 60, false, 0)]
		[InlineData(ResourceBook.Plains, 2, 60, false, 2)]
		[InlineData(ResourceBook.Plains, 3, 60, false, 2)]
		[InlineData(ResourceBook.Mistlands, 0, 60, false, 0)]
		[InlineData(ResourceBook.Mistlands, 1, 60, true, 1)]
		[InlineData(ResourceBook.Mistlands, 4, 60, false, 1)]
		[InlineData(ResourceBook.AshLands, 2, 60, false, 1)]
		public void OneForagerCanGoToTheMeadowsOrPastThePlains(int biome, int available, int village, bool cloudberriesWait, int expected)
		{
			QuestRule forage = new QuestRule { Kind = QuestKind.Forage, Vikings = 1, PlainsVikings = 2, MaxVikings = 2 };
			int spare = System.Math.Min(available, village - QuestRules.MinHome);
			int needed = System.Math.Min(CityQuests.Staffed(CityKind.Plains, QuestKind.Forage), CityQuests.ForageParty(biome, forage.VikingsFor(ResourceBook.Plains), spare, cloudberriesWait));
			Assert.Equal(expected, QuestRules.GroupSize(forage, ResourceBook.Plains, 0, available, village, true, needed));
		}

		/// <summary>
		/// Checks that only a harbor's Viking Forager forages and finds bees in the Meadows, while its Dvergr Foragers and
		/// those who took up Forager for the day still forage in the harder biomes and hunt in any, and that a Plains
		/// city sends anyone
		/// </summary>
		[Fact]
		public void OnlyAHarborsVikingForagerGoesToTheMeadows()
		{
			const CityProfessions.Profession Forager = CityProfessions.Profession.Forager;
			const CityProfessions.Profession Adventurer = CityProfessions.Profession.Adventurer;
			foreach (QuestKind kind in new[] { QuestKind.Forage, QuestKind.FindBees })
			{
				Assert.True(CityQuests.GoesTo(CityKind.Mistlands, kind, ResourceBook.Meadows, Forager, false));
				Assert.False(CityQuests.GoesTo(CityKind.Mistlands, kind, ResourceBook.Meadows, Forager, true));
				Assert.False(CityQuests.GoesTo(CityKind.Mistlands, kind, ResourceBook.Meadows, Adventurer, false));
				Assert.True(CityQuests.GoesTo(CityKind.Ashlands, kind, ResourceBook.Meadows, Forager, false));
				Assert.False(CityQuests.GoesTo(CityKind.Ashlands, kind, ResourceBook.Meadows, Forager, true));
				Assert.True(CityQuests.GoesTo(CityKind.Plains, kind, ResourceBook.Meadows, Adventurer, false));
			}
			foreach (int biome in new[] { ResourceBook.BlackForest, ResourceBook.Plains, ResourceBook.Mistlands })
			{
				Assert.True(CityQuests.GoesTo(CityKind.Mistlands, QuestKind.Forage, biome, Forager, true));
			}
			Assert.True(CityQuests.GoesTo(CityKind.Mistlands, QuestKind.Hunt, ResourceBook.Meadows, CityProfessions.Profession.Hunter, true));
		}

		/// <summary>
		/// Checks that a forage leaves Vikings home for the cloudberry trip only while the city needs cloudberries, none
		/// are being fetched, and it isn't that trip itself
		/// </summary>
		[Fact]
		public void CloudberryTripKeepsItsForagers()
		{
			List<string> needed = new List<string> { "Cloudberry", "Raspberry" };
			List<string> none = new List<string>();
			Assert.True(CityQuests.CloudberriesWait("Raspberry", needed, none));
			Assert.True(CityQuests.CloudberriesWait("Raspberry", needed, new List<string> { "Dandelion" }));
			Assert.False(CityQuests.CloudberriesWait("Raspberry", needed, new List<string> { "Cloudberry" }));
			Assert.False(CityQuests.CloudberriesWait("Raspberry", new List<string> { "Raspberry" }, none));
			Assert.False(CityQuests.CloudberriesWait("Cloudberry", needed, none));
		}

		/// <summary>
		/// Checks that a full day's foraging in the Meadows does a Forager in the Plains' gear no harm, even alone
		/// </summary>
		[Fact]
		public void MeadowsDoALoneForagerNoHarm()
		{
			Assert.Equal(0f, QuestSim.Harm(QuestKind.Forage, ResourceBook.Meadows, ResourceBook.Plains, 1, 2, QuestRules.ActiveSeconds(QuestKind.Forage), 100f));
		}

		/// <summary>
		/// Checks that a Viking who took up a profession for the day goes on its quests as well as their own, and one who
		/// took none up only on their own
		/// </summary>
		[Fact]
		public void GoesOnTheDayProfessionsQuestsToo()
		{
			Assert.True(CityQuests.Goes(QuestKind.Hunt, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Hunter));
			Assert.True(CityQuests.Goes(QuestKind.Forage, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Forager));
			Assert.True(CityQuests.Goes(QuestKind.MineSilver, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Hunter));
			Assert.False(CityQuests.Goes(QuestKind.ChopTrees, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Hunter));
			Assert.False(CityQuests.Goes(QuestKind.Hunt, CityProfessions.Profession.Adventurer, CityProfessions.Profession.None));
		}
	}
}
