using System.Collections.Generic;
using VikingVillages;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests picking which designs a city is built from
	/// </summary>
	public class CityPicksTests
	{
		private static readonly string[] Names = { "Gate2", "Gate", "Gate_Stone", "Plaza", "Tavern", "Tavern2", "Tavern_3", "Chapel", "Chapel2" };

		/// <summary>
		/// Checks a design's kind is the one the mod knows by name, or its name without its number
		/// </summary>
		/// <param name="name">The design's name</param>
		/// <param name="kind">Its kind</param>
		[Theory]
		[InlineData("Gate", "Gate")]
		[InlineData("Gate2", "Gate")]
		[InlineData("Gate_2", "Gate")]
		[InlineData("Gate_Stone", "Gate")]
		[InlineData("Wall_Segment", "Wall_Segment")]
		[InlineData("Wall_Stairs_2", "Wall_Stairs")]
		[InlineData("Storage_Hall3", "Storage_Hall")]
		[InlineData("Portal_Hub2", "Portal_Hub")]
		[InlineData("Player_House_2", "Player_House")]
		[InlineData("Chapel_2", "Chapel")]
		[InlineData("Base_Extension", "Base_Extension")]
		[InlineData("Bridge_Crossroads", "Bridge_Crossroads")]
		[InlineData("12", "12")]
		public void KnowsADesignsKind(string name, string kind)
		{
			Assert.Equal(kind, CityPicks.KindOf(name));
		}

		/// <summary>
		/// Checks a city gets one design of each kind and two different taverns, the same ones for the same seed, and that
		/// every gate is picked by some seed
		/// </summary>
		[Fact]
		public void PicksOneOfEachKind()
		{
			HashSet<string> gates = new HashSet<string>();
			for (int seed = 1; seed <= 100; seed++)
			{
				List<string> picks = CityPicks.Pick(Names, seed);
				Assert.Equal(picks, CityPicks.Pick(Names, seed));
				Assert.Equal(5, picks.Count);
				Assert.Equal(5, new HashSet<string>(picks).Count);
				Assert.Equal(2, picks.FindAll((string pick) => pick.StartsWith("Tavern")).Count);
				Assert.Single(picks, (string pick) => pick.StartsWith("Chapel"));
				gates.Add(Assert.Single(picks, (string pick) => pick.StartsWith("Gate")));
			}
			Assert.Equal(3, gates.Count);
		}

		/// <summary>
		/// Checks a city with no picks kept gets the design named for each kind
		/// </summary>
		[Fact]
		public void FirstAreTheOnesNamedForTheirKind()
		{
			Assert.Equal(new[] { "Chapel", "Gate", "Plaza", "Tavern", "Tavern2" }, CityPicks.First(Names));
		}

		/// <summary>
		/// Checks a city's picks read back as they were written, and a city with none kept has none
		/// </summary>
		[Fact]
		public void ReadsBackPicks()
		{
			List<string> picks = CityPicks.Pick(Names, 7);
			Assert.Equal(picks, CityPicks.Read(CityPicks.Write(picks)));
			Assert.Empty(CityPicks.Read(""));
		}

		/// <summary>
		/// Checks a city keeps its picks when designs are added, gets the first of a kind in place of a design that's
		/// gone, and goes without a kind that has none left
		/// </summary>
		[Fact]
		public void FindsACitysPicks()
		{
			List<string> picks = new List<string> { "Chapel", "Gate2", "Plaza", "Tavern", "Tavern2" };
			Assert.Equal(picks, CityPicks.Found(picks, Names));
			Assert.Equal(new[] { "Gate", "Plaza", "Tavern" }, CityPicks.Found(picks, new[] { "Gate", "Plaza", "Plaza2", "Tavern" }));
		}

		/// <summary>
		/// Checks each of the Plains' own designs is its own kind, so no city goes without one of its buildings
		/// </summary>
		[Fact]
		public void EveryPlainsDesignIsBuilt()
		{
			List<string> names = new List<string>();
			foreach (string resource in VillageBlueprints.ResourceNames(VillageBlueprints.CitiesFolder))
			{
				string path = resource.Replace('\\', '/');
				if (VillageBlueprints.CityOf(path) == CityKind.Plains.Folder)
				{
					names.Add(System.IO.Path.GetFileNameWithoutExtension(path));
				}
			}
			HashSet<string> kinds = new HashSet<string>(names.ConvertAll(CityPicks.KindOf));
			foreach (string needed in new[] { "Plaza", "Gate", "Tower", "Wall_Segment", "Wall_Stairs", "Farmhouse", "Apiary", "Bakery", "Barracks", "Brewery", "Cookhouse", "Jarl", "Player_House", "Portal_Hub", "Shop", "Smithy", "Storage_Hall", "Tavern", "Weaver" })
			{
				Assert.Contains(needed, kinds);
			}
		}

		/// <summary>
		/// Checks a gate with no walls isn't built while another gate can be, and is left to be reported when it's the
		/// only one
		/// </summary>
		[Fact]
		public void LeavesOutAGateThatFitsNoWalls()
		{
			VillageBlueprints.Design gate = CityLayoutTests.Marked("Gate");
			VillageBlueprints.Design broken = new VillageBlueprints.Design { Name = "Gate2", File = "Gate2.blueprint" };
			VillageBlueprints.Design bakery = new VillageBlueprints.Design { Name = "Bakery", File = "Bakery.blueprint" };
			Assert.Same(broken, Assert.Single(CityDesigns.WithoutPlace(new List<VillageBlueprints.Design> { bakery, broken, gate }, CityPlanTests.IsDoor)));
			Assert.Empty(CityDesigns.WithoutPlace(new List<VillageBlueprints.Design> { bakery, broken }, CityPlanTests.IsDoor));
		}
	}
}
