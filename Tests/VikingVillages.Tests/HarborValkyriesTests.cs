using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which valkyries live at a harbor and what it feeds them
	/// </summary>
	public class HarborValkyriesTests
	{
		/// <summary>
		/// Picks what to feed a valkyrie from what the chests hold
		/// </summary>
		/// <param name="chests">How many of each food the chests hold, by prefab name</param>
		/// <returns>The food's prefab name, or null</returns>
		private static string Pick(Dictionary<string, int> chests)
		{
			return(HarborValkyries.PickFood((string name) => (chests.TryGetValue(name, out int count) ? count : 0)));
		}

		/// <summary>
		/// Checks that hare meat comes first, then raw fish
		/// </summary>
		[Fact]
		public void HareMeatComesBeforeFish()
		{
			Assert.Equal("HareMeat", Pick(new Dictionary<string, int> { { "FishRaw", 50 }, { "HareMeat", 1 } }));
			Assert.Equal("FishRaw", Pick(new Dictionary<string, int> { { "FishRaw", 1 }, { "HareMeat", 0 } }));
		}

		/// <summary>
		/// Checks that seeker meat is never fed to them, even with nothing else in the chests
		/// </summary>
		[Fact]
		public void SeekerMeatIsKeptForTheHarbor()
		{
			Assert.Null(Pick(new Dictionary<string, int> { { "BugMeat", 50 }, { "CookedBugMeat", 50 } }));
		}

		/// <summary>
		/// Checks that a valkyrie below 30% health is too hurt to carry a quest
		/// </summary>
		[Fact]
		public void ABadlyHurtValkyrieStaysHome()
		{
			Assert.True(HarborValkyries.CanCarry(1f));
			Assert.True(HarborValkyries.CanCarry(0.3f));
			Assert.False(HarborValkyries.CanCarry(0.29f));
		}

		/// <summary>
		/// Checks that a valkyrie lives at the harbor whose farm she holds, and one holding none lives at no harbor, not
		/// even one at the middle of the world
		/// </summary>
		[Fact]
		public void SheLivesAtTheHarborSheHolds()
		{
			Vector3 farm = new Vector3(4000f, 32f, -2500f);
			Assert.True(HarborValkyries.IsHome(farm, farm));
			Assert.False(HarborValkyries.IsHome(new Vector3(4000f, 32f, 2500f), farm));
			Assert.False(HarborValkyries.IsHome(Vector3.zero, farm));
			Assert.False(HarborValkyries.IsHome(Vector3.zero, Vector3.zero));
		}
	}
}
