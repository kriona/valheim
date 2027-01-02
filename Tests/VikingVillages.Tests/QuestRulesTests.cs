using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when quests set out, how many vikings go, how long they're gone, how a quest is noted and what the vikings
	/// say as they go
	/// </summary>
	public class QuestRulesTests
	{
		[Theory]
		[InlineData(0.1f, false)]
		[InlineData(0.23f, false)]
		[InlineData(0.24f, true)]
		[InlineData(0.5f, true)]
		[InlineData(0.59f, true)]
		[InlineData(0.6f, false)]
		[InlineData(0.8f, false)]
		public void QuestsSetOutBetweenWakingAndLateAfternoon(float dayFraction, bool expected)
		{
			Assert.Equal(expected, QuestRules.CanSetOut(dayFraction));
		}

		/// <summary>
		/// Checks that a village asks for a quest's road when it has no recent answer and isn't waiting on one, or has
		/// waited RouteAnswerWait or longer, and never while its answer is recent
		/// </summary>
		/// <param name="fresh">Whether the village's answer is recent</param>
		/// <param name="asked">Whether it's waiting on an answer</param>
		/// <param name="askedAt">When it asked, in seconds</param>
		/// <param name="expected">Whether it asks at 1000 seconds</param>
		[Theory]
		[InlineData(false, false, 0f, true)]
		[InlineData(false, true, 900f, false)]
		[InlineData(false, true, 1000f - QuestRules.RouteAnswerWait + 1f, false)]
		[InlineData(false, true, 1000f - QuestRules.RouteAnswerWait, true)]
		[InlineData(false, true, 100f, true)]
		[InlineData(true, false, 0f, false)]
		[InlineData(true, true, 100f, false)]
		public void RoadsAreAskedForAgainOnceTheAnswerLooksLost(bool fresh, bool asked, float askedAt, bool expected)
		{
			Assert.Equal(expected, QuestRules.AskForRoute(fresh, asked, askedAt, 1000f));
		}

		/// <summary>
		/// Checks that a village gives up on a quest only once it's more than LostDays of 1200-second days past due and
		/// the village has been run here for LostGrace or longer, so a group kept out of the world while it was unloaded
		/// can still walk in
		/// </summary>
		/// <param name="pastDue">How long past due the quest is, in seconds</param>
		/// <param name="runFor">How long the village has been run here, in seconds</param>
		/// <param name="expected">Whether it gives up</param>
		[Theory]
		[InlineData(-100.0, 1000f, false)]
		[InlineData(2400.0, 1000f, false)]
		[InlineData(2401.0, 1000f, true)]
		[InlineData(2792.0, 0f, false)]
		[InlineData(2792.0, QuestRules.LostGrace - 1f, false)]
		[InlineData(2792.0, QuestRules.LostGrace, true)]
		public void QuestsAreGivenUpOnLongPastDueOnceTheVillageHasRunAWhile(double pastDue, float runFor, bool expected)
		{
			Assert.Equal(expected, QuestRules.GiveUpOnQuest(pastDue, 1200f, runFor));
		}

		/// <summary>
		/// A village whose way out isn't known yet waits to look again until it has waited ExitWait, then counts as
		/// trapped
		/// </summary>
		/// <param name="waited">How long it has waited, in seconds</param>
		/// <param name="expected">Whether it still waits</param>
		[Theory]
		[InlineData(0f, true)]
		[InlineData(QuestRules.ExitWait - 1f, true)]
		[InlineData(QuestRules.ExitWait, false)]
		[InlineData(QuestRules.ExitWait + 100f, false)]
		public void WaitForExitUntilExitWait(float waited, bool expected)
		{
			Assert.Equal(expected, QuestRules.WaitForExit(500f, 500f + waited));
		}

		/// <summary>
		/// A city whose gates aren't open yet by day waits to look again until it has waited GateWait, then works out its
		/// way out with them as they are
		/// </summary>
		/// <param name="waited">How long it has waited, in seconds</param>
		/// <param name="expected">Whether it still waits</param>
		[Theory]
		[InlineData(0f, true)]
		[InlineData(QuestRules.GateWait - 1f, true)]
		[InlineData(QuestRules.GateWait, false)]
		[InlineData(QuestRules.GateWait + 100f, false)]
		public void WaitForGatesUntilGateWait(float waited, bool expected)
		{
			Assert.Equal(expected, QuestRules.WaitForGates(500f, 500f + waited));
		}

		/// <summary>
		/// A wait to know the way out goes on from when it started while the village keeps looking, and starts over when
		/// none was noted or the last look was more than ExitWaitGap ago
		/// </summary>
		[Fact]
		public void ExitWaitStartsOverOnceBrokenOff()
		{
			Assert.Equal(100f, QuestRules.ExitWaitStart(true, 100f, 140f, 150f));
			Assert.Equal(100f, QuestRules.ExitWaitStart(true, 100f, 150f - QuestRules.ExitWaitGap, 150f));
			Assert.Equal(150f, QuestRules.ExitWaitStart(true, 100f, 149f - QuestRules.ExitWaitGap, 150f));
			Assert.Equal(150f, QuestRules.ExitWaitStart(false, 100f, 140f, 150f));
		}

		[Fact]
		public void DurationIsThereAndBackAndTheWork()
		{
			Assert.Equal(1000f, QuestRules.Duration(300f, 300f, 400f, 0f), 3);
			Assert.Equal(1020f, QuestRules.Duration(300f, 300f, 400f, 1f), 3);
			Assert.Equal(980f, QuestRules.Duration(300f, 300f, 400f, -1f), 3);
			Assert.Equal(1020f, QuestRules.Duration(300f, 300f, 400f, 5f), 3);
			Assert.Equal(400f, QuestRules.Duration(-10f, -10f, 400f, 0f), 3);
			// Through a portal there, and the long way home with ore no portal takes
			Assert.Equal(1300f, QuestRules.Duration(100f, 800f, 400f, 0f), 3);
		}

		/// <summary>
		/// Makes a rule like mining copper's - two vikings, up to four with more pickaxes
		/// </summary>
		/// <returns>The rule</returns>
		private static QuestRule Mining()
		{
			return(new QuestRule { Kind = QuestKind.MineCopper, Vikings = 2, PlainsVikings = 2, MaxVikings = 4 });
		}

		[Theory]
		[InlineData(0, 10, 10, 2)]
		[InlineData(3, 10, 10, 3)]
		[InlineData(9, 10, 10, 4)]
		[InlineData(9, 3, 10, 3)]
		[InlineData(9, 10, 5, 3)]
		[InlineData(0, 10, 4, 2)]
		[InlineData(0, 10, 3, 0)]
		[InlineData(0, 1, 10, 0)]
		public void GroupSizeLeavesTwoAtHome(int tools, int available, int village, int expected)
		{
			Assert.Equal(expected, QuestRules.GroupSize(Mining(), ResourceBook.BlackForest, tools, available, village));
		}

		[Fact]
		public void HuntingFromThePlainsTakesAGroup()
		{
			QuestRule hunt = new QuestRule { Kind = QuestKind.Hunt, Vikings = 1, PlainsVikings = 3, MaxVikings = 3 };
			Assert.Equal(1, QuestRules.GroupSize(hunt, ResourceBook.Mountain, 0, 10, 10));
			Assert.Equal(3, QuestRules.GroupSize(hunt, ResourceBook.Plains, 0, 10, 10));
			Assert.Equal(0, QuestRules.GroupSize(hunt, ResourceBook.Plains, 0, 10, 4));
		}

		/// <summary>
		/// Checks that a city's vikings fit to go can all go on a quest that takes extra vikings - as many as have tools,
		/// for one that takes them, and every one fit to go for one whose extras join, like the Hunters on a hunt - but
		/// not on one that takes no extras
		/// </summary>
		[Fact]
		public void EveryVikingFitGoesOnAQuestTakingExtras()
		{
			QuestRule hunt = new QuestRule { Kind = QuestKind.Hunt, Vikings = 1, PlainsVikings = 3, MaxVikings = 3, PlainsMaxVikings = 5, ExtrasJoin = true };
			Assert.Equal(5, QuestRules.GroupSize(hunt, ResourceBook.Plains, 0, 12, 60));
			Assert.Equal(12, QuestRules.GroupSize(hunt, ResourceBook.Plains, 0, 12, 60, true));
			Assert.Equal(4, QuestRules.GroupSize(Mining(), ResourceBook.Plains, 4, 12, 60));
			Assert.Equal(7, QuestRules.GroupSize(Mining(), ResourceBook.Plains, 7, 12, 60, true));
			QuestRule raid = new QuestRule { Kind = QuestKind.RaidCrypts, Vikings = 3, PlainsVikings = 3, MaxVikings = 3 };
			Assert.Equal(3, QuestRules.GroupSize(raid, ResourceBook.Plains, 0, 12, 60, true));
			Assert.Equal(10, QuestRules.GroupSize(hunt, ResourceBook.Plains, 0, 12, 12, true));
		}

		/// <summary>
		/// Checks that a city's quest needs no more vikings than it has of the professions that go on it - its one
		/// Woodcutter chopping trees alone, with an axe, and any who took up Woodcutter for the day going along
		/// </summary>
		[Fact]
		public void CityQuestNeedsNoMoreThanItsProfession()
		{
			QuestRule chop = new QuestRule { Kind = QuestKind.ChopTrees, Vikings = 1, PlainsVikings = 2, MaxVikings = 3 };
			Assert.Equal(0, QuestRules.GroupSize(chop, ResourceBook.Plains, 9, 1, 60, true));
			Assert.Equal(1, QuestRules.GroupSize(chop, ResourceBook.Plains, 9, 1, 60, true, 1));
			Assert.Equal(3, QuestRules.GroupSize(chop, ResourceBook.Plains, 9, 3, 60, true, 1));
			Assert.Equal(2, QuestRules.GroupSize(chop, ResourceBook.Plains, 9, 2, 60, true, 0));
		}

		/// <summary>
		/// Makes a rule like hunting's - 1-3 hunters, 3-5 from the Plains on, the extras going whenever they can be spared
		/// </summary>
		/// <returns>The rule</returns>
		private static QuestRule Hunting()
		{
			return(new QuestRule { Kind = QuestKind.Hunt, Vikings = 1, PlainsVikings = 3, MaxVikings = 3, PlainsMaxVikings = 5, ExtrasJoin = true });
		}

		[Theory]
		[InlineData(ResourceBook.Meadows, 10, 10, 3)]
		[InlineData(ResourceBook.Meadows, 10, 4, 2)]
		[InlineData(ResourceBook.Meadows, 1, 10, 1)]
		[InlineData(ResourceBook.Meadows, 10, 2, 0)]
		[InlineData(ResourceBook.Mountain, 10, 10, 3)]
		[InlineData(ResourceBook.Plains, 10, 10, 5)]
		[InlineData(ResourceBook.Plains, 4, 10, 4)]
		[InlineData(ResourceBook.Plains, 10, 6, 4)]
		[InlineData(ResourceBook.Plains, 10, 4, 0)]
		public void ExtraHuntersGoWhenTheyCanBeSpared(int biome, int available, int village, int expected)
		{
			Assert.Equal(expected, QuestRules.GroupSize(Hunting(), biome, 0, available, village));
		}

		/// <summary>
		/// Checks that a fighting quest's extra vikings go only while at least half the village stays home, those out on
		/// other quests counted as gone, and never more than the quest's most, in a city too - while the vikings it needs
		/// go as long as two stay home
		/// </summary>
		/// <param name="kind">The quest, as its number</param>
		/// <param name="available">How many are fit to go</param>
		/// <param name="village">How many the village has, but for those away</param>
		/// <param name="city">Whether it's a city</param>
		/// <param name="away">How many are out on other quests</param>
		/// <param name="expected">How many go</param>
		[Theory]
		[InlineData((int)QuestKind.HuntGolems, 10, 5, false, 0, 3)]
		[InlineData((int)QuestKind.HuntGolems, 10, 7, false, 0, 3)]
		[InlineData((int)QuestKind.HuntGolems, 10, 8, false, 0, 4)]
		[InlineData((int)QuestKind.HuntGolems, 3, 8, false, 0, 3)]
		[InlineData((int)QuestKind.HuntGolems, 10, 4, false, 0, 0)]
		[InlineData((int)QuestKind.HuntGolems, 12, 60, true, 0, 4)]
		[InlineData((int)QuestKind.HuntGolems, 10, 10, true, 3, 3)]
		[InlineData((int)QuestKind.HuntGoblins, 10, 8, false, 0, 4)]
		[InlineData((int)QuestKind.HuntGoblins, 10, 10, false, 0, 5)]
		[InlineData((int)QuestKind.KillYagluth, 10, 9, false, 0, 4)]
		[InlineData((int)QuestKind.KillYagluth, 10, 10, false, 0, 5)]
		public void ExtraFightersLeaveHalfTheVillageHome(int kind, int available, int village, bool city, int away, int expected)
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			Assert.Equal(expected, QuestRules.GroupSize(book.RuleOf((QuestKind)kind), ResourceBook.Plains, 0, available, village, city, int.MaxValue, away));
		}

		/// <summary>
		/// Checks that every quest whose rule lets more vikings go than it needs has a way for them to - with more tools,
		/// as hunters who join, or while half the village stays home
		/// </summary>
		[Fact]
		public void EveryQuestTakingExtrasCanReachItsMost()
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			List<QuestKind> tooled = new List<QuestKind> { QuestKind.ChopTrees, QuestKind.MineStone, QuestKind.MineCopper, QuestKind.MineTin, QuestKind.MineSilver, QuestKind.MineSoftTissue, QuestKind.RaidCrypts };
			foreach (QuestRule rule in book.Quests.Values)
			{
				bool extras = (rule.MostFor(ResourceBook.DeepNorth) > rule.VikingsFor(ResourceBook.DeepNorth));
				Assert.Equal(extras, rule.ExtrasJoin || rule.HalfStayHome || tooled.Contains(rule.Kind));
			}
		}

		/// <summary>
		/// Checks that the time until night is the world's own - 21 minutes from 6:00 to 18:00 on a 30 minute day, and
		/// the clock's hours before 6:00 passing faster than those by day
		/// </summary>
		/// <param name="hour">The hour on the clock</param>
		/// <param name="expected">How long it is until night, in seconds</param>
		[Theory]
		[InlineData(5f, 1305f)]
		[InlineData(5.76f, 1270.8f)]
		[InlineData(6f, 1260f)]
		[InlineData(12f, 630f)]
		[InlineData(14.4f, 378f)]
		[InlineData(18f, 0f)]
		[InlineData(21.6f, 0f)]
		public void NightFallsAtSixInTheEvening(float hour, float expected)
		{
			Assert.Equal(expected, QuestRules.SecondsToNight(hour / 24f, 1800f), 1);
			Assert.Equal(DayClock.SecondsUntil(hour, System.Math.Max(0f, 18f - hour), 1800f), QuestRules.SecondsToNight(hour / 24f, 1800f), 1);
		}

		/// <summary>
		/// Checks that a quest's daylight leaves its vikings time to get out of the village, and to sail off when it
		/// sails, and is never less than none
		/// </summary>
		[Fact]
		public void DaylightLeavesTimeToSetOut()
		{
			Assert.Equal(1080f, QuestRules.Daylight(0.25f, 1800f, false), 1);
			Assert.Equal(990f, QuestRules.Daylight(0.25f, 1800f, true), 1);
			Assert.Equal(0f, QuestRules.Daylight(0.74f, 1800f, false));
			Assert.Equal(0f, QuestRules.Daylight(0.9f, 1800f, true));
		}

		/// <summary>
		/// Checks how much hunters and foragers setting out at 6:00 on a 30 minute day get done by the road each way, and
		/// that with it done, the road home and the slowest way out of the village they're still back before night
		/// </summary>
		/// <param name="road">How long the road takes each way, in seconds</param>
		/// <param name="kills">How many prey each hunter takes</param>
		/// <param name="picks">How many plants each forager picks</param>
		[Theory]
		[InlineData(30f, 10, 12)]
		[InlineData(100f, 9, 11)]
		[InlineData(200f, 7, 9)]
		[InlineData(300f, 5, 6)]
		[InlineData(350f, 4, 5)]
		public void AMorningsWorkByTheRoad(float road, int kills, int picks)
		{
			float daylight = QuestRules.Daylight(0.25f, 1800f, false);
			Assert.Equal(kills, QuestRules.HuntKillsBeforeNight(daylight, road, road));
			Assert.Equal(picks, QuestRules.ForagePicksBeforeNight(daylight, road, road));
			float busiest = System.Math.Max(kills * QuestRules.HuntKillSeconds, picks * QuestRules.ForagePickSeconds);
			Assert.True(QuestRules.LeaveTimeout + QuestRules.Duration(road, road, busiest, 0f) <= QuestRules.SecondsToNight(0.25f, 1800f));
		}

		/// <summary>
		/// Checks that any quest that has to be home by night still has daylight for the least it's worth when it sets out
		/// at 6:00, so none waits for a morning that never leaves it enough
		/// </summary>
		[Fact]
		public void AQuestBoundByNightCanGoInTheMorning()
		{
			foreach (QuestKind kind in new[] { QuestKind.Hunt, QuestKind.Forage, QuestKind.ChopTrees })
			{
				for (float road = 0f; road <= 700f; road += 1f)
				{
					foreach (bool sails in new[] { false, true })
					{
						if (QuestRules.BoundByNight(kind, road, road, 1800f, sails))
						{
							Assert.True(QuestRules.WorkBeforeNight(QuestRules.Daylight(6.4f / 24f, 1800f, sails), road, road) >= QuestRules.LeastWork(kind));
						}
					}
				}
			}
		}

		/// <summary>
		/// Checks how long a quest that has to be home by night works once its vikings have left at a time of day on a road
		/// - all its work with daylight for it, whole prey or plants when it left late, and nothing when what's left is
		/// under the least it's worth - and that one that works is back at least HomeMargin before night
		/// </summary>
		/// <param name="kind">The quest, as its QuestKind's number</param>
		/// <param name="hour">The hour on the clock they left at</param>
		/// <param name="road">How long the road there and back takes, in seconds</param>
		/// <param name="active">How long all the work takes, in seconds</param>
		/// <param name="expected">How long they work, in seconds</param>
		[Theory]
		[InlineData((int)QuestKind.Forage, 10.4f, 273f, 375f, 375f)]
		[InlineData((int)QuestKind.Forage, 13.28f, 273f, 375f, 0f)]
		[InlineData((int)QuestKind.Forage, 7.88f, 353f, 825f, 600f)]
		[InlineData((int)QuestKind.Hunt, 7.88f, 353f, 900f, 630f)]
		[InlineData((int)QuestKind.Hunt, 16f, 20f, 90f, 90f)]
		[InlineData((int)QuestKind.Hunt, 17f, 20f, 90f, 0f)]
		[InlineData((int)QuestKind.ChopTrees, 12f, 270f, 500f, 300f)]
		[InlineData((int)QuestKind.Forage, 20f, 20f, 300f, 0f)]
		public void WorkFitsTheDaylightLeft(int kind, float hour, float road, float active, float expected)
		{
			double left = (3f + DayClock.Unscaled(hour / 24f)) * 1800.0;
			float work = QuestRules.WorkOnRoad((QuestKind)kind, active, left, road, 1800L);
			Assert.Equal(expected, work, 1);
			if (work > 0f)
			{
				Assert.True(left + road + work <= (3f + DayClock.Unscaled(QuestRules.NightFalls)) * 1800.0 - QuestRules.HomeMargin + 0.1);
				Assert.Equal(0f, QuestRules.UntilMorning(left + road + work, 1800L));
			}
		}

		/// <summary>
		/// Checks the share of what it was to bring home that a quest brings when it works less, with finding the trees
		/// left out of chopping them
		/// </summary>
		[Fact]
		public void LessWorkBringsAShare()
		{
			Assert.Equal(1f, QuestRules.WorkShare(QuestKind.Forage, 600f, 600f));
			Assert.Equal(0.5f, QuestRules.WorkShare(QuestKind.Forage, 600f, 300f), 3);
			Assert.Equal(0.25f, QuestRules.WorkShare(QuestKind.ChopTrees, 520f, 220f), 3);
		}

		/// <summary>
		/// Checks that a quest that would be back at night stays out until 6:30 the next morning, and one back by day
		/// doesn't stay out
		/// </summary>
		/// <param name="hour">The hour on the clock it would be back at</param>
		/// <param name="stays">Whether it stays out</param>
		[Theory]
		[InlineData(6.6f, false)]
		[InlineData(12f, false)]
		[InlineData(17.3f, false)]
		[InlineData(17.6f, true)]
		[InlineData(18.6f, true)]
		[InlineData(23.9f, true)]
		[InlineData(0f, true)]
		[InlineData(6.2f, true)]
		public void AQuestBackAtNightStaysOutUntilMorning(float hour, bool stays)
		{
			double due = (5f + DayClock.Unscaled(hour / 24f)) * 1800.0;
			float stay = QuestRules.UntilMorning(due, 1800L);
			Assert.Equal(stays, stay > 0f);
			if (stays)
			{
				Assert.Equal(QuestRules.MorningStart, DayClock.Scaled(DayClock.Fraction(due + stay, 1800L)), 3);
				Assert.True(stay < 1800f);
			}
		}

		/// <summary>
		/// Checks that whether a quest has to be home by night is written and read back
		/// </summary>
		[Fact]
		public void ByNightSurvivesBeingWrittenAndRead()
		{
			QuestRecord record = FullRecord();
			Assert.False(QuestRecord.Decode(record.Encode()).ByNight);
			record.ByNight = true;
			Assert.True(QuestRecord.Decode(record.Encode()).ByNight);
		}

		/// <summary>
		/// Checks that a quest's vikings have 3 minutes to pack, and longer to sail, pull the cart or craft up to 3 torches
		/// </summary>
		[Fact]
		public void SomeQuestsTakeLongerToPackFor()
		{
			Assert.Equal(180f, QuestRules.PackTime(false, false, 0));
			Assert.Equal(270f, QuestRules.PackTime(true, false, 0));
			Assert.Equal(330f, QuestRules.PackTime(false, true, 2));
			Assert.Equal(315f, QuestRules.PackTime(false, false, 5));
			Assert.Equal(180f, QuestRules.PackTime(false, false, -1));
		}

		/// <summary>
		/// Checks that a bigger group waits further around the spot it leaves from, up to 6 meters
		/// </summary>
		[Fact]
		public void ABigGroupWaitsFurtherOut()
		{
			Assert.Equal(3f, QuestRules.WaitReach(0));
			Assert.Equal(3f, QuestRules.WaitReach(1));
			Assert.Equal(3.9f, QuestRules.WaitReach(4), 3);
			Assert.Equal(6f, QuestRules.WaitReach(20));
		}

		/// <summary>
		/// Checks that what a quest notes while its vikings get ready is written and read back
		/// </summary>
		[Fact]
		public void GettingReadySurvivesBeingWrittenAndRead()
		{
			QuestRecord record = FullRecord();
			record.PackSeconds = 225f;
			record.CalledAt = 11L;
			record.StartedAt = 12L;
			record.GoAt = 13L;
			record.NeedsSpend = true;
			QuestRecord read = QuestRecord.Decode(record.Encode());
			Assert.Equal(225f, read.PackSeconds);
			Assert.Equal(11L, read.CalledAt);
			Assert.Equal(12L, read.StartedAt);
			Assert.Equal(13L, read.GoAt);
			Assert.True(read.NeedsSpend);
			Assert.False(read.NeedsTool);
			record.NeedsSpend = false;
			record.NeedsTool = true;
			read = QuestRecord.Decode(record.Encode());
			Assert.False(read.NeedsSpend);
			Assert.True(read.NeedsTool);
		}

		/// <summary>
		/// Checks that the time to pack starts once all have started, or without those who haven't after StartWait, and
		/// only once
		/// </summary>
		[Fact]
		public void TheTimeToPackStartsOnceAllHaveStarted()
		{
			QuestRecord record = new QuestRecord { CalledAt = 1000L, PackSeconds = 180f };
			Assert.Equal(long.MaxValue, record.PackedBy(10L));
			Assert.False(record.StartClock(false, 1000L + 1799L, 10L));
			Assert.True(record.StartClock(true, 1500L, 10L));
			Assert.Equal(1500L + 1800L, record.PackedBy(10L));
			Assert.False(record.StartClock(true, 1600L, 10L));
			Assert.Equal(1500L, record.StartedAt);
			record.RestartClock(1000L);
			Assert.Equal(long.MaxValue, record.PackedBy(10L));
			Assert.True(record.StartClock(false, 1000L + 1800L, 10L));
		}

		/// <summary>
		/// Checks that a viking puts loot away before it packs only for so long, and once the time to pack has started, only
		/// while enough of it is left
		/// </summary>
		/// <param name="spent">How long it has spent on it already, in seconds</param>
		/// <param name="startedAgo">How long ago the time to pack started, in seconds, or -1 before it has</param>
		/// <param name="expected">Whether it puts loot away first</param>
		[Theory]
		[InlineData(0f, -1, true)]
		[InlineData(QuestRules.LootFirstMost - 1f, -1, true)]
		[InlineData(QuestRules.LootFirstMost, -1, false)]
		[InlineData(0f, 0, true)]
		[InlineData(0f, 59, true)]
		[InlineData(0f, 60, false)]
		[InlineData(0f, 200, false)]
		public void LootIsPutAwayBeforePackingWhileThereIsTime(float spent, int startedAgo, bool expected)
		{
			QuestRecord record = new QuestRecord { CalledAt = 1000L, PackSeconds = QuestRules.LeaveTimeout };
			record.StartedAt = ((startedAgo >= 0) ? 5000L - startedAgo * 10L : 0L);
			Assert.Equal(expected, QuestRules.PutsLootAwayFirst(spent, record.PackLeft(5000L, 10L)));
		}

		/// <summary>
		/// Checks that putting loot away is over well before the group's time to pack starts without those who haven't
		/// started, and that one who starts on it as that time does can still use all the time it's given for it
		/// </summary>
		[Fact]
		public void PuttingLootAwayFitsInTheTimeAQuestWaits()
		{
			Assert.True(QuestRules.LootFirstMost < QuestRules.StartWait);
			Assert.True(QuestRules.LootFirstMost + QuestRules.LootPackLeast <= QuestRules.LeaveTimeout);
		}

		/// <summary>
		/// Checks that the time to pack is taken for run out with nobody there only once it's well past
		/// </summary>
		[Fact]
		public void TimeLongRunOutStartsOver()
		{
			QuestRecord record = new QuestRecord { CalledAt = 1000L, PackSeconds = 180f };
			Assert.False(record.ClockStale(1000000L, 10L));
			record.StartedAt = 1000L;
			Assert.False(record.ClockStale(1000L + 1800L + 300L, 10L));
			Assert.True(record.ClockStale(1000L + 1800L + 301L, 10L));
			record.RestartClock(5000L);
			Assert.Equal(5000L, record.CalledAt);
			Assert.Equal(0L, record.StartedAt);
		}

		/// <summary>
		/// Checks that the time enemies hold a quest at home is left out of the time its vikings have to pack, before and
		/// after that has started
		/// </summary>
		[Fact]
		public void TimeHeldAtHomeDoesntCount()
		{
			QuestRecord record = new QuestRecord { CalledAt = 1000L, PackSeconds = 180f, HeldSince = 1200L };
			record.LetGo(1500L);
			Assert.Equal(1300L, record.CalledAt);
			Assert.Equal(0L, record.StartedAt);
			Assert.Equal(0L, record.HeldSince);
			record.StartedAt = 1600L;
			record.HeldSince = 1700L;
			record.LetGo(1900L);
			Assert.Equal(1800L, record.StartedAt);
			record.LetGo(2500L);
			Assert.Equal(1800L, record.StartedAt);
		}

		/// <summary>
		/// Checks that a quest's vikings leaving together puts off when they're due back by how long they took, and that
		/// they're only going while the quest is setting out and nothing holds them
		/// </summary>
		[Fact]
		public void LeavingTogetherPutsOffWhenTheyreBack()
		{
			QuestRecord record = new QuestRecord { Phase = QuestPhase.Leaving, SetOutAt = 1000L, Due = 9000L };
			Assert.False(record.Going);
			record.Go(1700L);
			Assert.True(record.Going);
			Assert.Equal(1700L, record.SetOutAt);
			Assert.Equal(9700L, record.Due);
			record.HeldSince = 1800L;
			Assert.False(record.Going);
			record.HeldSince = 0L;
			record.Phase = QuestPhase.Away;
			Assert.False(record.Going);
		}

		[Theory]
		[InlineData(900f, 60f, 60f, 8)]
		[InlineData(5000f, 60f, 60f, 10)]
		[InlineData(400f, 60f, 60f, 3)]
		[InlineData(300f, 60f, 60f, 2)]
		[InlineData(100f, 60f, 60f, 0)]
		public void HuntersTakeWhatPreyDaylightLeavesTimeFor(float toNight, float there, float back, int expected)
		{
			Assert.Equal(expected, QuestRules.HuntKillsBeforeNight(toNight, there, back));
		}

		[Theory]
		[InlineData(1200f, 60f, 60f, 12)]
		[InlineData(600f, 60f, 60f, 6)]
		[InlineData(400f, 60f, 60f, 3)]
		[InlineData(50f, 60f, 60f, 0)]
		public void ForagersPickWhatDaylightLeavesTimeFor(float toNight, float there, float back, int expected)
		{
			Assert.Equal(expected, QuestRules.ForagePicksBeforeNight(toNight, there, back));
		}

		[Theory]
		[InlineData(900f, 12)]
		[InlineData(300f, 4)]
		[InlineData(0f, 0)]
		public void ForagersPickAPlantForEveryWhileForaging(float activeSeconds, int expected)
		{
			Assert.Equal(expected, QuestRules.ForagePicks(activeSeconds));
		}

		/// <summary>
		/// Checks that foragers pick enough plants for what the village wants at the least each gives, never fewer than
		/// the least a forage picks nor more than they have time for
		/// </summary>
		/// <param name="amount">How many the village wants</param>
		/// <param name="foragers">How many forage</param>
		/// <param name="perPick">The least each plant gives</param>
		/// <param name="most">The most each has time to pick</param>
		/// <param name="expected">How many plants each picks</param>
		[Theory]
		[InlineData(1100, 2, 15, 12, 12)]
		[InlineData(300, 2, 15, 12, 10)]
		[InlineData(301, 2, 15, 12, 11)]
		[InlineData(60, 2, 15, 12, 4)]
		[InlineData(1, 1, 1, 12, 4)]
		[InlineData(300, 2, 15, 6, 6)]
		[InlineData(30, 0, 0, 12, 12)]
		public void ForagersPickOnlyWhatTheVillageWants(int amount, int foragers, int perPick, int most, int expected)
		{
			Assert.Equal(expected, QuestRules.ForagePicksFor(amount, foragers, perPick, most));
		}

		[Fact]
		public void EverydayQuestsAreHomeByNight()
		{
			Assert.True(QuestRules.HomeByNight(QuestKind.Hunt));
			Assert.True(QuestRules.HomeByNight(QuestKind.Forage));
			Assert.True(QuestRules.HomeByNight(QuestKind.ChopTrees));
			Assert.False(QuestRules.HomeByNight(QuestKind.MineCopper));
			Assert.Equal(270f, QuestRules.LeastWork(QuestKind.Hunt), 3);
			Assert.Equal(300f, QuestRules.LeastWork(QuestKind.Forage), 3);
			Assert.Equal(180f, QuestRules.LeastWork(QuestKind.ChopTrees), 3);
			Assert.Equal(0f, QuestRules.LeastWork(QuestKind.RaidCrypts), 3);
			Assert.Equal(780f, QuestRules.WorkBeforeNight(900f, 60f, 60f), 3);
			Assert.Equal(0f, QuestRules.WorkBeforeNight(100f, 60f, 60f), 3);
		}

		/// <summary>
		/// Checks that an everyday quest has to be home by night only while its road leaves daylight enough for the
		/// least it's worth when it sets out in the morning - 1027 seconds of it on a 30 minute day, or 937 when it
		/// sails - and is gone overnight when its road is longer, and that no other quest is ever bound by night
		/// </summary>
		/// <param name="kind">The quest, as its QuestKind's number</param>
		/// <param name="there">How long the trip there takes, in seconds</param>
		/// <param name="back">How long the trip back takes, in seconds</param>
		/// <param name="sails">Whether it sails from the village</param>
		/// <param name="expected">Whether it has to be home by night</param>
		[Theory]
		[InlineData((int)QuestKind.Hunt, 375f, 375f, false, true)]
		[InlineData((int)QuestKind.Hunt, 385f, 385f, false, false)]
		[InlineData((int)QuestKind.Hunt, 750f, 0f, false, true)]
		[InlineData((int)QuestKind.Hunt, 375f, 375f, true, false)]
		[InlineData((int)QuestKind.Hunt, 330f, 330f, true, true)]
		[InlineData((int)QuestKind.Forage, 360f, 360f, false, true)]
		[InlineData((int)QuestKind.Forage, 370f, 370f, false, false)]
		[InlineData((int)QuestKind.ChopTrees, 420f, 420f, false, true)]
		[InlineData((int)QuestKind.ChopTrees, 430f, 430f, false, false)]
		[InlineData((int)QuestKind.MineCopper, 100f, 100f, false, false)]
		[InlineData((int)QuestKind.RaidCrypts, 1000f, 1000f, false, false)]
		public void LongRoadsAreGoneOvernight(int kind, float there, float back, bool sails, bool expected)
		{
			Assert.Equal(expected, QuestRules.BoundByNight((QuestKind)kind, there, back, 1800f, sails));
		}

		[Fact]
		public void AWholeDayLeftCountsNoMoreThanTheMost()
		{
			Assert.Equal(QuestRules.HuntKillsMost, QuestRules.HuntKillsBeforeNight(float.MaxValue, 0f, 0f));
		}

		[Fact]
		public void OnlyRemarkableQuestsAreTalkedAbout()
		{
			Assert.False(QuestRules.WorthTalkingAbout(QuestKind.Hunt));
			Assert.False(QuestRules.WorthTalkingAbout(QuestKind.Forage));
			Assert.False(QuestRules.WorthTalkingAbout(QuestKind.ChopTrees));
			Assert.False(QuestRules.WorthTalkingAbout(QuestKind.MineStone));
			Assert.False(QuestRules.WorthTalkingAbout(QuestKind.None));
			Assert.True(QuestRules.WorthTalkingAbout(QuestKind.RaidCrypts));
			Assert.True(QuestRules.WorthTalkingAbout(QuestKind.KillEikthyr));
		}

		[Fact]
		public void EveryQuestTakesSomeTime()
		{
			foreach (QuestKind kind in System.Enum.GetValues(typeof(QuestKind)))
			{
				Assert.True(QuestRules.ActiveSeconds(kind) > 0f);
			}
		}

		/// <summary>
		/// Makes a quest with every value set
		/// </summary>
		/// <returns>The quest</returns>
		private static QuestRecord FullRecord()
		{
			QuestRecord record = new QuestRecord();
			record.Id = "q1";
			record.Kind = QuestKind.MineTin;
			record.Item = "TinOre";
			record.Phase = QuestPhase.Away;
			record.Members.AddRange(new[] { "a", "b" });
			record.Names.AddRange(new[] { "Ragna", "" });
			record.Tools.AddRange(new[] { "PickaxeAntler", "" });
			record.Professions.Add((CityProfessions.Profession.Adventurer, false));
			record.Professions.Add(new CityProfessions.Role { Profession = CityProfessions.Profession.Forager, NPC = true, Dvergr = true });
			record.SetOutAt = 1000L;
			record.Due = 2000L;
			record.Exit = new Vector3(1f, 2f, 3f);
			record.Trapped = true;
			record.ByPortal = true;
			record.Jarl = "a";
			record.Guard = "b";
			record.GuardShift = CityProfessions.Shift.Night;
			record.Mages.AddRange(new[] { false, true });
			record.Hooks.AddRange(new[] { true, false });
			record.HookMeters = 1800f;
			return(record);
		}

		/// <summary>
		/// Checks that one of a city's Watch or Farm Guards going for their own pockets counts as away from when the trip
		/// sets out until they're home
		/// </summary>
		[Fact]
		public void ListsTheGuardsAway()
		{
			QuestRecord record = FullRecord();
			record.Professions[1] = new CityProfessions.Role { Profession = CityProfessions.Profession.Watch, Dvergr = true };
			List<QuestRecord> records = new List<QuestRecord> { record };
			CityGuardRelief.Post post = Assert.Single(QuestRecord.GuardsAway(records, new HashSet<string> { "a" }));
			Assert.Equal("b", post.Guard);
			Assert.Equal(CityProfessions.Profession.Watch, post.Profession);
			Assert.Equal(CityProfessions.Shift.Night, post.Shift);
			Assert.True(post.Dvergr);
			Assert.True(post.Mage);
			Assert.Empty(QuestRecord.GuardsAway(records, new HashSet<string> { "b" }));
			record.Phase = QuestPhase.Leaving;
			Assert.Single(QuestRecord.GuardsAway(records, new HashSet<string> { "b" }));
			record.Phase = QuestPhase.Waiting;
			Assert.Empty(QuestRecord.GuardsAway(records, new HashSet<string>()));
			record.Phase = QuestPhase.Away;
			record.Guard = "";
			Assert.Empty(QuestRecord.GuardsAway(records, new HashSet<string>()));
		}

		/// <summary>
		/// Checks that a quest names the city's Jarl only while it's away with the Jarl on it
		/// </summary>
		[Fact]
		public void NamesTheJarlOnlyWhileAway()
		{
			QuestRecord record = FullRecord();
			Assert.Equal("Ragna", record.JarlName());
			record.Phase = QuestPhase.Leaving;
			Assert.Equal("", record.JarlName());
			record.Phase = QuestPhase.Away;
			record.Jarl = "";
			Assert.Equal("", record.JarlName());
			record.Jarl = "z";
			Assert.Equal("", record.JarlName());
		}

		/// <summary>
		/// Checks that a village's vikings out on a quest are listed with their professions - not those at home, or on a
		/// quest still waiting to set out
		/// </summary>
		[Fact]
		public void ListsTheProfessionsOfThoseAway()
		{
			QuestRecord waiting = FullRecord();
			waiting.Phase = QuestPhase.Waiting;
			List<QuestRecord> records = new List<QuestRecord> { waiting, FullRecord() };
			Assert.Equal(new CityProfessions.Role { Profession = CityProfessions.Profession.Forager, NPC = true, Dvergr = true }, Assert.Single(QuestRecord.ProfessionsAway(records, new HashSet<string> { "a" })));
			Assert.Equal(2, QuestRecord.ProfessionsAway(records, new HashSet<string>()).Count);
			Assert.True(Assert.Single(QuestRecord.ProfessionsAway(records, new HashSet<string>(), true)).Dvergr);
			Assert.Empty(QuestRecord.ProfessionsAway(records, new HashSet<string> { "b" }, true));
		}

		[Fact]
		public void QuestSurvivesBeingWrittenAndRead()
		{
			QuestRecord record = FullRecord();
			QuestRecord read = QuestRecord.Decode(record.Encode());
			Assert.Equal(record.Id, read.Id);
			Assert.Equal(record.Kind, read.Kind);
			Assert.Equal(record.Item, read.Item);
			Assert.Equal(record.Phase, read.Phase);
			Assert.Equal(record.Members, read.Members);
			Assert.Equal(record.Professions, read.Professions);
			Assert.Equal(record.Names, read.Names);
			Assert.Equal(record.Tools, read.Tools);
			Assert.Equal(record.SetOutAt, read.SetOutAt);
			Assert.Equal(record.Due, read.Due);
			Assert.Equal(record.Exit, read.Exit);
			Assert.True(read.Trapped);
			Assert.True(read.ByPortal);
			Assert.Equal(record.Jarl, read.Jarl);
			Assert.Equal(record.Guard, read.Guard);
			Assert.Equal(record.GuardShift, read.GuardShift);
			Assert.Equal(record.Mages, read.Mages);
			Assert.True(read.HookOf("a"));
			Assert.False(read.HookOf("b"));
			Assert.Equal(record.HookMeters, read.HookMeters);
			Assert.Equal(0L, read.HeldSince);
			Assert.Empty(read.Gone);
		}

		/// <summary>
		/// Checks that a quest held at home is still held, with the same vikings gone, once it's read back
		/// </summary>
		[Fact]
		public void AHeldQuestSurvivesBeingWrittenAndRead()
		{
			QuestRecord record = FullRecord();
			record.Phase = QuestPhase.Leaving;
			record.HeldSince = 1234L;
			record.Gone.Add("a");
			QuestRecord read = QuestRecord.Decode(record.Encode());
			Assert.Equal(1234L, read.HeldSince);
			Assert.Equal(new List<string> { "a" }, read.Gone);
			Assert.True(read.StaysHome);
			Assert.False(read.Leaves);
		}

		/// <summary>
		/// Checks that a quest's vikings leave only while it sets out with no enemy holding them, and stay home while it
		/// waits or they're held
		/// </summary>
		/// <param name="phase">Where the quest is at, as its QuestPhase's number</param>
		/// <param name="held">Since when it's held, or 0</param>
		/// <param name="leaves">Whether its vikings leave</param>
		/// <param name="staysHome">Whether they stay home for now</param>
		[Theory]
		[InlineData((int)QuestPhase.Waiting, 0L, false, true)]
		[InlineData((int)QuestPhase.Leaving, 0L, true, false)]
		[InlineData((int)QuestPhase.Leaving, 5L, false, true)]
		[InlineData((int)QuestPhase.Away, 0L, false, false)]
		public void HeldVikingsStayHome(int phase, long held, bool leaves, bool staysHome)
		{
			QuestRecord record = new QuestRecord { Phase = (QuestPhase)phase, HeldSince = held };
			Assert.Equal(leaves, record.Leaves);
			Assert.Equal(staysHome, record.StaysHome);
		}

		/// <summary>
		/// Checks that a viking taken off a quest leaves nothing of itself on it, and the others keep what's theirs
		/// </summary>
		[Fact]
		public void AVikingTakenOffLeavesTheOthersTheirs()
		{
			QuestRecord record = FullRecord();
			record.Plans.Clear();
			record.Plans.Add(new MemberPlan { Kills = 1 });
			record.Plans.Add(new MemberPlan { Kills = 2 });
			record.Boats.Clear();
			record.Boats.Add(new QuestBoat { Prefab = "Karve", Crew = new List<string> { "a", "b" } });
			record.Gone.Add("b");
			Assert.Equal("Ragna", record.TakeOff("a"));
			Assert.Equal(new List<string> { "b" }, record.Members);
			Assert.Equal(new List<string> { "" }, record.Names);
			Assert.Equal(new List<string> { "" }, record.Tools);
			Assert.True(Assert.Single(record.Mages));
			Assert.False(Assert.Single(record.Hooks));
			Assert.Equal(CityProfessions.Profession.Forager, Assert.Single(record.Professions).Profession);
			Assert.Equal(2, record.PlanOf("b").Kills);
			Assert.Equal(new List<string> { "b" }, record.Boats[0].Crew);
			Assert.Equal(new List<string> { "b" }, record.Gone);
			Assert.Equal("", record.Jarl);
			Assert.Equal("b", record.Guard);
			Assert.Equal("", record.TakeOff("z"));
			Assert.Single(record.Members);
		}

		/// <summary>
		/// Checks that only a viking noted to walk out on this very quest counts as let off by the village - not one still
		/// on board, one that left or is just back, or one with no note, like a new viking
		/// </summary>
		/// <param name="walksOutOn">The quest noted on it</param>
		/// <param name="riding">Whether it's still on board</param>
		/// <param name="gone">Whether it's noted as gone</param>
		/// <param name="expected">Whether it counts</param>
		[Theory]
		[InlineData("q1", false, false, true)]
		[InlineData("q1", true, false, false)]
		[InlineData("q1", false, true, false)]
		[InlineData("q2", false, false, false)]
		[InlineData("", false, false, false)]
		public void OnlyOneNotedToWalkOutWasLetOff(string walksOutOn, bool riding, bool gone, bool expected)
		{
			Assert.Equal(expected, QuestRules.LetOffHome("q1", walksOutOn, riding, gone));
		}

		/// <summary>
		/// Checks that a quest setting out again keeps its vikings and times, and lets them leave at once
		/// </summary>
		[Fact]
		public void SettingOutAgainKeepsTheTrip()
		{
			QuestRecord record = new QuestRecord { Phase = QuestPhase.Away, Members = new List<string> { "a", "b" }, Gone = new List<string> { "a", "b" }, SetOutAt = 1000L, GoAt = 1000L, Due = 2000L, HeldSince = 900L };
			record.SetOutAgain();
			Assert.True(record.Going);
			Assert.Empty(record.Gone);
			Assert.Equal(new List<string> { "a", "b" }, record.Members);
			Assert.Equal(1000L, record.SetOutAt);
			Assert.Equal(2000L, record.Due);
		}

		/// <summary>
		/// Checks that only those noted as gone who are home are taken off the gone, staying on the quest, and that noting
		/// them home again changes nothing
		/// </summary>
		[Fact]
		public void OneHomeAgainIsNoLongerGone()
		{
			QuestRecord record = new QuestRecord { Members = new List<string> { "a", "b", "c" }, Names = new List<string> { "Alice", "Jane" }, Gone = new List<string> { "a", "c" } };
			Assert.Equal(new List<string> { "Alice" }, record.NoteHome(new List<string> { "a", "b" }));
			Assert.Equal(new List<string> { "c" }, record.Gone);
			Assert.Equal(3, record.Members.Count);
			Assert.Empty(record.NoteHome(new List<string> { "a", "b" }));
			Assert.Equal(new List<string> { "" }, record.NoteHome(new List<string> { "c" }));
			Assert.Empty(record.Gone);
		}

		/// <summary>
		/// Checks that a quest held at home is called off only while no one has left, past HoldMost, or at once with a
		/// guard on it
		/// </summary>
		/// <param name="anyLeft">Whether any of its vikings has left</param>
		/// <param name="heldFor">How long it has been held, in seconds</param>
		/// <param name="withGuard">Whether a guard is on it</param>
		/// <param name="expected">Whether it's called off</param>
		[Theory]
		[InlineData(false, 0.0, false, false)]
		[InlineData(false, 90.0, false, false)]
		[InlineData(false, 90.5, false, true)]
		[InlineData(true, 500.0, false, false)]
		[InlineData(false, 0.0, true, true)]
		[InlineData(true, 500.0, true, false)]
		public void AHeldQuestIsCalledOffWithNoOneGone(bool anyLeft, double heldFor, bool withGuard, bool expected)
		{
			Assert.Equal(expected, QuestRules.CalledOff(anyLeft, heldFor, withGuard));
		}

		/// <summary>
		/// Checks that vikings held at home can follow the others until the trip is half over
		/// </summary>
		/// <param name="now">The time, on a trip from 1000 to 2000</param>
		/// <param name="expected">Whether they're too late</param>
		[Theory]
		[InlineData(1000L, false)]
		[InlineData(1499L, false)]
		[InlineData(1500L, true)]
		[InlineData(2500L, true)]
		public void HeldVikingsFollowUntilTheTripIsHalfOver(long now, bool expected)
		{
			Assert.Equal(expected, QuestRules.TooLateToFollow(1000L, 2000L, now));
		}

		/// <summary>
		/// Checks that a viking missing as its quest sets out is lost only when it's neither on the quest's road nor alive
		/// anywhere in the world, and that one alive but not riding out is left to be asked about again
		/// </summary>
		/// <param name="left">Whether it's gone on the quest's road</param>
		/// <param name="alive">Whether it's alive in the world</param>
		/// <param name="riding">Whether it's riding out on the quest</param>
		/// <param name="expected">The list it ends up in, or "" for none</param>
		[Theory]
		[InlineData(true, false, false, "gone")]
		[InlineData(true, true, true, "gone")]
		[InlineData(false, true, true, "sailing")]
		[InlineData(false, true, false, "")]
		[InlineData(false, false, false, "lost")]
		public void OnlyAVikingNowhereInTheWorldIsLost(bool left, bool alive, bool riding, string expected)
		{
			HashSet<string> gone = new HashSet<string>();
			if (left)
			{
				gone.Add("a");
			}
			Dictionary<string, bool> living = new Dictionary<string, bool>();
			if (alive)
			{
				living["a"] = riding;
			}
			QuestRules.Missing missing = QuestRules.SortMissing(new List<string> { "a" }, gone, living);
			Assert.Equal((expected == "gone"), missing.Gone.Contains("a"));
			Assert.Equal((expected == "sailing"), missing.Sailing.Contains("a"));
			Assert.Equal((expected == "lost"), missing.Lost.Contains("a"));
		}

		/// <summary>
		/// Checks that each of a quest's missing vikings is sorted by what became of it, leaving out those not asked about
		/// </summary>
		[Fact]
		public void MissingVikingsAreSortedEachOnTheirOwn()
		{
			HashSet<string> left = new HashSet<string> { "a", "x" };
			Dictionary<string, bool> alive = new Dictionary<string, bool> { { "b", true }, { "c", false }, { "y", true } };
			QuestRules.Missing missing = QuestRules.SortMissing(new List<string> { "a", "b", "c", "d" }, left, alive);
			Assert.Equal(new List<string> { "a" }, missing.Gone);
			Assert.Equal(new List<string> { "b" }, missing.Sailing);
			Assert.Equal(new List<string> { "d" }, missing.Lost);
		}

		/// <summary>
		/// Checks that a viking forgets only the companions who never came along
		/// </summary>
		[Fact]
		public void CompanionsLeftBehindAreForgotten()
		{
			QuestOutcome outcome = new QuestOutcome { Companions = new List<string> { "Alice", "Jane" } };
			outcome.ForgetCompanions(new List<string> { "Jane", "", "Ragna" });
			Assert.Equal(new List<string> { "Alice" }, outcome.Companions);
		}

		/// <summary>
		/// Checks that a city's several quests are written and read back in order, and that none reads as an empty list
		/// </summary>
		[Fact]
		public void SeveralQuestsSurviveBeingWrittenAndRead()
		{
			QuestRecord first = FullRecord();
			QuestRecord second = FullRecord();
			second.Id = "second";
			second.Kind = QuestKind.Forage;
			second.Item = "";
			List<QuestRecord> read = QuestRecord.DecodeAll(QuestRecord.EncodeAll(new List<QuestRecord> { first, second }));
			Assert.Equal(2, read.Count);
			Assert.Equal(first.Id, read[0].Id);
			Assert.Equal(first.Item, read[0].Item);
			Assert.Equal("second", read[1].Id);
			Assert.Equal(QuestKind.Forage, read[1].Kind);
			Assert.Empty(QuestRecord.DecodeAll(QuestRecord.EncodeAll(new List<QuestRecord>())));
			Assert.Empty(QuestRecord.DecodeAll(null));
		}

		/// <summary>
		/// Checks that a village has one quest out at a time, one that grows nothing two, and a city as many as it can
		/// spare the vikings for
		/// </summary>
		[Fact]
		public void CitiesHaveSeveralQuestsOutAtOnce()
		{
			Assert.Equal(1, QuestRules.MostAtOnce(false, false));
			Assert.Equal(2, QuestRules.MostAtOnce(false, true));
			Assert.Equal(int.MaxValue, QuestRules.MostAtOnce(true, false));
		}

		/// <summary>
		/// Checks that a quest rests a quarter of a day after the last came back, and not at all when none has
		/// </summary>
		[Fact]
		public void QuestsRestAQuarterDay()
		{
			const long day = 1800L;
			Assert.True(QuestRules.Rested(0L, 100L, day));
			Assert.False(QuestRules.Rested(1000L, 1000L + day / 4 - 1, day));
			Assert.True(QuestRules.Rested(1000L, 1000L + day / 4, day));
		}

		/// <summary>
		/// Checks that a city's quest for wood rests less than its others, but not chopping trees for anything else
		/// </summary>
		[Fact]
		public void ChoppingWoodRestsLess()
		{
			Assert.Equal(QuestRules.WoodRest, QuestRules.RestOf(QuestKind.ChopTrees, "Wood"));
			Assert.Equal(QuestRules.RestBetween, QuestRules.RestOf(QuestKind.ChopTrees, "FineWood"));
			Assert.Equal(QuestRules.RestBetween, QuestRules.RestOf(QuestKind.Forage, "Wood"));
			Assert.True(QuestRules.WoodRest < QuestRules.RestBetween);
		}

		/// <summary>
		/// Checks that selling a city's excess rests a whole day, and pays a coin for each good
		/// </summary>
		[Fact]
		public void SellingExcessRestsADayAndPaysCoins()
		{
			const long day = 1800L;
			Assert.Equal(1f, QuestRules.RestOf(QuestKind.SellExcess));
			Assert.Equal(QuestRules.RestBetween, QuestRules.RestOf(QuestKind.Hunt));
			Assert.False(QuestRules.Rested(1000L, 1000L + day - 1, day, QuestRules.RestOf(QuestKind.SellExcess)));
			Assert.True(QuestRules.Rested(1000L, 1000L + day, day, QuestRules.RestOf(QuestKind.SellExcess)));
			Assert.True(ResourceBook.IsTrade(QuestKind.SellExcess));
			Assert.True(ResourceBook.TradesAtVillage(QuestKind.SellExcess));
			Assert.False(QuestRules.WorthTalkingAbout(QuestKind.SellExcess));
			List<KeyValuePair<string, int>> loot = QuestLoot.Trade(QuestKind.SellExcess, 0, 150 * FoodTrade.GoodsPrice("Wood"), 0, out bool spends);
			Assert.True(spends);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(ResourceBook.Coins, 150) }, loot);
		}

		[Fact]
		public void AQuestsSeaAndBoatsSurviveBeingWrittenAndRead()
		{
			QuestRecord record = FullRecord();
			record.Sea.Add(new Vector3(0f, 30f, 0f), TravelLeg.Foot);
			record.Sea.Add(new Vector3(100f, 30f, 0f), TravelLeg.Sea);
			record.Sea.Add(new Vector3(300f, 30f, 0f), TravelLeg.Foot);
			record.Boats.Add(new QuestBoat { Prefab = "Karve", Owned = true, Home = new Vector3(5f, 30f, 7f), HomeFacing = Vector3.right, Crew = new List<string> { "a", "b" } });
			record.Boats.Add(new QuestBoat { Prefab = "Raft", Owned = false, Crew = new List<string> { "c" } });
			QuestRecord read = QuestRecord.Decode(record.Encode());
			Assert.True(read.BySea);
			Assert.Equal(record.Sea.Points, read.Sea.Points);
			Assert.True(read.Sea.SeaLeg(1));
			Assert.Equal(2, read.Boats.Count);
			Assert.Equal("Karve", read.Boats[0].Prefab);
			Assert.True(read.Boats[0].Owned);
			Assert.Equal(new List<string> { "a", "b" }, read.Boats[0].Crew);
			Assert.Equal(new Vector3(5f, 30f, 7f), read.Boats[0].Home);
			Assert.Equal(Vector3.right, read.Boats[0].HomeFacing);
			Assert.Equal(Vector3.zero, read.Boats[1].Home);
			Assert.False(read.Boats[1].Owned);
			Assert.Equal(1, read.BoatOf("c"));
			Assert.Equal(-1, read.BoatOf("z"));
		}

		[Fact]
		public void AQuestOnFootHasNoBoats()
		{
			QuestRecord read = QuestRecord.Decode(FullRecord().Encode());
			Assert.False(read.BySea);
			Assert.Empty(read.Boats);
		}

		[Fact]
		public void NoQuestReadsAsNone()
		{
			Assert.Null(QuestRecord.Decode(null));
			Assert.Null(QuestRecord.Decode(new byte[0]));
			Assert.Null(QuestRecord.Decode(new byte[] { 9, 9 }));
		}

		[Fact]
		public void EachVikingHasItsOwnTool()
		{
			QuestRecord record = FullRecord();
			Assert.Equal("PickaxeAntler", record.ToolOf("a"));
			Assert.Equal("", record.ToolOf("b"));
			Assert.Equal("", record.ToolOf("c"));
		}

		[Fact]
		public void OthersLeavesOutTheSpeakerAndTheNameless()
		{
			QuestRecord record = FullRecord();
			record.Names.Add("Bjorn");
			record.Members.Add("c");
			Assert.Equal(new List<string> { "Bjorn" }, record.Others("Ragna"));
			Assert.Equal(new List<string> { "Ragna", "Bjorn" }, record.Others("Ulf"));
		}

		[Fact]
		public void NamesButLeavesOutThoseGivenAndTheNameless()
		{
			QuestRecord record = FullRecord();
			record.Names.Add("Bjorn");
			record.Members.Add("c");
			Assert.Equal(new List<string> { "Ragna", "Bjorn" }, record.NamesBut());
			Assert.Equal(new List<string> { "Bjorn" }, record.NamesBut("a", "x"));
			Assert.Equal(new List<string>(), record.NamesBut("a", "c"));
		}

		[Fact]
		public void DepartureSaysWhenTheyreBack()
		{
			Assert.Equal("Back tomorrow.", QuestSpeech.Fill("Back {when}.", "tomorrow", "", "", ""));
			List<string> lines = new List<string>(QuestSpeech.DepartureLines);
			foreach (string[] own in QuestSpeech.QuestDepartures.Values)
			{
				lines.AddRange(own);
			}
			foreach (string line in lines)
			{
				Assert.Contains(QuestSpeech.WhenToken, line);
			}
		}
	}
}
