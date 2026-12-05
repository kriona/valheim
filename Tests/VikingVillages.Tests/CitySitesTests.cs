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
		/// Checks that the zone corners listed for a city's site are every corner of every zone under its ground, each
		/// once, so no point of its ground can take its biome from a corner left unchecked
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
			List<Vector2> corners = CitySites.ZoneCorners(spot);
			Assert.Equal(corners.Count, new HashSet<Vector2>(corners).Count);
			for (float dx = -CitySites.SiteReach; dx <= CitySites.SiteReach + 0.001f; dx += 5f)
			{
				for (float dz = -CitySites.SiteReach; dz <= CitySites.SiteReach + 0.001f; dz += 5f)
				{
					Vector2 middle = CityGround.ZoneMiddle(new Vector2Int(CityGround.ZoneOf(x + dx), CityGround.ZoneOf(z + dz)));
					float half = ZoneSystem.c_ZoneSizeHalf;
					foreach (Vector2 corner in new[] { middle + new Vector2(-half, -half), middle + new Vector2(half, -half), middle + new Vector2(-half, half), middle + new Vector2(half, half) })
					{
						Assert.Contains(corner, corners);
					}
				}
			}
		}
	}
}
