using System;
using System.Collections.Generic;
using System.IO;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the village designs other mods and content packs add - how a folder is read, and which designs villages use
	/// </summary>
	public class AddedBlueprintsTests
	{
		/// <summary>
		/// Makes a design whose pieces have been looked up
		/// </summary>
		/// <param name="biome">Its biome's folder</param>
		/// <param name="kind">Its folder in the biome's</param>
		/// <param name="added">Whether another mod added it</param>
		/// <param name="stations">Its crafting stations</param>
		/// <returns>The design</returns>
		private static VillageBlueprints.Design Design(string biome, string kind, bool added, params string[] stations)
		{
			return(new VillageBlueprints.Design { Biome = biome, Kind = kind, Tier = 'A', Usable = true, AddedFrom = (added ? "pack" : null), Stations = new List<string>(stations) });
		}

		/// <summary>
		/// The mod's own designs the added ones are checked against
		/// </summary>
		private static readonly List<VillageBlueprints.Design> own = new List<VillageBlueprints.Design>
		{
			Design("Meadows", "Houses", false),
			Design("Meadows", "Workbench", false, "piece_workbench"),
			Design("Black Forest", "Forge", false, "forge", "piece_workbench"),
			Design("Black Forest", "Forge", false, "forge")
		};

		/// <summary>
		/// Checks that houses can be added to any biome, and station buildings to the folders the mod has designs in,
		/// however the biome's folder is spelled
		/// </summary>
		/// <param name="biome">The biome's folder</param>
		/// <param name="kind">The folder in it</param>
		/// <param name="station">The design's crafting station</param>
		[Theory]
		[InlineData("Meadows", "Houses", "")]
		[InlineData("Black Forest", "Houses", "")]
		[InlineData("Mountains", "houses", "")]
		[InlineData("Meadows", "Workbench", "piece_workbench")]
		[InlineData("BlackForest", "forge", "forge")]
		public void VillagesUseADesignInAFolderTheyBuildFrom(string biome, string kind, string station)
		{
			Assert.Null(AddedBlueprints.Problem(Design(biome, kind, true, station), own));
		}

		/// <summary>
		/// Checks that a design in a folder villages don't build from is left out, as is a biome's bonfire or windmill, and
		/// a station building without the station all of the mod's own have
		/// </summary>
		/// <param name="biome">The biome's folder</param>
		/// <param name="kind">The folder in it</param>
		/// <param name="station">The design's crafting station</param>
		/// <param name="reason">What the problem says</param>
		[Theory]
		[InlineData("Midgard", "Houses", "", "Midgard")]
		[InlineData("Meadows", "Forge", "forge", "no Forge")]
		[InlineData("Meadows", "Tavern", "", "no Tavern")]
		[InlineData("Meadows", "Bonfire", "", "can't be added")]
		[InlineData("Meadows", "Windmill", "", "can't be added")]
		[InlineData("Black Forest", "Forge", "piece_workbench", "no forge")]
		public void ADesignVillagesCantUseIsLeftOut(string biome, string kind, string station, string reason)
		{
			Assert.Contains(reason, AddedBlueprints.Problem(Design(biome, kind, true, station), own));
		}

		/// <summary>
		/// Checks that one added station building doesn't open its folder to others
		/// </summary>
		[Fact]
		public void AnAddedDesignDoesntMakeAFolder()
		{
			List<VillageBlueprints.Design> all = new List<VillageBlueprints.Design>(own) { Design("Meadows", "Forge", true, "forge") };
			Assert.NotNull(AddedBlueprints.Problem(Design("Meadows", "Forge", true, "forge"), all));
		}

		/// <summary>
		/// Makes a city design whose pieces have been looked up
		/// </summary>
		/// <param name="city">Its city's folder</param>
		/// <param name="name">Its file name, without the extension</param>
		/// <param name="added">Whether another mod added it</param>
		/// <param name="doors">How many doors it has</param>
		/// <param name="beds">How many beds</param>
		/// <param name="stations">Its crafting stations</param>
		/// <returns>The design</returns>
		private static VillageBlueprints.Design CityDesign(string city, string name, bool added, int doors, int beds, params string[] stations)
		{
			return(new VillageBlueprints.Design { City = city, File = name + ".blueprint", Usable = true, AddedFrom = (added ? "pack" : null), Doors = doors, Beds = beds, Stations = new List<string>(stations) });
		}

		/// <summary>
		/// Checks a city uses an added building of a new kind whatever it has, and one of a kind the mod has only with a
		/// station, beds, a door and walls like the mod's own
		/// </summary>
		/// <param name="city">Its city's folder</param>
		/// <param name="name">Its file name, without the extension</param>
		/// <param name="doors">How many doors it has</param>
		/// <param name="beds">How many beds</param>
		/// <param name="station">Its crafting station</param>
		/// <param name="reason">What the problem says, or null when cities use it</param>
		[Theory]
		[InlineData("Plains", "Chapel", 0, 0, "", null)]
		[InlineData("Plains", "Smithy2", 1, 2, "forge", null)]
		[InlineData("Plains", "Smithy_Large", 3, 4, "forge", null)]
		[InlineData("Plains", "Smithy2", 1, 2, "", "no forge")]
		[InlineData("Plains", "Smithy2", 1, 1, "forge", "1 beds")]
		[InlineData("Plains", "Smithy2", 0, 2, "forge", "no door")]
		[InlineData("Plains", "Tower2", 0, 0, "", "double walls")]
		[InlineData("Meadows", "Chapel", 0, 0, "", "no city called Meadows")]
		[InlineData("", "Chapel", 0, 0, "", "city's folder")]
		public void ACityUsesADesignWithWhatItsKindNeeds(string city, string name, int doors, int beds, string station, string reason)
		{
			VillageBlueprints.Design tower = CityLayoutTests.Marked("Tower");
			tower.City = "Plains";
			tower.Usable = true;
			List<VillageBlueprints.Design> designs = new List<VillageBlueprints.Design> { CityDesign("Plains", "Smithy", false, 1, 2, "forge"), tower };
			string problem = AddedBlueprints.CityProblem(CityDesign(city, name, true, doors, beds, station), designs, CityPlanTests.IsDoor);
			if (reason == null)
			{
				Assert.Null(problem);
				return;
			}
			Assert.Contains(reason, problem);
		}

		/// <summary>
		/// Checks each of the mod's own city buildings could be added as another of its kind, its walls and gate among them
		/// </summary>
		[Fact]
		public void ACopyOfEachOwnBuildingCanBeAdded()
		{
			foreach (string resource in VillageBlueprints.ResourceNames(VillageBlueprints.CitiesFolder))
			{
				string path = resource.Replace('\\', '/').Substring("Blueprints/".Length);
				VillageBlueprints.Design design = VillageBlueprints.ReadCity(path, VillageBlueprints.ReadResource(resource));
				VillageBlueprints.Design copy = VillageBlueprints.ReadCity(path, VillageBlueprints.ReadResource(resource));
				design.Usable = true;
				copy.AddedFrom = "pack";
				Assert.Null(AddedBlueprints.CityProblem(copy, new List<VillageBlueprints.Design> { design, copy }, CityPlanTests.IsDoor));
			}
		}

		/// <summary>
		/// Checks the example mod's chapel is read as a city building, stands on 9 stone floors low enough to step onto,
		/// with its sign on them, and is laid out in a city that fits its ground
		/// </summary>
		[Fact]
		public void ACityHasTheExamplesChapel()
		{
			string folder = Path.Combine(VillageBlueprintsTests.RepositoryFolder(), "Examples", "ExampleVikings", "Blueprints");
			Assert.Empty(AddedBlueprints.ReadFolder(folder, false, (string file, Exception e) => throw e));
			VillageBlueprints.Design chapel = Assert.Single(AddedBlueprints.ReadFolder(folder, true, (string file, Exception e) => throw e));
			Assert.Equal(CityKind.Plains.Folder, chapel.City);
			Assert.Equal("Chapel", CityPicks.KindOf(chapel.Id));
			string name = Assert.Single(AddedBlueprints.NamesOf(new List<VillageBlueprints.Design> { chapel }));
			Assert.StartsWith("the Plains blueprint Chapel (", name);
			Assert.DoesNotContain(",", name);
			Assert.Equal(1, CityDesigns.TakeGroundMarkers(chapel));
			List<VillageBlueprints.Part> floors = chapel.Parts.FindAll((VillageBlueprints.Part part) => part.Prefab == "stone_floor_2x2");
			Assert.Equal(9, floors.Count);
			Assert.All(floors, (VillageBlueprints.Part floor) => Assert.InRange(floor.Position.y + 0.5f, 0.05f, 0.25f));
			VillageBlueprints.Part sign = Assert.Single(chapel.Parts, (VillageBlueprints.Part part) => part.Prefab == "sign");
			Assert.Equal("Chapel", sign.Text);
			CityDesigns designs = CityPlanTests.Designs();
			designs.Buildings.Add(chapel);
			CityPlan plan = CityPlan.Make(designs, 1, CityPlanTests.IsDoor, (string crop) => 0.5f);
			Assert.Single(plan.Buildings, (CityPlan.Building building) => building.Design.Name == "Chapel");
			Assert.True(plan.FitsSite);
		}

		/// <summary>
		/// Checks that a folder's designs are read with their biome, folder and tier, that one with no tier says so, and
		/// that a folder that's missing or has no designs isn't added
		/// </summary>
		[Fact]
		public void ReadsAFolderOfDesigns()
		{
			string folder = Path.Combine(Path.GetTempPath(), "VikingVillagesTests_" + Guid.NewGuid().ToString("N"));
			try
			{
				Assert.NotNull(AddedBlueprints.Add(folder));
				string houses = Path.Combine(folder, "Black Forest", "Houses");
				Directory.CreateDirectory(houses);
				Assert.NotNull(AddedBlueprints.Add(folder));
				string[] lines = { "#Name:Long House", "#Pieces", "wood_door;Building;0;0;0;0;0;0;1;;1;1;1" };
				File.WriteAllLines(Path.Combine(houses, "Long_House_B_1.blueprint"), lines);
				File.WriteAllLines(Path.Combine(houses, "Shed.blueprint"), lines);
				List<VillageBlueprints.Design> read = AddedBlueprints.ReadFolder(folder, false, (string file, Exception e) => throw e);
				Assert.Empty(AddedBlueprints.ReadFolder(folder, true, (string file, Exception e) => throw e));
				Assert.Equal(2, read.Count);
				Assert.Equal("Long House", read[0].Name);
				Assert.Equal("Black Forest", read[0].Biome);
				Assert.Equal("Houses", read[0].Kind);
				Assert.Equal('B', read[0].Tier);
				Assert.Equal(folder, read[0].AddedFrom);
				Assert.Empty(read[0].Problems);
				Assert.Single(read[1].Problems);
			}
			finally
			{
				if (Directory.Exists(folder))
				{
					Directory.Delete(folder, true);
				}
			}
		}
	}
}
