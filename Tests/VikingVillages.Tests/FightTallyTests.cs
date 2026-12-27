using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the test log adds up and describes the fights between Vikings and their enemies
	/// </summary>
	public class FightTallyTests
	{
		private const string Shielded = "Plains PC Vikings with a shield";

		/// <summary>
		/// Fills in a side's numbers
		/// </summary>
		/// <param name="side">The side</param>
		/// <param name="seconds">How long it fought, in seconds</param>
		/// <param name="expected">How many attacks QuestFight would give it</param>
		/// <param name="ended">How many of its attacks ended each way, in Ending's order</param>
		private static void Fill(FightTally.Side side, double seconds, double expected, params int[] ended)
		{
			side.Seconds = seconds;
			side.Expected = expected;
			for (int i = 0; i < ended.Length; i++)
			{
				side.Ended[i] = ended[i];
				side.Begun += ended[i];
			}
		}

		/// <summary>
		/// Checks that an attack counts as landing whether or not it's blocked, and only a block that held as stopping it
		/// </summary>
		[Fact]
		public void BlockedAttacksStillLand()
		{
			FightTally.Side side = new FightTally.Side();
			Fill(side, 100.0, 50.0, 10, 2, 8, 4, 6, 5);
			Assert.Equal(24, side.Landed());
			Assert.Equal(12, side.Stopped());
		}

		/// <summary>
		/// Checks an enemy's line, with the shares QuestFight takes
		/// </summary>
		[Fact]
		public void AnEnemysLineGivesQuestFightsShares()
		{
			FightTally.Side side = new FightTally.Side();
			Fill(side, 100.0, 50.0, 10, 2, 8, 4, 6, 5);
			side.Others = 3;
			Assert.Equal("Goblin against " + Shielded + " - 35 attacks in 100.0s: 10 hit, 2 broke the block, 8 blocked, 4 parried, 6 missed, 5 cut short, 3 more caught by them; QuestFight gives it 50.0, 48% of them landing; 50% of those landing blocked", FightTally.DescribeEnemy("Goblin", Shielded, side));
		}

		/// <summary>
		/// Checks that a dodged attack counts toward the share QuestFight takes as landing, which it lowers by dodging
		/// itself, but not as one a shield could have blocked
		/// </summary>
		[Fact]
		public void DodgedAttacksCountTowardThoseLanding()
		{
			FightTally.Side side = new FightTally.Side();
			Fill(side, 100.0, 50.0, 5, 0, 5, 0, 6, 5, 10);
			Assert.Equal("Troll against " + Shielded + " - 31 attacks in 100.0s: 5 hit, 5 blocked, 6 missed, 5 cut short, 10 dodged; QuestFight gives it 50.0, 40% of them landing or dodged; 50% of those landing blocked", FightTally.DescribeEnemy("Troll", Shielded, side));
		}

		/// <summary>
		/// Checks the Vikings' line, with the share of their swings landing and how far apart they are
		/// </summary>
		[Fact]
		public void TheVikingsLineGivesTheirSwings()
		{
			FightTally.Side side = new FightTally.Side();
			Fill(side, 64.0, 0.0, 30, 0, 0, 0, 8, 2);
			Assert.Equal("Plains PC Vikings with SwordBlackmetal - 40 swings in 64.0s: 30 hit, 8 missed, 2 cut short; 75% landing, 1.6s apart", FightTally.DescribeVikings("Plains PC Vikings with SwordBlackmetal", side));
		}

		/// <summary>
		/// Checks that an enemy that never got to attack is described without shares of nothing
		/// </summary>
		[Fact]
		public void AFightWithNoAttacksHasNoShares()
		{
			Assert.Equal("Troll against NPC Vikings with no shield - 0 attacks in 0.0s: none ended; QuestFight gives it 0.0", FightTally.DescribeEnemy("Troll", "NPC Vikings with no shield", new FightTally.Side()));
			Assert.Equal("NPC Vikings with Club - 0 swings in 0.0s: none ended", FightTally.DescribeVikings("NPC Vikings with Club", new FightTally.Side()));
		}

		/// <summary>
		/// Checks that enemies are summed up only when there's more than one against a kind of Vikings, and that the
		/// Vikings come last
		/// </summary>
		[Fact]
		public void SeveralEnemiesAreSummedUp()
		{
			FightTally tally = new FightTally();
			Assert.Empty(tally.Lines());
			Fill(tally.Vikings("Plains PC Vikings with SwordBlackmetal"), 10.0, 0.0, 5);
			Fill(tally.Enemy("Lox", Shielded), 10.0, 4.0, 1);
			Fill(tally.Enemy("Goblin", Shielded), 20.0, 10.0, 3, 0, 2);
			Fill(tally.Enemy("Lox", "NPC Vikings with no shield"), 10.0, 4.0, 1);
			List<string> lines = tally.Lines();
			Assert.Equal(5, lines.Count);
			Assert.StartsWith("Lox against NPC Vikings", lines[0]);
			Assert.StartsWith("Goblin against " + Shielded, lines[1]);
			Assert.StartsWith("Lox against " + Shielded, lines[2]);
			Assert.StartsWith("all enemies against " + Shielded + " - 6 attacks in 30.0s: 4 hit, 2 blocked; QuestFight gives it 14.0, 43% of them landing", lines[3]);
			Assert.StartsWith("Plains PC Vikings with SwordBlackmetal", lines[4]);
		}

		/// <summary>
		/// Works out why a swing with a 2.2 m reach missed a living enemy as big around as a goblin
		/// </summary>
		/// <param name="distance">How far the enemy's edge was, in meters</param>
		/// <param name="angle">How far to the side it was, in degrees</param>
		/// <param name="sweep">How wide the swing sweeps, in degrees</param>
		/// <param name="width">How far to each side of its line it hits, in meters</param>
		/// <returns>Why</returns>
		private static FightTally.Miss Why(float distance, float angle, float sweep, float width)
		{
			return(FightTally.WhyMissed(false, new FightTally.Aim { Distance = distance, Angle = angle, Radius = 0.4f }, 2.2f, sweep, width));
		}

		/// <summary>
		/// Checks that a dead enemy comes before where it was, and one out of reach before how far aside it was
		/// </summary>
		[Fact]
		public void ADeadOrFarEnemyIsMissedForThat()
		{
			Assert.Equal(FightTally.Miss.Dead, FightTally.WhyMissed(true, new FightTally.Aim { Distance = 9f, Angle = 90f }, 2.2f, 90f, 0.3f));
			Assert.Equal(FightTally.Miss.OutOfReach, Why(2.3f, 90f, 90f, 0.3f));
			Assert.Equal(FightTally.Miss.Ahead, Why(2.1f, 0f, 90f, 0.3f));
		}

		/// <summary>
		/// Checks that a chop with no width passes an enemy a little to the side, one with some width catches it, and a
		/// sweep catches one farther around, with the enemy 2 m off from middle to middle
		/// </summary>
		[Fact]
		public void AChopIsNarrowerThanASweep()
		{
			Assert.Equal(FightTally.Miss.Ahead, Why(1.6f, 11f, 0f, 0f));
			Assert.Equal(FightTally.Miss.Aside, Why(1.6f, 12f, 0f, 0f));
			Assert.Equal(FightTally.Miss.Ahead, Why(1.6f, 20f, 0f, 0.3f));
			Assert.Equal(FightTally.Miss.Aside, Why(1.6f, 21f, 0f, 0.3f));
			Assert.Equal(FightTally.Miss.Ahead, Why(1.6f, 65f, 90f, 0.3f));
			Assert.Equal(FightTally.Miss.Aside, Why(1.6f, 66f, 90f, 0.3f));
		}

		/// <summary>
		/// Checks that an enemy pressed up against the Viking is never off to the side of a swing wide enough to meet it
		/// </summary>
		[Fact]
		public void AnEnemyUpCloseIsNeverAside()
		{
			Assert.Equal(FightTally.Miss.Ahead, Why(0f, 170f, 0f, 0f));
			Assert.Equal(FightTally.Miss.Ahead, Why(0.2f, 170f, 0f, 0.3f));
		}

		/// <summary>
		/// Checks the line for a weapon's power attacks at an enemy, with why they missed or were cut short, and where the
		/// enemies were on average, leaving out those already dead
		/// </summary>
		[Fact]
		public void AWeaponsLineSaysWhyItsSwingsMissed()
		{
			FightTally.Blows blows = new FightTally.Blows();
			Fill(blows, 0.0, 0.0, 4, 0, 0, 0, 3, 3);
			blows.AddMiss(FightTally.Miss.Aside, new FightTally.Aim { Distance = 1f, Angle = 2f }, new FightTally.Aim { Distance = 1.5f, Angle = 30f });
			blows.AddMiss(FightTally.Miss.OutOfReach, new FightTally.Aim { Distance = 2f, Angle = 4f }, new FightTally.Aim { Distance = 2.5f, Angle = 10f });
			blows.AddMiss(FightTally.Miss.Dead, new FightTally.Aim { Distance = 9f, Angle = 9f }, new FightTally.Aim());
			blows.Cuts[(int)FightTally.Cut.Staggered] = 2;
			blows.Cuts[(int)FightTally.Cut.Replaced] = 1;
			Assert.Equal("AxeBlackMetal power attacks at Goblin - 10: 4 hit, 3 missed (1 already dead, 1 out of reach, 1 off to the side), 3 cut short (2 staggered, 1 started another attack); 40% landing; living enemies missed were 1.5m off and 3.0 degrees aside as the swing began, 2.0m and 20.0 degrees as it struck", FightTally.DescribeBlows("AxeBlackMetal power attacks at Goblin", blows));
		}

		/// <summary>
		/// Checks that a replaced swing is sorted by how soon it was, with both gaps between the AI's updates, 0.04 and
		/// 0.06 seconds, in the first stretch
		/// </summary>
		/// <param name="seconds">How long after the swing started the other attack did, in seconds</param>
		/// <param name="expected">The stretch of time it belongs to</param>
		[Theory]
		[InlineData(0f, "within 0.07s")]
		[InlineData(0.04f, "within 0.07s")]
		[InlineData(0.0601f, "within 0.07s")]
		[InlineData(0.1f, "0.07 to 0.15s")]
		[InlineData(0.16f, "0.15 to 0.5s")]
		[InlineData(0.5f, "0.15 to 0.5s")]
		[InlineData(0.52f, "over 0.5s")]
		public void ReplacedSwingsAreSortedByHowSoon(float seconds, string expected)
		{
			Assert.Equal(expected, FightTally.ReplacedAfter(seconds));
		}

		/// <summary>
		/// Checks that a weapon's normal swings and power attacks are counted apart, by enemy, after the Vikings' lines
		/// </summary>
		[Fact]
		public void SwingsAreCountedByAttackAndEnemy()
		{
			FightTally tally = new FightTally();
			Fill(tally.BlowsOf("AxeBlackMetal", true, "Goblin"), 0.0, 0.0, 1);
			Fill(tally.BlowsOf("AxeBlackMetal", false, "Goblin"), 0.0, 0.0, 2);
			Fill(tally.BlowsOf("AxeBlackMetal", false, "Troll"), 0.0, 0.0, 3);
			Fill(tally.Vikings("Plains PC Vikings with AxeBlackMetal"), 10.0, 0.0, 6);
			Assert.Same(tally.BlowsOf("AxeBlackMetal", true, "Goblin"), tally.BlowsOf("AxeBlackMetal", true, "Goblin"));
			List<string> lines = tally.Lines();
			Assert.Equal(4, lines.Count);
			Assert.StartsWith("Plains PC Vikings with AxeBlackMetal", lines[0]);
			Assert.Equal("AxeBlackMetal normal swings at Goblin - 2: 2 hit; 100% landing", lines[1]);
			Assert.Equal("AxeBlackMetal normal swings at Troll - 3: 3 hit; 100% landing", lines[2]);
			Assert.Equal("AxeBlackMetal power attacks at Goblin - 1: 1 hit; 100% landing", lines[3]);
		}

		/// <summary>
		/// Checks a staff's line with the damage it did, for each cast and each second, and how much of it was burning
		/// </summary>
		[Fact]
		public void AWeaponsLineGivesItsDamage()
		{
			FightTally.Side side = new FightTally.Side();
			Fill(side, 50.0, 0.0, 6, 0, 0, 0, 4);
			side.Hurt(200.0, false);
			side.Hurt(100.0, false);
			side.Hurt(150.0, true);
			side.Kills = 2;
			Assert.Equal("Mistlands PC Viking mages with StaffFireball - 10 swings in 50.0s: 6 hit, 4 missed; 60% landing, 5.0s apart; 450.0 damage in 2 hits and 150.0 of it burning or poison after, 45.0 a swing, 9.0 a second, 2 killed", FightTally.DescribeVikings("Mistlands PC Viking mages with StaffFireball", side));
		}

		/// <summary>
		/// Checks a spell's line, which has no time of its own, and one for damage from no cast that's followed
		/// </summary>
		[Fact]
		public void ASpellsLineGivesItsCastsAndDamage()
		{
			FightTally.Side side = new FightTally.Side();
			Fill(side, 0.0, 0.0, 1, 0, 0, 0, 1);
			side.Others = 2;
			side.Hurt(80.0, false);
			Assert.Equal("Nova - 2 casts followed: 1 hit, 1 missed, 2 more caught by them; 50% landing; 80.0 damage in 1 hit, 40.0 a cast, 0 killed", FightTally.DescribeSpell("Nova", side));
			FightTally.Side orbs = new FightTally.Side();
			orbs.Hurt(30.0, false);
			Assert.Equal("Orbs - 0 casts followed; 30.0 damage in 1 hit, 0 killed", FightTally.DescribeSpell("Orbs", orbs));
		}

		/// <summary>
		/// Checks that an attack a mage's shield soaks up counts as landing, but not as blocked
		/// </summary>
		[Fact]
		public void ASoakedUpAttackLands()
		{
			FightTally.Side side = new FightTally.Side();
			Fill(side, 10.0, 0.0, 1, 0, 1, 0, 0, 0, 0, 2);
			Assert.Equal(4, side.Landed());
			Assert.Equal(1, side.Stopped());
			Assert.Contains("2 soaked up by a Staff of Protection's shield", FightTally.DescribeEnemy("Seeker", Shielded, side));
		}

		/// <summary>
		/// Checks that the damage is added up for all the enemies against a kind of Vikings
		/// </summary>
		[Fact]
		public void DamageIsSummedUpForAllEnemies()
		{
			FightTally tally = new FightTally();
			FightTally.Side lox = tally.Enemy("Lox", Shielded);
			Fill(lox, 10.0, 0.0, 1);
			lox.Hurt(60.0, false);
			lox.Kills = 1;
			FightTally.Side goblin = tally.Enemy("Goblin", Shielded);
			Fill(goblin, 10.0, 0.0, 1);
			goblin.Hurt(40.0, false);
			Assert.EndsWith("; 100.0 damage in 2 hits, 50.0 an attack, 5.0 a second, 1 killed", tally.Lines()[2]);
		}
	}
}
