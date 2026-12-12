using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the floors two navmesh tiles are joined at along the edge between them
	/// </summary>
	public class NavmeshStitchTests
	{
		/// <summary>
		/// A viking's height, the humanoids' navmesh's agent height
		/// </summary>
		private const float AgentHeight = 1.8f;

		/// <summary>
		/// Checks that the ground under a barracks' raised floor, hit just before the floor, keeps the floor out when
		/// they're gone through in the order given, and is kept out by it from the top down
		/// </summary>
		[Fact]
		public void GroundUnderARaisedFloor()
		{
			List<float> hits = new List<float> { 50.4f, 46.3f, 42.3f, 37f, 38.2f };
			Assert.Equal(new[] { 50.4f, 46.3f, 42.3f, 37f }, NavmeshStitch.Floors(hits, AgentHeight, false));
			Assert.Equal(new[] { 50.4f, 46.3f, 42.3f, 38.2f }, NavmeshStitch.Floors(hits, AgentHeight, true));
		}

		/// <summary>
		/// Checks that hits already from the top down keep the same floors either way, a viking's height apart
		/// </summary>
		[Fact]
		public void InOrderAlready()
		{
			List<float> hits = new List<float> { 46.3f, 45f, 42.3f, 38.2f, 37f };
			Assert.Equal(NavmeshStitch.Floors(hits, AgentHeight, true), NavmeshStitch.Floors(hits, AgentHeight, false));
			Assert.Equal(new[] { 46.3f, 42.3f, 38.2f }, NavmeshStitch.Floors(hits, AgentHeight, true));
		}

		/// <summary>
		/// Checks that a surface more than a viking's height below the last is kept, and one less isn't
		/// </summary>
		[Fact]
		public void KeptAtAVikingsHeight()
		{
			Assert.True(NavmeshStitch.Kept(39.9f, 41.8f, AgentHeight));
			Assert.False(NavmeshStitch.Kept(40.1f, 41.8f, AgentHeight));
			Assert.True(NavmeshStitch.Kept(37f, 6000f, AgentHeight));
		}
	}
}
