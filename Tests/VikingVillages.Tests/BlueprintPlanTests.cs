using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules a village built from blueprints follows - tiers, which designs its farmhouses are built from,
	/// which left-out station upgrades its vikings build, and which fires and floors stand on the ground
	/// </summary>
	public class BlueprintPlanTests
	{
		/// <summary>
		/// Makes a design with a name and tier
		/// </summary>
		/// <param name="name">Its name</param>
		/// <param name="tier">Its tier</param>
		/// <returns>The design</returns>
		private static VillageBlueprints.Design Design(string name, char tier)
		{
			return(new VillageBlueprints.Design { Name = name, Tier = tier });
		}

		/// <summary>
		/// Makes a random pick that's the same each run
		/// </summary>
		/// <param name="seed">The seed</param>
		/// <returns>The pick, from 0 up to but not including the number given</returns>
		private static System.Func<int, int> Seeded(int seed)
		{
			System.Random random = new System.Random(seed);
			return((int count) => random.Next(count));
		}

		/// <summary>
		/// Checks the tiers a village of each size uses and the one it has to have at least one of
		/// </summary>
		/// <param name="houses">How many houses it has</param>
		/// <param name="allowed">The tiers it uses</param>
		/// <param name="required">The tier it has to have, or a space for none</param>
		[Theory]
		[InlineData(1, "A", ' ')]
		[InlineData(3, "A", ' ')]
		[InlineData(4, "AB", 'B')]
		[InlineData(5, "ABC", 'C')]
		[InlineData(8, "ABC", 'C')]
		public void TiersBySize(int houses, string allowed, char required)
		{
			Assert.Equal(allowed, BlueprintPlan.AllowedTiers(houses));
			Assert.Equal((required == ' ') ? '\0' : required, BlueprintPlan.RequiredTier(houses));
		}

		/// <summary>
		/// Checks that a tier is the letter before the number a file name ends with, each after an underscore, in upper
		/// case
		/// </summary>
		/// <param name="file">The file name</param>
		/// <param name="tier">The tier, or a space for none</param>
		[Theory]
		[InlineData("Meadows_House_A_1.blueprint", 'A')]
		[InlineData("Meadows_House_A_2.blueprint", 'A')]
		[InlineData("Meadows_Workbench_c_12", 'C')]
		[InlineData("B_3", 'B')]
		[InlineData("Meadows_House_1A.blueprint", ' ')]
		[InlineData("Template_Meadows_House_A.blueprint", ' ')]
		[InlineData("Meadows_House_AB_1.blueprint", ' ')]
		[InlineData("Meadows_House_A_1b.blueprint", ' ')]
		[InlineData("Meadows_House_A_.blueprint", ' ')]
		[InlineData("Shed.blueprint", ' ')]
		[InlineData("House_2.blueprint", ' ')]
		[InlineData("B", ' ')]
		public void ReadsTheTier(string file, char tier)
		{
			Assert.Equal((tier == ' ') ? '\0' : tier, BlueprintPlan.TierOf(file));
		}

		/// <summary>
		/// Checks that a biome's cookhouse is put up first, in any case, and its other station buildings by name
		/// </summary>
		[Fact]
		public void PutsTheCookhouseFirst()
		{
			Assert.Equal(new List<string> { "Cookhouse", "Forge", "Workbench" }, BlueprintPlan.StationOrder(new[] { "Workbench", "Forge", "Cookhouse" }));
			Assert.Equal(new List<string> { "cookhouse", "Alchemy", "Forge" }, BlueprintPlan.StationOrder(new[] { "Forge", "cookhouse", "Alchemy" }));
			Assert.Equal(new List<string> { "Forge", "Workbench" }, BlueprintPlan.StationOrder(new[] { "Workbench", "Forge" }));
		}

		/// <summary>
		/// Checks that higher ground scores better, and so does even ground over ground standing as high at its lowest
		/// </summary>
		[Fact]
		public void ScoresDryEvenGroundBest()
		{
			Assert.True(BlueprintPlan.GroundScore(31f, 31.5f) > BlueprintPlan.GroundScore(30f, 30.5f));
			Assert.True(BlueprintPlan.GroundScore(31f, 31.2f) > BlueprintPlan.GroundScore(31f, 32.5f));
			Assert.Equal(30f, BlueprintPlan.GroundScore(30f, 30f), 4);
		}

		/// <summary>
		/// Checks that a village with fewer farmhouses than station folders, planned with as many as it has folders, gets
		/// a building from each, its cookhouse first
		/// </summary>
		[Fact]
		public void PlansEveryStationBuilding()
		{
			List<List<VillageBlueprints.Design>> stations = new List<List<VillageBlueprints.Design>>
			{
				new List<VillageBlueprints.Design> { Design("Cookhouse 1A", 'A') },
				new List<VillageBlueprints.Design> { Design("Forge 1A", 'A') },
				new List<VillageBlueprints.Design> { Design("Workbench 1A", 'A') }
			};
			List<VillageBlueprints.Design> houses = new List<VillageBlueprints.Design> { Design("House 1A", 'A') };
			List<VillageBlueprints.Design> plan = BlueprintPlan.Pick(Mathf.Max(2, stations.Count), stations, houses, (int count) => 0);
			Assert.Equal(new[] { "Cookhouse 1A", "Forge 1A", "Workbench 1A" }, plan.Select((VillageBlueprints.Design design) => design.Name));
		}

		/// <summary>
		/// Checks that only station buildings are counted, not houses or the game's own farmhouses
		/// </summary>
		[Fact]
		public void CountsTheStationBuildings()
		{
			VillageBlueprints.Design cookhouse = Design("Cookhouse 1A", 'A');
			cookhouse.Kind = "Cookhouse";
			VillageBlueprints.Design house = Design("House 1A", 'A');
			house.Kind = BlueprintPlan.HousesFolder;
			Assert.Equal(1, BlueprintPlan.StationCount(new List<VillageBlueprints.Design> { cookhouse, house, null }));
			Assert.Equal(0, BlueprintPlan.StationCount(null));
		}

		/// <summary>
		/// Checks that a design's biome and folder are read from its path, and a path not two folders deep isn't
		/// </summary>
		[Fact]
		public void ReadsTheFolders()
		{
			Assert.True(BlueprintPlan.ReadFolders("Meadows/Workbench/Meadows_Workbench_A_1.blueprint", out string biome, out string kind));
			Assert.Equal("Meadows", biome);
			Assert.Equal("Workbench", kind);
			Assert.False(BlueprintPlan.ReadFolders("Meadows/Meadows_House_A_1.blueprint", out _, out _));
			Assert.False(BlueprintPlan.ReadFolders("Meadows/Houses/Old/Meadows_House_A_1.blueprint", out _, out _));
		}

		/// <summary>
		/// Checks that a biome's Bonfire.blueprint, in the biome's own folder, is read as its bonfire, and one in a folder
		/// inside it isn't
		/// </summary>
		[Fact]
		public void ReadsABiomesBonfire()
		{
			Assert.True(BlueprintPlan.ReadFolders("Mountains/Bonfire.blueprint", out string biome, out string kind));
			Assert.Equal("Mountains", biome);
			Assert.True(BlueprintPlan.IsBonfire(kind));
			Assert.True(BlueprintPlan.ReadFolders("Mountains/Houses/Bonfire.blueprint", out _, out string inHouses));
			Assert.False(BlueprintPlan.IsBonfire(inHouses));
			Assert.False(BlueprintPlan.IsBonfire(BlueprintPlan.HousesFolder));
			Assert.False(BlueprintPlan.IsBonfire(null));
		}

		/// <summary>
		/// Checks that a biome's Windmill.blueprint, in the biome's own folder, is read as its windmill, which like its
		/// bonfire is no house or station building, and that another file there is in no folder
		/// </summary>
		[Fact]
		public void ReadsABiomesWindmill()
		{
			Assert.True(BlueprintPlan.ReadFolders("Plains/Windmill.blueprint", out string biome, out string kind));
			Assert.Equal("Plains", biome);
			Assert.True(BlueprintPlan.IsWindmill(kind));
			Assert.False(BlueprintPlan.IsBonfire(kind));
			Assert.True(BlueprintPlan.InBiomeFolder(kind));
			Assert.True(BlueprintPlan.InBiomeFolder(BlueprintPlan.BonfireKind));
			Assert.False(BlueprintPlan.InBiomeFolder(BlueprintPlan.CookhouseFolder));
			Assert.False(BlueprintPlan.ReadFolders("Plains/Barn.blueprint", out _, out _));
		}

		/// <summary>
		/// Checks that a bonfire gets as much open ground as its design reaches, at least a bonfire's own room and no more
		/// than the ground can be leveled for it
		/// </summary>
		/// <param name="halfX">How far its design reaches across</param>
		/// <param name="halfZ">How far its design reaches along</param>
		/// <param name="expected">The room it needs</param>
		[Theory]
		[InlineData(0f, 0f, 2.5f)]
		[InlineData(3f, 2f, 3f)]
		[InlineData(2f, 3.2f, 3.2f)]
		[InlineData(3.51f, 3.51f, 3.5f)]
		public void GivesABonfireRoomForItsDesign(float halfX, float halfZ, float expected)
		{
			Assert.Equal(expected, BlueprintPlan.BonfireRoom(new Vector2(halfX, halfZ), 2.5f, 3.5f), 4);
		}

		/// <summary>
		/// Checks that a biome's folder matches its game name in any case, with or without spaces between its words and
		/// an s on the end
		/// </summary>
		[Fact]
		public void MatchesBiomeFolders()
		{
			Assert.True(BlueprintPlan.FolderIsBiome("Meadows", "Meadows"));
			Assert.True(BlueprintPlan.FolderIsBiome("blackforest", "BlackForest"));
			Assert.True(BlueprintPlan.FolderIsBiome("Black Forest", "BlackForest"));
			Assert.True(BlueprintPlan.FolderIsBiome("Deep North", "DeepNorth"));
			Assert.True(BlueprintPlan.FolderIsBiome("Mountains", "Mountain"));
			Assert.True(BlueprintPlan.FolderIsBiome("Ashland", "AshLands"));
			Assert.False(BlueprintPlan.FolderIsBiome("Swamp", "Meadows"));
		}

		/// <summary>
		/// Checks that a small village builds one station building and houses of tier A only, the station building first
		/// </summary>
		[Fact]
		public void SmallVillageUsesTierA()
		{
			List<List<VillageBlueprints.Design>> stations = new List<List<VillageBlueprints.Design>> { new List<VillageBlueprints.Design> { Design("Workbench 1A", 'A'), Design("Workbench 1B", 'B') } };
			List<VillageBlueprints.Design> houses = new List<VillageBlueprints.Design> { Design("House 1A", 'A'), Design("House 2A", 'A'), Design("House 1B", 'B'), Design("House 1C", 'C') };
			for (int seed = 0; seed < 50; seed++)
			{
				List<VillageBlueprints.Design> plan = BlueprintPlan.Pick(3, stations, houses, Seeded(seed));
				Assert.Equal(3, plan.Count);
				Assert.Equal("Workbench 1A", plan[0].Name);
				Assert.All(plan, (VillageBlueprints.Design design) => Assert.Equal('A', design.Tier));
				Assert.NotEqual(plan[1], plan[2]);
			}
		}

		/// <summary>
		/// Checks that a village of 4 has at least one tier B building and none of tier C, and one of 5 at least one of
		/// tier C
		/// </summary>
		/// <param name="size">How many houses the village has</param>
		/// <param name="required">The tier it has to have</param>
		/// <param name="allowed">The tiers it can use</param>
		[Theory]
		[InlineData(4, 'B', "AB")]
		[InlineData(5, 'C', "ABC")]
		[InlineData(7, 'C', "ABC")]
		public void BiggerVillageHasItsTier(int size, char required, string allowed)
		{
			List<List<VillageBlueprints.Design>> stations = new List<List<VillageBlueprints.Design>> { new List<VillageBlueprints.Design> { Design("Workbench 1A", 'A'), Design("Workbench 1B", 'B'), Design("Workbench 1C", 'C') } };
			List<VillageBlueprints.Design> houses = new List<VillageBlueprints.Design> { Design("House 1A", 'A'), Design("House 2A", 'A'), Design("House 1B", 'B'), Design("House 1C", 'C') };
			for (int seed = 0; seed < 100; seed++)
			{
				List<VillageBlueprints.Design> plan = BlueprintPlan.Pick(size, stations, houses, Seeded(seed));
				Assert.Equal(size, plan.Count);
				Assert.StartsWith("Workbench", plan[0].Name);
				Assert.Contains(plan, (VillageBlueprints.Design design) => design.Tier == required);
				Assert.All(plan, (VillageBlueprints.Design design) => Assert.Contains(design.Tier, allowed));
			}
		}

		/// <summary>
		/// Checks that houses don't repeat until every allowed house has been used, then come round again
		/// </summary>
		[Fact]
		public void HousesRepeatOnlyOnceAllAreUsed()
		{
			List<VillageBlueprints.Design> houses = new List<VillageBlueprints.Design> { Design("House 1A", 'A'), Design("House 2A", 'A'), Design("House 3A", 'A') };
			for (int seed = 0; seed < 50; seed++)
			{
				List<VillageBlueprints.Design> plan = BlueprintPlan.Pick(3, new List<List<VillageBlueprints.Design>>(), houses, Seeded(seed));
				Assert.Equal(3, new HashSet<VillageBlueprints.Design>(plan).Count);
			}
			List<VillageBlueprints.Design> two = new List<VillageBlueprints.Design> { Design("House 1A", 'A'), Design("House 2A", 'A') };
			List<VillageBlueprints.Design> longer = BlueprintPlan.Pick(3, new List<List<VillageBlueprints.Design>>(), two, Seeded(1));
			Assert.Equal(2, new HashSet<VillageBlueprints.Design>(longer.GetRange(0, 2)).Count);
			Assert.NotNull(longer[2]);
		}

		/// <summary>
		/// Checks that with no house of an allowed tier the rest are the game's own farmhouses, and a station folder with
		/// none of an allowed tier still gives one of its designs
		/// </summary>
		[Fact]
		public void FallsBackWhenNoTierFits()
		{
			List<List<VillageBlueprints.Design>> stations = new List<List<VillageBlueprints.Design>> { new List<VillageBlueprints.Design> { Design("Forge 1C", 'C') } };
			List<VillageBlueprints.Design> houses = new List<VillageBlueprints.Design> { Design("House 1C", 'C') };
			List<VillageBlueprints.Design> plan = BlueprintPlan.Pick(2, stations, houses, Seeded(3));
			Assert.Equal("Forge 1C", plan[0].Name);
			Assert.Null(plan[1]);
		}

		/// <summary>
		/// Checks that a village with fewer houses than station folders builds only as many station buildings as it has
		/// houses
		/// </summary>
		[Fact]
		public void FewerHousesThanStations()
		{
			List<List<VillageBlueprints.Design>> stations = new List<List<VillageBlueprints.Design>> { new List<VillageBlueprints.Design> { Design("Forge 1A", 'A') }, new List<VillageBlueprints.Design> { Design("Workbench 1A", 'A') } };
			List<VillageBlueprints.Design> plan = BlueprintPlan.Pick(1, stations, new List<VillageBlueprints.Design>(), Seeded(0));
			Assert.Single(plan);
			Assert.Equal("Forge 1A", plan[0].Name);
		}

		/// <summary>
		/// Checks that a station short of its level gets its own upgrades left out built in their order, each prefab
		/// once, and none past the level
		/// </summary>
		[Fact]
		public void BuildsLeftOutUpgradesUpToTheLevel()
		{
			string[] order = { "piece_workbench_ext1", "piece_workbench_ext2" };
			List<string> leftOut = new List<string> { "piece_workbench_ext2", "piece_workbench_ext1" };
			Assert.Equal(new List<int> { 1 }, BlueprintPlan.UpgradesToBuild(new HashSet<string>(), leftOut, order, 2));
			Assert.Equal(new List<int> { 1, 0 }, BlueprintPlan.UpgradesToBuild(new HashSet<string>(), leftOut, order, 3));
			Assert.Empty(BlueprintPlan.UpgradesToBuild(new HashSet<string> { "piece_workbench_ext2" }, new List<string> { "piece_workbench_ext1" }, order, 2));
			Assert.Equal(new List<int> { 0 }, BlueprintPlan.UpgradesToBuild(new HashSet<string> { "piece_workbench_ext1" }, new List<string> { "piece_workbench_ext1", "piece_workbench_ext2" }, order, 3).ConvertAll((int index) => index - 1));
		}

		/// <summary>
		/// Checks that a station's upgrades from a biome before the village's are always built, like the adze in a
		/// Mountains workbench, and those from its own biome or later, or not known, only when their roll comes in under
		/// the chance
		/// </summary>
		[Fact]
		public void BuildsThePreviousBiomesUpgrades()
		{
			List<string> workbench = new List<string> { "piece_workbench_ext1", "piece_workbench_ext2", "piece_workbench_ext3", "piece_workbench_ext4" };
			Assert.Equal(new[] { true, true, true, false }, BlueprintPlan.BuiltUpgrades(workbench, ResourceBook.Mountain, () => 0.99f));
			Assert.Equal(new[] { true, true, true, true }, BlueprintPlan.BuiltUpgrades(workbench, ResourceBook.Plains, () => 0.99f));
			Assert.Equal(new[] { false, false, false, false }, BlueprintPlan.BuiltUpgrades(workbench, ResourceBook.Meadows, () => 0.99f));
			Assert.Equal(new[] { true, true, true, true }, BlueprintPlan.BuiltUpgrades(workbench, ResourceBook.Meadows, () => 0f));
			List<string> forge = new List<string> { "forge_ext1", "forge_ext2", "forge_ext3", "forge_ext4", "forge_ext5", "forge_ext6", "forge_ext9" };
			Assert.Equal(new[] { false, true, false, false, true, false, false }, BlueprintPlan.BuiltUpgrades(forge, ResourceBook.Swamp, () => 0.99f));
			Assert.Equal(new[] { true, true, true, true, true, true, false }, BlueprintPlan.BuiltUpgrades(forge, ResourceBook.Mountain, () => 0.99f));
		}

		/// <summary>
		/// Checks that a design's Wood Dragon Adornments are built as the dragon, the raven or the wolf by an even share
		/// of the roll, a roll of 1 included
		/// </summary>
		[Fact]
		public void PicksAnAdornmentByTheRoll()
		{
			Assert.Equal("wood_dragon1", BlueprintPlan.PickAdornment(0f));
			Assert.Equal("wood_dragon1", BlueprintPlan.PickAdornment(0.33f));
			Assert.Equal("darkwood_raven", BlueprintPlan.PickAdornment(0.34f));
			Assert.Equal("darkwood_raven", BlueprintPlan.PickAdornment(0.66f));
			Assert.Equal("darkwood_wolf", BlueprintPlan.PickAdornment(0.67f));
			Assert.Equal("darkwood_wolf", BlueprintPlan.PickAdornment(1f));
		}

		/// <summary>
		/// Reads one of the village designs from the DLL, stood the way it's built (see VillageBlueprints.StandOnBlockFloor
		/// and VillageBlueprints.StandRaised)
		/// </summary>
		/// <param name="name">Its file name, without the extension</param>
		/// <returns>The design</returns>
		private static VillageBlueprints.Design VillageDesign(string name)
		{
			foreach (string resource in VillageBlueprints.ResourceNames(VillageBlueprints.VillagesFolder))
			{
				if (resource.Replace('\\', '/').EndsWith("/" + name + ".blueprint"))
				{
					VillageBlueprints.Design design = VillageBlueprints.Parse(resource, VillageBlueprints.ReadResource(resource));
					VillageBlueprints.StandOnBlockFloor(design);
					VillageBlueprints.StandRaised(design);
					return(design);
				}
			}
			throw new System.Exception("No village design " + name);
		}

		/// <summary>
		/// Checks that the Swamp's designs on stilts are raised, standing on their lowest piece, and that the Meadows'
		/// designs, beams reaching below their floors and all, stand on their floors
		/// </summary>
		[Theory]
		[InlineData("Swamp_House_A_1", true)]
		[InlineData("Swamp_House_C_1", true)]
		[InlineData("Swamp_Workbench_B_1", true)]
		[InlineData("Swamp_Forge_A_1", true)]
		[InlineData("Swamp_Cookhouse_A_1", false)]
		[InlineData("Meadows_House_A_1", false)]
		[InlineData("Meadows_House_B_1", false)]
		[InlineData("Meadows_Workbench_C_1", false)]
		[InlineData("Black_Forest_Forge_B_1", false)]
		public void StandsRaisedDesignsOnTheirLowestPiece(string name, bool raised)
		{
			VillageBlueprints.Design design = VillageDesign(name);
			Assert.Equal(raised, design.Raised);
			Assert.True(!raised || design.Lift >= 2f, name + " stands " + design.Lift + "m up");
			float lowestPiece = design.Parts.Min((VillageBlueprints.Part part) => part.Position.y);
			float lowestFloor = design.Parts.Where((VillageBlueprints.Part part) => BlueprintPlan.IsFloor(part.Prefab)).Min((VillageBlueprints.Part part) => part.Position.y);
			Assert.Equal(0f, (raised ? lowestPiece : lowestFloor), 3);
		}

		/// <summary>
		/// Checks that the Plains designs, on stone floors with steps up to the door, stand with their floors' undersides
		/// and their steps on the ground, with no ground dug under their floors, while the Mountains' wood floors stand
		/// with the ground at their top and dug under them
		/// </summary>
		[Theory]
		[InlineData("Plains_House_A_1", 0f, 0f)]
		[InlineData("Plains_Cookhouse_A_1", 0f, 0f)]
		[InlineData("Plains_Forge_A_1", 0f, 0f)]
		[InlineData("Plains_Workbench_A_1", 0f, 0f)]
		[InlineData("Mountains_House_A_1", -0.5f, 0.5f)]
		public void StandsStoneFloorsOnTheGround(string name, float lowestPiece, float gap)
		{
			VillageBlueprints.Design design = VillageDesign(name);
			Assert.False(design.Raised);
			Assert.Equal(lowestPiece, design.Parts.Min((VillageBlueprints.Part part) => part.Position.y), 3);
			Assert.Equal(gap, design.Gap, 3);
		}

		/// <summary>
		/// Checks that the ground meets a stone floor just up its underside, and any other floor at its top
		/// </summary>
		[Fact]
		public void GroundMeetsAStoneFloorsFoot()
		{
			Assert.Equal(30.1f, VillagePaths.FloorLevel("stone_floor_2x2", 30f, 31f), 3);
			Assert.Equal(31f, VillagePaths.FloorLevel("wood_floor", 30.5f, 31f), 3);
			Assert.Equal(0.5f, BlueprintPlan.BlockFloorDepth("stone_floor_2x2"), 3);
			Assert.Equal(0f, BlueprintPlan.BlockFloorDepth("wood_floor_1x1"), 3);
		}

		/// <summary>
		/// Checks that a design on its floors takes ground rising and falling up to MaxUnevenness, and a raised one ground
		/// that needs up to MaxRaisedMove of raising or lowering to keep between its stilts' feet and its floor
		/// </summary>
		[Fact]
		public void FitsRaisedDesignsToRougherGround()
		{
			Assert.True(BlueprintPlan.GroundFits(9f, 11f, false));
			Assert.False(BlueprintPlan.GroundFits(8f, 11f, false));
			Assert.True(BlueprintPlan.GroundFits(10f, 11f, true));
			Assert.True(BlueprintPlan.GroundFits(5f, 12.5f, true));
			Assert.False(BlueprintPlan.GroundFits(5f, 12.6f, true));
		}

		/// <summary>
		/// Checks that a design on its floors in the Mountains takes ground rising and falling up to MountainsUnevenness,
		/// and in any other biome only up to MaxUnevenness
		/// </summary>
		[Fact]
		public void FitsMountainsDesignsToRougherGround()
		{
			float mountains = BlueprintPlan.Unevenness(ResourceBook.Mountain);
			Assert.Equal(BlueprintPlan.MountainsUnevenness, mountains);
			Assert.Equal(BlueprintPlan.MaxUnevenness, BlueprintPlan.Unevenness(ResourceBook.Meadows));
			Assert.Equal(BlueprintPlan.MaxUnevenness, BlueprintPlan.Unevenness(ResourceBook.Plains));
			Assert.True(BlueprintPlan.GroundFits(7f, 11f, false, mountains));
			Assert.False(BlueprintPlan.GroundFits(6.9f, 11f, false, mountains));
			Assert.False(BlueprintPlan.GroundFits(7f, 11f, false, BlueprintPlan.Unevenness(ResourceBook.Meadows)));
		}

		/// <summary>
		/// Checks that the ground under a raised design moves nowhere while it rises and falls no more than the band
		/// between its stilts' feet and RaisedClearance under its floor, and past that as much at its lowest as at its
		/// highest
		/// </summary>
		[Theory]
		[InlineData(10f, 10f, 0f)]
		[InlineData(10f, 11.5f, 0f)]
		[InlineData(10f, 12.5f, 0.5f)]
		[InlineData(10f, 17.5f, 3f)]
		public void MovesTheGroundUnderARaisedDesignAsLittleAsItCan(float low, float high, float move)
		{
			Assert.Equal(move, BlueprintPlan.RaisedMove(low, high), 4);
		}

		/// <summary>
		/// Checks that a raised design stands its stilts' feet on the lowest ground when the highest stays under its
		/// floor, and otherwise halfway, so the ground moves as far up at its lowest as down at its highest - for a design
		/// whose stilts stand on its base and one whose stilts' feet are a meter above it
		/// </summary>
		[Theory]
		[InlineData(10f, 10f, 2f, 10f)]
		[InlineData(10f, 11.5f, 2f, 10f)]
		[InlineData(10f, 12.5f, 2f, 10.5f)]
		[InlineData(10f, 11f, 3f, 9f)]
		[InlineData(10f, 12.5f, 3f, 9.5f)]
		public void StandsRaisedDesignsOnTheirStilts(float low, float high, float lift, float expected)
		{
			float stood = BlueprintPlan.RaisedBase(low, high, lift);
			Assert.Equal(expected, stood, 4);
			float floor = stood + lift;
			float move = BlueprintPlan.RaisedMove(low, high);
			Assert.Equal(move, Mathf.Max(0f, floor - BlueprintPlan.StiltDepth - low), 4);
			Assert.Equal(move, Mathf.Max(0f, high - (floor - BlueprintPlan.RaisedClearance)), 4);
		}

		/// <summary>
		/// Checks that a raised design stands on the ground instead only where the ground under it is dry, even enough for
		/// a design on its floors and no lower than the farm's rooms
		/// </summary>
		[Fact]
		public void StandsRaisedDesignsOnDryEvenGround()
		{
			Assert.True(BlueprintPlan.StandsOnGround(31f, 33f, 32f, 31f, 30f));
			Assert.False(BlueprintPlan.StandsOnGround(31f, 33.1f, 32f, 31f, 30f));
			Assert.False(BlueprintPlan.StandsOnGround(30.4f, 31f, 30.8f, float.MinValue, 30f));
			Assert.True(BlueprintPlan.StandsOnGround(30.5f, 31f, 30.8f, float.MinValue, 30f));
			Assert.False(BlueprintPlan.StandsOnGround(31f, 31.5f, 31.2f, 31.5f, 30f));
		}

		/// <summary>
		/// Checks that a raised design standing on the ground keeps the pieces from just under its lowest floor up, and
		/// the fires and standing torches below that
		/// </summary>
		[Fact]
		public void KeepsThePiecesAboveTheGround()
		{
			Assert.True(BlueprintPlan.KeptOnGround(2f, 2f, false));
			Assert.True(BlueprintPlan.KeptOnGround(1.5f, 2f, false));
			Assert.False(BlueprintPlan.KeptOnGround(1f, 2f, false));
			Assert.False(BlueprintPlan.KeptOnGround(0f, 2f, false));
			Assert.True(BlueprintPlan.KeptOnGround(0.65f, 2f, true));
		}

		/// <summary>
		/// Checks that the Swamp's designs on stilts stand on the ground with their lowest floor at their base, no longer
		/// raised, leaving out their stilts and ladders and keeping their torch by the ladders and the rest of their pieces
		/// </summary>
		[Theory]
		[InlineData("Swamp_House_A_1")]
		[InlineData("Swamp_House_C_1")]
		[InlineData("Swamp_Forge_B_1")]
		public void StandsSwampDesignsOnTheGround(string name)
		{
			VillageBlueprints.Design design = VillageDesign(name);
			VillageBlueprints.Design grounded = BlueprintGround.Grounded(design);
			Assert.False(grounded.Raised);
			Assert.Equal(0f, grounded.Parts.Where((VillageBlueprints.Part part) => BlueprintPlan.IsFloor(part.Prefab)).Min((VillageBlueprints.Part part) => part.Position.y), 3);
			Assert.DoesNotContain(grounded.Parts, (VillageBlueprints.Part part) => part.Prefab == "wood_stepladder" || (part.Position.y < -BlueprintPlan.GroundFloorReach && !VillageLighting.IsStandingTorch(part.Prefab)));
			Assert.Contains(grounded.Parts, (VillageBlueprints.Part part) => part.Prefab == "piece_groundtorch_wood");
			Assert.Equal(design.Parts.Count((VillageBlueprints.Part part) => part.Position.y >= design.Lift - BlueprintPlan.GroundFloorReach || VillageLighting.IsStandingTorch(part.Prefab)), grounded.Parts.Count);
			Assert.Same(grounded, BlueprintGround.Grounded(design));
		}

		/// <summary>
		/// Checks that a design on its floors stands no lower than the farm's rooms, and a raised one anywhere its floor
		/// stays RaisedWaterClearance above the water
		/// </summary>
		[Fact]
		public void StandsRaisedDesignsInTheWater()
		{
			Assert.True(BlueprintPlan.HighEnough(31f, 31f, 30f, false, 0f));
			Assert.False(BlueprintPlan.HighEnough(30.5f, 31f, 30f, false, 0f));
			Assert.True(BlueprintPlan.HighEnough(29f, 31f, 30f, true, 2f));
			Assert.False(BlueprintPlan.HighEnough(28.9f, 31f, 30f, true, 2f));
			Assert.True(BlueprintPlan.HighEnough(28f, 31f, 30f, true, 3f));
		}

		/// <summary>
		/// Checks that only a Meadows village builds the game's farmhouses
		/// </summary>
		[Fact]
		public void BuildsGameFarmhousesOnlyInTheMeadows()
		{
			Assert.True(BlueprintPlan.BuildsGameFarmhouses(0));
			Assert.False(BlueprintPlan.BuildsGameFarmhouses(1));
			Assert.False(BlueprintPlan.BuildsGameFarmhouses(2));
			Assert.False(BlueprintPlan.BuildsGameFarmhouses(7));
		}

		/// <summary>
		/// Checks that a design is raised only when its lowest floor stands more than RaisedHeight above its lowest piece
		/// with a ladder or stair up to it
		/// </summary>
		[Fact]
		public void FindsRaisedDesigns()
		{
			Assert.True(BlueprintPlan.IsRaised(2f, 0f, 0f));
			Assert.False(BlueprintPlan.IsRaised(1f, 0f, 0f));
			Assert.False(BlueprintPlan.IsRaised(0f, 0f, 0f));
			Assert.False(BlueprintPlan.IsRaised(2f, 0f, float.MaxValue));
			Assert.False(BlueprintPlan.IsRaised(2f, 0f, 3f));
		}

		/// <summary>
		/// Checks that ladders and stairs are told from other pieces
		/// </summary>
		/// <param name="prefab">The piece</param>
		/// <param name="climb">Whether it's a ladder or stair</param>
		[Theory]
		[InlineData("wood_stepladder", true)]
		[InlineData("wood_stair", true)]
		[InlineData("wood_beam_67", false)]
		[InlineData("wood_floor", false)]
		public void KnowsLaddersAndStairs(string prefab, bool climb)
		{
			Assert.Equal(climb, BlueprintPlan.IsClimb(prefab));
		}

		/// <summary>
		/// Checks that a design keeps room under its floors only when its lowest piece, like a stair set into the ground,
		/// stands from MinGroundGap to MaxGroundGap under them - not for a fire pit set into the floor or a beam reaching
		/// down
		/// </summary>
		[Fact]
		public void KeepsRoomUnderFloorsByAStairSetIntoTheGround()
		{
			Assert.Equal(0.5f, BlueprintPlan.GroundGap(0.5f, 0f), 3);
			Assert.Equal(0.46f, BlueprintPlan.GroundGap(0.46f, 0f), 3);
			Assert.Equal(0f, BlueprintPlan.GroundGap(0.03f, 0f), 3);
			Assert.Equal(0f, BlueprintPlan.GroundGap(1f, 0f), 3);
			Assert.Equal(0f, BlueprintPlan.GroundGap(2f, 0f), 3);
		}

		/// <summary>
		/// Checks that a second copy of an upgrade left out isn't built, since the game counts each upgrade once
		/// </summary>
		[Fact]
		public void CountsEachUpgradeOnce()
		{
			string[] order = { "forge_ext1", "forge_ext2", "forge_ext3" };
			List<string> leftOut = new List<string> { "forge_ext1", "forge_ext1", "forge_ext2" };
			Assert.Equal(new List<int> { 0, 2 }, BlueprintPlan.UpgradesToBuild(new HashSet<string>(), leftOut, order, 4));
		}

		/// <summary>
		/// Checks that a fire over a floor and near its height is on it, and one beside it, below it or well above it
		/// isn't, with the floor turned
		/// </summary>
		[Fact]
		public void TellsAFireOnAFloor()
		{
			List<VillageBlueprints.Part> floors = new List<VillageBlueprints.Part>
			{
				new VillageBlueprints.Part { Prefab = "wood_floor", Position = new Vector3(0f, 0f, 0f), Rotation = new Quaternion(0f, 0.3826834f, 0f, 0.9238795f) },
				new VillageBlueprints.Part { Prefab = "wood_floor_1x1", Position = new Vector3(10f, 0f, 0f), Rotation = Quaternion.identity }
			};
			Assert.True(BlueprintPlan.OnFloor(new Vector3(0.5f, 0.1f, 0.5f), floors));
			Assert.True(BlueprintPlan.OnFloor(new Vector3(1.3f, 0f, 0f), floors));
			Assert.False(BlueprintPlan.OnFloor(new Vector3(1.0f, 0f, 1.0f), floors));
			Assert.False(BlueprintPlan.OnFloor(new Vector3(0f, 2f, 0f), floors));
			Assert.False(BlueprintPlan.OnFloor(new Vector3(0f, -1f, 0f), floors));
			Assert.True(BlueprintPlan.OnFloor(new Vector3(10.5f, 0f, 0f), floors));
			Assert.False(BlueprintPlan.OnFloor(new Vector3(10.7f, 0f, 0f), floors));
		}

		/// <summary>
		/// Checks that a cookhouse's fire set on ground leveled with its floor's top is neither buried, which would put it
		/// out, nor too far under the cauldron over it to hold it up
		/// </summary>
		/// <param name="name">The cookhouse's design</param>
		[Theory]
		[InlineData("Black_Forest_Cookhouse_A_1")]
		[InlineData("Black_Forest_Cookhouse_A_2")]
		[InlineData("Black_Forest_Cookhouse_A_3")]
		[InlineData("Black_Forest_Cookhouse_A_4")]
		[InlineData("Swamp_Cookhouse_A_1")]
		public void GroundFireHoldsUpItsCauldron(string name)
		{
			// From the game's prefabs, in meters: how far a wood floor's top is over its spot, how far a campfire's
			// collider reaches over its spot, and how far under a cauldron's spot the game finds what holds it up
			const float floorTop = 0.097f;
			const float fireTop = 0.2f;
			const float cauldronReach = 0.056f;
			VillageBlueprints.Design design = VillageDesign(name);
			Vector3 cauldron = design.Parts.Single((VillageBlueprints.Part part) => part.Prefab == "piece_cauldron").Position;
			Vector3 built = design.Parts.Where((VillageBlueprints.Part part) => part.Prefab == "fire_pit").OrderBy((VillageBlueprints.Part part) => Vector3.Distance(part.Position, cauldron)).First().Position;
			float floor = design.Parts.Where((VillageBlueprints.Part part) => BlueprintPlan.IsFloor(part.Prefab)).OrderBy((VillageBlueprints.Part part) => Vector3.Distance(part.Position, built)).First().Position.y;
			float ground = floor + floorTop;
			float fire = BlueprintPlan.FireHeight(ground);
			Assert.True(fire < ground && ground < fire + fireTop, name + "'s fire stands at " + fire + " in ground at " + ground);
			Assert.True(fire + fireTop >= cauldron.y - cauldronReach, name + "'s fire stands at " + fire + " under a cauldron at " + cauldron.y);
		}

		/// <summary>
		/// Checks that the floors within half a meter of the lowest count as on the ground, and higher ones don't
		/// </summary>
		[Fact]
		public void PicksTheGroundFloors()
		{
			Assert.Equal(new List<int> { 0, 1, 3 }, BlueprintPlan.GroundFloors(new List<float> { 10f, 10.4f, 12f, 10f }));
			Assert.Empty(BlueprintPlan.GroundFloors(new List<float>()));
		}

		/// <summary>
		/// Makes a design with a name and tier that takes up some ground
		/// </summary>
		/// <param name="name">Its name</param>
		/// <param name="tier">Its tier</param>
		/// <param name="halfX">Half its size across</param>
		/// <param name="halfZ">Half its size deep</param>
		/// <returns>The design</returns>
		private static VillageBlueprints.Design Sized(string name, char tier, float halfX, float halfZ)
		{
			VillageBlueprints.Design design = Design(name, tier);
			design.Half = new Vector2(halfX, halfZ);
			return(design);
		}

		/// <summary>
		/// Checks that a station building that found no room tries the other designs of its own station folder first,
		/// smallest first, then the tier A houses, smallest first - never the design that failed or another station
		/// folder's
		/// </summary>
		[Fact]
		public void StationBuildingTriesItsFolderFirst()
		{
			VillageBlueprints.Design workbenchA = Sized("Workbench 1A", 'A', 7f, 5f);
			VillageBlueprints.Design workbenchB = Sized("Workbench 1B", 'B', 10f, 9f);
			VillageBlueprints.Design workbenchC = Sized("Workbench 1C", 'C', 9f, 7f);
			VillageBlueprints.Design forge = Sized("Forge 1A", 'A', 4f, 4f);
			VillageBlueprints.Design houseA = Sized("House 1A", 'A', 8f, 8f);
			VillageBlueprints.Design houseB = Sized("House 1B", 'B', 3f, 3f);
			VillageBlueprints.Design house2A = Sized("House 2A", 'A', 7f, 5f);
			List<List<VillageBlueprints.Design>> stationFolders = new List<List<VillageBlueprints.Design>> { new List<VillageBlueprints.Design> { forge }, new List<VillageBlueprints.Design> { workbenchC, workbenchB, workbenchA } };
			List<VillageBlueprints.Design> houses = new List<VillageBlueprints.Design> { houseA, houseB, house2A };
			List<VillageBlueprints.Design> order = BlueprintPlan.Fallbacks(workbenchC, stationFolders, houses);
			Assert.Equal(new List<VillageBlueprints.Design> { workbenchA, workbenchB, house2A, houseA }, order);
		}

		/// <summary>
		/// Checks that a house that found no room, or a farmhouse with no design, tries only the tier A houses, smallest
		/// first, leaving out a tier A house that failed itself
		/// </summary>
		[Fact]
		public void HouseTriesTierAHouses()
		{
			VillageBlueprints.Design workbench = Sized("Workbench 1A", 'A', 2f, 2f);
			VillageBlueprints.Design houseA = Sized("House 1A", 'A', 8f, 8f);
			VillageBlueprints.Design houseC = Sized("House 1C", 'C', 7f, 9f);
			VillageBlueprints.Design house2A = Sized("House 2A", 'A', 7f, 5f);
			List<List<VillageBlueprints.Design>> stationFolders = new List<List<VillageBlueprints.Design>> { new List<VillageBlueprints.Design> { workbench } };
			List<VillageBlueprints.Design> houses = new List<VillageBlueprints.Design> { houseA, houseC, house2A };
			Assert.Equal(new List<VillageBlueprints.Design> { house2A, houseA }, BlueprintPlan.Fallbacks(houseC, stationFolders, houses));
			Assert.Equal(new List<VillageBlueprints.Design> { house2A }, BlueprintPlan.Fallbacks(houseA, stationFolders, houses));
			Assert.Equal(new List<VillageBlueprints.Design> { house2A, houseA }, BlueprintPlan.Fallbacks(null, stationFolders, houses));
		}

		/// <summary>
		/// Checks that every station building is required and a house isn't, and that a required building on ground that
		/// doesn't fit it stands at the ground's average height, or out of the water and no lower than the farm's rooms
		/// when that's higher, with the ground moving as far as its farthest point from the floor
		/// </summary>
		[Fact]
		public void RaisesTheGroundToARequiredBuildingsFloor()
		{
			Assert.True(BlueprintPlan.IsRequired("Cookhouse"));
			Assert.True(BlueprintPlan.IsRequired("Workbench"));
			Assert.True(BlueprintPlan.IsRequired("Forge"));
			Assert.False(BlueprintPlan.IsRequired(BlueprintPlan.HousesFolder));
			Assert.False(BlueprintPlan.IsRequired(null));
			Assert.Equal(34f, BlueprintPlan.RequiredFloor(34f, 31f, 30f), 3);
			Assert.Equal(30f + BlueprintPlan.DryClearance, BlueprintPlan.RequiredFloor(28.5f, 0f, 30f), 3);
			Assert.Equal(31f, BlueprintPlan.RequiredFloor(28.5f, 31f, 30f), 3);
			// A flat Swamp floor 1.5 meters under the water is raised 2 meters, to half a meter above it
			float floor = BlueprintPlan.RequiredFloor(28.5f, 0f, 30f);
			Assert.Equal(2f, BlueprintPlan.GroundMove(28.5f, 28.5f, floor), 3);
			Assert.Equal(3f, BlueprintPlan.GroundMove(30f, 36f, 33f), 3);
		}

		/// <summary>
		/// Checks that a required raised building on ground that doesn't fit it stands where the ground moves least, or
		/// with its floor RaisedWaterClearance above the water at 30 when that's higher, and that the ground moves only as
		/// far as keeps it between its stilts' feet and its floor
		/// </summary>
		/// <param name="low">The lowest ground under it</param>
		/// <param name="high">The highest ground under it</param>
		/// <param name="lift">How far its lowest floor stands above its base</param>
		/// <param name="floor">The height its lowest floor stands at</param>
		/// <param name="move">How far the ground moves</param>
		[Theory]
		[InlineData(27f, 27f, 2f, 31f, 2f)]
		[InlineData(27f, 27f, 3f, 31f, 2f)]
		[InlineData(21f, 21f, 2f, 31f, 8f)]
		[InlineData(25f, 32f, 2f, 31f, 4f)]
		[InlineData(32f, 41.5f, 2f, 38f, 4f)]
		public void MovesTheGroundToARequiredRaisedBuilding(float low, float high, float lift, float floor, float move)
		{
			float stood = BlueprintPlan.RequiredRaisedBase(low, high, lift, 30f);
			Assert.Equal(floor, stood + lift, 3);
			Assert.True(BlueprintPlan.HighEnough(stood, 31f, 30f, true, lift));
			Assert.Equal(move, BlueprintPlan.RaisedGroundMove(low, high, stood + lift), 3);
		}

		/// <summary>
		/// Checks that the ground a raised building fits as it is doesn't move, and that anywhere else out of the water it
		/// moves as far as RaisedMove works out
		/// </summary>
		/// <param name="low">The lowest ground under it</param>
		/// <param name="high">The highest ground under it</param>
		[Theory]
		[InlineData(32f, 33f)]
		[InlineData(32f, 36f)]
		[InlineData(32f, 44f)]
		public void MovesTheGroundAsARaisedDesignOutOfTheWaterDoes(float low, float high)
		{
			float stood = BlueprintPlan.RequiredRaisedBase(low, high, 2f, 30f);
			Assert.Equal(BlueprintPlan.RaisedBase(low, high, 2f), stood, 3);
			Assert.Equal(BlueprintPlan.RaisedMove(low, high), BlueprintPlan.RaisedGroundMove(low, high, stood + 2f), 3);
		}
	}
}
