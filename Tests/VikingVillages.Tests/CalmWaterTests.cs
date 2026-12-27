using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how small the waves are in and around an area of calm water, and how areas are kept in global keys
	/// </summary>
	public class CalmWaterTests
	{
		/// <summary>
		/// Makes a list of one area the size of the test harbor with its boats
		/// </summary>
		/// <param name="x">Its middle, east</param>
		/// <param name="y">Its middle, north</param>
		/// <param name="turn">How far it's turned, in degrees</param>
		/// <returns>The list</returns>
		private static List<CalmWater.Area> Harbor(float x, float y, float turn)
		{
			return(new List<CalmWater.Area> { new CalmWater.Area { Middle = new Vector2(x, y), Half = new Vector2(34f, 15f), Turn = turn } });
		}

		/// <summary>
		/// Works out the waves' size at a point
		/// </summary>
		/// <param name="limits">The corners' lowered depths</param>
		/// <param name="point">The point</param>
		/// <returns>Their share of their full size</returns>
		private static float Share(Dictionary<Vector2Int, float> limits, Vector2 point)
		{
			return(CalmWater.Share(limits, point, new float[4], out Vector2Int _));
		}

		/// <summary>
		/// Checks that wherever a harbor lies across the zones and however it's turned, the waves are small all over it
		/// and back to nearly their full size 150 meters from its middle
		/// </summary>
		[Fact]
		public void KeepsWavesSmallOnlyAroundTheHarbor()
		{
			for (float x = -32f; x < 32f; x += 8f)
			{
				for (float y = -32f; y < 32f; y += 8f)
				{
					for (float turn = 0f; turn < 180f; turn += 30f)
					{
						List<CalmWater.Area> areas = Harbor(x, y, turn);
						Dictionary<Vector2Int, float> limits = CalmWater.Limits(areas);
						List<Vector2> points = new List<Vector2>();
						CalmWater.AddPoints(points, areas[0]);
						foreach (Vector2 point in points)
						{
							Assert.InRange(Share(limits, point), 0f, CalmWater.WaveShare + 0.01f);
						}
						foreach (Vector2 way in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
						{
							Assert.InRange(Share(limits, areas[0].Middle + way * 150f), 0.9f, 1.001f);
						}
					}
				}
			}
		}

		/// <summary>
		/// Checks that two areas near each other are both calm
		/// </summary>
		[Fact]
		public void KeepsEveryAreaCalm()
		{
			List<CalmWater.Area> areas = Harbor(0f, 0f, 0f);
			areas.AddRange(Harbor(90f, 20f, 45f));
			Dictionary<Vector2Int, float> limits = CalmWater.Limits(areas);
			Assert.InRange(Share(limits, areas[0].Middle), 0f, CalmWater.WaveShare + 0.01f);
			Assert.InRange(Share(limits, areas[1].Middle), 0f, CalmWater.WaveShare + 0.01f);
		}

		/// <summary>
		/// Checks that with no areas the waves keep their full size
		/// </summary>
		[Fact]
		public void NothingIsCalmWithoutAreas()
		{
			Assert.Empty(CalmWater.Limits(new List<CalmWater.Area>()));
		}

		/// <summary>
		/// Checks that an area's points reach its edges, turned from east toward north
		/// </summary>
		[Fact]
		public void PointsFollowTheTurn()
		{
			List<Vector2> points = new List<Vector2>();
			CalmWater.AddPoints(points, Harbor(100f, 200f, 90f)[0]);
			Assert.Equal(234f, Mathf.Max(points.ConvertAll((Vector2 point) => point.y).ToArray()), 2);
			Assert.Equal(115f, Mathf.Max(points.ConvertAll((Vector2 point) => point.x).ToArray()), 2);
		}

		/// <summary>
		/// Checks that the distance to an area is measured from its edges as it's turned, and is 0 inside it
		/// </summary>
		/// <param name="x">The point, east</param>
		/// <param name="y">The point, north</param>
		/// <param name="expected">How far it is</param>
		[Theory]
		[InlineData(100f, 230f, 0f)]
		[InlineData(100f, 244f, 10f)]
		[InlineData(135f, 200f, 20f)]
		[InlineData(118f, 238f, 5f)]
		public void MeasuresFromTheEdges(float x, float y, float expected)
		{
			Assert.Equal(expected, CalmWater.Distance(Harbor(100f, 200f, 90f)[0], new Vector2(x, y)), 2);
		}

		/// <summary>
		/// Checks that an area reads back from its global key to the meter, never smaller, and that the key survives the
		/// game's changes to one - put in lower case, with everything past a space taken for its value
		/// </summary>
		[Fact]
		public void KeyReadsBack()
		{
			string key = CalmWater.Key(new CalmWater.Area { Middle = new Vector2(-1234.4f, 5678.6f), Half = new Vector2(33.2f, 15f), Turn = -120.3f });
			Assert.Equal(key.ToLower(), key);
			Assert.DoesNotContain(' ', key);
			Assert.True(CalmWater.TryRead(key, out CalmWater.Area area));
			Assert.Equal(new Vector2(-1234f, 5679f), area.Middle);
			Assert.Equal(new Vector2(34f, 15f), area.Half);
			Assert.Equal(-120f, area.Turn);
		}

		/// <summary>
		/// Checks that other global keys and broken ones aren't read as areas
		/// </summary>
		/// <param name="key">The key</param>
		[Theory]
		[InlineData("defeated_eikthyr")]
		[InlineData("kriona.vikingvillages.calmwater")]
		[InlineData("kriona.vikingvillages.calmwater:1:2:3")]
		[InlineData("kriona.vikingvillages.calmwater:1:two:3:4:5")]
		public void OtherKeysAreNoAreas(string key)
		{
			Assert.False(CalmWater.TryRead(key, out CalmWater.Area _));
		}
	}
}
