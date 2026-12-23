using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which things lying about a viking looks at as it goes by, from where they were noted to lie
	/// </summary>
	public class LyingNearTests
	{
		private static readonly Vector3 Viking = new Vector3(-1950f, 42f, 6950f);

		/// <summary>
		/// Checks that anything within reach is looked at, right up to the reach and in any direction
		/// </summary>
		[Fact]
		public void WithinReachIsLookedAt()
		{
			Assert.True(VillageLife.MayLieWithin(Viking, Viking, VillageLife.GrabRange));
			Assert.True(VillageLife.MayLieWithin(Viking + Vector3.right * VillageLife.GrabRange, Viking, VillageLife.GrabRange));
			Assert.True(VillageLife.MayLieWithin(Viking + Vector3.down * VillageLife.GrabRange, Viking, VillageLife.GrabRange));
		}

		/// <summary>
		/// Checks that something noted a little past the reach is still looked at, since it may have been pulled nearer,
		/// and something farther off isn't
		/// </summary>
		[Fact]
		public void OnlyTheSlackPastReachIsLookedAt()
		{
			float farthest = VillageLife.GrabRange + VillageLife.SpotSlack;
			Assert.True(VillageLife.MayLieWithin(Viking + Vector3.forward * (farthest - 0.1f), Viking, VillageLife.GrabRange));
			Assert.False(VillageLife.MayLieWithin(Viking + Vector3.forward * (farthest + 0.1f), Viking, VillageLife.GrabRange));
			Assert.False(VillageLife.MayLieWithin(Viking + Vector3.up * (farthest + 0.1f), Viking, VillageLife.GrabRange));
		}
	}
}
