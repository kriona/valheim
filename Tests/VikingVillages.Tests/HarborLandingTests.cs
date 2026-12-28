using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the check of the ground past a harbor's stairs
	/// </summary>
	public class HarborLandingTests
	{
		private const float Lowest = 30f;

		/// <summary>
		/// Works out how much the ground north of 0 rises and falls
		/// </summary>
		/// <param name="ground">The ground's height by x and z</param>
		/// <param name="foot">The height of the last stair's foot, under the ground unless given</param>
		/// <returns>How much, infinite when it can't be walked</returns>
		private static float Rise(System.Func<float, float, float?> ground, float foot = 0f)
		{
			return(HarborLanding.Rise((Vector3 point) => ground(point.x, point.z), new Vector3(0f, foot, 0f), Vector3.forward, Lowest));
		}

		/// <summary>
		/// Checks that stairs that come down onto the edge of a bank pass, over water or not, and those that end inside
		/// one don't, however flat it is on top
		/// </summary>
		[Fact]
		public void KeepsStairsOutOfBanks()
		{
			System.Func<float, float, float?> bank = (float x, float z) => ((z > -1f) ? 33f : 20f);
			Assert.Equal(0f, Rise(bank, 33f));
			Assert.Equal(0f, Rise(bank, 32.5f));
			Assert.True(float.IsInfinity(Rise(bank, 31f)));
		}

		/// <summary>
		/// Checks that a slope up to the steepest allowed is measured, and a steeper one can't be walked, along the way
		/// inland, against it or across it
		/// </summary>
		[Fact]
		public void MeasuresSlopes()
		{
			Assert.Equal(0f, Rise((float x, float z) => 31f));
			Assert.Equal(HarborLanding.Inland * 0.4f, Rise((float x, float z) => 31f + z * 0.4f), 3);
			Assert.Equal(HarborLanding.Inland * 0.4f, Rise((float x, float z) => 45f - z * 0.4f), 3);
			Assert.Equal(HarborLanding.HalfWidth * 0.8f, Rise((float x, float z) => 40f + x * 0.4f), 3);
			Assert.True(float.IsInfinity(Rise((float x, float z) => 31f + z * 0.6f)));
			Assert.True(float.IsInfinity(Rise((float x, float z) => 45f - z * 0.6f)));
			Assert.True(float.IsInfinity(Rise((float x, float z) => 40f + x * 0.6f)));
		}

		/// <summary>
		/// Checks that a cliff in the way or a drop rules the ground out, and one past the strip or behind the stairs
		/// doesn't
		/// </summary>
		/// <param name="at">How far inland the cliff is</param>
		/// <param name="height">How high it stands over the ground, or how far it drops</param>
		/// <param name="blocks">Whether it rules the ground out</param>
		[Theory]
		[InlineData(1f, 10f, true)]
		[InlineData(9f, 10f, true)]
		[InlineData(15.5f, 10f, true)]
		[InlineData(9f, -5f, true)]
		[InlineData(17f, 10f, false)]
		public void KeepsFromCliffs(float at, float height, bool blocks)
		{
			Assert.Equal(blocks, float.IsInfinity(Rise((float x, float z) => 40f + ((z > at) ? height : 0f))));
		}

		/// <summary>
		/// Checks that ground under the water or that hasn't loaded rules it out
		/// </summary>
		[Fact]
		public void NeedsKnownDryGround()
		{
			Assert.True(float.IsInfinity(Rise((float x, float z) => 31f - z * 0.1f)));
			Assert.True(float.IsInfinity(Rise((float x, float z) => ((z > 10f) ? (float?)null : 31f))));
		}
	}
}
