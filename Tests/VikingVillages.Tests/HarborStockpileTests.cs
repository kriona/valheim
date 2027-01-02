using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the cooked hare meat a harbor stockpiles for an emergency (see CityFood.SharedStockKept)
	/// </summary>
	public class HarborStockpileTests
	{
		/// <summary>
		/// How long a day and the cooked hare meat last, in seconds
		/// </summary>
		private const float DayLength = 1800f;
		private const float BurnTime = 1200f;

		/// <summary>
		/// Makes a harbor's ledger with feasts, holding back its stockpile
		/// </summary>
		/// <param name="stored">The cooked hare meat in its stores</param>
		/// <param name="delivered">The cooked hare meat delivered to its households</param>
		/// <returns>The ledger</returns>
		private static CityLedger Ledger(int stored, int delivered)
		{
			CityLedger ledger = new CityLedger { Diet = CityFood.Diet.MistlandsFeast };
			ledger.Stored[CityFood.CookedHareMeat] = stored;
			ledger.Delivered[CityFood.CookedHareMeat] = delivered;
			ledger.HeldBack[CityFood.CookedHareMeat] = CityFood.SharedStockKept(ledger.Diet, 14);
			return(ledger);
		}

		/// <summary>
		/// Checks that a harbor with feasts keeps 70 cooked hare meat for its 14 vikings on the PC vikings' diet, and none
		/// without feasts, and that a Plains city keeps none
		/// </summary>
		[Fact]
		public void KeepsTwoDaysForThePCVikings()
		{
			CityFood.CountDiets(CityKind.Mistlands, false, out int pcs, out int _);
			Assert.Equal(14, pcs);
			Assert.Equal(70, CityFood.SharedStockKept(CityFood.Diet.MistlandsFeast, pcs));
			Assert.Equal(0, CityFood.SharedStockKept(CityFood.Diet.Mistlands, pcs));
			Assert.Equal(0, CityFood.SharedStockKept(CityFood.Diet.Feast, pcs));
			Assert.Equal(0, CityFood.SharedStockKept(CityFood.Diet.Deer, pcs));
			Assert.Equal(0, CityFood.DeerMeatKept(CityFood.Diet.MistlandsFeast, CityFood.Level.Enough, pcs));
		}

		/// <summary>
		/// Checks that those on the PC vikings' diet eat the stockpile only while food is very low, and that each kind of
		/// city's is its own meat
		/// </summary>
		[Fact]
		public void PCVikingsEatItWhileFoodIsVeryLow()
		{
			CityFood.Diet diet = CityFood.Diet.MistlandsFeast;
			Assert.False(CityFood.Eats(CityFood.CookedHareMeat, false, false, CityFood.Level.Enough, diet, CityKind.Mistlands));
			Assert.False(CityFood.Eats(CityFood.CookedHareMeat, false, false, CityFood.Level.Low, diet, CityKind.Mistlands));
			Assert.True(CityFood.Eats(CityFood.CookedHareMeat, false, false, CityFood.Level.VeryLow, diet, CityKind.Mistlands));
			Assert.Equal(CityFood.CookedHareMeat, CityFood.Stockpiled(CityKind.Mistlands));
			Assert.Equal(CityFood.CookedDeerMeat, CityFood.Stockpiled(CityKind.Plains));
		}

		/// <summary>
		/// Checks that only the hare meat in the pantry past the stockpile is there for the NPC vikings and Dvergr, and all
		/// of it in their homes, and all of any other food
		/// </summary>
		/// <param name="role">The chest's role's name</param>
		/// <param name="food">The food</param>
		/// <param name="held">How many the chest holds</param>
		/// <param name="past">How many are past the stockpile of 70</param>
		[Theory]
		[InlineData(CityFood.PantryChest, CityFood.CookedHareMeat, 100, 30)]
		[InlineData(CityFood.PantryChest, CityFood.CookedHareMeat, 70, 0)]
		[InlineData(CityFood.PantryChest, CityFood.CookedHareMeat, 20, 0)]
		[InlineData(CityFood.PantryChest, "Sausages", 20, 20)]
		[InlineData("Smith:5", CityFood.CookedHareMeat, 20, 20)]
		[InlineData(null, CityFood.CookedHareMeat, 20, 20)]
		public void LeavesTheStockpileInThePantry(string role, string food, int held, int past)
		{
			Assert.Equal(past, CityFood.PastStockpile(role, food, held, 70));
		}

		/// <summary>
		/// Checks that the stockpile is what the stores hold up to what's kept, never what's been delivered, and that it's
		/// kept back from deliveries
		/// </summary>
		[Fact]
		public void CountsWhatTheStoresHold()
		{
			Assert.Equal(70, CityFood.SharedStockHeld(Ledger(100, 30)));
			Assert.Equal(40, CityFood.SharedStockHeld(Ledger(40, 30)));
			Assert.Equal(0, CityFood.SharedStockHeld(new CityLedger()));
			Assert.Equal(70, CityDeliveries.KeptBack(Ledger(100, 30), CityFood.CookedHareMeat));
		}

		/// <summary>
		/// Checks that a harbor's festival needs its hare meat past the stockpile
		/// </summary>
		[Fact]
		public void FestivalLeavesItOut()
		{
			int needed = CityFood.Eaten(CityFood.CookedHareMeat, CityFestival.FoodDays, 14, 5, DayLength, BurnTime, CityFood.Diet.MistlandsFeast);
			foreach (int missing in new[] { 0, 1 })
			{
				CityLedger ledger = Ledger(70 + needed - missing, 0);
				foreach (string food in new[] { CityFood.CookedSeekerMeat, CityFood.CookedFish, CityFood.MistlandsFeast })
				{
					ledger.Stored[food] = 500;
				}
				Assert.Equal(missing == 0,CityFestival.HasFood(ledger, 14, 5, DayLength, (string food) => BurnTime));
			}
		}

		/// <summary>
		/// Checks that a new harbor's pantry starts with the whole stockpile and some hare meat to deliver, and has room for
		/// both
		/// </summary>
		[Fact]
		public void StartsWithTheStockpile()
		{
			CityFood.CountDiets(CityKind.Mistlands, false, out int pcs, out int _);
			int starts = CityDeliveries.Target(CityFood.CookedHareMeat, CityStock.OthersPCs, CityStock.OthersNPCs, DayLength, BurnTime, CityFood.Diet.MistlandsFeast);
			Assert.InRange(starts, CityFood.SharedStockKept(CityFood.Diet.MistlandsFeast, pcs) + 1, CityChests.PantryCookedHareSlots * 20);
		}
	}
}
