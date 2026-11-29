using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules for how the vikings answer a player's emote - what counts as just now, how a dance spreads and
	/// where a viking sits to rest with them at the fire
	/// </summary>
	public class EmoteRulesTests
	{
		/// <summary>
		/// Checks what counts as just now - never for something that hasn't happened, and not for something in the future
		/// </summary>
		[Fact]
		public void WithinAndLatelyCountOnlyThePast()
		{
			Assert.False(EmoteRules.Within(float.MinValue, 10f, 30f));
			Assert.True(EmoteRules.Within(5f, 10f, 30f));
			Assert.False(EmoteRules.Within(5f, 40f, 30f));
			Assert.False(EmoteRules.Within(20f, 10f, 30f));
			Assert.False(EmoteRules.Lately(0L, 100L, 50L));
			Assert.True(EmoteRules.Lately(80L, 100L, 50L));
			Assert.False(EmoteRules.Lately(10L, 100L, 50L));
		}

		/// <summary>
		/// Checks that a viking as good at fighting as the player counts itself the stronger
		/// </summary>
		[Fact]
		public void StrongerTiesGoToTheViking()
		{
			Assert.True(EmoteRules.Stronger(20f, 20f));
			Assert.True(EmoteRules.Stronger(30f, 20f));
			Assert.False(EmoteRules.Stronger(10f, 20f));
		}

		/// <summary>
		/// Checks that a dance is likelier to be joined the more are dancing, up to the most
		/// </summary>
		[Fact]
		public void DanceSpreadsWithMoreDancers()
		{
			Assert.Equal(EmoteRules.DanceChanceBase, EmoteRules.DanceChance(0), 3);
			Assert.True(EmoteRules.DanceChance(2) > EmoteRules.DanceChance(1));
			Assert.Equal(EmoteRules.DanceChanceMax, EmoteRules.DanceChance(20), 3);
		}

		/// <summary>
		/// Checks that those joining a player at the fire sit on the player's ring, one to each side, and not on them
		/// </summary>
		[Fact]
		public void FireSpotsSitOnEitherSideOfThePlayer()
		{
			Vector3 fire = Vector3.zero;
			Vector3 player = new Vector3(0f, 0f, 3f);
			Vector3 first = EmoteRules.FireSpot(fire, player, 0, 1.75f);
			Vector3 second = EmoteRules.FireSpot(fire, player, 1, 1.75f);
			Assert.Equal(3f, new Vector3(first.x, 0f, first.z).magnitude, 3);
			Assert.Equal(3f, new Vector3(second.x, 0f, second.z).magnitude, 3);
			Assert.True(first.x * second.x < 0f);
			Assert.True(Vector3.Distance(first, player) > 1f);
		}
	}
}
