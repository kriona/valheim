using System.Collections.Generic;
using Kriona.Vikings;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which vikings count as the toughest for a quest, by their health, armor and weapon together
	/// </summary>
	public class QuestToughnessTests
	{
		/// <summary>
		/// Weighs up a viking for a fight against one enemy with 200 health that hits for 40 every 4 seconds, two of them
		/// going
		/// </summary>
		/// <param name="health">The health it has now</param>
		/// <param name="armor">Its armor</param>
		/// <param name="swing">What a swing of its deals the enemy</param>
		/// <param name="blockPower">Its shield's block power, or 0 without one</param>
		/// <param name="hit">What the enemy's hit deals, before armor</param>
		/// <returns>How tough it is</returns>
		private static Toughness Weigh(float health, float armor, float swing, float blockPower = 0f, float hit = 40f)
		{
			Enemy enemy = new Enemy { Health = 200f };
			enemy.Attacks.Add(new EnemyAttack { Interval = 4f });
			Fighter fighter = new Fighter { Health = health, Armor = armor, BlockPower = blockPower, BlockShare = 0.25f };
			fighter.Swings.Add(swing);
			fighter.Blows.Add(new List<Blow> { new Blow { Direct = hit } });
			return(QuestToughness.Of(new List<Enemy> { enemy }, new List<int> { 0 }, 1, fighter, 2));
		}

		/// <summary>
		/// Checks that more health, armor, damage or a shield each makes a viking tougher than one alike in the rest
		/// </summary>
		/// <param name="health">The health it has now</param>
		/// <param name="armor">Its armor</param>
		/// <param name="swing">What a swing of its deals</param>
		/// <param name="blockPower">Its shield's block power</param>
		[Theory]
		[InlineData(101f, 10f, 20f, 0f)]
		[InlineData(100f, 11f, 20f, 0f)]
		[InlineData(100f, 10f, 21f, 0f)]
		[InlineData(100f, 10f, 20f, 10f)]
		public void HealthArmorWeaponAndShieldEachMakeAVikingTougher(float health, float armor, float swing, float blockPower)
		{
			Toughness better = Weigh(health, armor, swing, blockPower);
			Toughness plain = Weigh(100f, 10f, 20f);
			Assert.True(QuestToughness.Compare(better, plain) < 0);
			Assert.True(QuestToughness.Compare(plain, better) > 0);
		}

		/// <summary>
		/// Checks that health, armor and weapon are weighed together, so the most health alone doesn't come first
		/// </summary>
		[Fact]
		public void TheyCountTogether()
		{
			// Twice the damage halves the fight, which is worth as much as twice the health
			Assert.Equal(Weigh(200f, 10f, 20f).HarmShare, Weigh(100f, 10f, 40f).HarmShare, 4);
			Assert.True(QuestToughness.Compare(Weigh(100f, 10f, 45f), Weigh(200f, 10f, 20f)) < 0);
		}

		/// <summary>
		/// Checks that a hurt viking counts as less tough than one just like it at full health
		/// </summary>
		[Fact]
		public void AHurtVikingIsLessTough()
		{
			Assert.True(QuestToughness.Compare(Weigh(80f, 10f, 20f), Weigh(100f, 10f, 20f)) > 0);
			Assert.Equal(float.MaxValue, Weigh(0f, 10f, 20f).HarmShare);
		}

		/// <summary>
		/// Checks that of two vikings the enemy can't hurt, the one who'd bring it down sooner is the tougher, and that
		/// two alike are as tough
		/// </summary>
		[Fact]
		public void TheQuickerOfTwoUnhurtIsTougher()
		{
			Toughness quick = Weigh(100f, 10f, 40f, 0f, 0f);
			Toughness slow = Weigh(200f, 10f, 20f, 0f, 0f);
			Assert.Equal(0f, quick.HarmShare);
			Assert.True(QuestToughness.Compare(quick, slow) < 0);
			Assert.Equal(0, QuestToughness.Compare(slow, slow));
		}

		/// <summary>
		/// Checks that every quest but foraging and trading trips takes the toughest first, fighting or not
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="expected">Whether it does</param>
		[Theory]
		[InlineData(QuestKind.RaidCrypts, true)]
		[InlineData(QuestKind.KillEikthyr, true)]
		[InlineData(QuestKind.Hunt, true)]
		[InlineData(QuestKind.MineCopper, true)]
		[InlineData(QuestKind.FindBees, true)]
		[InlineData(QuestKind.Forage, false)]
		[InlineData(QuestKind.SellTreasure, false)]
		[InlineData(QuestKind.BuyBelt, false)]
		[InlineData(QuestKind.TradeFood, false)]
		internal void AllButForagingAndTradingTakeTheToughest(QuestKind kind, bool expected)
		{
			Assert.Equal(expected, QuestToughness.TakesToughest(kind));
		}

		/// <summary>
		/// Checks that every biome has a monster to weigh vikings against
		/// </summary>
		[Fact]
		public void EveryBiomeHasAMonsterToWeighVikingsAgainst()
		{
			Assert.Equal(VikingGear.Biomes.Length, QuestFightGame.Prowlers.Length);
		}
	}
}
