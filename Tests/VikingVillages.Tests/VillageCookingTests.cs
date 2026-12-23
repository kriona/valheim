using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which station a village cooks at, how the food on the stations is described and the order the stations are
	/// listed in
	/// </summary>
	public class VillageCookingTests
	{
		/// <summary>
		/// Checks that villages cook at wooden stations up to the Swamp, and at iron ones from the Mountains on
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <param name="expected">The station's prefab name</param>
		[Theory]
		[InlineData(ResourceBook.Meadows, VillageCooking.StationPrefab)]
		[InlineData(ResourceBook.BlackForest, VillageCooking.StationPrefab)]
		[InlineData(ResourceBook.Swamp, VillageCooking.StationPrefab)]
		[InlineData(ResourceBook.Mountain, VillageCooking.IronStationPrefab)]
		[InlineData(ResourceBook.Plains, VillageCooking.IronStationPrefab)]
		[InlineData(ResourceBook.DeepNorth, VillageCooking.IronStationPrefab)]
		public void IronStationsStartInTheMountains(int biome, string expected)
		{
			Assert.Equal(expected, VillageCooking.StationOf(biome));
		}

		/// <summary>
		/// Checks that the food on the stations is described by what's cooking, done and burnt, leaving out what there's
		/// none of, and as empty when there's nothing on them
		/// </summary>
		/// <param name="cooking">How many pieces are cooking</param>
		/// <param name="done">How many are done</param>
		/// <param name="burnt">How many are burnt</param>
		/// <param name="expected">The description</param>
		[Theory]
		[InlineData(0, 0, 0, "empty")]
		[InlineData(3, 1, 2, "3 cooking, 1 done, 2 burnt")]
		[InlineData(4, 0, 0, "4 cooking")]
		[InlineData(0, 0, 5, "5 burnt")]
		[InlineData(2, 0, 1, "2 cooking, 1 burnt")]
		public void LoadLeavesOutWhatThereIsNoneOf(int cooking, int done, int burnt, string expected)
		{
			Assert.Equal(expected, VillageCooking.DescribeLoad(cooking, done, burnt));
		}

		/// <summary>
		/// Checks that putting values in where SortedPlace says keeps them smallest first, an equal one going after
		/// those already there
		/// </summary>
		[Fact]
		public void StationsGoNearestFirst()
		{
			List<float> sorted = new List<float>();
			foreach (float value in new[] { 9f, 1f, 4f, 4f, 16f, 0f })
			{
				sorted.Insert(VillageCooking.SortedPlace(sorted, value), value);
			}
			Assert.Equal(new List<float> { 0f, 1f, 4f, 4f, 9f, 16f }, sorted);
			Assert.Equal(0, VillageCooking.SortedPlace(new List<float>(), 3f));
			Assert.Equal(3, VillageCooking.SortedPlace(new List<float> { 1f, 2f, 2f, 5f }, 2f));
		}
	}
}
