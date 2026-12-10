using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the wolf's lying pose points a leg bone so its far end rests at a height
	/// </summary>
	public class WolfLiePoseTests
	{
		/// <summary>
		/// Checks that a bone reaching down from a joint ends at the height asked for, its length kept, the rest of its
		/// length going the way across asked for
		/// </summary>
		[Fact]
		public void EndRestsAtTheHeight()
		{
			Vector3 across = new Vector3(0f, 0f, 1f);
			Vector3 way = WolfLiePose.Reach(0.4f, 0.5f, 0.1f, across, Vector3.up);
			Assert.Equal(1f, way.magnitude, 4);
			Vector3 end = new Vector3(0f, 0.4f, 0f) + way * 0.5f;
			Assert.Equal(0.1f, end.y, 4);
			Assert.Equal(0.4f, end.z, 4);
			Assert.Equal(0f, end.x, 4);
		}

		/// <summary>
		/// Checks that a bone too short to reach the height points straight down, and one ending as high as its joint
		/// lies straight across
		/// </summary>
		[Fact]
		public void TooShortPointsStraightDown()
		{
			Vector3 across = new Vector3(1f, 0f, 0f);
			Vector3 down = WolfLiePose.Reach(1f, 0.3f, 0.1f, across, Vector3.up);
			Assert.Equal(-1f, down.y, 4);
			Assert.Equal(0f, down.x, 4);
			Vector3 level = WolfLiePose.Reach(0.2f, 0.3f, 0.2f, across, Vector3.up);
			Assert.Equal(1f, level.x, 4);
			Assert.Equal(0f, level.y, 4);
		}
	}
}
