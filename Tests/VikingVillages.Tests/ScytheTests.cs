using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests where a viking's swing of the scythe harvests around (see VillageLife.ScytheMiddle)
	/// </summary>
	public class ScytheTests
	{
		/// <summary>
		/// Checks that a swing harvests around a point out ahead of the viking by the attack's range, raised by its height
		/// and moved right by its offset, as the game's scythe does for a player
		/// </summary>
		[Fact]
		public void HarvestsOutAheadByItsRange()
		{
			Vector3 middle = VillageLife.ScytheMiddle(new Vector3(10f, 2f, 20f), new Vector3(0f, 0f, 1f), new Vector3(1f, 0f, 0f), 1f, 0.5f, 2.5f);
			Assert.Equal(10.5f, middle.x, 4);
			Assert.Equal(3f, middle.y, 4);
			Assert.Equal(22.5f, middle.z, 4);
		}

		/// <summary>
		/// Checks that a swing reaches out its range along the ground the way the viking faces, whatever it looks up or
		/// down at
		/// </summary>
		[Fact]
		public void ReachesAlongTheGround()
		{
			Vector3 forward = new Vector3(1f, 1f, 0f).normalized;
			Vector3 middle = VillageLife.ScytheMiddle(Vector3.zero, forward, new Vector3(0f, 0f, -1f), 0f, 0f, 3f);
			Assert.Equal(3f, middle.x, 4);
			Assert.Equal(0f, middle.y, 4);
			Assert.Equal(0f, middle.z, 4);
		}
	}
}
