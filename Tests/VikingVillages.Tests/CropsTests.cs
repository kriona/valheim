using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the crops villages grow - which ground each grows on, how a bed's rows are laid out, and which crops a
	/// village of each biome grows
	/// </summary>
	public class CropsTests
	{
		/// <summary>
		/// The biomes the game's carrots grow in - the Meadows, the Black Forest, the Plains and the Ashlands
		/// </summary>
		private const Heightmap.Biome CarrotBiomes = Heightmap.Biome.Meadows | Heightmap.Biome.BlackForest | Heightmap.Biome.Plains | Heightmap.Biome.AshLands;

		/// <summary>
		/// Checks that a crop only grows on ground of a biome it grows in, never in the Ashlands' heat or the cold of the
		/// Mountains and the Deep North unless it stands them, the way the game's plants do
		/// </summary>
		[Fact]
		public void CropsGrowWhereTheGameLetsThem()
		{
			Assert.True(Crops.GrowsOn(CarrotBiomes, false, false, Heightmap.Biome.Meadows));
			Assert.True(Crops.GrowsOn(CarrotBiomes, false, false, Heightmap.Biome.Plains));
			Assert.False(Crops.GrowsOn(CarrotBiomes, false, false, Heightmap.Biome.Swamp));
			Assert.False(Crops.GrowsOn(CarrotBiomes, false, false, Heightmap.Biome.AshLands));
			Assert.True(Crops.GrowsOn(CarrotBiomes, true, false, Heightmap.Biome.AshLands));
			Assert.False(Crops.GrowsOn(Heightmap.Biome.Mountain, false, false, Heightmap.Biome.Mountain));
			Assert.True(Crops.GrowsOn(Heightmap.Biome.Mountain, false, true, Heightmap.Biome.Mountain));
			Assert.False(Crops.GrowsOn(CarrotBiomes, false, true, Heightmap.Biome.DeepNorth));
			Assert.True(Crops.GrowsOn(CarrotBiomes, false, false, Heightmap.Biome.AshLands, true));
			Assert.False(Crops.GrowsOn(CarrotBiomes, false, false, Heightmap.Biome.DeepNorth, true));
		}

		/// <summary>
		/// Checks that a bed's rows hold as many plants as fit their spacing apart, centered on the bed's middle
		/// </summary>
		/// <param name="spacing">How far apart the plants stand, in meters</param>
		/// <param name="across">How many fit across the bed</param>
		[Theory]
		[InlineData(0.74f, 8)]
		[InlineData(0.95f, 6)]
		[InlineData(1.35f, 4)]
		public void RowsFitTheirSpacing(float spacing, int across)
		{
			List<KeyValuePair<Vector2, Vector2Int>> spots = Crops.RowSpots(FarmPlots.BedSize, spacing);
			Assert.Equal(across * across, spots.Count);
			Vector2 sum = Vector2.zero;
			foreach (KeyValuePair<Vector2, Vector2Int> spot in spots)
			{
				sum += spot.Key;
				Assert.True(Mathf.Abs(spot.Key.x) <= FarmPlots.BedSize / 2f);
				Assert.True(Mathf.Abs(spot.Key.y) <= FarmPlots.BedSize / 2f);
			}
			Assert.True(sum.magnitude < 0.001f);
			float nearest = float.MaxValue;
			for (int i = 1; i < spots.Count; i++)
			{
				nearest = Mathf.Min(nearest, Vector2.Distance(spots[0].Key, spots[i].Key));
			}
			Assert.True(nearest >= spacing - 0.001f);
		}

		/// <summary>
		/// Checks that onions stand far enough apart for a grown seed onion, the widest thing an onion bed grows, to leave
		/// its neighbors' saplings their room to grow, with the game's numbers - a 0.5m room to grow, saplings 0.18m
		/// across, onions 0.14m and seed onions 0.3m, scaled up to 1.1 times as they grow - six to a bed's row
		/// </summary>
		[Fact]
		public void GrownSeedPlantsLeaveTheirNeighborsRoom()
		{
			float onion = Crops.Widest(0.18f, new List<float> { 0.14f }, 1.1f);
			float seedOnion = Crops.Widest(0.18f, new List<float> { 0.3f }, 1.1f);
			Assert.Equal(0.33f, seedOnion, 3);
			float spacing = Crops.SpacingFor(0.5f, Mathf.Max(onion, seedOnion));
			Assert.True(spacing - seedOnion > 0.5f);
			Assert.Equal(36, Crops.RowSpots(FarmPlots.BedSize, spacing).Count);
			Assert.Equal(0.18f, Crops.Widest(0.18f, new List<float>(), 1.1f), 3);
		}

		/// <summary>
		/// Checks that every crop has a key of its own and a biome from the Black Forest on
		/// </summary>
		[Fact]
		public void EveryCropIsKnownByItsKey()
		{
			Assert.Equal(Crops.All.Length, Crops.All.Select((Crops.Crop crop) => crop.Key).Distinct().Count());
			foreach (Crops.Crop crop in Crops.All)
			{
				Assert.Same(crop, Crops.Find(crop.Key));
				Assert.True(crop.Biome >= ResourceBook.BlackForest);
			}
			Assert.Null(Crops.Find("Raspberry"));
		}

		/// <summary>
		/// Checks that a village grows every crop of its own biome first, then the easier biomes' crops that do it good,
		/// hardest first, and none of the harder biomes'
		/// </summary>
		[Fact]
		public void VillagesGrowTheirOwnCropsFirst()
		{
			List<Crops.Crop> wanted = CropUse.Wanted(ResourceBook.DeepNorth, Crops.All, (Crops.Crop crop) => crop.Key == "Carrot" || crop.Key == "Barley");
			Assert.Equal(new List<string> { "Kale", "Oats", "Poteitr", "Barley", "Carrot" }, wanted.Select((Crops.Crop crop) => crop.Key).ToList());
			List<Crops.Crop> plains = CropUse.Wanted(ResourceBook.Plains, Crops.All, (Crops.Crop crop) => true);
			Assert.Equal(new List<string> { "Barley", "Flax", "Onion", "Turnip", "Carrot" }, plains.Select((Crops.Crop crop) => crop.Key).ToList());
			Assert.Empty(CropUse.Wanted(ResourceBook.Meadows, Crops.All, (Crops.Crop crop) => true));
		}

		/// <summary>
		/// Checks that the crops standing in for a village's own leave out what it grows already and the harder biomes',
		/// hardest first
		/// </summary>
		[Fact]
		public void StandInsAreTheBestLeft()
		{
			List<Crops.Crop> standIns = CropUse.StandIns(ResourceBook.Plains, new List<string> { "Barley", "Flax", "Turnip" });
			Assert.Equal(new List<string> { "Onion", "Carrot" }, standIns.Select((Crops.Crop crop) => crop.Key).ToList());
		}
	}
}
