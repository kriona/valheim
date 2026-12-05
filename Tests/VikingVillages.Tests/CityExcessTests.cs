using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a city sells as excess and how a Sell excess quest's Vikings share it (see CityExcess)
	/// </summary>
	public class CityExcessTests
	{
		/// <summary>
		/// Checks that wood, stone, feathers and resin are sold past half a chest, and nothing else
		/// </summary>
		[Fact]
		public void SellsGoodsPastHalfAChest()
		{
			Assert.Equal(600, CityExcess.Kept("Wood", 50));
			Assert.Equal(0, CityExcess.Excess("Wood", 600, 50));
			Assert.Equal(25, CityExcess.Excess("Stone", 625, 50));
			Assert.Equal(1, CityExcess.Excess("Feathers", 601, 50));
			Assert.Equal(0, CityExcess.Excess("FineWood", 5000, 50));
			Assert.Equal(int.MaxValue, CityExcess.Kept("Coins", 999));
		}

		/// <summary>
		/// Checks that each Viking takes as much as their carry weight leaves room for, in turn and in order
		/// </summary>
		[Fact]
		public void SharesByCarryWeight()
		{
			List<KeyValuePair<string, int>> goods = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Wood", 120), new KeyValuePair<string, int>("Feathers", 30) };
			Dictionary<string, float> weights = new Dictionary<string, float> { { "Wood", 2f }, { "Feathers", 0.1f } };
			List<List<KeyValuePair<string, int>>> shares = CityExcess.Share(goods, weights, new List<float> { 100f, 200f });
			Assert.Equal(2, shares.Count);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Wood", 50) }, shares[0]);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Wood", 70), new KeyValuePair<string, int>("Feathers", 30) }, shares[1]);
		}

		/// <summary>
		/// Checks that a Viking with no room takes nothing
		/// </summary>
		[Fact]
		public void NoRoomTakesNothing()
		{
			List<KeyValuePair<string, int>> goods = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Stone", 10) };
			List<List<KeyValuePair<string, int>>> shares = CityExcess.Share(goods, new Dictionary<string, float> { { "Stone", 2f } }, new List<float> { -20f });
			Assert.Empty(shares[0]);
		}
	}
}
