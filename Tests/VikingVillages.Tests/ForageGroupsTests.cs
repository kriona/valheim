using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how what stands around a village to forage is grouped, and when it's listed again
	/// </summary>
	public class ForageGroupsTests
	{
		/// <summary>
		/// Makes groups with two raspberries, a flint and a stone
		/// </summary>
		/// <returns>The groups, listed at 100 seconds</returns>
		private static ForageGroups<int> Listed()
		{
			ForageGroups<int> groups = new ForageGroups<int>();
			groups.Restart(100f);
			groups.Add("Raspberry", 1);
			groups.Add("Flint", 2);
			groups.Add("Raspberry", 3);
			groups.Add("Stone", 4);
			return(groups);
		}

		/// <summary>
		/// Lists everything a look goes through, in order of number
		/// </summary>
		/// <param name="groups">The groups</param>
		/// <param name="only">The one thing it's for, or null</param>
		/// <param name="leftOut">What a look for anything leaves out, or null</param>
		/// <returns>The numbers</returns>
		private static int[] Found(ForageGroups<int> groups, string only, string leftOut)
		{
			return(groups.For(only, leftOut).SelectMany((KeyValuePair<string, List<int>> group) => group.Value).OrderBy((int item) => item).ToArray());
		}

		/// <summary>
		/// Checks that a look for one thing goes through only what gives it, even what a look for anything leaves out
		/// </summary>
		[Fact]
		public void OneThingFindsOnlyItsGroup()
		{
			Assert.Equal(new int[] { 1, 3 }, Found(Listed(), "Raspberry", "Stone"));
			Assert.Equal(new int[] { 4 }, Found(Listed(), "Stone", "Stone"));
			Assert.Empty(Listed().For("Resin", "Stone"));
		}

		/// <summary>
		/// Checks that a look for anything goes through all but what's left out
		/// </summary>
		[Fact]
		public void AnythingLeavesOutOne()
		{
			Assert.Equal(new int[] { 1, 2, 3 }, Found(Listed(), null, "Stone"));
			Assert.Equal(new int[] { 1, 2, 3, 4 }, Found(Listed(), null, null));
		}

		/// <summary>
		/// Checks that listing again drops what was listed before
		/// </summary>
		[Fact]
		public void RestartingEmptiesTheGroups()
		{
			ForageGroups<int> groups = Listed();
			groups.Restart(110f);
			Assert.Empty(groups.For(null, null));
			Assert.Empty(groups.For("Flint", null));
			groups.Add("Flint", 5);
			Assert.Equal(new int[] { 5 }, Found(groups, null, "Stone"));
		}

		/// <summary>
		/// Checks that it's listed again when it never has been, or was as long ago as it may be old
		/// </summary>
		[Fact]
		public void OutdatedOnceTooOld()
		{
			Assert.True(new ForageGroups<int>().Outdated(0f, 10f));
			ForageGroups<int> groups = Listed();
			Assert.False(groups.Outdated(100f, 10f));
			Assert.False(groups.Outdated(109f, 10f));
			Assert.True(groups.Outdated(110f, 10f));
			Assert.True(groups.Outdated(102f, 2f));
		}
	}
}
