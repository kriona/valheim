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
				List<VillageBlueprints.Design> read = AddedBlueprints.ReadFolder(folder, (string file, Exception e) => throw e);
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
