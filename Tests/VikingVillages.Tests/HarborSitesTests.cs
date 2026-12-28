using System;
using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which spots a harbor could stand on, and the order they're picked in
	/// </summary>
	public class HarborSitesTests
	{
		private const float Water = 30f;
		private const float Reach = HarborSites.DefaultReach;

		/// <summary>
		/// Makes a world with a coast along x = 0 - flat Mistlands to the west, and to the east water that gets deeper
		/// over 100 meters and is the ocean past 300
		/// </summary>
		/// <param name="depth">How deep the water gets, in meters</param>
		/// <returns>The world</returns>
		private static HarborSites.World Coast(float depth = 10f)
		{
			return(new HarborSites.World
			{
				Water = Water,
				Height = (float x, float z) => ((x < 0f) ? Water + 3f : Water - Mathf.Min(depth, x * depth / 100f)),
				Biome = (float x, float z) => ((x < 300f) ? Heightmap.Biome.Mistlands : Heightmap.Biome.Ocean),
				Boils = (float x, float z) => false
			});
		}

		/// <summary>
		/// Checks that a spot off a Mistlands coast will do, with how much of it is over water, how deep that is and the
		/// ground for its buildings on land
		/// </summary>
		[Fact]
		public void TakesASpotOffTheCoast()
		{
			HarborSites.Survey survey = HarborSites.Measure(new Vector2(60f, 0f), Reach, Coast());
			Assert.Null(survey.Failed);
			Assert.InRange(survey.WaterShare, 0.8f, 0.98f);
			Assert.InRange(survey.Depth, 5f, 8f);
			Assert.Equal(10f, survey.Deepest, 3);
			Assert.Equal(0f, survey.LandRise, 3);
			Assert.True(survey.Land.x <= -HarborSites.LandRadius);
			Assert.True(Vector2.Distance(survey.Land, survey.Spot) <= Reach + HarborSites.LandBeyond);
		}

		/// <summary>
		/// Checks that deep water never turns a spot down, since a harbor's ground can be raised as far as it needs
		/// </summary>
		[Fact]
		public void TakesDeepWater()
		{
			HarborSites.Survey survey = HarborSites.Measure(new Vector2(60f, 0f), Reach, Coast(60f));
			Assert.Null(survey.Failed);
			Assert.Equal(60f, survey.Deepest, 3);
		}

		/// <summary>
		/// Checks that a spot is turned down with its middle on land, too far out for a shore, or with no Mistlands by it
		/// </summary>
		[Fact]
		public void NeedsAMistlandsShore()
		{
			Assert.Contains("middle on land", HarborSites.Measure(new Vector2(-50f, 0f), Reach, Coast()).Failed);
			Assert.Contains("no ground on a Mistlands shore", HarborSites.Measure(new Vector2(150f, 0f), Reach, Coast()).Failed);
			Assert.Contains("no Mistlands", HarborSites.Measure(new Vector2(600f, 0f), Reach, Coast()).Failed);
			HarborSites.World plains = Coast();
			plains.Biome = (float x, float z) => ((x < 300f) ? Heightmap.Biome.Plains : Heightmap.Biome.Ocean);
			Assert.Contains("no Mistlands", HarborSites.Measure(new Vector2(60f, 0f), Reach, plains).Failed);
		}

		/// <summary>
		/// Checks that a harbor keeps out of the Ashlands and out of water that boils
		/// </summary>
		[Fact]
		public void KeepsOutOfTheAshlands()
		{
			HarborSites.World world = Coast();
			world.Boils = (float x, float z) => z < -40f;
			Assert.Contains("Ashlands", HarborSites.Measure(new Vector2(60f, 0f), Reach, world).Failed);
			world = Coast();
			world.Biome = (float x, float z) => ((z < -40f) ? Heightmap.Biome.AshLands : Heightmap.Biome.Mistlands);
			Assert.Contains("Ashlands", HarborSites.Measure(new Vector2(60f, 0f), Reach, world).Failed);
		}

		/// <summary>
		/// Checks that a lake that never reaches the sea is turned down, its other spots without following it again
		/// </summary>
		[Fact]
		public void NeedsTheSea()
		{
			HarborSites.World world = Coast();
			Func<float, float, float> height = world.Height;
			world.Height = (float x, float z) => ((x * x + z * z > 200f * 200f) ? Water + 3f : height(x, z));
			Assert.Contains("never reaching the sea", HarborSites.Measure(new Vector2(60f, 0f), Reach, world).Failed);
			int known = world.Landlocked.Count;
			Assert.True(known > 0);
			Assert.Contains("never reaching the sea", HarborSites.Measure(new Vector2(60f, 50f), Reach, world).Failed);
			Assert.Equal(known, world.Landlocked.Count);
		}

		/// <summary>
		/// Checks that a shore on a small island is turned down
		/// </summary>
		[Fact]
		public void NeedsMoreThanAnIsland()
		{
			HarborSites.World world = Coast();
			world.Height = (float x, float z) => ((x < 0f && x > -100f && Mathf.Abs(z) < 50f) ? Water + 3f : Water - 10f);
			Assert.Contains("small island", HarborSites.Measure(new Vector2(60f, 0f), Reach, world).Failed);
		}

		/// <summary>
		/// Checks that a shore too rough to build on is turned down, and one a little uneven is measured
		/// </summary>
		[Fact]
		public void MeasuresTheShore()
		{
			HarborSites.World world = Coast();
			world.Height = (float x, float z) => ((x < 0f) ? Water + 3f - x * 0.1f : Water - 10f);
			HarborSites.Survey survey = HarborSites.Measure(new Vector2(60f, 0f), Reach, world);
			Assert.Null(survey.Failed);
			Assert.Equal(3f, survey.LandRise, 2);
			world.Height = (float x, float z) => ((x < 0f) ? Water + 3f - x : Water - 10f);
			Assert.Contains("no ground on a Mistlands shore", HarborSites.Measure(new Vector2(60f, 0f), Reach, world).Failed);
		}

		/// <summary>
		/// Checks that the Gate's place has its stairs on land with flat ground past them and heads inland, and that the
		/// Gate itself fits the shore there
		/// </summary>
		[Fact]
		public void FindsTheGateAPlace()
		{
			HarborSites.World world = Coast();
			world.Height = (float x, float z) => Water - Mathf.Clamp(x * 0.1f, -3f, 10f);
			HarborSites.Survey survey = HarborSites.Measure(new Vector2(60f, 0f), Reach, world);
			Assert.Null(survey.Failed);
			Assert.InRange(survey.GateRise, 0f, HarborSites.GateRiseWanted);
			Assert.InRange(world.Height(survey.Gate.x, survey.Gate.y), Water, Water + HarborDeck.DeckAbove);
			Assert.True(survey.GateInland.x < -0.5f);
			Func<Vector3, float?> ground = (Vector3 point) => world.Height(point.x, point.z);
			HarborTryLayout gate = HarborTryLayout.Alone(HarborTryCommand.ReadParts("Gate"), null, (string text) => false);
			Assert.True(HarborSite.OnShore(gate, ground, ground, new List<Vector3>(), new Vector3(survey.Gate.x, 0f, survey.Gate.y), Vector3.right, Water, Water + HarborDeck.DeckAbove, out _, out _));
		}

		/// <summary>
		/// Checks that a shore that's a low ledge under a cliff has no place for the Gate, and a gap in the cliff makes one
		/// </summary>
		[Fact]
		public void KeepsTheGateFromCliffs()
		{
			HarborSites.World world = Coast();
			world.Height = (float x, float z) => ((x >= 0f) ? Water - 10f : ((x > -12f) ? Water + 2f : Water + 9f));
			Assert.Contains("Gate's stairs", HarborSites.Measure(new Vector2(60f, 0f), Reach, world).Failed);
			world.Height = (float x, float z) => ((x >= 0f) ? Water - 10f : ((x > -12f || Mathf.Abs(z - 40f) < 15f) ? Water + 2f : Water + 9f));
			HarborSites.Survey survey = HarborSites.Measure(new Vector2(60f, 0f), Reach, world);
			Assert.Null(survey.Failed);
			Assert.InRange(survey.Gate.y, 25f, 55f);
		}

		/// <summary>
		/// Checks that the Gate's size is what its blueprint has
		/// </summary>
		[Fact]
		public void KnowsTheGatesSize()
		{
			HarborTryLayout gate = HarborTryLayout.Alone(HarborTryCommand.ReadParts("Gate"), null, (string text) => false);
			foreach (HarborStairs stair in HarborStairs.Find(gate.Parts))
			{
				Assert.Equal(HarborSites.GateOut, stair.Next.z - HarborStairs.HalfRun - gate.Shore, 1);
				Assert.Equal(-HarborSites.GateFoot, stair.Next.y + HarborStairs.Drop, 1);
			}
			Assert.Equal(HarborSites.GateDeck, gate.Shore - gate.Min.z, 1);
			float middle = 0f;
			List<HarborStairs> stairs = HarborStairs.Find(gate.Parts);
			stairs.ForEach((HarborStairs stair) => middle += stair.Next.x / stairs.Count);
			Assert.True(middle - gate.Min.x <= HarborSites.GateHalfWidth);
			Assert.True(gate.Max.x - middle <= HarborSites.GateHalfWidth);
		}

		/// <summary>
		/// Checks that good spots come before the rest, the easiest to build on first in each, and that harbors only go
		/// nearer each other in the later steps
		/// </summary>
		[Fact]
		public void PicksGoodSpotsFirst()
		{
			HarborSites.Survey deep = new HarborSites.Survey { Spot = new Vector2(1f, 0f), WaterShare = 0.9f, Depth = 20f, LandRise = 1f };
			HarborSites.Survey shallow = new HarborSites.Survey { Spot = new Vector2(2f, 0f), WaterShare = 0.9f, Depth = 5f, LandRise = 4f };
			HarborSites.Survey rough = new HarborSites.Survey { Spot = new Vector2(3f, 0f), WaterShare = 0.9f, Depth = 3f, LandRise = 12f };
			HarborSites.Survey dry = new HarborSites.Survey { Spot = new Vector2(4f, 0f), WaterShare = 0.55f, Depth = 3f, LandRise = 1f };
			List<CitySites.Tier> tiers = HarborSites.TiersOf(new List<HarborSites.Survey> { deep, rough, shallow, dry });
			Assert.Equal(new List<Vector2> { shallow.Spot, deep.Spot }, tiers[0].Spots);
			Assert.Equal(new List<Vector2> { dry.Spot, shallow.Spot, rough.Spot, deep.Spot }, tiers[1].Spots);
			for (int i = 1; i < tiers.Count; i++)
			{
				Assert.True(tiers[i].Gap <= tiers[i - 1].Gap);
			}
		}
	}
}
