using System.Collections.Generic;
using RecentLogins.Logins;

namespace RecentLogins.Tests
{
	/// <summary>
	/// Tests how the bosses rank and finding the latest a character has killed (see Bosses)
	/// </summary>
	public class BossesTests
	{
		/// <summary>
		/// Checks that the bosses rank in the order they're fought, with none and other creatures at 0, matching names
		/// ignoring case and spaces around them
		/// </summary>
		[Fact]
		public void RanksInTheOrderTheyreFought()
		{
			Assert.Equal(0, Bosses.Rank(""));
			Assert.Equal(0, Bosses.Rank(null));
			Assert.Equal(0, Bosses.Rank("$enemy_troll"));
			Assert.Equal(1, Bosses.Rank(Bosses.Eikthyr));
			Assert.Equal(5, Bosses.Rank(" $Enemy_GoblinKing "));
			Assert.True(Bosses.Rank(Bosses.Moder) < Bosses.Rank(Bosses.Yagluth));
			Assert.True(Bosses.Rank(Bosses.Queen) < Bosses.Rank(Bosses.Fader));
		}

		/// <summary>
		/// Checks that the later of two bosses is picked, as Order names it, and that a boss beats none or another
		/// creature
		/// </summary>
		[Fact]
		public void StrongestPicksTheLaterBoss()
		{
			Assert.Equal(Bosses.Bonemass, Bosses.Strongest(Bosses.Elder, Bosses.Bonemass));
			Assert.Equal(Bosses.Fader, Bosses.Strongest(Bosses.Fader, Bosses.Eikthyr));
			Assert.Equal(Bosses.Yagluth, Bosses.Strongest("", "$ENEMY_GOBLINKING"));
			Assert.Equal("", Bosses.Strongest("", "$enemy_troll"));
		}

		/// <summary>
		/// Checks that the latest boss among a character's kills is found, whatever else they've killed and in whatever
		/// order, leaving out a count of none
		/// </summary>
		[Fact]
		public void LatestFindsTheLatestBossKilled()
		{
			Dictionary<string, float> kills = new Dictionary<string, float>
			{
				{ "$enemy_greydwarf", 300f },
				{ Bosses.Yagluth, 1f },
				{ Bosses.Eikthyr, 3f },
				{ Bosses.Queen, 0f }
			};
			Assert.Equal(Bosses.Yagluth, Bosses.Latest(kills));
			Assert.Equal("", Bosses.Latest(new Dictionary<string, float> { { "$enemy_neck", 12f } }));
		}
	}
}
