using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a village's training circle - which villages can have one, where its dummy stands and faces, how long the
	/// dummy spars with whoever hit it, and the dummy as a piece to build back
	/// </summary>
	public class VillageTrainingTests
	{
		/// <summary>
		/// Checks that villages from the Black Forest on can have a training circle, and the Meadows' can't
		/// </summary>
		[Fact]
		public void CirclesFromTheBlackForestOn()
		{
			Assert.False(VillageTraining.GetsCircle(ResourceBook.Meadows));
			Assert.True(VillageTraining.GetsCircle(ResourceBook.BlackForest));
			Assert.True(VillageTraining.GetsCircle(ResourceBook.DeepNorth));
		}

		/// <summary>
		/// Checks that the dummy stands on the far side of the circle from where its path comes in, inside the circle,
		/// facing its middle
		/// </summary>
		[Fact]
		public void DummyStandsOnTheFarSideFacingIn()
		{
			Vector3 center = new Vector3(10f, 2f, 5f);
			Vector3 dummy = VillageTraining.DummySpot(center, new Vector3(30f, 0f, 5f), out float yaw);
			Assert.True(dummy.x < center.x, "the dummy at " + dummy + " stands on the side the path comes in from");
			Assert.Equal(center.z, dummy.z, 3);
			Assert.InRange(Utils.DistanceXZ(dummy, center), 1f, VillageTraining.CircleRadius);
			Assert.Equal(90f, yaw, 3);
			// Facing the way the yaw turns it, the dummy looks at the circle's middle
			Vector3 facing = new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(yaw * Mathf.Deg2Rad));
			Vector3 toMiddle = (center - dummy);
			toMiddle.y = 0f;
			Assert.True(Vector3.Dot(facing, toMiddle.normalized) > 0.999f, "the dummy faces away from the circle's middle");
		}

		/// <summary>
		/// Checks that a path coming in from the middle itself still puts the dummy inside the circle, facing north
		/// </summary>
		[Fact]
		public void DummyStandsWithAPathFromTheMiddle()
		{
			Vector3 dummy = VillageTraining.DummySpot(Vector3.zero, Vector3.zero, out float yaw);
			Assert.Equal(0f, yaw, 3);
			Assert.True(dummy.z < 0f);
			Assert.InRange(Utils.DistanceXZ(dummy, Vector3.zero), 1f, VillageTraining.CircleRadius);
		}

		/// <summary>
		/// Checks that the dummy spars with someone for SparTime seconds after they last hit it, and no longer
		/// </summary>
		[Fact]
		public void SparsForAWhileAfterAHit()
		{
			Assert.True(VillageTraining.StillSparring(100f, 100f));
			Assert.True(VillageTraining.StillSparring(100f, 100f + VillageTraining.SparTime));
			Assert.False(VillageTraining.StillSparring(100f, 100.5f + VillageTraining.SparTime));
		}

		/// <summary>
		/// Checks that the dummy is told apart from the village's other pieces to build back
		/// </summary>
		[Fact]
		public void DummyIsToldApartFromPieces()
		{
			Assert.True(VillageTraining.IsDummyRecord(new PieceRecord { Prefab = VillageTraining.DummyPrefab.GetStableHashCode() }));
			Assert.False(VillageTraining.IsDummyRecord(new PieceRecord { Prefab = "wood_wall".GetStableHashCode() }));
		}
	}
}
