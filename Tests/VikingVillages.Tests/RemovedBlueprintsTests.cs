using System.Collections.Generic;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which blueprints other mods and content packs can take out, and how one is named
	/// </summary>
	public class RemovedBlueprintsTests
	{
		/// <summary>
		/// Makes a village design
		/// </summary>
		/// <param name="biome">Its biome's folder</param>
		/// <param name="kind">Its folder in the biome's</param>
		/// <param name="name">Its file name, without the extension, ending in its tier and number</param>
		/// <returns>The design</returns>
		private static VillageBlueprints.Design House(string biome, string kind, string name)
		{
			return(new VillageBlueprints.Design { Biome = biome, Kind = kind, File = name + ".blueprint", Tier = BlueprintPlan.TierOf(name), Usable = true });
		}

		/// <summary>
		/// Makes a Plains city design
		/// </summary>
		/// <param name="name">Its file name, without the extension</param>
		/// <param name="added">Whether another mod added it</param>
		/// <returns>The design</returns>
		private static VillageBlueprints.Design Building(string name, bool added = false)
		{
			return(new VillageBlueprints.Design { City = "Plains", File = name + ".blueprint", Usable = true, AddedFrom = (added ? "pack" : null) });
		}

		/// <summary>
		/// Finds the designs some names take out
		/// </summary>
		/// <param name="designs">The designs</param>
		/// <param name="names">The names, as a mod gives them</param>
		/// <returns>Their file names</returns>
		private static List<string> Found(List<VillageBlueprints.Design> designs, params string[] names)
		{
			return(RemovedBlueprints.Find(designs, new List<string>(names).ConvertAll(RemovedBlueprints.Tidy), out List<VillageBlueprints.Design> _).ConvertAll((VillageBlueprints.Design design) => design.File));
		}

		/// <summary>
		/// Checks a blueprint goes by its file name or the end of its path, in any case and with either slash
		/// </summary>
		/// <param name="name">The name a mod gives</param>
		/// <param name="matches">Whether it's the Black Forest's workbench's</param>
		[Theory]
		[InlineData("BF_Workbench_A_1", true)]
		[InlineData("bf_workbench_a_1.blueprint", true)]
		[InlineData("Workbench/BF_Workbench_A_1", true)]
		[InlineData("Villages\\Black Forest\\Workbench\\BF_Workbench_A_1.blueprint", true)]
		[InlineData("Workbench_A_1", false)]
		[InlineData("Meadows/Workbench/BF_Workbench_A_1", false)]
		public void ABlueprintGoesByTheEndOfItsPath(string name, bool matches)
		{
			Assert.Equal(matches, RemovedBlueprints.Matches(RemovedBlueprints.Tidy(name), RemovedBlueprints.PathOf(House("Black Forest", "Workbench", "BF_Workbench_A_1"))));
		}

		/// <summary>
		/// Checks the mod's last house of a tier stays, while the others and those of other tiers go
		/// </summary>
		[Fact]
		public void TheLastOfATierStays()
		{
			List<VillageBlueprints.Design> designs = new List<VillageBlueprints.Design> { House("Meadows", "Houses", "House_A_1"), House("Meadows", "Houses", "House_A_2"), House("Meadows", "Houses", "House_B_1") };
			Assert.Equal(new[] { "House_A_1.blueprint" }, Found(designs, "House_A_1"));
			Assert.Equal(new[] { "House_A_2.blueprint" }, Found(designs, "House_A_1", "House_A_2", "House_B_1"));
		}

		/// <summary>
		/// Checks the mod's only gate goes once another is added, and stays when that one is taken out too, and that an
		/// added building can always be taken out
		/// </summary>
		[Fact]
		public void AnAddedGateReplacesTheUsualOne()
		{
			List<VillageBlueprints.Design> designs = new List<VillageBlueprints.Design> { Building("Gate"), Building("Plaza") };
			Assert.Empty(Found(designs, "Gate"));
			designs.Add(Building("Gate2", true));
			designs.Add(Building("Chapel", true));
			Assert.Equal(new[] { "Gate.blueprint" }, Found(designs, "Plains/Gate"));
			Assert.Equal(new[] { "Gate2.blueprint", "Chapel.blueprint" }, Found(designs, "Gate", "Gate2", "Chapel"));
		}
	}
}
