using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests telling the small groups of pieces standing on their own, like a signpost, which ride the village's ground
	/// as it's flattened, from the larger ones the ground under is kept for, like a house or a fence
	/// </summary>
	public class LooseGroupsTests
	{
		/// <summary>
		/// Works out which pieces stand in small groups, with the village's own distances
		/// </summary>
		/// <param name="pieces">Each piece's middle and how far it reaches from it</param>
		/// <returns>Whether each is in a small group</returns>
		private static List<bool> Loose(params (Vector3 Center, float Radius)[] pieces)
		{
			List<Vector3> centers = new List<Vector3>();
			List<float> radii = new List<float>();
			foreach ((Vector3 center, float radius) in pieces)
			{
				centers.Add(center);
				radii.Add(radius);
			}
			return(VillagePaths.LooseGroups(centers, radii, VillagePaths.LooseLink, VillagePaths.LooseReach));
		}

		/// <summary>
		/// Checks that a signpost - a post with two signs on it - is a small group, and rides the ground
		/// </summary>
		[Fact]
		public void SignpostsRideTheGround()
		{
			List<bool> loose = Loose((new Vector3(10f, 0f, 10f), 0.15f), (new Vector3(10.3f, 1.5f, 10f), 0.45f), (new Vector3(9.7f, 1.2f, 10f), 0.45f));
			Assert.All(loose, Assert.True);
		}

		/// <summary>
		/// Checks that a row of fence sections touching each other is one group too large to ride the ground, however
		/// small each section is
		/// </summary>
		[Fact]
		public void FencesKeepTheirGround()
		{
			List<bool> loose = Loose((new Vector3(0f, 0f, 0f), 1f), (new Vector3(2f, 0f, 0f), 1f), (new Vector3(4f, 0f, 0f), 1f));
			Assert.All(loose, Assert.False);
		}

		/// <summary>
		/// Checks that a small piece standing beside a house is part of the house's group and keeps its ground, while
		/// one standing apart rides it
		/// </summary>
		[Fact]
		public void PiecesBesideAHouseKeepTheirGround()
		{
			List<bool> loose = Loose((new Vector3(0f, 0f, 0f), 4f), (new Vector3(4.3f, 0f, 0f), 0.2f), (new Vector3(20f, 0f, 0f), 0.2f));
			Assert.False(loose[0]);
			Assert.False(loose[1]);
			Assert.True(loose[2]);
		}
	}
}
