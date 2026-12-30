using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a city sends a second party for something it already has a quest out for (see SecondParties)
	/// </summary>
	public class SecondPartiesTests
	{
		/// <summary>
		/// Makes a quest that has set out, each of its vikings bringing home the same
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for</param>
		/// <param name="amount">How many of it the city wanted</param>
		/// <param name="vikings">How many vikings are on it</param>
		/// <param name="each">How many each brings home</param>
		/// <returns>The quest</returns>
		private static QuestRecord Out(QuestKind kind, string item, int amount, int vikings, int each)
		{
			QuestRecord record = Waiting(kind, item, amount);
			for (int i = 0; i < vikings; i++)
			{
				record.Plans.Add(new MemberPlan { Loot = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(item, each) } });
			}
			return(record);
		}

		/// <summary>
		/// Makes a quest that hasn't set out yet
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for</param>
		/// <param name="amount">How many of it the city wants</param>
		/// <returns>The quest</returns>
		private static QuestRecord Waiting(QuestKind kind, string item, int amount)
		{
			return(new QuestRecord { Kind = kind, Item = item, Amount = amount });
		}

		/// <summary>
		/// Checks that hunts, forages and raids for an item can have a second party
		/// </summary>
		/// <param name="kind">The quest, by name</param>
		/// <param name="item">What it's for</param>
		[Theory]
		[InlineData("Hunt", "")]
		[InlineData("Hunt", "DeerMeat")]
		[InlineData("Forage", "Raspberry")]
		[InlineData("HuntAbominations", "Root")]
		[InlineData("HuntBears", "BjornHide")]
		[InlineData("RaidInfestedMines", "Mandible")]
		public void SendsASecondPartyForItems(string kind, string item)
		{
			Assert.True(SecondParties.Allows((QuestKind)System.Enum.Parse(typeof(QuestKind), kind), item));
		}

		/// <summary>
		/// Checks that sap, coins, trades and bosses never have a second party
		/// </summary>
		/// <param name="kind">The quest, by name</param>
		/// <param name="item">What it's for</param>
		[Theory]
		[InlineData("CollectSap", "Sap")]
		[InlineData("RaidBurialChambers", "Coins")]
		[InlineData("BuySpice", "")]
		[InlineData("BuyBarley", "")]
		[InlineData("TradeFood", "")]
		[InlineData("SellTreasure", "")]
		[InlineData("SellExcess", "")]
		[InlineData("KillEikthyr", "HardAntler")]
		[InlineData("KillFader", "")]
		public void SendsOnePartyForTheRest(string kind, string item)
		{
			Assert.False(SecondParties.Allows((QuestKind)System.Enum.Parse(typeof(QuestKind), kind), item));
		}

		/// <summary>
		/// Checks that every quest for a boss is left out
		/// </summary>
		[Fact]
		public void LeavesOutEveryBoss()
		{
			foreach (QuestKind kind in System.Enum.GetValues(typeof(QuestKind)))
			{
				Assert.False(kind.ToString().StartsWith("Kill") && SecondParties.Allows(kind, "Anything"), kind.ToString());
			}
		}

		/// <summary>
		/// Checks that a second party waits until the first has set out, and that there's never a third
		/// </summary>
		[Fact]
		public void JoinsOnePartyThatHasSetOut()
		{
			QuestRecord first = Out(QuestKind.HuntBears, "BjornHide", 20, 3, 2);
			Assert.True(SecondParties.CanJoin(new List<QuestRecord> { first }));
			Assert.False(SecondParties.CanJoin(new List<QuestRecord> { Waiting(QuestKind.HuntBears, "BjornHide", 20) }));
			Assert.False(SecondParties.CanJoin(new List<QuestRecord> { first, Out(QuestKind.HuntBears, "BjornHide", 14, 3, 2) }));
		}

		/// <summary>
		/// Checks that what's short leaves out what every quest is bringing home of the item, whatever the quest is for,
		/// and is never less than none
		/// </summary>
		[Fact]
		public void CountsWhatIsOnItsWayHome()
		{
			List<QuestRecord> records = new List<QuestRecord> { Out(QuestKind.HuntAbominations, "Root", 20, 3, 2), Out(QuestKind.HuntBears, "BjornHide", 20, 3, 5) };
			Assert.Equal(14, SecondParties.StillShort(records, "Root", 20));
			Assert.Equal(0, SecondParties.StillShort(records, "Root", 6));
			Assert.Equal(0, SecondParties.StillShort(records, "Root", 2));
			records[1].Plans[0].CartLoot.Add(new KeyValuePair<string, int>("Root", 4));
			Assert.Equal(10, SecondParties.StillShort(records, "Root", 20));
		}
	}
}
