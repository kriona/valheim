using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules for when a living viking may start its next attack, and which ways it tries a swing to land it on
	/// an enemy's weak spot
	/// </summary>
	public class SwingRulesTests
	{
		/// <summary>
		/// Checks that an attack waits for its animation until it begins or the attack is over, but not past
		/// AnimationWaitMost
		/// </summary>
		/// <param name="done">Whether the attack is over</param>
		/// <param name="begun">Whether its animation has begun</param>
		/// <param name="since">How long ago it started, in seconds</param>
		/// <param name="expected">Whether it waits</param>
		[Theory]
		[InlineData(false, false, 0f, true)]
		[InlineData(false, false, 0.25f, true)]
		[InlineData(false, false, 0.54f, true)]
		[InlineData(false, false, SwingRules.AnimationWaitMost, false)]
		[InlineData(false, false, 5f, false)]
		[InlineData(false, true, 0.1f, false)]
		[InlineData(true, false, 0.1f, false)]
		public void WaitsForTheAnimationToBegin(bool done, bool begun, float since, bool expected)
		{
			Assert.Equal(expected, SwingRules.AwaitsAnimation(done, begun, since));
		}

		/// <summary>
		/// Checks that a viking tries a swing the way it faces first, then turned farther to each side in turn, up to
		/// WeakSpotTurnMost
		/// </summary>
		[Fact]
		public void TriesTheLeastTurnedSwingFirst()
		{
			List<Vector3> tries = SwingRules.WeakSpotTries(Vector3.forward, new Vector3(0f, 0f, 2f), 10f);
			Assert.Equal(7, tries.Count);
			Assert.Equal(0f, Vector3.Angle(Vector3.forward, tries[0]), 1);
			for (int i = 1; i < tries.Count; i += 2)
			{
				float turned = SwingRules.WeakSpotTurnStep * ((i + 1) / 2);
				Assert.Equal(turned, Vector3.Angle(Vector3.forward, tries[i]), 1);
				Assert.Equal(turned, Vector3.Angle(Vector3.forward, tries[i + 1]), 1);
				Assert.Equal(-tries[i].x, tries[i + 1].x, 4);
			}
			Assert.Equal(SwingRules.WeakSpotTurnMost, Vector3.Angle(Vector3.forward, tries[6]), 1);
		}

		/// <summary>
		/// Checks that every tried swing is raised or lowered toward the weak spot, but no farther than the weapon swings
		/// </summary>
		/// <param name="height">How far above where the swing starts the weak spot is, 2 meters ahead</param>
		/// <param name="tiltMost">How far up or down the weapon swings, in degrees</param>
		/// <param name="expected">How far up the swing goes, in degrees</param>
		[Theory]
		[InlineData(0f, 30f, 0f)]
		[InlineData(2f, 60f, 45f)]
		[InlineData(2f, 30f, 30f)]
		[InlineData(-2f, 30f, -30f)]
		[InlineData(2f, 0f, 0f)]
		public void TiltsOnlyAsFarAsTheWeaponSwings(float height, float tiltMost, float expected)
		{
			foreach (Vector3 tried in SwingRules.WeakSpotTries(Vector3.forward, new Vector3(0f, height, 2f), tiltMost))
			{
				Assert.Equal(1f, tried.magnitude, 3);
				Assert.Equal(expected, Mathf.Asin(tried.y) * Mathf.Rad2Deg, 1);
			}
		}

		/// <summary>
		/// Checks that a viking facing no way across the ground tries no swings
		/// </summary>
		[Fact]
		public void TriesNoSwingFacingStraightUp()
		{
			Assert.Empty(SwingRules.WeakSpotTries(Vector3.up, Vector3.forward, 30f));
		}
	}
}
