using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the vines a city grows up its walls (see CityVines) and what it plants and tends its crops with
	/// </summary>
	public class CityVinesTests
	{
		/// <summary>
		/// Checks that the vines' places are read as they were written
		/// </summary>
		[Fact]
		public void KeepsWhereVinesArePlanted()
		{
			List<Vector3> spots = new List<Vector3> { new Vector3(1f, 30f, 2f), new Vector3(-4f, 31f, 7.5f) };
			Assert.Equal(spots, CityVines.Read(CityVines.Write(spots)));
			Assert.Empty(CityVines.Read(CityVines.Write(new List<Vector3>())));
			Assert.Empty(CityVines.Read(null));
		}

		/// <summary>
		/// Checks that a look at a city's fields takes in every vine once, as a vineberry spot
		/// </summary>
		[Fact]
		public void AddsEachVineOnce()
		{
			List<FarmPlots.Spot>[] byQuarter = Enumerable.Range(0, CityFields.Quarters).Select((int quarter) => new List<FarmPlots.Spot>()).ToArray();
			List<Vector3> spots = Enumerable.Range(0, 10).Select((int i) => new Vector3(i * 3f, 30f, 0f)).ToList();
			CityVines.AddTo(byQuarter, spots);
			Assert.Equal(spots, byQuarter.SelectMany((List<FarmPlots.Spot> quarter) => quarter).Select((FarmPlots.Spot spot) => spot.Position).OrderBy((Vector3 spot) => spot.x));
			Assert.All(byQuarter.SelectMany((List<FarmPlots.Spot> quarter) => quarter), (FarmPlots.Spot spot) => Assert.True(spot.Crop == CityVines.Crop && !spot.Seed));
			Assert.True(Crops.Find(CityVines.Crop).Vine);
		}

		/// <summary>
		/// Checks that berries near a vine's spot are the city's at any height, picked on any day, and that nothing else
		/// there is
		/// </summary>
		[Fact]
		public void PicksBerriesOnAnyDay()
		{
			List<Vector3> spots = new List<Vector3> { new Vector3(10f, 30f, 10f) };
			Assert.True(CityVines.Bears(spots, CityFood.Vineberry, new Vector3(12f, 36f, 10f)));
			Assert.False(CityVines.Bears(spots, CityFood.Vineberry, new Vector3(15f, 30f, 10f)));
			Assert.False(CityVines.Bears(spots, "Onion", new Vector3(10f, 30f, 10f)));
			Assert.False(CityVines.Bears(new List<Vector3>(), CityFood.Vineberry, new Vector3(10f, 30f, 10f)));
			for (int ready = 0; ready < CityFields.Quarters; ready++)
			{
				Assert.True(CityFields.HarvestedToday(CityVines.Crop, -1, ready, false));
			}
		}

		/// <summary>
		/// Checks that reinforced grausten is told from the game's other grausten
		/// </summary>
		/// <param name="prefab">The prefab</param>
		/// <param name="expected">Whether it's reinforced grausten</param>
		[Theory]
		[InlineData("Ashlands_Wall_2x2", true)]
		[InlineData("Ashlands_Wall_2x2_cornerL", true)]
		[InlineData("Ashlands_Wall_2x2_edge2_top", true)]
		[InlineData("Piece_grausten_wall_2x2", false)]
		[InlineData("Ashlands_Wall_2x20", false)]
		[InlineData(null, false)]
		public void KnowsReinforcedGrausten(string prefab, bool expected)
		{
			Assert.Equal(expected, ReinforcedGrausten.Is(prefab));
		}

		/// <summary>
		/// Checks that an Ashlands city keeps its farm tools with no farm outside its walls, in a chest with room for them
		/// beside its seeds
		/// </summary>
		[Fact]
		public void AshlandsCitiesKeepFarmTools()
		{
			Dictionary<string, int> held = new Dictionary<string, int> { { VillageLife.ScythePrefab, 2 }, { VillageLife.CultivatorPrefab, 3 } };
			Assert.Equal(new List<string> { VillageLife.ScythePrefab }, CityTools.Short(held, 0, CityKind.Ashlands));
			Assert.Empty(CityTools.Short(held, 0, CityKind.Harbor));
			CityChests.Kept[] chest = CityChests.RoleFrom(CityChests.FarmingChest, CityKind.Ashlands);
			foreach (string tool in new[] { VillageLife.ScythePrefab, VillageLife.CultivatorPrefab })
			{
				Assert.Contains(chest, (CityChests.Kept kept) => kept.Item == tool && kept.Count == CityTools.Wanted(tool, 0, CityKind.Ashlands));
			}
			Assert.Contains(chest, (CityChests.Kept kept) => kept.Item == CityVines.Seeds);
			Assert.Contains(chest, (CityChests.Kept kept) => kept.Item == "OnionSeeds");
		}
	}
}
