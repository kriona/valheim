using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which spots an Ashlands city could stand on, and the order they're picked in
	/// </summary>
	public class AshlandsSitesTests
	{
		private const float Water = 30f;
		private const float Reach = AshlandsSites.DefaultReach;

		/// <summary>
		/// Makes a world that's flat Ashlands everywhere, 5 meters over the water and with no lava
		/// </summary>
		/// <returns>The world</returns>
		private static AshlandsSites.World Flat()
		{
			return(new AshlandsSites.World
			{
				Water = Water,
				Height = (float x, float z) => Water + 5f,
				Biome = (float x, float z) => Heightmap.Biome.AshLands,
				Lava = (float x, float z) => false
			});
		}

		/// <summary>
		/// Checks that flat Ashlands with no lava is a good spot
		/// </summary>
		[Fact]
		public void TakesFlatGround()
		{
			AshlandsSites.Survey survey = AshlandsSites.Measure(Vector2.zero, Reach, Flat());
			Assert.Null(survey.Failed);
			Assert.Equal(Water + 5f, survey.Level, 3);
			Assert.Equal(0f, survey.GroundRise, 3);
			Assert.Equal(0f, survey.BankRise, 3);
			Assert.Equal(0f, survey.LavaShare);
			Assert.True(AshlandsSites.IsGood(survey));
		}

		/// <summary>
		/// Checks that lava never turns a spot down, and that one with a lot of it isn't a good one
		/// </summary>
		[Fact]
		public void CountsTheLava()
		{
			AshlandsSites.World world = Flat();
			world.Lava = (float x, float z) => x > 1f;
			AshlandsSites.Survey survey = AshlandsSites.Measure(Vector2.zero, Reach, world);
			Assert.Null(survey.Failed);
			Assert.InRange(survey.LavaShare, 0.45f, 0.5f);
			Assert.False(AshlandsSites.IsGood(survey));
			// Lava past the city's ground doesn't count
			Assert.Equal(0f, AshlandsSites.Measure(new Vector2(-Reach - 10f, 0f), Reach, world).LavaShare);
		}

		/// <summary>
		/// Checks that a spot is turned down with its middle or any of its ground in the water, and not for water past it
		/// </summary>
		[Fact]
		public void KeepsOutOfTheWater()
		{
			AshlandsSites.World world = Flat();
			world.Height = (float x, float z) => ((x > 0f) ? Water - 3f : Water + 5f);
			Assert.NotNull(AshlandsSites.Measure(new Vector2(20f, 0f), Reach, world).Failed);
			Assert.NotNull(AshlandsSites.Measure(new Vector2(-Reach + 15f, 0f), Reach, world).Failed);
			AshlandsSites.Survey survey = AshlandsSites.Measure(new Vector2(-Reach - 5f, 0f), Reach, world);
			Assert.Null(survey.Failed);
			// A bank running into the water ends at the water's edge
			Assert.Equal(5f, survey.BankRise, 3);
		}

		/// <summary>
		/// Checks that a spot is turned down out of the Ashlands, and where a zone under it takes in another biome from a
		/// corner
		/// </summary>
		[Fact]
		public void KeepsInTheAshlands()
		{
			AshlandsSites.World world = Flat();
			world.Biome = (float x, float z) => ((x < 0f) ? Heightmap.Biome.AshLands : Heightmap.Biome.Ocean);
			Assert.NotNull(AshlandsSites.Measure(new Vector2(20f, 0f), Reach, world).Failed);
			// The zone its east edge is in has its corner at 32, past the edge of the Ashlands
			Assert.NotNull(AshlandsSites.Measure(new Vector2(-Reach - 5f, 0f), Reach, world).Failed);
			Assert.Null(AshlandsSites.Measure(new Vector2(-Reach - 40f, 0f), Reach, world).Failed);
		}

		/// <summary>
		/// Checks that the spots are picked by how little lava they have and then how flat the ground around them is, the
		/// good ones in a step before the rest
		/// </summary>
		[Fact]
		public void PicksTheLeastLavaFirst()
		{
			List<CitySites.Tier> tiers = AshlandsSites.TiersOf(new List<AshlandsSites.Survey>
			{
				new AshlandsSites.Survey { Spot = new Vector2(1f, 0f), LavaShare = 0.5f },
				new AshlandsSites.Survey { Spot = new Vector2(2f, 0f), LavaShare = 0.1f, BankRise = 4f },
				new AshlandsSites.Survey { Spot = new Vector2(3f, 0f), LavaShare = 0.1f, BankRise = 2f },
				new AshlandsSites.Survey { Spot = new Vector2(4f, 0f), LavaShare = 0.05f, BankRise = CitySites.BankRise + 1f }
			});
			Assert.Equal(new[] { 3f, 2f }, tiers[0].Spots.ConvertAll((Vector2 spot) => spot.x));
			Assert.Equal(new[] { 4f, 3f, 2f, 1f }, tiers[1].Spots.ConvertAll((Vector2 spot) => spot.x));
			Assert.True(tiers[2].Gap < tiers[1].Gap);
		}
	}
}
