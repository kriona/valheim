using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the box the navmesh is kept clear of around a piece to sit on
	/// </summary>
	public class ChairBlockersTests
	{
		/// <summary>
		/// Checks that a chair's box - its seat and its back behind it - reaches SeatMargin past them on every side seen
		/// from above, and no higher or lower than they do
		/// </summary>
		[Fact]
		public void BoxReachesTheMarginPastTheSeatOnEverySide()
		{
			Vector3 min = new Vector3(-0.275f, 0f, -0.305f);
			Vector3 max = new Vector3(0.275f, 1.22f, 0.255f);
			ChairBlockers.PadBox(min, max, ChairBlockers.SeatMargin, out Vector3 center, out Vector3 size);
			Assert.Equal(0f, center.x, 4);
			Assert.Equal(0.61f, center.y, 4);
			Assert.Equal(-0.025f, center.z, 4);
			Assert.Equal(0.55f + ChairBlockers.SeatMargin * 2f, size.x, 4);
			Assert.Equal(1.22f, size.y, 4);
			Assert.Equal(0.56f + ChairBlockers.SeatMargin * 2f, size.z, 4);
		}

		/// <summary>
		/// Checks that the margin keeps a viking's body, a player's 0.49 meters from its middle, clear of a seat at the
		/// navmesh's edge, which is the humanoid agent's 0.4 meters past the box
		/// </summary>
		[Fact]
		public void MarginKeepsABodyClearAtTheNavmeshEdge()
		{
			Assert.True(0.4f + ChairBlockers.SeatMargin >= 0.49f);
		}
	}
}
