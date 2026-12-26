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
	}
}
