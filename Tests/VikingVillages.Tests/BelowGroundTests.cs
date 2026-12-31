using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the log puts a held-up viking below the ground into words (see VillageLife.GroundNote)
	/// </summary>
	public class BelowGroundTests
	{
		/// <summary>
		/// Checks that feet on the terrain, above it or sunk a little into rough ground don't count as below it, and that
		/// feet well under it do
		/// </summary>
		/// <param name="above">How far the feet are above the terrain, in meters</param>
		/// <param name="below">Whether they count as below it</param>
		[Theory]
		[InlineData(2f, false)]
		[InlineData(0f, false)]
		[InlineData(-0.1f, false)]
		[InlineData(-0.3f, true)]
		[InlineData(-3f, true)]
		public void OnlyFeetWellUnderTheTerrainAreBelowIt(float above, bool below)
		{
			Assert.Equal(below, VillageLife.IsBelowGround(above));
		}

		/// <summary>
		/// Checks that the count tells a floor under a roof from the open terrain, and from a viking off the ground
		/// </summary>
		/// <param name="standsOn">What it stands on, or null</param>
		/// <param name="roofed">Whether something is overhead</param>
		/// <param name="expected">The words</param>
		[Theory]
		[InlineData("stone_floor_2x2", true, "on the stone_floor_2x2, something overhead")]
		[InlineData("terrain", false, "on the terrain, open to the sky")]
		[InlineData(null, false, "off the ground, open to the sky")]
		public void ThePlaceSaysWhatItStandsOnAndWhatsOverhead(string standsOn, bool roofed, string expected)
		{
			Assert.Equal(expected, VillageLife.BelowGroundPlace(standsOn, roofed));
		}

		/// <summary>
		/// Checks that a push is told by how far up or down it slopes
		/// </summary>
		/// <param name="x">How far the way goes level</param>
		/// <param name="y">How far it goes up</param>
		/// <param name="expected">The words</param>
		[Theory]
		[InlineData(1f, 0f, "level")]
		[InlineData(0f, 1f, "90 degrees up")]
		[InlineData(0f, -1f, "90 degrees down")]
		[InlineData(1f, -1f, "45 degrees down")]
		public void APushIsToldByItsSlope(float x, float y, string expected)
		{
			Assert.Equal(expected, VillageLife.PushWay(new Vector3(x, y, 0f).normalized));
		}
	}
}
