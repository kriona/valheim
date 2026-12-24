using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests finding the way into ground cut off on foot by the jumps that land on it, on patches of ground 10 meters
	/// wide side by side along x, each cut off from the next on foot
	/// </summary>
	public class JumpWaysTests
	{
		/// <summary>
		/// How many polygons the searches can look through in all when a test isn't about running out
		/// </summary>
		private const int Plenty = 10000;

		/// <summary>
		/// The patch too large to search to its end
		/// </summary>
		private const int LargePatch = 9;

		/// <summary>
		/// How many walks the test has searched for
		/// </summary>
		private int walks;

		/// <summary>
		/// Gives a point on a patch of ground
		/// </summary>
		/// <param name="patch">The patch</param>
		/// <param name="along">How far along the patch the point is, in meters, under 10</param>
		/// <returns>The point</returns>
		private static Vector3 On(int patch, float along = 5f)
		{
			return(new Vector3(patch * 10f + along, 40f, 0f));
		}

		/// <summary>
		/// Makes a jump from one patch to another
		/// </summary>
		/// <param name="from">The patch it's taken from</param>
		/// <param name="to">The patch it lands on</param>
		/// <returns>The jump</returns>
		private static JumpLinks.Link Jump(int from, int to)
		{
			return(new JumpLinks.Link { Start = On(from, 2f), End = On(to, 7f) });
		}

		/// <summary>
		/// Searches for a walk the way the navmesh does - whole on one patch, none between two, and not settled from the
		/// large one to another
		/// </summary>
		/// <param name="from">Where the walk starts</param>
		/// <param name="to">Where it goes</param>
		/// <param name="looked">Set to 10 polygons</param>
		/// <returns>What it found</returns>
		private PathSearch.Way Walk(Vector3 from, Vector3 to, out int looked)
		{
			walks++;
			looked = 10;
			int start = Mathf.FloorToInt(from.x / 10f);
			if (start == Mathf.FloorToInt(to.x / 10f))
			{
				return(PathSearch.Way.Whole);
			}
			return((start == LargePatch) ? PathSearch.Way.Unsettled : PathSearch.Way.None);
		}

		/// <summary>
		/// Looks for the way by jumps from one patch to another
		/// </summary>
		/// <param name="from">The patch it starts on</param>
		/// <param name="to">The patch it goes to</param>
		/// <param name="jumps">The jumps</param>
		/// <returns>What it found</returns>
		private PathSearch.Way Find(int from, int to, params JumpLinks.Link[] jumps)
		{
			PathSearch.Way way = JumpWays.Into(On(from), On(to), new List<JumpLinks.Link>(jumps), Walk, Plenty, out bool ranOut);
			Assert.False(ranOut);
			return(way);
		}

		/// <summary>
		/// Checks that a jump leads the way it goes and not back - as off a ledge too high to jump up onto
		/// </summary>
		[Fact]
		public void AJumpLeadsOnlyTheWayItGoes()
		{
			Assert.Equal(PathSearch.Way.Whole, Find(1, 2, Jump(1, 2)));
			Assert.Equal(PathSearch.Way.None, Find(2, 1, Jump(1, 2)));
		}

		/// <summary>
		/// Checks that jumps landing elsewhere, or landing there from ground the start isn't on, lead nowhere
		/// </summary>
		[Fact]
		public void JumpsElsewhereLeadNowhere()
		{
			Assert.Equal(PathSearch.Way.None, Find(1, 2));
			Assert.Equal(PathSearch.Way.None, Find(1, 2, Jump(1, 3), Jump(4, 2)));
		}

		/// <summary>
		/// Checks that one jump after another is followed back, whichever order they come in
		/// </summary>
		[Fact]
		public void FollowsJumpsOneAfterAnother()
		{
			Assert.Equal(PathSearch.Way.Whole, Find(1, 4, Jump(3, 4), Jump(2, 3), Jump(1, 2)));
			Assert.Equal(PathSearch.Way.Whole, Find(1, 4, Jump(1, 2), Jump(2, 3), Jump(3, 4)));
		}

		/// <summary>
		/// Checks that jumps back and forth between patches that lead nowhere else end the search
		/// </summary>
		[Fact]
		public void JumpsRoundInACircleEnd()
		{
			Assert.Equal(PathSearch.Way.None, Find(1, 2, Jump(2, 3), Jump(3, 2), Jump(3, 4), Jump(4, 3), Jump(2, 2)));
		}

		/// <summary>
		/// Checks that a jump from ground too large to search to its end leaves it unsettled
		/// </summary>
		[Fact]
		public void AJumpFromLargeGroundIsUnsettled()
		{
			Assert.Equal(PathSearch.Way.Unsettled, Find(1, 2, Jump(LargePatch, 2)));
			Assert.Equal(PathSearch.Way.Whole, Find(LargePatch, 2, Jump(LargePatch, 2)));
		}

		/// <summary>
		/// Checks that the searches stop once they've looked through as many polygons as they can, saying so, rather than
		/// trying every jump in a city
		/// </summary>
		[Fact]
		public void StopsOnceItRunsOut()
		{
			List<JumpLinks.Link> jumps = new List<JumpLinks.Link>();
			for (int i = 0; i < 500; i++)
			{
				jumps.Add(Jump(3, 4));
			}
			jumps.Add(Jump(1, 2));
			int each = 10 + JumpWays.SearchCost;
			Assert.Equal(PathSearch.Way.None, JumpWays.Into(On(1), On(2), jumps, Walk, each * 20, out bool ranOut));
			Assert.True(ranOut);
			Assert.Equal(20, walks);
		}
	}
}
