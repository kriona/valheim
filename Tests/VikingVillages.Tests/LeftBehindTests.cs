using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what vikings moving to a village of an easier biome leave behind, and the biome each item is from
	/// </summary>
	public class LeftBehindTests
	{
		private const int Unknown = -1;

		/// <summary>
		/// Checks that only vikings from a harder biome than the village's leave things behind, and only what's harder
		/// than the village's biome or not known
		/// </summary>
		/// <param name="item">The item's biome</param>
		/// <param name="load">The biome the vikings come from</param>
		/// <param name="village">The village's biome</param>
		/// <param name="expected">Whether they leave it</param>
		[Theory]
		[InlineData(ResourceBook.Swamp, ResourceBook.Swamp, ResourceBook.Meadows, true)]
		[InlineData(ResourceBook.BlackForest, ResourceBook.Swamp, ResourceBook.Meadows, true)]
		[InlineData(ResourceBook.Meadows, ResourceBook.Swamp, ResourceBook.Meadows, false)]
		[InlineData(ResourceBook.Swamp, ResourceBook.Plains, ResourceBook.Swamp, false)]
		[InlineData(Unknown, ResourceBook.Plains, ResourceBook.Swamp, true)]
		[InlineData(Unknown, ResourceBook.Swamp, ResourceBook.Swamp, false)]
		[InlineData(ResourceBook.Plains, ResourceBook.Swamp, ResourceBook.Swamp, false)]
		public void LeavesWhatIsFromHarderBiomes(int item, int load, int village, bool expected)
		{
			Assert.Equal(expected, LeftBehind.Leaves(item, load, village));
		}

		/// <summary>
		/// Makes a book with the quests' own table and a few of the game's recipes and smelts, listed before what they
		/// take
		/// </summary>
		/// <returns>The book</returns>
		private static ResourceBook MakeBook()
		{
			ResourceBook book = new ResourceBook();
			book.AddGathered();
			Craft(book, "SwordIron", "Wood", "Iron", "LeatherScraps");
			Craft(book, "Bronze", "Copper", "Tin");
			Craft(book, "BronzeNails", "Bronze");
			Craft(book, "CapeLinen", "LinenThread");
			Craft(book, "LoopA", "LoopB");
			Craft(book, "LoopB", "LoopA");
			Smelt(book, "Iron", "IronScrap");
			Smelt(book, "Copper", "CopperOre");
			Smelt(book, "Tin", "TinOre");
			book.Add("Coal", new ResourceSource { Kind = SourceKind.Smelt, Station = ResourceBook.Kiln, From = "Wood" });
			book.AddQuests();
			return(book);
		}

		/// <summary>
		/// Adds a recipe taking one of each ingredient to a book
		/// </summary>
		/// <param name="book">The book</param>
		/// <param name="item">What it crafts</param>
		/// <param name="ingredients">What it takes</param>
		private static void Craft(ResourceBook book, string item, params string[] ingredients)
		{
			ResourceSource source = new ResourceSource { Kind = SourceKind.Craft };
			foreach (string ingredient in ingredients)
			{
				source.Ingredients.Add(new KeyValuePair<string, int>(ingredient, 1));
			}
			book.Add(item, source);
		}

		/// <summary>
		/// Adds a smelt burning coal to a book
		/// </summary>
		/// <param name="book">The book</param>
		/// <param name="item">What it makes</param>
		/// <param name="from">What it's smelted from</param>
		private static void Smelt(ResourceBook book, string item, string from)
		{
			book.Add(item, new ResourceSource { Kind = SourceKind.Smelt, Station = ResourceBook.Smelter, From = from, Fuel = "Coal", FuelPer = 1 });
		}

		/// <summary>
		/// Checks that an item is from the easiest biome it can be got in, through what it's crafted and smelted from
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="expected">Its biome, or -1 when the book has no way to get it</param>
		[Theory]
		[InlineData("Wood", ResourceBook.Meadows)]
		[InlineData("Coal", ResourceBook.Meadows)]
		[InlineData("Thistle", ResourceBook.BlackForest)]
		[InlineData("BronzeNails", ResourceBook.BlackForest)]
		[InlineData("Iron", ResourceBook.Swamp)]
		[InlineData("SwordIron", ResourceBook.Swamp)]
		[InlineData("BjornHide", ResourceBook.BlackForest)]
		[InlineData("FlametalOreNew", ResourceBook.AshLands)]
		[InlineData("FaderEmber", ResourceBook.DeepNorth)]
		[InlineData("CapeLinen", Unknown)]
		[InlineData("LoopA", Unknown)]
		[InlineData("NoSuchItem", Unknown)]
		public void KnowsWhichBiomeAnItemIsFrom(string item, int expected)
		{
			Assert.Equal(expected, MakeBook().BiomeOf(item));
		}
	}
}
