using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when the navmesh around a piece of a city's gates that moved is built again (see CityGateNavmesh)
	/// </summary>
	public class CityGateNavmeshTests
	{
		/// <summary>
		/// Checks that a piece looking settled before its animator has had time to start moving it waits
		/// </summary>
		[Fact]
		public void WaitsForAnimationToStart()
		{
			Assert.False(CityGateNavmesh.Due(true, 100f, 100f));
			Assert.False(CityGateNavmesh.Due(true, 100f, 100f + CityGateNavmesh.SettleMin - 0.01f));
			Assert.True(CityGateNavmesh.Due(true, 100f, 100f + CityGateNavmesh.SettleMin));
		}

		/// <summary>
		/// Checks that a piece still moving waits until it settles, or until the cap has passed
		/// </summary>
		[Fact]
		public void WaitsWhileMovingUpToTheCap()
		{
			Assert.False(CityGateNavmesh.Due(false, 100f, 102f));
			Assert.False(CityGateNavmesh.Due(false, 100f, 100f + CityGateNavmesh.SettleCap - 0.01f));
			Assert.True(CityGateNavmesh.Due(false, 100f, 100f + CityGateNavmesh.SettleCap));
			Assert.True(CityGateNavmesh.Due(true, 100f, 102f));
		}
	}
}
