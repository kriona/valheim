using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a held-up viking counts as caught in a pocket between furniture and a wall, and the spots around it
	/// looked at for the room's floor
	/// </summary>
	public class PocketsTests
	{
		/// <summary>
		/// Checks that a viking counts as caught only with the nearest navmesh well off and past a wall - as between a bed,
		/// a bench and a forge's outer wall, 1.4m from the navmesh outside - and not at the navmesh's edge, or in the strip
		/// beside a moat, which sees the navmesh over the farm's fence
		/// </summary>
		/// <param name="toNavmesh">How far the nearest navmesh is</param>
		/// <param name="inSight">Whether it's in sight</param>
		/// <param name="caught">Whether the viking is caught</param>
		[Theory]
		[InlineData(1.4f, false, true)]
		[InlineData(1.2f, true, false)]
		[InlineData(0.3f, false, false)]
		[InlineData(Pockets.Edge, false, false)]
		public void CaughtPastAWall(float toNavmesh, bool inSight, bool caught)
		{
			Assert.Equal(caught, Pockets.Caught(toNavmesh, inSight));
		}

		/// <summary>
		/// Checks that the spots go out ring by ring to Reach, at the height the viking stands at
		/// </summary>
		[Fact]
		public void SpotsNearestRingFirst()
		{
			Vector3 feet = new Vector3(-1160.2f, 43.6f, -1231.1f);
			List<Vector3> spots = Pockets.Spots(feet);
			Assert.Equal(6 * Pockets.Sides, spots.Count);
			for (int i = 0; i < spots.Count; i++)
			{
				float off = new Vector2(spots[i].x - feet.x, spots[i].z - feet.z).magnitude;
				Assert.Equal((i / Pockets.Sides + 1) * Pockets.Step, off, 2);
				Assert.Equal(feet.y, spots[i].y);
			}
		}
	}
}
