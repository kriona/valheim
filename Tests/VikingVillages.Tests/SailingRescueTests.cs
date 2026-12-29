using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules a Sailing rescue goes by - how much stamina a player uses swimming, how far they can swim on what
	/// they have, when they're stranded, where the rescuers come from, when they give up on a player out of the water and
	/// how their ship comes to a stop beside them
	/// </summary>
	public class SailingRescueTests
	{
		/// <summary>
		/// Checks that swimming uses the game's most stamina at no skill and least at the top, raised by what's worn
		/// </summary>
		[Fact]
		public void DrainFollowsSkillAndEquipment()
		{
			Assert.Equal(5f, SailingRules.SwimDrain(5f, 2f, 0f, 0f), 3);
			Assert.Equal(2f, SailingRules.SwimDrain(5f, 2f, 1f, 0f), 3);
			Assert.Equal(3.5f, SailingRules.SwimDrain(5f, 2f, 0.5f, 0f), 3);
			Assert.Equal(6f, SailingRules.SwimDrain(5f, 2f, 0f, 0.2f), 3);
		}

		/// <summary>
		/// Checks that a player swims as far as their stamina lasts at their speed, none with none left, and without end
		/// when swimming uses none
		/// </summary>
		[Fact]
		public void ReachLastsAsLongAsStamina()
		{
			Assert.Equal(40f, SailingRules.SwimReach(100f, 5f, 2f), 3);
			Assert.Equal(0f, SailingRules.SwimReach(0f, 5f, 2f), 3);
			Assert.Equal(0f, SailingRules.SwimReach(-3f, 5f, 2f), 3);
			Assert.Equal(float.MaxValue, SailingRules.SwimReach(100f, 0f, 2f));
		}

		/// <summary>
		/// Checks that a player is stranded with the nearest shore or boat past what they can swim less the margin kept
		/// back, or none in sight
		/// </summary>
		/// <param name="refuge">How far the nearest shore or boat is</param>
		/// <param name="reach">How far they can swim</param>
		/// <param name="expected">Whether they're stranded</param>
		[Theory]
		[InlineData(30f, 100f, false)]
		[InlineData(80f, 100f, false)]
		[InlineData(81f, 100f, true)]
		[InlineData(float.MaxValue, 100f, true)]
		[InlineData(5f, 0f, true)]
		public void StrandedPastReach(float refuge, float reach, bool expected)
		{
			Assert.Equal(expected, SailingRules.Stranded(refuge, reach));
		}

		/// <summary>
		/// Checks that rescuers in the Ashlands and the Deep North come from there, elsewhere from any biome from the
		/// Mountains on, and in the boiling sea always in a ship that holds up in it
		/// </summary>
		[Fact]
		public void RescuersFromTheirWaters()
		{
			Assert.Equal(SailingRules.AshlandsBiome, SailingRules.RescueBiome(SailingRules.AshlandsBiome, false, 0f));
			Assert.Equal(SailingRules.DeepNorthBiome, SailingRules.RescueBiome(SailingRules.DeepNorthBiome, false, 0.9f));
			HashSet<int> picked = new HashSet<int>();
			for (int i = 0; i <= 100; i++)
			{
				int biome = SailingRules.RescueBiome(0, false, i / 100f);
				Assert.InRange(biome, SailingRules.FirstBiome, SailingRules.LastBiome);
				picked.Add(biome);
				Assert.True(TravelTime.BoatSurvivesAshlands(SailingRules.RescueBiome(0, true, i / 100f)));
			}
			Assert.Equal(SailingRules.LastBiome - SailingRules.FirstBiome + 1, picked.Count);
		}

		/// <summary>
		/// Checks that a player who got on a ship that takes none is put in the water off the side they're nearest, or the other with
		/// a ship in the way, as far along it as they stand but never past its ends
		/// </summary>
		[Fact]
		public void PutOffTheSideTheyreNearest()
		{
			Vector3 middle = new Vector3(100f, 30f, 200f);
			Vector3 near = BoatRules.AsideSpot(middle, Vector3.forward, middle + new Vector3(2f, 3f, 5f), 10f, 18f, false);
			Assert.Equal(new Vector3(110f, 30f, 205f), near);
			Vector3 other = BoatRules.AsideSpot(middle, Vector3.forward, middle + new Vector3(2f, 3f, 5f), 10f, 18f, true);
			Assert.Equal(new Vector3(90f, 30f, 205f), other);
			Vector3 past = BoatRules.AsideSpot(middle, Vector3.right, middle + new Vector3(40f, 0f, 1f), 10f, 18f, false);
			Assert.Equal(118f, past.x, 3);
			Assert.Equal(210f, past.z, 3);
		}

		/// <summary>
		/// Checks that a rescue ship gives up on a player only once they've been out of the water long enough without a
		/// break, counting afresh each time they're back in it
		/// </summary>
		[Fact]
		public void OutOfWaterOnlyAfterAWhile()
		{
			float since = -1f;
			Assert.False(SailingRules.OutOfWater(true, 100f, ref since));
			Assert.False(SailingRules.OutOfWater(false, 101f, ref since));
			Assert.False(SailingRules.OutOfWater(false, 100.9f + SailingRules.OutOfWaterFor, ref since));
			Assert.False(SailingRules.OutOfWater(true, 106f, ref since));
			Assert.False(SailingRules.OutOfWater(false, 107f, ref since));
			Assert.False(SailingRules.OutOfWater(false, 106.9f + SailingRules.OutOfWaterFor, ref since));
			Assert.True(SailingRules.OutOfWater(false, 107f + SailingRules.OutOfWaterFor, ref since));
		}

		/// <summary>
		/// Checks that a rescue ship may go slower the nearer its ladder is to the player, down to a standstill beside
		/// them
		/// </summary>
		[Fact]
		public void ArriveSpeedSlowsToAStandstill()
		{
			Assert.Equal(0f, SailingRules.ArriveSpeed(SailingRules.ArriveAt), 3);
			Assert.Equal(0f, SailingRules.ArriveSpeed(0f), 3);
			Assert.Equal(8f * SailingRules.ArriveRate, SailingRules.ArriveSpeed(SailingRules.ArriveAt + 8f), 3);
			Assert.True(SailingRules.ArriveSpeed(20f) > SailingRules.ArriveSpeed(10f));
		}

		/// <summary>
		/// Checks that a rescue ship takes in sail as its ladder nears the player, glides in with none, and sets a little
		/// again only when it would stop short of them
		/// </summary>
		[Fact]
		public void ArriveSailTakesInSail()
		{
			Assert.Equal(Ship.Speed.Half, SailingRules.ArriveSail(SailingRules.SlowSailFrom + 1f, 6f));
			Assert.Equal(Ship.Speed.Slow, SailingRules.ArriveSail(SailingRules.GlideFrom + 1f, 6f));
			Assert.Equal(Ship.Speed.Stop, SailingRules.ArriveSail(15f, 4f));
			Assert.Equal(Ship.Speed.Slow, SailingRules.ArriveSail(15f, 0.2f));
			Assert.Equal(Ship.Speed.Stop, SailingRules.ArriveSail(SailingRules.LadderReach, 0f));
		}

		/// <summary>
		/// Checks that a rescue ship makes for the spot that puts its ladder where the player is, on the flat
		/// </summary>
		[Fact]
		public void LadderTargetPutsTheLadderAtThePlayer()
		{
			Vector3 middle = new Vector3(100f, 30f, 100f);
			Vector3 ladder = new Vector3(103f, 31f, 96f);
			Vector3 player = new Vector3(50f, 28f, 60f);
			Vector3 target = SailingRules.LadderTarget(player, middle, ladder);
			Assert.Equal(47f, target.x, 3);
			Assert.Equal(64f, target.z, 3);
			Assert.Equal(middle.y, target.y, 3);
		}
	}
}
