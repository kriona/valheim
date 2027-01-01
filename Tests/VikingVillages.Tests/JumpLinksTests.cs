using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a viking's path goes through a jump link, when its jump counts as made, and how the links are found
	/// and told apart
	/// </summary>
	public class JumpLinksTests
	{
		/// <summary>
		/// A jump up onto a ledge 1 meter high and 1.5 meters out
		/// </summary>
		private static readonly Vector3 Start = new Vector3(100f, 40f, 200f);
		private static readonly Vector3 End = new Vector3(100f, 41f, 201.5f);

		/// <summary>
		/// Checks that a path whose next corner is the link's end goes through it from beside the link's start
		/// </summary>
		[Fact]
		public void LeadsWhenTheNextCornerIsItsEnd()
		{
			List<Vector3> corners = new List<Vector3> { End + new Vector3(0.2f, 0f, 0f), new Vector3(100f, 41f, 210f) };
			Assert.True(JumpLinks.Leads(Start, End, Start + new Vector3(0.5f, 0f, -0.5f), corners));
		}

		/// <summary>
		/// Checks that a path whose next corner is the link's start, with its end after, goes through it
		/// </summary>
		[Fact]
		public void LeadsWhenTheNextCornerIsItsStart()
		{
			List<Vector3> corners = new List<Vector3> { Start, End, new Vector3(100f, 41f, 210f) };
			Assert.True(JumpLinks.Leads(Start, End, Start + new Vector3(0f, 0f, -0.8f), corners));
		}

		/// <summary>
		/// Checks that a viking too far from the link's start, or on another floor, doesn't jump it, nor one whose path
		/// goes elsewhere
		/// </summary>
		[Fact]
		public void DoesntLeadFromAfarOrElsewhere()
		{
			List<Vector3> corners = new List<Vector3> { End };
			Assert.False(JumpLinks.Leads(Start, End, Start + new Vector3(0f, 0f, -1.2f), corners));
			Assert.False(JumpLinks.Leads(Start, End, Start + new Vector3(0f, 1f, 0f), corners));
			Assert.False(JumpLinks.Leads(Start, End, Start, new List<Vector3> { new Vector3(105f, 40f, 200f) }));
			Assert.False(JumpLinks.Leads(Start, End, Start, new List<Vector3>()));
		}

		/// <summary>
		/// Checks that a viking past the middle of a level jump, nearer its end than its start, doesn't jump it, while one
		/// at its start does
		/// </summary>
		[Fact]
		public void DoesntLeadOverALevelJumpBehindIt()
		{
			Vector3 start = new Vector3(5256.3f, 31.8f, -1802.1f);
			Vector3 end = new Vector3(5255.5f, 31.8f, -1801.2f);
			List<Vector3> corners = new List<Vector3> { end };
			Assert.False(JumpLinks.Leads(start, end, new Vector3(5255.5f, 31.7f, -1801.6f), corners));
			Assert.True(JumpLinks.Leads(start, end, new Vector3(5256.4f, 31.7f, -1802.3f), corners));
		}

		/// <summary>
		/// Checks that a viking right under a ledge, nearer the jump's end than its start, still jumps up onto it
		/// </summary>
		[Fact]
		public void LeadsUpFromRightUnderALedge()
		{
			Assert.True(JumpLinks.Leads(Start, End, Start + new Vector3(0f, 0f, 0.9f), new List<Vector3> { End }));
		}

		/// <summary>
		/// Checks that landing a jump takes the corner it started at off the path, and keeps its end
		/// </summary>
		[Fact]
		public void DropsTheCornerJumpedFrom()
		{
			Vector3 next = new Vector3(100f, 41f, 210f);
			List<Vector3> corners = new List<Vector3> { Start + new Vector3(0.2f, 0f, 0f), End, next };
			Assert.True(JumpLinks.DropStart(Start, End, corners));
			Assert.Equal(new List<Vector3> { End, next }, corners);
		}

		/// <summary>
		/// Checks that landing a jump leaves a path alone that doesn't begin with the jump's two ends
		/// </summary>
		[Fact]
		public void KeepsOtherCornersOnLanding()
		{
			Vector3 next = new Vector3(100f, 41f, 210f);
			List<List<Vector3>> paths = new List<List<Vector3>>
			{
				new List<Vector3> { End, next },
				new List<Vector3> { Start, next },
				new List<Vector3> { Start },
				new List<Vector3>()
			};
			foreach (List<Vector3> corners in paths)
			{
				List<Vector3> before = new List<Vector3>(corners);
				Assert.False(JumpLinks.DropStart(Start, End, corners));
				Assert.Equal(before, corners);
			}
		}

		/// <summary>
		/// Checks that a viking down off a low ledge, just past the jump's end, isn't led back up over it once the corner
		/// it jumped from is off its path
		/// </summary>
		[Fact]
		public void DoesntLeadBackOverALandedJump()
		{
			Vector3 top = new Vector3(100f, 31.1f, 200f);
			Vector3 foot = new Vector3(100f, 30.7f, 199.1f);
			Vector3 landed = new Vector3(100f, 30.6f, 198.8f);
			List<Vector3> corners = new List<Vector3> { top, foot, new Vector3(95f, 30.2f, 190f) };
			Assert.True(JumpLinks.Leads(foot, top, landed, corners));
			JumpLinks.DropStart(top, foot, corners);
			Assert.False(JumpLinks.Leads(foot, top, landed, corners));
		}

		/// <summary>
		/// Checks that a jump counts as going back over the last one only soon after it, and only the other way over it
		/// </summary>
		[Fact]
		public void TellsAJumpBack()
		{
			JumpLinks.Link there = new JumpLinks.Link { Start = Start, End = End };
			JumpLinks.Link back = new JumpLinks.Link { Start = End + new Vector3(0.3f, 0f, 0f), End = Start };
			Assert.True(JumpLinks.GoesBack(there, back, 1f));
			Assert.False(JumpLinks.GoesBack(there, back, 10f));
			Assert.False(JumpLinks.GoesBack(there, there, 1f));
			Assert.False(JumpLinks.GoesBack(null, back, 1f));
		}

		/// <summary>
		/// Checks that a jump counts as made landing near the link's end, and not falling back below it
		/// </summary>
		[Fact]
		public void LandsNearItsEnd()
		{
			JumpLinks.Link link = new JumpLinks.Link { Start = Start, End = End };
			Assert.True(JumpLinks.Landed(link, End + new Vector3(0.5f, 0.1f, 0.8f)));
			Assert.False(JumpLinks.Landed(link, Start));
			Assert.False(JumpLinks.Landed(link, End + new Vector3(0f, 0f, 2f)));
		}

		/// <summary>
		/// Checks that a jump with both ends near a link already found is the same jump, and one with either end
		/// farther isn't
		/// </summary>
		[Fact]
		public void TellsTheSameJump()
		{
			List<JumpLinks.Link> links = new List<JumpLinks.Link> { new JumpLinks.Link { Start = Start, End = End } };
			Vector3 along = new Vector3(1f, 0f, 0f);
			Assert.True(JumpLinks.Same(links, Start + along, End + along));
			Assert.False(JumpLinks.Same(links, Start + along * 2f, End + along * 2f));
			Assert.False(JumpLinks.Same(links, Start, End + new Vector3(0f, -2f, 0f)));
		}

		/// <summary>
		/// Checks that the jump back over a short one isn't the same jump, whether it goes up a ledge or across a gap, nor
		/// is the jump down the far side of a low wall the short one goes up onto - while one beside it, going a little to
		/// the side, still is
		/// </summary>
		[Fact]
		public void KeepsTheWayBackOfAShortJump()
		{
			Vector3 ledge = Start + new Vector3(0f, 1f, 0.8f);
			List<JumpLinks.Link> up = new List<JumpLinks.Link> { new JumpLinks.Link { Start = Start, End = ledge } };
			Assert.False(JumpLinks.Same(up, ledge, Start));
			Assert.False(JumpLinks.Same(up, ledge + new Vector3(0.4f, 0f, 0f), Start + new Vector3(0.4f, 0f, 0.1f)));
			Assert.False(JumpLinks.Same(up, ledge + new Vector3(0f, 0f, 0.2f), Start + new Vector3(0f, 0f, 1.4f)));
			Assert.True(JumpLinks.Same(up, Start + new Vector3(0.5f, 0f, 0f), ledge + new Vector3(0.9f, 0f, 0f)));
			Vector3 across = Start + new Vector3(0f, 0f, 1f);
			List<JumpLinks.Link> gap = new List<JumpLinks.Link> { new JumpLinks.Link { Start = Start, End = across } };
			Assert.False(JumpLinks.Same(gap, across, Start));
			Assert.True(JumpLinks.Same(gap, Start, across));
		}

		/// <summary>
		/// Checks that a point counts as in a tile only within its sides, less the margin
		/// </summary>
		[Fact]
		public void FindsPointsInTheTile()
		{
			Vector3 center = new Vector3(96f, 2500f, 192f);
			Assert.True(JumpLinks.InTile(center, 16f, new Vector3(111f, 40f, 180f), 0f));
			Assert.False(JumpLinks.InTile(center, 16f, new Vector3(113f, 40f, 180f), 0f));
			Assert.False(JumpLinks.InTile(center, 16f, new Vector3(111.5f, 40f, 180f), 0.75f));
			Assert.True(JumpLinks.InTile(center, 16f, new Vector3(111f, 40f, 180f), 0.75f));
		}

		/// <summary>
		/// Checks that points fall in squares CellSize across, below 0 as well as above
		/// </summary>
		[Fact]
		public void FilesBySquare()
		{
			Assert.Equal(new Vector2Int(25, 50), JumpLinks.CellOf(new Vector3(101f, 40f, 202f)));
			Assert.Equal(new Vector2Int(-1, -1), JumpLinks.CellOf(new Vector3(-0.5f, 40f, -3.9f)));
		}

		/// <summary>
		/// Checks that points within the same half meter share a stretch of edge, and points on floors apart don't
		/// </summary>
		[Fact]
		public void KeysEdgesByHalfMeter()
		{
			Assert.Equal(JumpLinks.EdgeKey(new Vector3(10.1f, 40.1f, 20.1f)), JumpLinks.EdgeKey(new Vector3(10.4f, 40.4f, 20.4f)));
			Assert.NotEqual(JumpLinks.EdgeKey(new Vector3(10.1f, 40.1f, 20.1f)), JumpLinks.EdgeKey(new Vector3(10.1f, 41.1f, 20.1f)));
		}

		/// <summary>
		/// Checks that a tile's links stay up to date while the game hasn't built it again, or built it again within 30
		/// seconds of its look
		/// </summary>
		[Fact]
		public void KeepsLinksUpToDate()
		{
			Assert.Equal(JumpLinks.TileState.UpToDate, JumpLinks.Due(false, 100f, 100f, 100f, 500f));
			Assert.Equal(JumpLinks.TileState.UpToDate, JumpLinks.Due(false, 100f, 120f, 100f, 125f));
		}

		/// <summary>
		/// Checks that a tile built again 30 seconds or more after its look is checked for a change to its navmesh,
		/// including one the city's gates marked to be built next, whose build time is 0
		/// </summary>
		[Fact]
		public void ChecksATileBuiltAgain()
		{
			Assert.Equal(JumpLinks.TileState.Check, JumpLinks.Due(false, 100f, 140f, 100f, 145f));
			Assert.Equal(JumpLinks.TileState.Check, JumpLinks.Due(false, 100f, 0f, 100f, 200f));
			Assert.Equal(JumpLinks.TileState.UpToDate, JumpLinks.Due(false, 0f, 0f, 100f, 200f));
		}

		/// <summary>
		/// Checks that a tile is looked through again once a jump taken out of it has come back, and RelookAfter after
		/// its last look whether the game built it again or not
		/// </summary>
		[Fact]
		public void LooksThroughAgainWhenDue()
		{
			Assert.Equal(JumpLinks.TileState.Revived, JumpLinks.Due(true, 100f, 100f, 100f, 101f));
			Assert.Equal(JumpLinks.TileState.Stale, JumpLinks.Due(false, 100f, 100f, 100f, 100f + JumpLinks.RelookAfter));
			Assert.Equal(JumpLinks.TileState.UpToDate, JumpLinks.Due(false, 100f, 100f, 100f, 99f + JumpLinks.RelookAfter));
		}

		/// <summary>
		/// Checks that a frame's look takes up to FrameBudget, less once the second's budget is nearly spent, and
		/// nothing once it's spent
		/// </summary>
		[Fact]
		public void KeepsWithinTheBudgets()
		{
			Assert.Equal(JumpLinks.FrameBudget, JumpLinks.FrameAllowance(0.0));
			Assert.Equal(0.5, JumpLinks.FrameAllowance(JumpLinks.SecondBudget - 0.5), 6);
			Assert.True(JumpLinks.FrameAllowance(JumpLinks.SecondBudget) <= 0.0);
			Assert.True(JumpLinks.FrameAllowance(JumpLinks.SecondBudget + 3.0) <= 0.0);
		}

		/// <summary>
		/// Checks that a tile dropping out of the links keeps its jumps only when its sources were noted, no jump taken
		/// out of it has come back, and RelookAfter hasn't passed since they were found
		/// </summary>
		[Fact]
		public void KeepsADroppedTilesJumps()
		{
			Assert.True(JumpLinks.KeepDropped(true, false, 100f, 160f));
			Assert.False(JumpLinks.KeepDropped(false, false, 100f, 160f));
			Assert.False(JumpLinks.KeepDropped(true, true, 100f, 160f));
			Assert.True(JumpLinks.KeepDropped(true, false, 100f, 99f + JumpLinks.RelookAfter));
			Assert.False(JumpLinks.KeepDropped(true, false, 100f, 100f + JumpLinks.RelookAfter));
		}

		/// <summary>
		/// Checks that a tile is near a ladder's link that ends in it or close beside it, at any height, and not one
		/// farther off
		/// </summary>
		[Fact]
		public void FindsTilesNearALadder()
		{
			Vector3 center = new Vector3(32f, 2500f, 64f);
			Assert.True(JumpLinks.NearAny(center, 16f, new List<Vector3> { new Vector3(500f, 30f, 64f), new Vector3(30f, 30f, 70f) }));
			Assert.True(JumpLinks.NearAny(center, 16f, new List<Vector3> { new Vector3(55f, 30f, 64f) }));
			Assert.False(JumpLinks.NearAny(center, 16f, new List<Vector3> { new Vector3(57f, 30f, 64f) }));
			Assert.False(JumpLinks.NearAny(center, 16f, new List<Vector3>()));
		}
	}
}
