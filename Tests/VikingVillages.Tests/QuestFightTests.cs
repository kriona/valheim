using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a quest's fight is worked out - how long it takes, how often the enemies attack and for how long, and
	/// what their hits deal the vikings through their shields and armor
	/// </summary>
	public class QuestFightTests
	{
		/// <summary>
		/// Makes a viking for a fight against one kind of enemy, who blocks a quarter of the hits landing on it with a
		/// shield
		/// </summary>
		/// <param name="swing">What a swing of its deals the enemy</param>
		/// <param name="health">Its most health</param>
		/// <param name="armor">Its armor</param>
		/// <param name="blockPower">Its shield's block power, or 0 without one</param>
		/// <param name="hits">What each of the enemy's attacks deals it at once, before its shield and armor</param>
		/// <returns>The viking</returns>
		private static Fighter Viking(float swing, float health, float armor, float blockPower, params float[] hits)
		{
			Fighter fighter = new Fighter { Health = health, Armor = armor, BlockPower = blockPower, BlockShare = 0.25f };
			fighter.Swings.Add(swing);
			fighter.Blows.Add(new List<float>(hits).ConvertAll((float hit) => new Blow { Direct = hit }));
			return(fighter);
		}

		/// <summary>
		/// Makes a number of vikings alike
		/// </summary>
		/// <param name="count">How many</param>
		/// <param name="make">Makes one</param>
		/// <returns>The vikings</returns>
		private static List<Fighter> Alike(int count, System.Func<Fighter> make)
		{
			List<Fighter> fighters = new List<Fighter>();
			for (int i = 0; i < count; i++)
			{
				fighters.Add(make());
			}
			return(fighters);
		}

		/// <summary>
		/// Makes Eikthyr, as his prefab gives him - 500 health, a gore every 5 seconds, a charge every 25 and a stomp
		/// that strikes all around every 40, and 2 seconds at least between them
		/// </summary>
		/// <returns>Eikthyr</returns>
		private static Enemy Eikthyr()
		{
			Enemy enemy = new Enemy { Health = 500f, MinInterval = 2f };
			enemy.Attacks.Add(new EnemyAttack { Interval = 5f });
			enemy.Attacks.Add(new EnemyAttack { Interval = 25f });
			enemy.Attacks.Add(new EnemyAttack { Interval = 40f, Area = true });
			return(enemy);
		}

		/// <summary>
		/// Makes an enemy with one attack
		/// </summary>
		/// <param name="health">Its health</param>
		/// <param name="interval">How long it waits before attacking again, in seconds</param>
		/// <param name="area">Whether the attack strikes all around</param>
		/// <returns>The enemy</returns>
		private static Enemy OneAttack(float health, float interval, bool area)
		{
			Enemy enemy = new Enemy { Health = health };
			enemy.Attacks.Add(new EnemyAttack { Interval = interval, Area = area });
			return(enemy);
		}

		/// <summary>
		/// Fights one enemy of one kind
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <param name="fighters">The vikings</param>
		/// <returns>How it goes</returns>
		private static FightResult FightOne(Enemy enemy, List<Fighter> fighters)
		{
			return(QuestFight.Fight(new List<Enemy> { enemy }, new List<int> { 0 }, 1, fighters));
		}

		[Fact]
		public void AFightLastsTheEnemysHealthOverTheDamageDealtEachSecond()
		{
			Assert.Equal(50f, QuestFight.FightSeconds(500f, 10f), 3);
			Assert.Equal(QuestFight.MostSeconds, QuestFight.FightSeconds(500f, 0f), 3);
			Assert.Equal(QuestFight.MostSeconds, QuestFight.FightSeconds(1000000f, 1f), 3);
		}

		[Fact]
		public void EachVikingSwingsEverySwingSecondsLandingSomeOfThem()
		{
			FightResult result = FightOne(new Enemy { Health = 500f }, Alike(2, () => Viking(16f, 60f, 0f, 0f)));
			float perSecond = 2f * 16f * QuestFight.LandShare / QuestSim.SwingSeconds;
			Assert.Equal(500f / perSecond, result.Seconds, 3);
		}

		[Fact]
		public void AnEnemyUsesEachAttackAsOftenAsItsIntervalLetsIt()
		{
			List<float> uses = QuestFight.Uses(Eikthyr().Attacks, 2f, 100f);
			Assert.Equal(20f, uses[0], 3);
			Assert.Equal(4f, uses[1], 3);
			Assert.Equal(2.5f, uses[2], 3);
		}

		[Fact]
		public void AnEnemyNeverAttacksMoreOftenThanItsLeastInterval()
		{
			List<EnemyAttack> quick = new List<EnemyAttack> { new EnemyAttack { Interval = 0f }, new EnemyAttack { Interval = 1f } };
			List<float> uses = QuestFight.Uses(quick, 4f, 100f);
			Assert.Equal(25f, uses[0] + uses[1], 3);
			Assert.Equal(uses[0], uses[1], 3);
			List<float> unhurried = QuestFight.Uses(quick, 0f, 100f);
			Assert.Equal(100f / QuestFight.AttackSeconds, unhurried[0] + unhurried[1], 3);
		}

		[Fact]
		public void AWeaponAnEnemyMayHaveIsUsedAsOftenAsItsChanceOfHavingIt()
		{
			// A draugr has an axe 3 times in 4 and a bow otherwise
			List<EnemyAttack> draugr = new List<EnemyAttack> { new EnemyAttack { Interval = 3f, Share = 0.75f }, new EnemyAttack { Interval = 4f, Share = 0.25f } };
			List<float> uses = QuestFight.Uses(draugr, 0f, 60f);
			Assert.Equal(15f, uses[0], 3);
			Assert.Equal(3.75f, uses[1], 3);
		}

		[Fact]
		public void ArmorTakesOffHitsTheWayTheGamesDoes()
		{
			Assert.Equal(12f, QuestFight.Taken(20f, Viking(0f, 100f, 8f, 0f)), 3);
			Assert.Equal(5f, QuestFight.Taken(20f, Viking(0f, 100f, 20f, 0f)), 3);
			Assert.Equal(20f, QuestFight.Taken(20f, Viking(0f, 100f, 0f, 0f)), 3);
			Assert.Equal(0f, QuestFight.Taken(0f, Viking(0f, 100f, 8f, 0f)), 3);
		}

		[Fact]
		public void AShieldBlocksSomeOfTheHitsLikeArmorFirst()
		{
			// Blocked, a quarter of the time, 20 through a block power of 10 leaves 10, and unblocked it's all 20
			Assert.Equal(17.5f, QuestFight.Taken(20f, Viking(0f, 100f, 0f, 10f)), 3);
			Assert.True(QuestFight.Taken(20f, Viking(0f, 100f, 6f, 10f)) < QuestFight.Taken(20f, Viking(0f, 100f, 6f, 0f)));
		}

		/// <summary>
		/// Checks the share of the hits a viking blocks at the middle of the skills of the Meadows, the Black Forest, the
		/// Swamp, the Mountains and the Plains, and at the least and most a skill can be
		/// </summary>
		/// <param name="level">Its Blocking skill's level</param>
		/// <param name="expected">The share</param>
		[Theory]
		[InlineData(0f, 0.112f)]
		[InlineData(6.5f, 0.132f)]
		[InlineData(19f, 0.171f)]
		[InlineData(31f, 0.207f)]
		[InlineData(44f, 0.248f)]
		[InlineData(56f, 0.284f)]
		[InlineData(100f, 0.42f)]
		[InlineData(150f, 0.42f)]
		public void ABetterBlockerBlocksMoreOfTheHits(float level, float expected)
		{
			Assert.Equal(expected, QuestFight.BlockShare(level), 3);
		}

		/// <summary>
		/// Checks that of two vikings alike with the same shield, the one with the better Blocking skill is harmed less
		/// </summary>
		[Fact]
		public void ABetterBlockerIsHarmedLess()
		{
			Fighter novice = Viking(10f, 100f, 0f, 10f, 20f);
			novice.BlockShare = QuestFight.BlockShare(6.5f);
			Fighter master = Viking(10f, 100f, 0f, 10f, 20f);
			master.BlockShare = QuestFight.BlockShare(56f);
			Enemy enemy = OneAttack(500f, 5f, false);
			Assert.True(FightOne(enemy, new List<Fighter> { master }).Harms[0] < FightOne(enemy, new List<Fighter> { novice }).Harms[0]);
		}

		/// <summary>
		/// Checks that a viking dodges its share of the hits that would take 30% of its health, but no weaker ones and
		/// none a roll can't dodge
		/// </summary>
		[Fact]
		public void OnlyHardHitsAreDodged()
		{
			Fighter dodger = Viking(10f, 100f, 0f, 0f, 40f);
			dodger.DodgeShare = 0.25f;
			Assert.Equal(30f, QuestFight.Taken(40f, dodger), 3);
			Assert.Equal(40f, QuestFight.Taken(40f, dodger, false), 3);
			Assert.Equal(20f, QuestFight.Taken(20f, dodger), 3);
		}

		[Fact]
		public void AnAttackThatStrikesAllAroundHitsEveryViking()
		{
			float areaHarm = FightOne(OneAttack(500f, 10f, true), Alike(2, () => Viking(10f, 100f, 0f, 0f, 20f))).HarmShares[0];
			float aimedHarm = FightOne(OneAttack(500f, 10f, false), Alike(2, () => Viking(10f, 100f, 0f, 0f, 20f))).HarmShares[0];
			Assert.Equal(areaHarm, aimedHarm * 2f, 2);
		}

		[Fact]
		public void PoisonFromOneAttackOfAnEnemyCountsOnceAtMost()
		{
			// Attacking every 2 seconds for 60, 9 of its 30 attacks land, but its poison only takes once
			Enemy blob = OneAttack(50f, 2f, true);
			List<Blow> poison = new List<Blow> { new Blow { OverTime = 90f } };
			List<Blow> direct = new List<Blow> { new Blow { Direct = 90f } };
			List<float> third = new List<float> { 1f / 3f };
			Fighter bare = Viking(0f, 100f, 0f, 0f);
			Assert.Equal(90f, QuestFight.HarmFrom(blob, poison, 60f, third, bare), 3);
			Assert.Equal(90f * 9f, QuestFight.HarmFrom(blob, direct, 60f, third, bare), 2);
			// Barely attacking, the poison counts for as much of a dose as lands
			Assert.Equal(90f * 0.3f * 0.5f, QuestFight.HarmFrom(blob, poison, 1f, third, bare), 3);
		}

		[Fact]
		public void AlikeVikingsDrawAnEnemysAttacksEvenly()
		{
			List<float> draws = QuestFight.Draws(Alike(4, () => Viking(10f, 100f, 5f, 0f, 20f)), 0, 0);
			Assert.All(draws, (float draw) => Assert.Equal(0.25f, draw, 3));
		}

		[Fact]
		public void AStrongerVikingDrawsMoreOfAnEnemysAttacks()
		{
			// The first takes 20 of a hit to its 100 health, 5 hits, and the second 10 to its 200, 20 hits - 4 times as
			// many, drawing 16 times as many of the attacks, squared
			List<Fighter> fighters = new List<Fighter> { Viking(10f, 100f, 0f, 0f, 20f), Viking(10f, 200f, 0f, 0f, 10f) };
			List<float> draws = QuestFight.Draws(fighters, 0, 0);
			Assert.Equal(1f / 17f, draws[0], 3);
			Assert.Equal(16f / 17f, draws[1], 3);
		}

		[Fact]
		public void TheStrongerLosesMoreOfTheirHealthToSpareTheWeaker()
		{
			FightResult result = FightOne(OneAttack(500f, 5f, false), new List<Fighter> { Viking(10f, 100f, 0f, 0f, 20f), Viking(10f, 200f, 0f, 0f, 10f) });
			Assert.True(result.HarmShares[1] > result.HarmShares[0]);
			Assert.True(result.Harms[1] > result.Harms[0]);
		}

		[Fact]
		public void AStrongerFellowSparesTheWeaker()
		{
			Enemy enemy = OneAttack(500f, 5f, false);
			float withAlike = FightOne(enemy, Alike(2, () => Viking(10f, 100f, 0f, 0f, 20f))).HarmShares[0];
			float withStronger = FightOne(enemy, new List<Fighter> { Viking(10f, 100f, 0f, 0f, 20f), Viking(10f, 200f, 0f, 0f, 10f) }).HarmShares[0];
			Assert.True(withStronger < withAlike);
		}

		[Fact]
		public void AVikingAHitCantHurtDrawsItAll()
		{
			List<Fighter> fighters = new List<Fighter> { Viking(10f, 100f, 0f, 0f, 20f), Viking(10f, 100f, 0f, 0f, 0f), Viking(10f, 100f, 0f, 0f, 0f) };
			List<float> draws = QuestFight.Draws(fighters, 0, 0);
			Assert.Equal(new List<float> { 0f, 0.5f, 0.5f }, draws);
		}

		[Fact]
		public void MoreVikingsEndAFightSoonerAndEachTakesLess()
		{
			FightResult byTwo = FightOne(Eikthyr(), Alike(2, () => Viking(16f, 60f, 6f, 0f, 20f, 15f, 15f)));
			FightResult byThree = FightOne(Eikthyr(), Alike(3, () => Viking(16f, 60f, 6f, 0f, 20f, 15f, 15f)));
			Assert.True(byThree.Seconds < byTwo.Seconds);
			Assert.True(byThree.HarmShares[0] < byTwo.HarmShares[0]);
		}

		[Fact]
		public void BetterGearHurtsLess()
		{
			float rags = FightOne(Eikthyr(), Alike(2, () => Viking(10f, 50f, 2f, 0f, 20f, 15f, 15f))).HarmShares[0];
			float leather = FightOne(Eikthyr(), Alike(2, () => Viking(20f, 50f, 8f, 10f, 20f, 15f, 15f))).HarmShares[0];
			Assert.True(leather < rags);
		}

		[Fact]
		public void TwoVikingsAgainstEikthyr()
		{
			// Two vikings each swinging for 16, with 6 armor and 60 health, bring 500 health down in 33.3 seconds, in
			// which each takes 1 gore of 20 through its armor - 14 - 0.2 charges and 0.25 stomps of 15 - 9 - for 18.05
			FightResult result = FightOne(Eikthyr(), Alike(2, () => Viking(16f, 60f, 6f, 0f, 20f, 15f, 15f)));
			Assert.Equal(33.33f, result.Seconds, 1);
			Assert.Equal(0.3f, result.HarmShares[0], 3);
			Assert.Equal(0.3f, result.HarmShares[1], 3);
			Assert.Equal(18.05f, result.Harms[0], 1);
			Assert.Equal(18.05f, result.Harms[1], 1);
		}

		/// <summary>
		/// Checks that a viking who takes a healing mead along drinks it as the fight wears it down below half its health,
		/// leaving it harmed by less, while the harm the fight does it stays the same
		/// </summary>
		[Fact]
		public void AMeadDrunkInTheFightLeavesLessHarm()
		{
			Fighter withMead = Viking(8f, 60f, 6f, 0f, 20f, 15f, 15f);
			withMead.Meads = 1;
			withMead.MeadHeal = 50f;
			withMead.MeadCooldown = 120f;
			FightResult result = FightOne(Eikthyr(), new List<Fighter> { withMead, Viking(8f, 60f, 6f, 0f, 20f, 15f, 15f) });
			Assert.Equal(result.Harms[1], result.Harms[0], 3);
			Assert.True(result.Healed[0] > 0f);
			Assert.Equal(0f, result.Healed[1]);
			Assert.True(result.HarmShares[0] < result.HarmShares[1]);
		}

		/// <summary>
		/// Checks that a viking drinks a mead once a fight leaves it below half its health, another only once the last
		/// one's cooldown is over, none past what it has, and that a mead never heals it past its full health
		/// </summary>
		[Fact]
		public void MeadsAreDrunkWhenBadlyHurtAndNoSoonerThanTheirCooldown()
		{
			// 150 harm over 100 seconds to 100 health: below 50 at 34 seconds, healed 50 to 99, and below 50 again at 68
			Assert.Equal(50f, QuestFight.MeadHealing(150f, 100f, 100f, 2, 50f, 120f, out int waiting), 3);
			Assert.Equal(1, waiting);
			Assert.Equal(100f, QuestFight.MeadHealing(150f, 100f, 100f, 2, 50f, 10f, out int ready), 3);
			Assert.Equal(2, ready);
			Assert.Equal(100f, QuestFight.MeadHealing(150f, 100f, 100f, 5, 50f, 10f, out int _), 3);
			Assert.Equal(0f, QuestFight.MeadHealing(40f, 100f, 100f, 2, 50f, 10f, out int unhurt), 3);
			Assert.Equal(0, unhurt);
			Assert.Equal(0f, QuestFight.MeadHealing(150f, 100f, 100f, 0, 50f, 10f, out int _), 3);
			// Brought to 49 at once, a 125 mead heals only the 51 it's missing
			Assert.Equal(51f, QuestFight.MeadHealing(51f, 100f, 1f, 1, 125f, 120f, out int _), 3);
		}

		[Fact]
		public void VikingsWhoCantHurtTheirEnemyFightTheLongest()
		{
			FightResult result = FightOne(OneAttack(500f, 5f, false), new List<Fighter> { Viking(0f, 60f, 0f, 0f, 20f) });
			Assert.Equal(QuestFight.MostSeconds, result.Seconds, 3);
			Assert.True(result.HarmShares[0] >= 1f);
		}

		[Fact]
		public void EnemiesOfAPackKeepAttackingUntilTheirTurnToGoDown()
		{
			// Three that take 10 seconds each to bring down, in packs of 2: the first attacks for 10, the second for 20,
			// and the third, coming after, for 10 - while the fight takes 30, the time to bring all three down
			List<float> alive = QuestFight.AliveSeconds(new List<int> { 0, 0, 0 }, new List<float> { 10f }, 2, out float seconds);
			Assert.Equal(new List<float> { 10f, 20f, 10f }, alive);
			Assert.Equal(30f, seconds, 3);
			List<float> together = QuestFight.AliveSeconds(new List<int> { 0, 0, 0 }, new List<float> { 10f }, 0, out float allSeconds);
			Assert.Equal(new List<float> { 10f, 20f, 30f }, together);
			Assert.Equal(30f, allSeconds, 3);
		}

		[Fact]
		public void BiggerPacksHurtMore()
		{
			List<Enemy> kinds = new List<Enemy> { OneAttack(100f, 3f, false) };
			List<int> foes = new List<int> { 0, 0, 0, 0 };
			float alone = QuestFight.Fight(kinds, foes, 1, Alike(2, () => Viking(20f, 100f, 0f, 0f, 20f))).HarmShares[0];
			float paired = QuestFight.Fight(kinds, foes, 2, Alike(2, () => Viking(20f, 100f, 0f, 0f, 20f))).HarmShares[0];
			Assert.True(paired > alone);
		}

		[Fact]
		public void EachKindIsWeighedOnItsOwn()
		{
			// A viking who can't hurt the second kind fights it the longest, so it's the second that harms it most
			List<Enemy> kinds = new List<Enemy> { OneAttack(100f, 3f, false), OneAttack(100f, 3f, false) };
			Fighter fighter = Viking(20f, 100f, 0f, 0f, 20f);
			fighter.Swings.Add(0f);
			fighter.Blows.Add(new List<Blow> { new Blow { Direct = 20f } });
			FightResult result = QuestFight.Fight(kinds, new List<int> { 0, 1 }, 1, new List<Fighter> { fighter });
			Assert.Equal(QuestFight.MostSeconds, result.Seconds, 3);
			Assert.True(result.HarmShares[0] > 10f);
		}

		[Fact]
		public void EnemiesComeOneOfEachKindInTurn()
		{
			Assert.Equal(new List<int> { 0, 1, 2, 0, 1, 0, 0 }, QuestFight.Order(new List<int> { 4, 2, 1 }));
			Assert.Equal(new List<int> { 1, 1 }, QuestFight.Order(new List<int> { 0, 2 }));
			Assert.Empty(QuestFight.Order(new List<int>()));
		}

		/// <summary>
		/// Makes an Elsa for a fight against one kind of enemy
		/// </summary>
		/// <param name="swing">What a swing of hers deals the enemy</param>
		/// <param name="bolt">What a hit of her Icebolt deals it</param>
		/// <param name="nova">What a hit of her Nova deals it</param>
		/// <returns>The viking</returns>
		private static Fighter Elsa(float swing, float bolt, float nova)
		{
			Fighter fighter = Viking(swing, 100f, 0f, 0f, 20f);
			fighter.Bolts.Add(bolt);
			fighter.Novas.Add(nova);
			return(fighter);
		}

		[Fact]
		public void AVikingWhoDoesntCastDealsOnlyTheirSwings()
		{
			float expected = 16f * QuestFight.LandShare / QuestSim.SwingSeconds;
			Assert.Equal(expected, QuestFight.PerSecond(Viking(16f, 100f, 0f, 0f), 0, 3), 4);
			Assert.Equal(expected, QuestFight.PerSecond(Elsa(16f, 0f, 0f), 0, 3), 4);
		}

		[Fact]
		public void ElsaCastsBetweenHerSwings()
		{
			// In a pack of 3, Icebolt half of every 8 seconds, 1.5 seconds of casting and rest each, and Nova every 15
			// for the two thirds of the fight with 2 or more up, catching 2.5 of them, 1.7 seconds each - her swings
			// for the rest: 16 * 0.5192 + 40 * 0.0625 + 30 * 0.0444 * 2.5 = 14.14, three quarters landing
			Assert.Equal(10.605f, QuestFight.PerSecond(Elsa(16f, 40f, 30f), 0, 3), 3);
		}

		[Fact]
		public void NovaWaitsForACrowd()
		{
			// Alone, an enemy only ever gets Icebolt, and her Nova takes none of her time
			float bolts = QuestFight.BoltShare / IceSpellRules.BoltCooldown;
			float swings = (1f - bolts * (IceSpellRules.BoltCastTime + IceSpellRules.WeaponRest)) / QuestSim.SwingSeconds;
			Assert.Equal((16f * swings + 40f * bolts) * QuestFight.LandShare, QuestFight.PerSecond(Elsa(16f, 40f, 30f), 0, 1), 4);
		}

		[Theory]
		[InlineData(1, 0f, 0f)]
		[InlineData(2, 0.5f, 2f)]
		[InlineData(3, 0.6667f, 2.5f)]
		[InlineData(4, 0.75f, 3f)]
		public void NovaCatchesThoseOfThePackStillUp(int pack, float up, float caught)
		{
			Assert.Equal(up, QuestFight.NovaUp(pack), 3);
			Assert.Equal(caught, QuestFight.NovaCaught(pack), 3);
		}

		[Fact]
		public void ElsaEndsAFightSooner()
		{
			Enemy enemy = OneAttack(500f, 5f, false);
			FightResult plain = FightOne(enemy, new List<Fighter> { Viking(16f, 100f, 0f, 0f, 20f) });
			FightResult elsa = FightOne(enemy, new List<Fighter> { Elsa(16f, 40f, 30f) });
			Assert.True(elsa.Seconds < plain.Seconds);
			Assert.True(elsa.Harms[0] < plain.Harms[0]);
		}

		/// <summary>
		/// Makes a brood, weak and coming in swarms - 20 health, and an attack every 3 seconds
		/// </summary>
		/// <returns>The brood</returns>
		private static Enemy Brood()
		{
			Enemy brood = OneAttack(20f, 3f, false);
			brood.Swarms = true;
			return(brood);
		}

		/// <summary>
		/// Makes a mage whose blast fells a brood, cast every 5 seconds, and who swings a knife that does too
		/// </summary>
		/// <returns>The mage</returns>
		private static Fighter Mage()
		{
			Fighter mage = Viking(30f, 100f, 0f, 0f, 20f);
			mage.Blasts.Add(150f);
			mage.BlastSeconds = 5f;
			return(mage);
		}

		[Fact]
		public void ASwingBringsDownOneOfASwarmHoweverHard()
		{
			float one = QuestFight.LandShare / QuestSim.SwingSeconds;
			Assert.Equal(one, QuestFight.Downs(Viking(20f, 100f, 0f, 0f), 0, 20f, 6f), 4);
			Assert.Equal(one, QuestFight.Downs(Viking(200f, 100f, 0f, 0f), 0, 20f, 6f), 4);
			Assert.Equal(one / 2f, QuestFight.Downs(Viking(10f, 100f, 0f, 0f), 0, 20f, 6f), 4);
		}

		[Fact]
		public void ABlastCatchesAllOfASwarmStillUp()
		{
			// 3.5 of 6 up on average, against a swing's one every 1.6 seconds
			Assert.Equal(3.5f * QuestFight.LandShare / 5f, QuestFight.Downs(Mage(), 0, 20f, 6f), 4);
			// With only one up, the knife is quicker
			Assert.Equal(QuestFight.LandShare / QuestSim.SwingSeconds, QuestFight.Downs(Mage(), 0, 20f, 1f), 4);
		}

		[Fact]
		public void FirstBlastsThinASwarmBeforeItAttacks()
		{
			Assert.Equal(1f, QuestFight.LeftAfterBlasts(new List<Fighter> { Viking(30f, 100f, 0f, 0f) }, 0, 20f), 4);
			Assert.Equal(0.25f, QuestFight.LeftAfterBlasts(new List<Fighter> { Mage() }, 0, 20f), 4);
			Assert.Equal(0.0625f, QuestFight.LeftAfterBlasts(new List<Fighter> { Mage(), Mage() }, 0, 20f), 4);
		}

		[Fact]
		public void AMageSparesTheVikingsMostOfASwarmsHarm()
		{
			List<int> broods = new List<int>(new int[12]);
			FightResult plain = QuestFight.Fight(new List<Enemy> { Brood() }, broods, 3, Alike(4, () => Viking(30f, 100f, 0f, 0f, 20f)));
			List<Fighter> withMage = Alike(3, () => Viking(30f, 100f, 0f, 0f, 20f));
			withMage.Add(Mage());
			FightResult mage = QuestFight.Fight(new List<Enemy> { Brood() }, broods, 3, withMage);
			Assert.InRange(mage.Harms[0], 0.01f, plain.Harms[0] / 5f);
			Assert.True(mage.Seconds < plain.Seconds);
		}

		[Fact]
		public void SwarmsAreFoughtApartFromTheRest()
		{
			List<Enemy> kinds = new List<Enemy> { OneAttack(200f, 5f, false), Brood() };
			List<Fighter> fighters = Alike(3, () =>
			{
				Fighter viking = Viking(30f, 100f, 0f, 0f, 20f);
				viking.Swings.Add(30f);
				viking.Blows.Add(new List<Blow> { new Blow { Direct = 20f } });
				return(viking);
			});
			FightResult seekers = QuestFight.Fight(kinds, new List<int> { 0, 0, 0 }, 3, fighters);
			FightResult broods = QuestFight.Fight(kinds, new List<int> { 1, 1, 1, 1 }, 3, fighters);
			FightResult both = QuestFight.Fight(kinds, QuestFight.Order(new List<int> { 3, 4 }), 3, fighters);
			Assert.Equal(seekers.Seconds + broods.Seconds, both.Seconds, 3);
			Assert.Equal(seekers.Harms[0] + broods.Harms[0], both.Harms[0], 3);
		}

		[Fact]
		public void ADvergrMageThrowsSpellsAsOftenAsTheirIntervalLetsThem()
		{
			Fighter mage = Viking(130f, 350f, 0f, 0f);
			mage.SwingSeconds = 6f;
			Assert.Equal(130f * QuestFight.LandShare / 6f, QuestFight.PerSecond(mage, 0, 3), 3);
		}

		/// <summary>
		/// Makes a list of creatures and how many of each
		/// </summary>
		/// <param name="pairs">Each creature's prefab name followed by how many</param>
		/// <returns>The list</returns>
		private static List<KeyValuePair<string, int>> Creatures(params object[] pairs)
		{
			List<KeyValuePair<string, int>> list = new List<KeyValuePair<string, int>>();
			for (int i = 0; i + 1 < pairs.Length; i += 2)
			{
				list.Add(new KeyValuePair<string, int>((string)pairs[i], (int)pairs[i + 1]));
			}
			return(list);
		}

		[Fact]
		public void RaidsFightEveryCreatureOfThePlace()
		{
			Assert.Equal(Creatures("Skeleton", 8, "Skeleton_Poison", 2, "Ghost", 1), QuestFightGame.Fought(QuestKind.RaidBurialChambers, 2));
			// One who goes alone fights as many as 2 do, for the same loot
			Assert.Equal(Creatures("Skeleton", 8, "Skeleton_Poison", 2, "Ghost", 1), QuestFightGame.Fought(QuestKind.RaidBurialChambers, 1));
			Assert.Equal(Creatures("Ghost", 6, "Skeleton", 9, "Skeleton_Poison", 3), QuestFightGame.Fought(QuestKind.HuntGhosts, 3));
			Assert.Equal(Creatures("Draugr", 9, "Draugr_Elite", 2, "Blob", 3), QuestFightGame.Fought(QuestKind.RaidCrypts, 3));
			Assert.Equal(Creatures("Ulv", 9, "Fenring_Cultist", 3, "Bat", 6), QuestFightGame.Fought(QuestKind.RaidFrostCaves, 3));
		}

		/// <summary>
		/// Checks that a viking in Plains gear can clear burial chambers alone at no risk of dying - harmed by less than a
		/// third of its health, with no meads and no blocking, by 8 skeletons, 2 rancid remains and a ghost that attack
		/// as often as any enemy can
		/// </summary>
		[Fact]
		public void OnePlainsVikingClearsBurialChambersAlone()
		{
			List<Enemy> dead = new List<Enemy> { OneAttack(40f, QuestFight.AttackSeconds, false), OneAttack(100f, QuestFight.AttackSeconds, false), OneAttack(60f, QuestFight.AttackSeconds, false) };
			// A black metal sword at a Plains viking's skill, which ghosts resist, and lox armor
			Fighter viking = new Fighter { Health = 195f, Armor = 60f };
			viking.Swings.AddRange(new[] { 60f, 60f, 30f });
			viking.Blows.Add(new List<Blow> { new Blow { Direct = 25f } });
			viking.Blows.Add(new List<Blow> { new Blow { Direct = 20f, OverTime = 30f } });
			viking.Blows.Add(new List<Blow> { new Blow { Direct = 25f } });
			FightResult result = QuestFight.Fight(dead, QuestFight.Order(new List<int> { 8, 2, 1 }), 2, new List<Fighter> { viking });
			Assert.InRange(result.HarmShares[0], 0f, 0.33f);
			Assert.InRange(result.Seconds, 1f, 60f);
		}

		[Fact]
		public void QuestsThatKillNothingFightNothing()
		{
			Assert.Equal(Creatures("Eikthyr", 1), QuestFightGame.Fought(QuestKind.KillEikthyr, 2));
			Assert.Empty(QuestFightGame.Fought(QuestKind.MineCopper, 2));
			Assert.Empty(QuestFightGame.Fought(QuestKind.SellTreasure, 2));
		}

		[Theory]
		[InlineData(55.5f, 100f, 0.55f)]
		[InlineData(100f, 100f, 1f)]
		[InlineData(150f, 100f, 1.5f)]
		[InlineData(0.5f, 100f, 0f)]
		[InlineData(10f, 0f, 0f)]
		public void HarmRoundsDownToWholeHundredths(float harm, float health, float expected)
		{
			Assert.Equal(expected, QuestFight.Share(harm, health), 4);
		}
	}
}
