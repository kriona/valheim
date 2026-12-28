using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests where a city's site is checked
	/// </summary>
	public class CitySitesTests
	{
		/// <summary>
		/// Checks that the zone corners listed for the ground under a city's walls and moat are every corner of every zone
		/// under it, each once, so no point of that ground can take its biome from a corner left unchecked
		/// </summary>
		/// <param name="x">The city's middle's x</param>
		/// <param name="z">Its z</param>
		[Theory]
		[InlineData(0f, 0f)]
		[InlineData(1234.5f, -876.2f)]
		[InlineData(-31.9f, 32f)]
		public void ListsEveryZoneCorner(float x, float z)
		{
			Vector2 spot = new Vector2(x, z);
			float reach = CitySites.PlainsReach;
			List<Vector2> corners = CitySites.ZoneCorners(spot - Vector2.one * reach, spot + Vector2.one * reach);
			Assert.Equal(corners.Count, new HashSet<Vector2>(corners).Count);
			for (float dx = -reach; dx <= reach + 0.001f; dx += 5f)
			{
				for (float dz = -reach; dz <= reach + 0.001f; dz += 5f)
				{
					Vector2 middle = CityGround.ZoneMiddle(new Vector2Int(CityGround.ZoneOf(x + dx), CityGround.ZoneOf(z + dz)));
					float half = ZoneSystem.c_ZoneSizeHalf;
					foreach (Vector2 corner in new[] { middle + new Vector2(-half, -half), middle + new Vector2(half, -half), middle + new Vector2(-half, half), middle + new Vector2(half, half) })
					{
						Assert.Contains(corner, corners);
					}
				}
			}
			// Filling a list used before empties it first
			List<Vector2> filled = new List<Vector2> { new Vector2(1f, 1f) };
			CitySites.ZoneCorners(spot - Vector2.one * reach, spot + Vector2.one * reach, filled);
			Assert.Equal(corners, filled);
		}

		/// <summary>
		/// Checks that two cities RunGap apart stand far enough that the area the game runs around a ward at the edge of
		/// one, from anywhere in its zone, never comes within a zone of the other's ground, and that the world's cities
		/// keep at least that far apart
		/// </summary>
		[Fact]
		public void RunGapKeepsCitiesApart()
		{
			float zone = ZoneSystem.c_ZoneSize;
			// A ward at the near edge of one city, at the far corner of its zone, with the area 1.5 zones out from the
			// zone's middle, reaching to the square's corner
			float wardAreaReach = Mathf.Sqrt(2f) * 2f * zone;
			float nearestReach = CitySites.SiteReach + wardAreaReach;
			Assert.True(CitySites.RunGap - nearestReach >= CitySites.SiteReach + zone);
			Assert.True(CitySites.LeastCityGap >= CitySites.RunGap);
			Assert.True(CitySites.NearCityGap >= CitySites.LeastCityGap);
		}

		/// <summary>
		/// Checks that a city is refused nearer another than RunGap, saying how far to move, and allowed from RunGap out
		/// </summary>
		[Fact]
		public void RefusesCityWithinRunGap()
		{
			Vector3 other = new Vector3(-3100f, 35f, 3250f);
			string near = CitySpawnCommand.CityTooNear(other, false, new Vector3(-2675f, 38f, 3021f), CitySites.RunGap);
			Assert.NotNull(near);
			Assert.Contains("483 meters away", near);
			Assert.Contains(CitySites.RunGap.ToString("F0"), near);
			Assert.Contains("city's layout", CitySpawnCommand.CityTooNear(other, true, other + new Vector3(100f, 0f, 0f), CitySites.RunGap));
			Vector3 atGap = other + new Vector3(CitySites.RunGap, 50f, 0f);
			Assert.Null(CitySpawnCommand.CityTooNear(other, false, atGap, CitySites.RunGap));
			Assert.NotNull(CitySpawnCommand.CityTooNear(other, false, atGap, CitySize.RunGap(CitySize.Usual, CitySize.Largest)));
		}
	}
}
