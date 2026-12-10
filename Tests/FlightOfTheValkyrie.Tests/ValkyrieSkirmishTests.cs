using UnityEngine;
using Xunit;

namespace FlightOfTheValkyrie.Tests
{
	/// <summary>
	/// Tests which creatures a valkyrie fights hit and run, how far their blows reach, and how high she hovers above them,
	/// and where she keeps from them defending a city
	/// </summary>
	public class ValkyrieSkirmishTests
	{
		[Fact]
		public void ThrowingOrShootingStrikesAtRange()
		{
			Assert.True(ValkyrieSkirmish.StrikesAtRange(new[] { Attack.AttackType.Horizontal, Attack.AttackType.Projectile }));
			Assert.True(ValkyrieSkirmish.StrikesAtRange(new[] { Attack.AttackType.TriggerProjectile }));
			Assert.False(ValkyrieSkirmish.StrikesAtRange(new[] { Attack.AttackType.Horizontal, Attack.AttackType.Vertical, Attack.AttackType.Area }));
			Assert.False(ValkyrieSkirmish.StrikesAtRange(new Attack.AttackType[0]));
		}

		[Fact]
		public void GreydwarvesThrownStonesDontCount()
		{
			Assert.False(ValkyrieSkirmish.RangedCounts("Greydwarf"));
			Assert.False(ValkyrieSkirmish.RangedCounts("Greydwarf_Elite"));
			Assert.False(ValkyrieSkirmish.RangedCounts("Greydwarf_Shaman_Frozen"));
			Assert.True(ValkyrieSkirmish.RangedCounts("GoblinArcher"));
			Assert.True(ValkyrieSkirmish.RangedCounts("Draugr_Ranged"));
		}

		[Fact]
		public void ACreaturesReachIsItsLongestAttacksOrADefault()
		{
			Assert.Equal(3.5f, ValkyrieSkirmish.ReachOf(new[] { 2f, 3.5f, 1f }));
			Assert.Equal(ValkyrieSkirmish.DefaultReach, ValkyrieSkirmish.ReachOf(new float[0]));
		}

		[Fact]
		public void SheHoversAboveItsHeadAndReachWithAMargin()
		{
			Assert.Equal(1.8f + 2.5f + ValkyrieSkirmish.Margin, ValkyrieSkirmish.SafeHeight(1.8f, 2.5f), 4);
		}

		[Fact]
		public void DefendingACityShesOverAnEnemyThatCantStrikeAtRangeOutOfItsReach()
		{
			Vector3 feet = new Vector3(10f, 2f, -4f);
			Vector3 spot = ValkyrieSkirmish.StandOffSpot(feet, Vector3.right, false, 1.8f, 2.5f);
			Assert.Equal(feet.y + ValkyrieSkirmish.SafeHeight(1.8f, 2.5f), spot.y, 4);
			Assert.Equal(feet.x + ValkyrieSkirmish.OverOffset, spot.x, 4);
			Assert.Equal(feet.z, spot.z, 4);
		}

		[Fact]
		public void DefendingACityHerSpinReachesAGreydwarfFromOutOfItsReach()
		{
			Vector3 spot = ValkyrieSkirmish.StandOffSpot(Vector3.zero, Vector3.forward, false, 1.8f, 2.5f);
			Assert.True(spot.magnitude < ValkyrieCombat.SpinRadius);
		}

		[Fact]
		public void DefendingACitySheKeepsOffAnEnemyThatStrikesAtRangeWithinHerVolleysRange()
		{
			Vector3 spot = ValkyrieSkirmish.StandOffSpot(Vector3.zero, Vector3.left, true, 1.8f, 30f);
			Assert.Equal(-ValkyrieSkirmish.AwayDistance, spot.x, 4);
			Assert.Equal(ValkyrieSkirmish.AwayHeight, spot.y, 4);
			Assert.InRange(spot.magnitude, 5f, 20f);
		}
	}
}
