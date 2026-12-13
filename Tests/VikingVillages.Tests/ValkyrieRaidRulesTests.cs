using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules the Valkyries Drake Raid Assist event goes by - its odds, telling raids apart, where its valkyries
	/// hover and how they fly there and away, and the lines their riders shout
	/// </summary>
	public class ValkyrieRaidRulesTests
	{
		/// <summary>
		/// Checks that the valkyries come on a roll below 33% and not on one at or above it
		/// </summary>
		/// <param name="roll">The roll</param>
		/// <param name="expected">Whether they come</param>
		[Theory]
		[InlineData(0f, true)]
		[InlineData(0.329f, true)]
		[InlineData(0.33f, false)]
		[InlineData(0.9f, false)]
		public void HappensOnAThird(float roll, bool expected)
		{
			Assert.Equal(expected, ValkyrieRaidRules.Happens(roll));
		}

		/// <summary>
		/// Checks that a raid is the same one only by the same name and the same middle, whatever its height, and that a
		/// raid with no name is never the same as one
		/// </summary>
		[Fact]
		public void TellsRaidsApart()
		{
			Vector3 middle = new Vector3(100f, 30f, -200f);
			Assert.True(ValkyrieRaidRules.SameRaid("army_moder", middle, "army_moder", new Vector3(100.4f, 0f, -200.4f)));
			Assert.False(ValkyrieRaidRules.SameRaid("army_moder", middle, "army_eikthyr", middle));
			Assert.False(ValkyrieRaidRules.SameRaid("army_moder", middle, "army_moder", middle + new Vector3(5f, 0f, 0f)));
			Assert.False(ValkyrieRaidRules.SameRaid("", middle, "", middle));
		}

		/// <summary>
		/// Checks that a raid reaches a city when its middle is on the city's ground or its area reaches over the edge of
		/// it, side or corner, and not when its area stops short of it
		/// </summary>
		/// <param name="x">The raid's middle along the world's x</param>
		/// <param name="z">Its middle along the world's z</param>
		/// <param name="expected">Whether it reaches the city</param>
		[Theory]
		[InlineData(1000f, 2000f, true)]
		[InlineData(1250f, 2000f, true)]
		[InlineData(1251f, 2000f, false)]
		[InlineData(1000f, 1750f, true)]
		[InlineData(1220f, 2220f, true)]
		[InlineData(1240f, 2240f, false)]
		public void ReachesACityOverItsEdge(float x, float z, bool expected)
		{
			CityLayout.Box site = CityLayout.Box.Of(new Vector2(-150f, -150f), new Vector2(150f, 150f));
			Vector3 origin = new Vector3(1000f, 40f, 2000f);
			Assert.Equal(expected, ValkyrieRaidRules.ReachesCity(site, origin, new Vector3(x, 0f, z), 100f));
		}

		/// <summary>
		/// Checks that the two valkyries hover on either side of the raid's middle, across from the way they came in,
		/// HoverHeight over the ground
		/// </summary>
		[Fact]
		public void HoverOnEitherSide()
		{
			Vector3 cameIn = new Vector3(0f, 0f, 1f);
			Vector3 middle = new Vector3(10f, 0f, 10f);
			Vector3 left = ValkyrieRaidRules.HoverSpot(middle, ValkyrieRaidRules.Side(cameIn, 0), 50f);
			Vector3 right = ValkyrieRaidRules.HoverSpot(middle, ValkyrieRaidRules.Side(cameIn, 1), 50f);
			Assert.Equal(10f - ValkyrieRaidRules.SideGap, left.x, 3);
			Assert.Equal(10f + ValkyrieRaidRules.SideGap, right.x, 3);
			Assert.Equal(10f, left.z, 3);
			Assert.Equal(50f + ValkyrieRaidRules.HoverHeight, left.y, 3);
			Assert.Equal(50f + ValkyrieRaidRules.HoverHeight, right.y, 3);
		}

		/// <summary>
		/// Checks that a valkyrie hovers StandOff across from a target on her side of it, over the ground by HoverHeight or
		/// over the target by OverTarget, whichever is higher
		/// </summary>
		[Fact]
		public void HoverAcrossFromTarget()
		{
			Vector3 side = Vector3.zero;
			Vector3 target = new Vector3(0f, 10f, 0f);
			Vector3 from = new Vector3(40f, 30f, 0f);
			Vector3 spot = ValkyrieRaidRules.FightSpot(Vector3.zero, 100f, target, from, side, 0f);
			Assert.Equal(ValkyrieRaidRules.StandOff, spot.x, 3);
			Assert.Equal(0f, spot.z, 3);
			Assert.Equal(ValkyrieRaidRules.HoverHeight, spot.y, 3);
			Vector3 flier = new Vector3(0f, 20f, 0f);
			Vector3 high = ValkyrieRaidRules.FightSpot(Vector3.zero, 100f, flier, from, side, 0f);
			Assert.Equal(20f + ValkyrieRaidRules.OverTarget, high.y, 3);
		}

		/// <summary>
		/// Checks that a valkyrie goes no farther after a target than ChaseBeyond past the raid's reach from its middle
		/// </summary>
		[Fact]
		public void StayOverTheRaid()
		{
			Vector3 target = new Vector3(200f, 0f, 0f);
			Vector3 from = new Vector3(300f, 0f, 0f);
			Vector3 spot = ValkyrieRaidRules.FightSpot(Vector3.zero, 50f, target, from, Vector3.zero, 0f);
			Assert.Equal(50f + ValkyrieRaidRules.ChaseBeyond, new Vector2(spot.x, spot.z).magnitude, 3);
		}

		/// <summary>
		/// Checks that a valkyrie slows as she comes to her spot and never flies faster than the speed given
		/// </summary>
		[Fact]
		public void SteerSlowsNearTheSpot()
		{
			Vector3 far = ValkyrieRaidRules.Steer(Vector3.zero, new Vector3(100f, 0f, 0f), 8f);
			Assert.Equal(8f, far.magnitude, 3);
			Vector3 near = ValkyrieRaidRules.Steer(Vector3.zero, new Vector3(2f, 0f, 0f), 8f);
			Assert.Equal(2f * ValkyrieRaidRules.Gain, near.magnitude, 3);
			Assert.Equal(Vector3.zero, ValkyrieRaidRules.Steer(Vector3.one, Vector3.one, 8f));
		}

		/// <summary>
		/// Checks that a valkyrie leaves out from the raid's middle through where she is, or back the way she came in when
		/// she's right over it
		/// </summary>
		[Fact]
		public void LeaveOutFromTheMiddle()
		{
			Vector3 way = ValkyrieRaidRules.LeaveWay(Vector3.zero, new Vector3(0f, 20f, 10f), Vector3.right);
			Assert.Equal(1f, way.z, 3);
			Assert.Equal(0f, way.y, 3);
			Vector3 over = ValkyrieRaidRules.LeaveWay(Vector3.zero, new Vector3(0.1f, 20f, 0f), new Vector3(-2f, 0f, 0f));
			Assert.Equal(-1f, over.x, 3);
		}

		/// <summary>
		/// Checks that a leaving valkyrie climbs until she's twice HoverHeight over the ground, then flies level, and is
		/// never put below HoverHeight over it
		/// </summary>
		[Fact]
		public void LeaveClimbsThenLevels()
		{
			Vector3 low = ValkyrieRaidRules.LeaveSpot(new Vector3(0f, 20f, 0f), Vector3.forward, 0f);
			Assert.Equal(20f + ValkyrieRaidRules.LeaveAhead * ValkyrieRaidRules.LeaveClimb, low.y, 3);
			Assert.Equal(ValkyrieRaidRules.LeaveAhead, low.z, 3);
			Vector3 high = ValkyrieRaidRules.LeaveSpot(new Vector3(0f, 100f, 0f), Vector3.forward, 0f);
			Assert.Equal(100f, high.y, 3);
			Vector3 hill = ValkyrieRaidRules.LeaveSpot(new Vector3(0f, 100f, 0f), Vector3.forward, 120f);
			Assert.Equal(120f + ValkyrieRaidRules.HoverHeight, hill.y, 3);
		}

		/// <summary>
		/// Checks that the two riders of the same valkyries always shout different lines, whatever the seed
		/// </summary>
		[Fact]
		public void RidersShoutDifferentLines()
		{
			foreach (string[] lines in new[] { ValkyrieRaidRules.ArriveLines, ValkyrieRaidRules.LeaveLines })
			{
				for (int seed = 0; seed < 20; seed++)
				{
					Assert.NotEqual(ValkyrieRaidRules.PickLine(lines, seed, 0), ValkyrieRaidRules.PickLine(lines, seed, 1));
				}
			}
		}

		/// <summary>
		/// Checks that every line can be picked, and that every line as they leave wishes the player luck
		/// </summary>
		[Fact]
		public void EveryLineIsSaid()
		{
			HashSet<string> said = new HashSet<string>();
			for (int seed = 0; seed < ValkyrieRaidRules.LeaveLines.Length; seed++)
			{
				said.Add(ValkyrieRaidRules.PickLine(ValkyrieRaidRules.LeaveLines, seed, 0));
			}
			Assert.Equal(ValkyrieRaidRules.LeaveLines.Length, said.Count);
			foreach (string line in ValkyrieRaidRules.LeaveLines)
			{
				Assert.Contains("luck", line);
			}
		}
	}
}
