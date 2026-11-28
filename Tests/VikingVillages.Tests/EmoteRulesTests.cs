using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules for who answers a player's emote - the viking they face, what they point at, how often the same
	/// emote is answered, how a dance spreads and where a viking sits to rest with them at the fire
	/// </summary>
	public class EmoteRulesTests
	{
		/// <summary>
		/// Checks that the viking a player looks at is picked over a nearer one off to the side
		/// </summary>
		[Fact]
		public void FacedPicksTheOneLookedAt()
		{
			List<Vector3> vikings = new List<Vector3> { new Vector3(2f, 0f, 0f), new Vector3(0f, 0f, 6f) };
			Assert.Equal(1, EmoteRules.Faced(Vector3.zero, Vector3.forward, vikings, EmoteRules.FaceRange, EmoteRules.FaceCone));
		}

		/// <summary>
		/// Checks that with no viking where a player looks, the nearest in range is picked, and none out of range
		/// </summary>
		[Fact]
		public void FacedFallsBackToTheNearest()
		{
			List<Vector3> vikings = new List<Vector3> { new Vector3(5f, 0f, 0f), new Vector3(-3f, 0f, 0f), new Vector3(0f, 0f, 20f) };
			Assert.Equal(1, EmoteRules.Faced(Vector3.zero, Vector3.forward, vikings, EmoteRules.FaceRange, EmoteRules.FaceCone));
			Assert.Equal(-1, EmoteRules.Faced(Vector3.zero, Vector3.forward, new List<Vector3> { new Vector3(0f, 0f, 9f) }, EmoteRules.FaceRange, EmoteRules.FaceCone));
		}

		/// <summary>
		/// Checks that where a player looks up or down doesn't change who they face, since it's worked out on the ground
		/// </summary>
		[Fact]
		public void FacedIgnoresLookingUp()
		{
			List<Vector3> vikings = new List<Vector3> { new Vector3(-4f, 0f, 1f), new Vector3(0f, 1f, 5f) };
			Assert.Equal(1, EmoteRules.Faced(Vector3.zero, new Vector3(0f, -0.8f, 0.2f), vikings, EmoteRules.FaceRange, EmoteRules.FaceCone));
		}

		/// <summary>
		/// Checks that a point picks what lies nearest the line pointed along, ahead and in range, and nothing behind or
		/// too far to the side
		/// </summary>
		[Fact]
		public void PointedPicksWhatLiesAlongTheLine()
		{
			List<Vector3> things = new List<Vector3> { new Vector3(0f, 0f, -5f), new Vector3(3f, 0f, 10f), new Vector3(0.2f, 0f, 20f) };
			Assert.Equal(2, EmoteRules.Pointed(Vector3.zero, Vector3.forward, things, EmoteRules.PointRange, EmoteRules.PointWidth, EmoteRules.PointWidthGrowth));
			Assert.Equal(-1, EmoteRules.Pointed(Vector3.zero, Vector3.forward, new List<Vector3> { new Vector3(0f, 0f, -5f), new Vector3(3f, 0f, 10f) }, EmoteRules.PointRange, EmoteRules.PointWidth, EmoteRules.PointWidthGrowth));
			Assert.Equal(-1, EmoteRules.Pointed(Vector3.zero, Vector3.forward, new List<Vector3> { new Vector3(0f, 0f, 50f) }, EmoteRules.PointRange, EmoteRules.PointWidth, EmoteRules.PointWidthGrowth));
			Assert.Equal(-1, EmoteRules.Pointed(Vector3.zero, Vector3.zero, things, EmoteRules.PointRange, EmoteRules.PointWidth, EmoteRules.PointWidthGrowth));
		}

		/// <summary>
		/// Checks that something far off can be farther to the side of the line and still be pointed at
		/// </summary>
		[Fact]
		public void PointedAllowsMoreToTheSideFarOff()
		{
			Assert.Equal(-1, EmoteRules.Pointed(Vector3.zero, Vector3.forward, new List<Vector3> { new Vector3(1f, 0f, 5f) }, EmoteRules.PointRange, EmoteRules.PointWidth, EmoteRules.PointWidthGrowth));
			Assert.Equal(0, EmoteRules.Pointed(Vector3.zero, Vector3.forward, new List<Vector3> { new Vector3(1f, 0f, 30f) }, EmoteRules.PointRange, EmoteRules.PointWidth, EmoteRules.PointWidthGrowth));
		}

		/// <summary>
		/// Checks that the same emote isn't answered again within the gap, while another is
		/// </summary>
		[Fact]
		public void ReadyKeepsTheGapForEachEmote()
		{
			Dictionary<string, float> answered = new Dictionary<string, float>();
			Assert.True(EmoteRules.Ready(answered, "wave", 100f, 30f));
			Assert.False(EmoteRules.Ready(answered, "wave", 120f, 30f));
			Assert.True(EmoteRules.Ready(answered, "laugh", 120f, 30f));
			Assert.True(EmoteRules.Ready(answered, "wave", 130f, 30f));
		}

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
