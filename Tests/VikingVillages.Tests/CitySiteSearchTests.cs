using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the search of a world for city spots - the grid it measures, which spots fit, the order they're taken in
	/// and how far apart (see CitySiteSearch and CitySites)
	/// </summary>
	public class CitySiteSearchTests
	{
		/// <summary>
		/// Checks that the grid keeps to a circle around the world's middle, its spots the gap apart
		/// </summary>
		[Fact]
		public void GridKeepsToTheCircle()
		{
			List<Vector2> grid = CitySiteSearch.Grid(100f, 200f);
			Assert.Contains(new Vector2(0f, 0f), grid);
			Assert.Contains(new Vector2(200f, 0f), grid);
			Assert.Contains(new Vector2(100f, 100f), grid);
			Assert.DoesNotContain(new Vector2(200f, 100f), grid);
			Assert.Equal(13, grid.Count);
		}

		/// <summary>
		/// Checks that what was found at a spot nothing turned down is found again by the spot, and nothing for any other
		/// </summary>
		[Fact]
		public void FindsWhatWasFoundAtASpot()
		{
			CitySiteSearch search = new CitySiteSearch(5000f, CitySize.Usual);
			search.Passed.Add(new CitySites.Survey { Spot = new Vector2(100f, 200f), BankRise = 4f, FarmRise = 9f });
			search.Passed.Add(new CitySites.Survey { Spot = new Vector2(300f, 200f), BankRise = 7f, FarmRise = 2f });
			Assert.True(search.Found(new Vector2(300f, 200f), out CitySites.Survey survey));
			Assert.Equal(7f, survey.BankRise);
			Assert.Equal(2f, survey.FarmRise);
			Assert.False(search.Found(new Vector2(200f, 200f), out survey));
		}

		/// <summary>
		/// Checks that spots are taken in order, each one that keeps the gap from those taken before it and that the rule
		/// allows, up to how many are wanted, keeping those taken before
		/// </summary>
		[Fact]
		public void PicksSpotsInOrderKeepingTheGap()
		{
			List<Vector2> spots = new List<Vector2> { new Vector2(0f, 0f), new Vector2(1000f, 0f), new Vector2(1600f, 0f), new Vector2(3200f, 0f), new Vector2(0f, 1500f) };
			List<Vector2> taken = new List<Vector2>();
			CitySites.Pick(spots, taken, null, int.MaxValue, 1500f);
			Assert.Equal(new List<Vector2> { new Vector2(0f, 0f), new Vector2(1600f, 0f), new Vector2(3200f, 0f), new Vector2(0f, 1500f) }, taken);
			taken = new List<Vector2>();
			CitySites.Pick(spots, taken, null, 2, 1500f);
			Assert.Equal(2, taken.Count);
			taken = new List<Vector2> { new Vector2(1600f, 0f) };
			CitySites.Pick(spots, taken, (Vector2 spot) => spot.y == 0f, 3, 1500f);
			Assert.Equal(new List<Vector2> { new Vector2(1600f, 0f), new Vector2(0f, 0f), new Vector2(3200f, 0f) }, taken);
		}

		/// <summary>
		/// Checks that cities are taken from the best tier first, going down a tier only while there are too few, each
		/// tier's spots keeping its own gap from every city before - those the world has included - and that each new
		/// city is said to come from its tier
		/// </summary>
		[Fact]
		public void PicksDownTheTiersUntilThereAreEnough()
		{
			List<CitySites.Tier> tiers = new List<CitySites.Tier>
			{
				new CitySites.Tier { Name = "best", Spots = new List<Vector2> { new Vector2(0f, 0f), new Vector2(800f, 0f) }, Gap = 1500f },
				new CitySites.Tier { Name = "near", Spots = new List<Vector2> { new Vector2(800f, 0f), new Vector2(1200f, 0f), new Vector2(0f, 600f) }, Gap = 750f },
				new CitySites.Tier { Name = "close", Spots = new List<Vector2> { new Vector2(0f, 600f), new Vector2(5000f, 0f) }, Gap = 500f }
			};
			List<System.Predicate<Vector2>> rules = new List<System.Predicate<Vector2>> { null };
			List<Vector2> taken = new List<Vector2>();
			List<string> why = new List<string>();
			CitySites.PickInTiers(tiers, taken, rules, 3, why);
			Assert.Equal(new List<Vector2> { new Vector2(0f, 0f), new Vector2(800f, 0f), new Vector2(0f, 600f) }, taken);
			Assert.Equal(new List<string> { "best", "near", "close" }, why);
			// A world with a city already only gets the rest, kept apart from it
			taken = new List<Vector2> { new Vector2(5000f, 0f) };
			why = new List<string>();
			CitySites.PickInTiers(tiers, taken, rules, 3, why);
			Assert.Equal(new List<Vector2> { new Vector2(5000f, 0f), new Vector2(0f, 0f), new Vector2(800f, 0f) }, taken);
			Assert.Equal(new List<string> { "best", "near" }, why);
			// The best tier alone is enough when it has room
			taken = new List<Vector2>();
			why = new List<string>();
			CitySites.PickInTiers(tiers, taken, rules, 1, why);
			Assert.Equal(new List<string> { "best" }, why);
		}

		/// <summary>
		/// Checks that a spot keeps the worst of what's wrong with the ground under its walls and moat, that a spot with
		/// a flaw never fits however flat, and that its flaw is what's said to be wrong with it
		/// </summary>
		[Fact]
		public void KeepsTheWorstFlaw()
		{
			CitySites.Survey survey = new CitySites.Survey();
			CitySites.AddFlaw(ref survey, CitySites.BiomeFlaw, "the ground under its walls and moat reaches into the Mistlands", new Vector2(1f, 2f));
			CitySites.AddFlaw(ref survey, CitySites.WaterFlaw, "the ground under its walls and moat reaches into the water", new Vector2(3.2f, 3.6f));
			CitySites.AddFlaw(ref survey, CitySites.BiomeFlaw, "the ground under its walls and moat reaches into the Meadows", new Vector2(5f, 6f));
			Assert.Equal(CitySites.WaterFlaw, survey.FlawRank);
			Assert.Equal("the ground under its walls and moat reaches into the water at (3, 4)", CitySites.Problem(survey));
			Assert.False(CitySites.Fits(survey, 100f, 100f));
			Assert.True(CitySites.Fits(new CitySites.Survey(), 100f, 100f));
		}

		/// <summary>
		/// Checks that a city keeps clear of dungeon entrances, boss altars, the Ashlands' fortress and tombs, traders and
		/// Hildir's locations, whatever their case, and may go over any other location - ruins whose only use is their
		/// vegvisir too
		/// </summary>
		[Fact]
		public void KeepsOnlyTheLocationsItMustNotTakeAway()
		{
			Assert.True(CitySites.Keeps("Hildir_plainsfortress"));
			Assert.True(CitySites.Keeps("GoblinKing"));
			Assert.True(CitySites.Keeps("CharredFortress"));
			Assert.True(CitySites.Keeps("PlaceofMystery1"));
			Assert.False(CitySites.Keeps("Ruin2"));
			Assert.False(CitySites.Keeps("StoneTowerRuins03"));
			Assert.False(CitySites.Keeps("SwampRuin1"));
			Assert.False(CitySites.Keeps("CharredRuins2"));
			Assert.False(CitySites.Keeps("StoneHenge1"));
			Assert.False(CitySites.Keeps("StoneHenge3"));
			Assert.False(CitySites.Keeps("StoneHenge5"));
			Assert.False(CitySites.Keeps("StoneTower1"));
			Assert.False(CitySites.Keeps("StoneTower3"));
			Assert.True(CitySites.Keeps("Crypt4"));
			Assert.True(CitySites.Keeps("morkborg"));
			Assert.True(CitySites.Keeps("Vendor_BlackForest"));
			Assert.False(CitySites.Keeps("GoblinCamp2"));
			Assert.False(CitySites.Keeps("TarPit1"));
			Assert.False(CitySites.Keeps("StoneHenge2"));
			Assert.False(CitySites.Keeps("Runestone_Plains"));
			Assert.False(CitySites.Keeps(""));
			Assert.False(CitySites.Keeps((string)null));
		}

		/// <summary>
		/// Checks that a spot fits only within both limits, and never one turned down whatever the limits
		/// </summary>
		[Fact]
		public void FitsWithinBothLimits()
		{
			CitySites.Survey flat = new CitySites.Survey { BankRise = 5f, FarmRise = 9f };
			Assert.True(CitySites.Fits(flat, 6f, 10f));
			Assert.False(CitySites.Fits(flat, 4f, 10f));
			Assert.False(CitySites.Fits(flat, 6f, 8f));
			Assert.True(CitySites.Fits(new CitySites.Survey { BankRise = 6f, FarmRise = 10f }, 6f, 10f));
			Assert.False(CitySites.Fits(new CitySites.Survey { Failed = "the ground under its walls and moat reaches into the water" }, 12f, 20f));
		}

		/// <summary>
		/// Checks that what's wrong with a spot names what turned it down and where, or the limit its ground stands past,
		/// and nothing for one that fits the limits cities use
		/// </summary>
		[Fact]
		public void SaysWhatsWrong()
		{
			Assert.Equal("the ground under its walls and moat reaches into the water at (5, 6)", CitySites.Problem(new CitySites.Survey { Failed = "the ground under its walls and moat reaches into the water", At = new Vector2(5f, 6f) }));
			Assert.Equal("fewer than 2 of its sides have Plains above the water past them for a farm", CitySites.Problem(new CitySites.Survey { Failed = "fewer than 2 of its sides have Plains above the water past them for a farm" }));
			Assert.StartsWith("the ground around its walls stands", CitySites.Problem(new CitySites.Survey { BankRise = CitySites.BankRise + 1f, FarmRise = 0f }));
			Assert.StartsWith("the ground past its farms' sides stands", CitySites.Problem(new CitySites.Survey { BankRise = 0f, FarmRise = CitySites.FarmRise + 1f }));
			Assert.Null(CitySites.Problem(new CitySites.Survey { BankRise = CitySites.BankRise, FarmRise = CitySites.FarmRise }));
		}

		/// <summary>
		/// Checks that spots are ordered by the farther the ground around the walls or past the farms stands from the
		/// city's height, then by the two together
		/// </summary>
		[Fact]
		public void OrdersTheFlattestFirst()
		{
			List<CitySites.Survey> surveys = new List<CitySites.Survey>
			{
				new CitySites.Survey { Spot = new Vector2(1f, 0f), BankRise = 9f, FarmRise = 10f },
				new CitySites.Survey { Spot = new Vector2(2f, 0f), BankRise = 4f, FarmRise = 8f },
				new CitySites.Survey { Spot = new Vector2(3f, 0f), BankRise = 8f, FarmRise = 2f },
				new CitySites.Survey { Spot = new Vector2(4f, 0f), BankRise = 3f, FarmRise = 7f }
			};
			surveys.Sort(CitySiteSearch.Flatter);
			Assert.Equal(4f, surveys[0].Spot.x);
			Assert.Equal(3f, surveys[1].Spot.x);
			Assert.Equal(2f, surveys[2].Spot.x);
			Assert.Equal(1f, surveys[3].Spot.x);
		}

		/// <summary>
		/// Checks that the farms' sides are the ones whose ground stands nearest the city's height, the second of them
		/// setting how far the farms' ground stands, and that too few sides with ground for a farm leave none
		/// </summary>
		[Fact]
		public void TakesTheFarmsBestSides()
		{
			float none = float.PositiveInfinity;
			Assert.Equal(6f, CitySites.FarmRiseOf(new[] { 9f, 6f, none, 3f }));
			Assert.Equal(none, CitySites.FarmRiseOf(new[] { none, 6f, none, none }));
			Assert.Equal(4f, CitySites.FarmRiseOf(new[] { 4f, 9f, 4f, 1f }));
			Assert.Equal(4f, CitySites.FarmRiseOf(new[] { 4f, 4f, 4f, 4f }));
			Assert.Equal(none, CitySites.FarmRiseOf(new[] { 2f }));
			Assert.Equal(none, CitySites.FarmRiseOf(new float[0]));
		}

		/// <summary>
		/// Checks that the farms' sides are worked out the same as taking the FarmSidesNeeded-th of the sides sorted
		/// nearest first, for every mix of a few heights
		/// </summary>
		[Fact]
		public void TakesTheFarmsSidesAsSortingWould()
		{
			float[] heights = { 0f, 2.5f, 7f, float.PositiveInfinity };
			for (int code = 0; code < 256; code++)
			{
				float[] sides = new float[4];
				for (int i = 0; i < sides.Length; i++)
				{
					sides[i] = heights[(code >> (i * 2)) & 3];
				}
				List<float> sorted = new List<float>(sides);
				sorted.Sort();
				Assert.Equal(sorted[CitySites.FarmSidesNeeded - 1], CitySites.FarmRiseOf(sides));
			}
		}

		/// <summary>
		/// Checks that a biome's words are put together once and given back the same after, each kind of words kept
		/// apart
		/// </summary>
		[Fact]
		public void PutsTheBiomeWordsTogetherOnce()
		{
			Dictionary<int, string> known = new Dictionary<int, string>();
			string first = CitySites.BiomeWords(known, "its middle is in the ", Heightmap.Biome.Meadows, "");
			Assert.Equal("its middle is in the Meadows", first);
			Assert.Same(first, CitySites.BiomeWords(known, "its middle is in the ", Heightmap.Biome.Meadows, ""));
			Assert.Equal("a zone takes in the Swamp from a corner", CitySites.BiomeWords(known, "a zone takes in the ", Heightmap.Biome.Swamp, " from a corner"));
		}

		/// <summary>
		/// Checks that ground stands from a city's height by how far above it it is, or how far below it down to the
		/// water
		/// </summary>
		[Fact]
		public void MeasuresHowFarGroundStands()
		{
			Assert.Equal(5f, CitySites.Stands(45f, 40f, 30f));
			Assert.Equal(4f, CitySites.Stands(36f, 40f, 30f));
			Assert.Equal(10f, CitySites.Stands(12f, 40f, 30f));
		}
	}
}
