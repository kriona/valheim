using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the points remembered as cut off from where a path search started, which the next search toward them starts
	/// from
	/// </summary>
	public class CutOffTargetsTests
	{
		/// <summary>
		/// Checks that a point remembered counts for points within its reach and not for those past it
		/// </summary>
		[Fact]
		public void NearCountsWithinReach()
		{
			CutOffTargets targets = new CutOffTargets(0.5f, 30f);
			targets.Note(new Vector3(10f, 2f, 10f), 0f);
			Assert.True(targets.Near(new Vector3(10f, 2f, 10f), 1f));
			Assert.True(targets.Near(new Vector3(10.4f, 2f, 10f), 1f));
			Assert.False(targets.Near(new Vector3(10.6f, 2f, 10f), 1f));
			Assert.False(targets.Near(new Vector3(10f, 3f, 10f), 1f));
		}

		/// <summary>
		/// Checks that a point is remembered until its life runs out
		/// </summary>
		[Fact]
		public void PointIsForgottenOnceItsLifeRunsOut()
		{
			CutOffTargets targets = new CutOffTargets(0.5f, 30f);
			targets.Note(Vector3.zero, 5f);
			Assert.True(targets.Near(Vector3.zero, 34.9f));
			Assert.False(targets.Near(Vector3.zero, 35f));
		}

		/// <summary>
		/// Checks that Forget drops the points within reach of the one given and keeps the rest
		/// </summary>
		[Fact]
		public void ForgetDropsOnlyThePointsWithinReach()
		{
			CutOffTargets targets = new CutOffTargets(0.5f, 30f);
			targets.Note(Vector3.zero, 0f);
			targets.Note(new Vector3(5f, 0f, 0f), 0f);
			targets.Forget(new Vector3(0.2f, 0f, 0f));
			Assert.False(targets.Near(Vector3.zero, 1f));
			Assert.True(targets.Near(new Vector3(5f, 0f, 0f), 1f));
			Assert.Equal(1, targets.Count);
		}

		/// <summary>
		/// Checks that noting a point drops the points whose time ran out and replaces one within its reach, so the list
		/// doesn't grow with the same point
		/// </summary>
		[Fact]
		public void NoteDropsExpiredAndNearbyPoints()
		{
			CutOffTargets targets = new CutOffTargets(0.5f, 30f);
			targets.Note(new Vector3(20f, 0f, 0f), 0f);
			targets.Note(Vector3.zero, 10f);
			targets.Note(new Vector3(0.1f, 0f, 0f), 20f);
			Assert.Equal(2, targets.Count);
			targets.Note(new Vector3(40f, 0f, 0f), 31f);
			Assert.Equal(2, targets.Count);
			Assert.False(targets.Near(new Vector3(20f, 0f, 0f), 31f));
			Assert.True(targets.Near(Vector3.zero, 49f));
			Assert.False(targets.Near(Vector3.zero, 50f));
		}
	}
}
