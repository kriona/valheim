using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how much of the world counts as Mistlands around a harbor
	/// </summary>
	public class HarborBiomeTests
	{
		/// <summary>
		/// Checks whether a point counts as Mistlands
		/// </summary>
		/// <param name="corners">The corners that do</param>
		/// <param name="point">The point, x east and y north</param>
		/// <returns>True when it does</returns>
		private static bool Covers(HashSet<Vector2Int> corners, Vector2 point)
		{
			return(corners.Contains(HarborBiome.NearestCorner(point.x, point.y)));
		}

		/// <summary>
		/// Checks that wherever a harbor lies across the zones and however it's turned, all of every zone it touches
		/// counts as Mistlands, and nothing more than a zone and a half from it does
		/// </summary>
		[Fact]
		public void CoversEveryZoneItTouches()
		{
			for (float x = -5032f; x < -4968f; x += 16f)
			{
				for (float y = 2968f; y < 3032f; y += 16f)
				{
					for (float turn = 0f; turn < 180f; turn += 22.5f)
					{
						CalmWater.Area area = new CalmWater.Area { Middle = new Vector2(x, y), Half = new Vector2(60f, 45f), Turn = turn };
						HashSet<Vector2Int> corners = HarborBiome.Corners(area);
						List<Vector2> points = new List<Vector2>();
						CalmWater.AddPoints(points, area);
						foreach (Vector2 point in points)
						{
							Vector2 low = new Vector2(Mathf.Floor((point.x + 32f) / 64f) * 64f - 32f, Mathf.Floor((point.y + 32f) / 64f) * 64f - 32f);
							Assert.True(Covers(corners, point));
							Assert.True(Covers(corners, low + new Vector2(0.1f, 0.1f)));
							Assert.True(Covers(corners, low + new Vector2(63.9f, 63.9f)));
							Assert.True(Covers(corners, low + new Vector2(63.9f, 0.1f)));
							Assert.True(Covers(corners, low + new Vector2(0.1f, 63.9f)));
						}
						for (float east = -260f; east <= 260f; east += 13f)
						{
							for (float north = -260f; north <= 260f; north += 13f)
							{
								Vector2 point = area.Middle + new Vector2(east, north);
								Assert.True(!Covers(corners, point) || CalmWater.Distance(area, point) < 96f * 1.4143f);
							}
						}
					}
				}
			}
		}

		/// <summary>
		/// Checks that a point goes by the zone corner it's nearest to, which is the southwest one of the zone named
		/// </summary>
		/// <param name="x">The point, east</param>
		/// <param name="z">The point, north</param>
		/// <param name="zoneX">The zone, east</param>
		/// <param name="zoneZ">The zone, north</param>
		[Theory]
		[InlineData(-32f, -32f, 0, 0)]
		[InlineData(-1f, -1f, 0, 0)]
		[InlineData(1f, -1f, 1, 0)]
		[InlineData(32f, 32f, 1, 1)]
		[InlineData(-63f, 65f, 0, 2)]
		[InlineData(-65f, 63f, -1, 1)]
		public void GoesByTheNearestCorner(float x, float z, int zoneX, int zoneZ)
		{
			Assert.Equal(new Vector2Int(zoneX, zoneZ), HarborBiome.NearestCorner(x, z));
		}
	}
}
