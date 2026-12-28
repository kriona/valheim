using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a mage casts and when it takes its knife instead to spare the village's building pieces
	/// </summary>
	public class CastRulesTests
	{
		/// <summary>
		/// Checks what a cast does to the pieces it hits, by the health they have, in whatever order they're found
		/// </summary>
		/// <param name="healths">The share of its health each has</param>
		/// <param name="expected">What the cast does, as a CastHarm</param>
		[Theory]
		[InlineData(new float[0], (int)CastHarm.None)]
		[InlineData(new[] { 1f }, (int)CastHarm.Sound)]
		[InlineData(new[] { 1f, 0.5f }, (int)CastHarm.Sound)]
		[InlineData(new[] { 0.49f }, (int)CastHarm.Worn)]
		[InlineData(new[] { 1f, 0.2f, 1f }, (int)CastHarm.Worn)]
		public void OneWornPieceMakesACastHarmful(float[] healths, int expected)
		{
			CastHarm harm = CastHarm.None;
			foreach (float health in healths)
			{
				harm = CastRules.With(harm, health);
			}
			Assert.Equal((CastHarm)expected, harm);
		}

		/// <summary>
		/// Checks that a mage casts over sound pieces, and takes its knife to spare a worn one from any distance, or when
		/// an enemy it has no clear shot at is up close
		/// </summary>
		/// <param name="harm">What the cast would do to the pieces, as a CastHarm</param>
		/// <param name="clear">Whether enough of its shots would hit</param>
		/// <param name="close">Whether the enemy is up close</param>
		/// <param name="expected">Whether it takes its knife</param>
		[Theory]
		[InlineData((int)CastHarm.None, true, false, false)]
		[InlineData((int)CastHarm.None, true, true, false)]
		[InlineData((int)CastHarm.Sound, true, true, false)]
		[InlineData((int)CastHarm.Sound, false, false, false)]
		[InlineData((int)CastHarm.None, false, true, true)]
		[InlineData((int)CastHarm.Worn, true, false, true)]
		[InlineData((int)CastHarm.Worn, false, true, true)]
		public void MagesTakeTheirKnifeOnlyWithNoShotToTake(int harm, bool clear, bool close, bool expected)
		{
			Assert.Equal(expected, CastRules.TakesKnife((CastHarm)harm, clear, close, false));
		}

		/// <summary>
		/// Checks that a mage fighting for its life casts whatever that does to the pieces, and takes its knife only when
		/// an enemy it has no clear shot at is up close
		/// </summary>
		/// <param name="harm">What the cast would do to the pieces, as a CastHarm</param>
		[Theory]
		[InlineData((int)CastHarm.None)]
		[InlineData((int)CastHarm.Sound)]
		[InlineData((int)CastHarm.Worn)]
		public void MagesNearDeathCastOverAnyPiece(int harm)
		{
			Assert.True(CastRules.MayCast((CastHarm)harm, true));
			Assert.False(CastRules.TakesKnife((CastHarm)harm, true, true, true));
			Assert.False(CastRules.TakesKnife((CastHarm)harm, false, false, true));
			Assert.True(CastRules.TakesKnife((CastHarm)harm, false, true, true));
		}

		/// <summary>
		/// Checks that the harms go from best to worst, since a mage aims at a weak spot only when it's no worse for the
		/// pieces than aiming at the enemy's middle
		/// </summary>
		[Fact]
		public void HarmsGoFromBestToWorst()
		{
			Assert.True(CastHarm.None < CastHarm.Sound);
			Assert.True(CastHarm.Sound < CastHarm.Worn);
		}
	}
}
