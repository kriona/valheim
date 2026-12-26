using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules of a viking's dodges
	/// </summary>
	public class DodgeRulesTests
	{
		[Fact]
		public void RollsToTheSideOrOffFromTheEnemy()
		{
			Vector3[] close = DodgeRules.Ways(new Vector3(0f, 3f, 5f), false, false);
			Assert.Equal(1f, close[0].x, 3);
			Assert.Equal(0f, close[0].z, 3);
			Assert.Equal(-1f, close[1].x, 3);
			Assert.Equal(-1f, DodgeRules.Ways(Vector3.forward, false, true)[0].x, 3);
			Vector3[] away = DodgeRules.Ways(Vector3.forward, true, false);
			Assert.Equal(-1f, away[0].z, 3);
			foreach (Vector3 way in away)
			{
				Assert.True(way.z < 0f);
				Assert.Equal(1f, way.magnitude, 3);
				Assert.Equal(0f, way.y, 3);
			}
			Assert.Empty(DodgeRules.Ways(Vector3.up, true, false));
		}

		[Theory]
		[InlineData(0f, 2f, true)]
		[InlineData(0.8f, 2f, true)]
		[InlineData(1.2f, 2f, false)]
		[InlineData(0f, 4.4f, true)]
		[InlineData(0f, 4.6f, false)]
		[InlineData(0f, -0.5f, false)]
		public void SomeoneInTheWayStopsIt(float x, float z, bool expected)
		{
			Assert.Equal(expected, DodgeRules.InWay(Vector3.zero, Vector3.forward, 3.5f, new Vector3(x, 9f, z), 1f));
		}

		[Fact]
		public void NeverRollsOnStairs()
		{
			Assert.False(DodgeRules.TooSteep(1f, false));
			Assert.True(DodgeRules.TooSteep(-1f, true));
			Assert.True(DodgeRules.TooSteep(-2f, false));
			Assert.False(DodgeRules.TooSteep(0.2f, true));
		}

		[Fact]
		public void TheCommandTurnsTheWayThePlayerSeesIt()
		{
			Assert.Equal(2, DodgeCommand.Ways(Vector3.forward, "").Length);
			Assert.Equal(-1f, DodgeCommand.Ways(Vector3.forward, "left")[0].x, 3);
			Assert.Equal(1f, DodgeCommand.Ways(Vector3.forward, "away")[0].z, 3);
			Assert.Equal(-1f, DodgeCommand.Ways(new Vector3(0f, 2f, 1f), "toward")[0].z, 3);
			Assert.Null(DodgeCommand.Ways(Vector3.forward, "up"));
		}
	}
}
