using Kriona.Ground;
using UnityEngine;

namespace KrionaDevTools.Tests
{
	/// <summary>
	/// Tests how a beehive's cover rays drawn with the navmesh are counted against the most its bees allow, and how far
	/// out a clear one is drawn
	/// </summary>
	public class HiveRaysTests
	{
		/// <summary>
		/// Checks the most rays that can be blocked with the bees still happy - those whose share stays under the hive's
		/// most cover, one fewer when the share lands on it exactly, and every ray for a hive with no most cover
		/// </summary>
		/// <param name="maxCover">The hive's most cover</param>
		/// <param name="rays">How many rays there are</param>
		/// <param name="most">The most that can be blocked</param>
		[Theory]
		[InlineData(0.6f, 17, 10)]
		[InlineData(0.25f, 17, 4)]
		[InlineData(0.5f, 4, 1)]
		[InlineData(1f, 17, 16)]
		[InlineData(0f, 17, 17)]
		[InlineData(0.01f, 17, 0)]
		public void AllowsTheRaysUnderTheMostCover(float maxCover, int rays, int most)
		{
			Assert.Equal(most, HiveRays.MostBlocked(maxCover, rays));
		}

		/// <summary>
		/// Checks that the description says the bees are happy up to the most rays they allow, and too covered past it
		/// </summary>
		[Fact]
		public void SaysWhetherTheBeesAreHappy()
		{
			Assert.Equal("10 of 17 cover rays blocked (59%) - its bees allow 10 (under 60%), so they're happy", HiveRays.Describe(10, 17, 0.6f).Replace(" ", " ").Replace(" %", "%"));
			Assert.EndsWith("so they're too covered", HiveRays.Describe(11, 17, 0.6f));
		}

		/// <summary>
		/// Checks that a clear ray ends as far from the point as the game looks along it - 30 meters along an axis, and
		/// farther slanting along two or all three, since the game's rays aren't normalized
		/// </summary>
		/// <param name="x">How far the ray goes along x</param>
		/// <param name="y">How far it goes along y</param>
		/// <param name="z">How far it goes along z</param>
		/// <param name="reach">How far from the point it ends, in meters</param>
		[Theory]
		[InlineData(0f, 1f, 0f, CoverRays.Reach)]
		[InlineData(-1f, 0f, 0f, CoverRays.Reach)]
		[InlineData(1f, 0f, -1f, 42.426f)]
		[InlineData(0f, 1f, 1f, 42.426f)]
		[InlineData(-1f, 1f, 1f, CoverRays.FarReach)]
		public void DrawsAClearRayAsFarAsTheGameLooks(float x, float y, float z, float reach)
		{
			Vector3 point = new Vector3(100f, 40f, -200f);
			Vector3 direction = new Vector3(x, y, z);
			Vector3 end = CoverRays.ClearEnd(new CoverRays.Ray { Start = point + direction * CoverRays.StartOut, Direction = direction });
			Assert.Equal(reach, (end - point).magnitude, 0.01f);
			Assert.Equal(1f, Vector3.Dot((end - point).normalized, direction.normalized), 0.0001f);
		}
	}
}
