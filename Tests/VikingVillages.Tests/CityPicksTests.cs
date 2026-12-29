using System.Collections.Generic;
using UnityEngine;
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
		[InlineData("Base_3x3", "Base_3x3")]
		[InlineData("Base_3x3_2", "Base_3x3")]
		[InlineData("Base_2x2", "Base_2x2")]
		[InlineData("Base_Extension_3x3", "Base_Extension_3x3")]
		[InlineData("Base_Extension_2x2", "Base_Extension_2x2")]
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
		/// Checks an added design goes by its name and what's in it, whatever its line endings, and is of the kind its name
		/// says
		/// </summary>
		[Fact]
		public void AnAddedDesignGoesByWhatsInIt()
		{
			string id = CityPicks.IdOf("Gate2", new[] { "#Name:Gate", "#Pieces" });
			Assert.Equal(id, CityPicks.IdOf("Gate2", new[] { "#Name:Gate\r", "#Pieces\r" }));
			Assert.NotEqual(id, CityPicks.IdOf("Gate2", new[] { "#Name:Other", "#Pieces" }));
			Assert.Equal("Gate2", CityPicks.NameIn(id));
			Assert.Equal("Gate", CityPicks.KindOf(id));
			Assert.True(CityPicks.IsAdded(id));
			Assert.False(CityPicks.IsAdded("Gate2"));
		}

		/// <summary>
		/// Makes an added city design
		/// </summary>
		/// <param name="name">Its file name, without the extension</param>
		/// <param name="half">Half its size each way</param>
		/// <returns>The design</returns>
		private static VillageBlueprints.Design Added(string name, float half)
		{
			return(new VillageBlueprints.Design { Name = name, File = name + ".blueprint", Id = name + "@0000abcd", AddedFrom = "pack", Usable = true, Half = new Vector2(half, half + 0.1f), DoorDirection = new Vector3(0.6f, 0f, -0.8f) });
		}

		/// <summary>
		/// Checks a city is built from an added building as long as the mod adding it is there, and from an empty stand-in
		/// with its exact footprint once it's gone, while an added gate that's gone gives way to the usual one
		/// </summary>
		[Fact]
		public void AStandInHoldsAGoneBuildingsPlace()
		{
			VillageBlueprints.Design chapel = Added("Chapel", 4.1f);
			VillageBlueprints.Design gate = Added("Gate2", 6f);
			VillageBlueprints.Design own = new VillageBlueprints.Design { Name = "Gate", File = "Gate.blueprint", Id = "Gate", Usable = true, TakenOut = true };
			List<VillageBlueprints.Design> pool = new List<VillageBlueprints.Design> { own, chapel, gate };
			string picks = CityPicks.Write(CityDesigns.PickFrom(pool, 1));
			Assert.Equal(new[] { chapel, gate }, CityDesigns.Picked(pool, picks));
			List<VillageBlueprints.Design> left = CityDesigns.Picked(new List<VillageBlueprints.Design> { own }, picks);
			Assert.Equal(2, left.Count);
			Assert.Equal("Chapel", CityDesigns.NameOf(left[0]));
			Assert.Empty(left[0].Parts);
			Assert.Equal(chapel.Half.x, left[0].Half.x);
			Assert.Equal(chapel.Half.y, left[0].Half.y);
			Assert.Equal(chapel.DoorDirection.x, left[0].DoorDirection.x);
			Assert.Equal(chapel.DoorDirection.z, left[0].DoorDirection.z);
			Assert.Same(own, left[1]);
		}

		/// <summary>
		/// Checks the largest added building goes first from a city too large for its ground, with the mod's own of its kind
		/// back in its place, and that the mod's own buildings stay
		/// </summary>
		[Fact]
		public void TakesTheLargestAddedBuildingFirst()
		{
			List<string> picks = new List<string> { CityPicks.WithFootprint(Added("Bakery2", 20f)), CityPicks.WithFootprint(Added("Chapel", 4f)), "Gate" };
			string[] names = { "Bakery", "Bakery2@0000abcd", "Chapel@0000abcd", "Gate" };
			Assert.Equal("Bakery2", CityPicks.NameIn(CityPicks.TakeLargest(picks, names)));
			Assert.Equal("Bakery", picks[0]);
			Assert.Equal("Chapel", CityPicks.NameIn(CityPicks.TakeLargest(picks, names)));
			Assert.Equal(new[] { "Bakery", "Gate" }, picks);
			Assert.Null(CityPicks.TakeLargest(picks, names));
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
