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
	}
}
