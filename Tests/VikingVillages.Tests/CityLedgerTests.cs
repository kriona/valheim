using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a city's ledger (see CityLedger) - how it's written to its anchor, what it counts and what quests bring home
	/// </summary>
	public class CityLedgerTests
	{
		/// <summary>
		/// Makes a ledger with something in each of its counts
		/// </summary>
		/// <returns>The ledger</returns>
		private static CityLedger Sample()
		{
			CityLedger ledger = new CityLedger { At = 1234567L, LoxMeatShort = 12, FoodCounted = true, Food = CityFood.Level.Low, PCFoodLeft = false, Diet = CityFood.Diet.Feast };
			ledger.FoodCount = new CityFood.Count { Food = 220, Days = 0.6f, PCs = 48, NPCs = 14, PerDay = 366.5f };
			ledger.Stored["Bread"] = 30;
			ledger.Stored["Onion"] = 12;
			ledger.Delivered["Bread"] = 8;
			ledger.Carried["Bread"] = 3;
			ledger.Lying["Cloudberry"] = 5;
			ledger.OnTheWay["LoxMeat"] = 20;
			ledger.HeldBack["Onion"] = 10;
			ledger.Kept["Cloudberry"] = 100;
			ledger.Room["Bread"] = 25;
			ledger.Brewing["MeadHealthMedium"] = 18;
			ledger.Coming["MeadHealthMedium"] = 4;
			ledger.Short["LoxPie"] = 6;
			ledger.StockSpare["LoxMeat"] = 9;
			ledger.FieldWork = 17;
			return(ledger);
		}

		/// <summary>
		/// Checks that a ledger reads back as it was written
		/// </summary>
		[Fact]
		public void ReadsBackAsWritten()
		{
			CityLedger ledger = Sample();
			CityLedger read = CityLedger.FromBytes(ledger.ToBytes());
			Assert.NotNull(read);
			Assert.Equal(ledger.At, read.At);
			Assert.Equal(30, CityLedger.Get(read.Stored, "Bread"));
			Assert.Equal(12, CityLedger.Get(read.Stored, "Onion"));
			Assert.Equal(8, CityLedger.Get(read.Delivered, "Bread"));
			Assert.Equal(3, CityLedger.Get(read.Carried, "Bread"));
			Assert.Equal(5, CityLedger.Get(read.Lying, "Cloudberry"));
			Assert.Equal(20, CityLedger.Get(read.OnTheWay, "LoxMeat"));
			Assert.Equal(10, CityLedger.Get(read.HeldBack, "Onion"));
			Assert.Equal(100, CityLedger.Get(read.Kept, "Cloudberry"));
			Assert.Equal(25, CityLedger.Get(read.Room, "Bread"));
			Assert.Equal(18, CityLedger.Get(read.Brewing, "MeadHealthMedium"));
			Assert.Equal(4, CityLedger.Get(read.Coming, "MeadHealthMedium"));
			Assert.Equal(6, CityLedger.Get(read.Short, "LoxPie"));
			Assert.Equal(9, CityLedger.Get(read.StockSpare, "LoxMeat"));
			Assert.Equal(17, read.FieldWork);
			Assert.Equal(12, read.LoxMeatShort);
			Assert.True(read.FoodCounted);
			Assert.Equal(CityFood.Level.Low, read.Food);
			Assert.Equal(220, read.FoodCount.Food);
			Assert.Equal(0.6f, read.FoodCount.Days);
			Assert.Equal(48, read.FoodCount.PCs);
			Assert.Equal(14, read.FoodCount.NPCs);
			Assert.Equal(366.5f, read.FoodCount.PerDay);
			Assert.False(read.PCFoodLeft);
			Assert.Equal(CityFood.Diet.Feast, read.Diet);
			Assert.Equal(CityFood.StartingDiet, new CityLedger().Diet);
			Assert.True(ledger.SameCounts(read));
		}

		/// <summary>
		/// Checks that nothing, a ledger written another way and broken bytes all read as no ledger
		/// </summary>
		[Fact]
		public void ReadsNothingFromOtherBytes()
		{
			Assert.Null(CityLedger.FromBytes(null));
			Assert.Null(CityLedger.FromBytes(new byte[0]));
			ZPackage other = new ZPackage();
			other.Write(CityLedger.Version + 1);
			other.Write(1L);
			Assert.Null(CityLedger.FromBytes(other.GetArray()));
			byte[] cut = Sample().ToBytes();
			System.Array.Resize(ref cut, cut.Length / 2);
			Assert.Null(CityLedger.FromBytes(cut));
		}

		/// <summary>
		/// Checks that the same counts write the same bytes whatever order the items were counted in, and that only the
		/// time they were counted at doesn't make them differ
		/// </summary>
		[Fact]
		public void ComparesCountsNotTimes()
		{
			CityLedger a = new CityLedger { At = 10L };
			a.Stored["Bread"] = 1;
			a.Stored["Onion"] = 2;
			CityLedger b = new CityLedger { At = 20L };
			b.Stored["Onion"] = 2;
			b.Stored["Bread"] = 1;
			Assert.True(a.SameCounts(b));
			Assert.Equal(20L, b.At);
			b.Stored["Bread"] = 3;
			Assert.False(a.SameCounts(b));
			Assert.False(a.SameCounts(null));
		}

		/// <summary>
		/// Checks that what the city can use leaves out what's been delivered to its households, and its total doesn't
		/// </summary>
		[Fact]
		public void UsesAllButWhatsDelivered()
		{
			CityLedger ledger = Sample();
			Assert.Equal(33, ledger.Usable("Bread"));
			Assert.Equal(41, ledger.Total("Bread"));
			Assert.Equal(5, ledger.Usable("Cloudberry"));
			Assert.Equal(0, ledger.Usable("Raspberry"));
			Assert.Equal(0, ledger.Usable(null));
		}

		/// <summary>
		/// Checks that a ledger goes stale once it's older than the time allowed, and one never counted always is
		/// </summary>
		[Theory]
		[InlineData(100L, 150L, 60L, true)]
		[InlineData(100L, 160L, 60L, true)]
		[InlineData(100L, 161L, 60L, false)]
		[InlineData(0L, 10L, 60L, false)]
		public void GoesStale(long at, long now, long stale, bool expected)
		{
			Assert.Equal(expected, CityLedger.Fresh(at, now, stale));
		}

		/// <summary>
		/// Checks that the ledger counted last is picked, the first when both were counted at once, and the only one when
		/// the other is missing
		/// </summary>
		[Fact]
		public void PicksTheLaterCount()
		{
			CityLedger early = new CityLedger { At = 100L };
			CityLedger late = new CityLedger { At = 200L };
			Assert.Same(late, CityLedger.Later(early, late));
			Assert.Same(late, CityLedger.Later(late, early));
			Assert.Same(late, CityLedger.Later(late, new CityLedger { At = 200L }));
			Assert.Same(early, CityLedger.Later(null, early));
			Assert.Same(early, CityLedger.Later(early, null));
			Assert.Null(CityLedger.Later(null, null));
		}

		/// <summary>
		/// Checks that two ledgers differ only by what the city's rules go by - its food level, whether it needs lox meat
		/// and whether its Foragers would go for a plant
		/// </summary>
		[Fact]
		public void DiffersByWhatTheRulesGoBy()
		{
			CityLedger a = Sample();
			CityLedger b = Sample();
			b.Stored["Bread"] = 31;
			b.LoxMeatShort = 4;
			Assert.Empty(CityLedger.Differences(a, b));
			b.Kept[CityFood.DeerMeat] = 200;
			Assert.Equal(new[] { "deer meat needed" }, CityLedger.Differences(a, b));
			b.Kept.Remove(CityFood.DeerMeat);
			b.Food = CityFood.Level.VeryLow;
			b.LoxMeatShort = 0;
			b.Lying["Cloudberry"] = 100;
			Assert.Equal(new List<string> { "food level", "lox meat needed", "room for Cloudberry" }, CityLedger.Differences(a, b));
			b.FoodCounted = false;
			Assert.DoesNotContain("food level", CityLedger.Differences(a, b));
		}

		/// <summary>
		/// Checks that a quest that hasn't set out brings home what it's for and what it buys, but not wider pockets, and
		/// one that has brings home what its vikings and the cart do
		/// </summary>
		[Fact]
		public void CountsWhatQuestsBringHome()
		{
			QuestRecord waiting = new QuestRecord { Kind = QuestKind.Forage, Item = "Cloudberry", Amount = 40 };
			waiting.Buys.Add(new KeyValuePair<string, int>("Barley", 20));
			waiting.Buys.Add(new KeyValuePair<string, int>(ResourceBook.WiderPockets, 1));
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Cloudberry", 40), new KeyValuePair<string, int>("Barley", 20) }, VillageLife.QuestBringsHome(waiting));
			QuestRecord away = new QuestRecord { Kind = QuestKind.Hunt, Phase = QuestPhase.Away, Item = "", Amount = 0 };
			MemberPlan one = new MemberPlan();
			one.Loot.Add(new KeyValuePair<string, int>("DeerMeat", 4));
			MemberPlan two = new MemberPlan();
			two.Loot.Add(new KeyValuePair<string, int>("DeerMeat", 2));
			two.CartLoot.Add(new KeyValuePair<string, int>("DeerHide", 6));
			away.Plans.Add(one);
			away.Plans.Add(two);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("DeerMeat", 4), new KeyValuePair<string, int>("DeerMeat", 2), new KeyValuePair<string, int>("DeerHide", 6) }, VillageLife.QuestBringsHome(away));
			Assert.Empty(VillageLife.QuestBringsHome(new QuestRecord { Kind = QuestKind.Hunt }));
		}
	}
}
