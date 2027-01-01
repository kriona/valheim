using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules farms added to the world are placed by in each biome, and how many a biome still needs
	/// </summary>
	public class VillageSiteRulesTests
	{
		/// <summary>
		/// Checks that the villages are added in every biome from the Meadows to the Plains, easiest first
		/// </summary>
		[Fact]
		public void AddsFromTheMeadowsToThePlains()
		{
			Assert.Equal(new[] { Heightmap.Biome.Meadows, Heightmap.Biome.BlackForest, Heightmap.Biome.Swamp, Heightmap.Biome.Mountain, Heightmap.Biome.Plains }, VillageSiteRules.Biomes);
		}

		/// <summary>
		/// Checks that the Meadows, the Black Forest and the Plains keep the game's altitudes and biome area, with the
		/// portal search's looser limit on uneven ground
		/// </summary>
		/// <param name="biome">The biome</param>
		[Theory]
		[InlineData(Heightmap.Biome.Meadows)]
		[InlineData(Heightmap.Biome.BlackForest)]
		[InlineData(Heightmap.Biome.Plains)]
		public void KeepsTheGameRules(Heightmap.Biome biome)
		{
			VillageSiteRules.Rules rules = VillageSiteRules.For(biome);
			Assert.Equal(3f, VillageSiteRules.Altitude(rules.MinAltitude, 3f));
			Assert.Equal(500f, VillageSiteRules.Altitude(rules.MaxAltitude, 500f));
			Assert.Equal(VillagePortalSites.LooseTerrainDelta, rules.LooseDelta);
			Assert.True(rules.BiomeArea);
		}

		/// <summary>
		/// Checks that a Swamp farm's middle can stand just under the water, and keeps the game's highest altitude
		/// </summary>
		[Fact]
		public void LetsSwampFarmsStandLow()
		{
			VillageSiteRules.Rules rules = VillageSiteRules.For(Heightmap.Biome.Swamp);
			Assert.Equal(VillageSiteRules.SwampMinAltitude, VillageSiteRules.Altitude(rules.MinAltitude, 3f));
			Assert.True(VillageSiteRules.SwampMinAltitude < 0f);
			Assert.Equal(500f, VillageSiteRules.Altitude(rules.MaxAltitude, 500f));
			Assert.True(rules.BiomeArea);
		}

		/// <summary>
		/// Checks that a Mountains farm stands at any height, anywhere in its biome, on ground more uneven than any
		/// other biome's
		/// </summary>
		[Fact]
		public void LetsMountainsFarmsStandHighOnRougherGround()
		{
			VillageSiteRules.Rules rules = VillageSiteRules.For(Heightmap.Biome.Mountain);
			Assert.Equal(3f, VillageSiteRules.Altitude(rules.MinAltitude, 3f));
			Assert.True(float.IsPositiveInfinity(VillageSiteRules.Altitude(rules.MaxAltitude, 500f)));
			Assert.True(rules.LooseDelta > VillagePortalSites.LooseTerrainDelta);
			Assert.False(rules.BiomeArea);
		}

		/// <summary>
		/// Checks how many farms a biome still needs, never fewer than none
		/// </summary>
		/// <param name="wanted">How many villages the setting asks for</param>
		/// <param name="have">How many the biome has</param>
		/// <param name="needed">How many more it needs</param>
		[Theory]
		[InlineData(10, 0, 10)]
		[InlineData(10, 7, 3)]
		[InlineData(10, 10, 0)]
		[InlineData(5, 8, 0)]
		[InlineData(0, 0, 0)]
		public void CountsWhatsNeeded(int wanted, int have, int needed)
		{
			Assert.Equal(needed, VillageSiteRules.Needed(wanted, have));
		}

		/// <summary>
		/// Checks that ground of a kind is found anywhere within the distance, off to the side and out at its edge
		/// included, and not past it
		/// </summary>
		[Fact]
		public void FindsGroundWithinTheDistance()
		{
			Assert.True(VillageSiteRules.IsWithin(1000f, -500f, 152f, (float x, float z) => x >= 1151f));
			Assert.False(VillageSiteRules.IsWithin(1000f, -500f, 152f, (float x, float z) => x >= 1153f));
			Assert.True(VillageSiteRules.IsWithin(1000f, -500f, 152f, (float x, float z) => Vector2.Distance(new Vector2(x, z), new Vector2(1090f, -410f)) < 8f));
			// Past the corner of the square around the spot, but not within the distance
			Assert.False(VillageSiteRules.IsWithin(1000f, -500f, 152f, (float x, float z) => x >= 1120f && z >= -380f));
		}

		/// <summary>
		/// Checks which ring around the world's start a distance is in, with none too near the start or too far out
		/// </summary>
		/// <param name="distance">How far from the start</param>
		/// <param name="ring">The ring's index, or -1 for none</param>
		[Theory]
		[InlineData(0f, -1)]
		[InlineData(249f, -1)]
		[InlineData(250f, 0)]
		[InlineData(500f, 0)]
		[InlineData(501f, 1)]
		[InlineData(1500f, 2)]
		[InlineData(1501f, -1)]
		public void FindsTheRingAroundTheStart(float distance, int ring)
		{
			Assert.Equal(ring, VillageSiteRules.FirstRing(distance));
		}

		/// <summary>
		/// Checks that a stream or shallow water can be crossed on foot and a wide stretch of deep water can't
		/// </summary>
		[Fact]
		public void WalksOverStreamsButNotWideWater()
		{
			Vector2 from = new Vector2(0f, 0f);
			Vector2 to = new Vector2(400f, 0f);
			Assert.True(VillageSiteRules.CanWalk(from, to, (float x, float z) => 5f));
			Assert.True(VillageSiteRules.CanWalk(from, to, (float x, float z) => -0.5f));
			Assert.True(VillageSiteRules.CanWalk(from, to, (float x, float z) => ((x > 195f && x < 215f) ? -4f : 5f)));
			Assert.False(VillageSiteRules.CanWalk(from, to, (float x, float z) => ((x > 195f && x < 265f) ? -4f : 5f)));
			Assert.True(VillageSiteRules.CanWalk(from, from, (float x, float z) => 5f));
		}

		/// <summary>
		/// Checks that a spot has to be the gap from every place, and any spot is far enough with no places
		/// </summary>
		[Fact]
		public void KeepsAwayFromPlaces()
		{
			List<Vector2> places = new List<Vector2> { new Vector2(0f, 0f), new Vector2(3000f, 0f) };
			Assert.True(VillageSiteRules.FarFrom(new Vector2(1500f, 0f), places, 1000f));
			Assert.True(VillageSiteRules.FarFrom(new Vector2(1000f, 0f), places, 1000f));
			Assert.False(VillageSiteRules.FarFrom(new Vector2(999f, 0f), places, 1000f));
			Assert.False(VillageSiteRules.FarFrom(new Vector2(2500f, 0f), places, 1000f));
			Assert.True(VillageSiteRules.FarFrom(new Vector2(0f, 0f), new List<Vector2>(), 1000f));
		}
	}
}
