using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace CreatureMarker.Tests
{
	/// <summary>
	/// Tests how the markers of creatures landing close together on screen are grouped - only of the same kind, only
	/// within reach of a group's first marker, and kept in last frame's group until they're farther off than it takes to
	/// join one
	/// </summary>
	public class CreatureGroupsTests
	{
		/// <summary>
		/// Lists -1 for each marker, as none was in a group the frame before
		/// </summary>
		/// <param name="count">How many markers there are</param>
		/// <returns>The list</returns>
		private static List<int> NoneBefore(int count)
		{
			List<int> previous = new List<int>();
			for (int i = 0; i < count; i++)
			{
				previous.Add(-1);
			}
			return(previous);
		}

		[Fact]
		public void CreaturesOfAnotherLevelOrProfessionAreAnotherKind()
		{
			int kind = CreatureGroups.Kind(1234, 99, 2, 0, false, true);
			Assert.Equal(kind, CreatureGroups.Kind(1234, 99, 2, 0, false, true));
			Assert.NotEqual(kind, CreatureGroups.Kind(1234, 99, 3, 0, false, true));
			Assert.NotEqual(kind, CreatureGroups.Kind(1234, 99, 2, 5, false, true));
			Assert.NotEqual(CreatureGroups.Kind(1234, 99, 1, 3, false, true), CreatureGroups.Kind(1234, 99, 1, 4, false, true));
			Assert.NotEqual(kind, CreatureGroups.Kind(1234, 99, 2, 0, false, false));
		}

		/// <summary>
		/// Checks that a zombie is never of a kind with the living creatures of its prefab, on screen or pinned to its
		/// edge, while zombies of a prefab are of a kind with each other
		/// </summary>
		[Fact]
		public void ZombiesAreAKindOfTheirOwn()
		{
			Assert.NotEqual(CreatureGroups.Kind(1234, 99, 2, 0, false, true), CreatureGroups.Kind(1234, 99, 2, 0, true, true));
			Assert.NotEqual(CreatureGroups.Kind(1234, 99, 2, 0, false, false), CreatureGroups.Kind(1234, 99, 2, 0, true, false));
			Assert.Equal(CreatureGroups.Kind(1234, 99, 2, 0, true, true), CreatureGroups.Kind(1234, 99, 2, 0, true, true));
			List<Vector2> points = new List<Vector2> { new Vector2(100f, 100f), new Vector2(110f, 100f), new Vector2(120f, 100f) };
			List<int> kinds = new List<int> { CreatureGroups.Kind(1234, 99, 1, 0, true, true), CreatureGroups.Kind(1234, 99, 1, 0, false, true), CreatureGroups.Kind(1234, 99, 1, 0, true, true) };
			List<List<int>> groups = CreatureGroups.Group(points, kinds, NoneBefore(3), CreatureGroups.JoinReach, CreatureGroups.LeaveReach);
			Assert.Equal(2, groups.Count);
			Assert.Equal(new List<int> { 0, 2 }, groups[0]);
			Assert.Equal(new List<int> { 1 }, groups[1]);
		}

		/// <summary>
		/// Checks that a zombie's name has the zombie word in front, and that a living creature's, or any name while the
		/// word is empty, is left as it is
		/// </summary>
		/// <param name="name">The name</param>
		/// <param name="zombie">Whether it names a zombie</param>
		/// <param name="word">The zombie word</param>
		/// <param name="expected">The name shown</param>
		[Theory]
		[InlineData("Viking", true, "Zombie", "Zombie Viking")]
		[InlineData("$enemy_greyling", true, "Zombie", "Zombie $enemy_greyling")]
		[InlineData("Viking", true, "Undead", "Undead Viking")]
		[InlineData("Viking", false, "Zombie", "Viking")]
		[InlineData("Viking", true, "", "Viking")]
		public void ZombieNamesHaveTheWordInFront(string name, bool zombie, string word, string expected)
		{
			Assert.Equal(expected, ZombieNames.Name(name, zombie, word));
		}

		[Fact]
		public void MarkersOfAKindLandingTogetherShareOne()
		{
			List<Vector2> points = new List<Vector2> { new Vector2(500f, 500f), new Vector2(530f, 510f), new Vector2(490f, 540f) };
			List<List<int>> groups = CreatureGroups.Group(points, new List<int> { 1, 1, 1 }, NoneBefore(3), 60f, 90f);
			Assert.Single(groups);
			Assert.Equal(new List<int> { 0, 1, 2 }, groups[0]);
		}

		[Fact]
		public void MarkersOfAnotherKindOrFartherApartKeepTheirOwn()
		{
			List<Vector2> points = new List<Vector2> { new Vector2(500f, 500f), new Vector2(510f, 500f), new Vector2(600f, 500f) };
			List<List<int>> groups = CreatureGroups.Group(points, new List<int> { 1, 2, 1 }, NoneBefore(3), 60f, 90f);
			Assert.Equal(3, groups.Count);
		}

		[Fact]
		public void ALineOfMarkersDoesntChainIntoOneGroup()
		{
			// Each 40 pixels from the last, so only the first two land within reach of the first
			List<Vector2> points = new List<Vector2> { new Vector2(0f, 0f), new Vector2(40f, 0f), new Vector2(80f, 0f), new Vector2(120f, 0f) };
			List<List<int>> groups = CreatureGroups.Group(points, new List<int> { 1, 1, 1, 1 }, NoneBefore(4), 60f, 90f);
			Assert.Equal(new List<int> { 0, 1 }, groups[0]);
			Assert.Equal(new List<int> { 2, 3 }, groups[1]);
		}

		[Fact]
		public void AMarkerStaysInItsGroupUntilItsPastLeaveReach()
		{
			// The second was in the first's group, and has moved 75 pixels off - too far to join, not far enough to leave
			List<Vector2> points = new List<Vector2> { new Vector2(0f, 0f), new Vector2(75f, 0f) };
			List<List<int>> groups = CreatureGroups.Group(points, new List<int> { 1, 1 }, new List<int> { 0, 0 }, 60f, 90f);
			Assert.Single(groups);
			points[1] = new Vector2(95f, 0f);
			Assert.Equal(2, CreatureGroups.Group(points, new List<int> { 1, 1 }, new List<int> { 0, 0 }, 60f, 90f).Count);
		}

		[Fact]
		public void AMarkerNotInTheGroupBeforeOnlyJoinsWithinJoinReach()
		{
			List<Vector2> points = new List<Vector2> { new Vector2(0f, 0f), new Vector2(75f, 0f) };
			List<List<int>> groups = CreatureGroups.Group(points, new List<int> { 1, 1 }, new List<int> { 0, -1 }, 60f, 90f);
			Assert.Equal(2, groups.Count);
		}

		[Fact]
		public void LastFramesFirstMarkerStaysFirst()
		{
			// The second started the group last frame, so it starts it again although it comes later in the list
			List<Vector2> points = new List<Vector2> { new Vector2(0f, 0f), new Vector2(30f, 0f) };
			List<List<int>> groups = CreatureGroups.Group(points, new List<int> { 1, 1 }, new List<int> { 1, 1 }, 60f, 90f);
			Assert.Single(groups);
			Assert.Equal(new List<int> { 1, 0 }, groups[0]);
		}

		[Fact]
		public void GroupsDriftingTogetherMerge()
		{
			// Each was first of its own group last frame, and they now land within reach of each other
			List<Vector2> points = new List<Vector2> { new Vector2(0f, 0f), new Vector2(50f, 0f), new Vector2(60f, 10f) };
			List<List<int>> groups = CreatureGroups.Group(points, new List<int> { 1, 1, 1 }, new List<int> { 0, 1, 1 }, 60f, 90f);
			Assert.Single(groups);
			Assert.Equal(new List<int> { 0, 1, 2 }, groups[0]);
		}

		[Fact]
		public void AMarkerOfAnotherKindNowLeavesItsGroup()
		{
			// The second was in the first's group, and is now of another kind, like one pinned to the screen's edge
			List<Vector2> points = new List<Vector2> { new Vector2(0f, 0f), new Vector2(10f, 0f) };
			List<List<int>> groups = CreatureGroups.Group(points, new List<int> { 1, 2 }, new List<int> { 0, 0 }, 60f, 90f);
			Assert.Equal(2, groups.Count);
		}
	}
}
