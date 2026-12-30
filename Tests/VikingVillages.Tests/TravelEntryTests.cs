using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the groups the server keeps on the road - how they're written and how far they've come
	/// </summary>
	public class TravelEntryTests
	{
		/// <summary>
		/// Checks that a group's road is a quest's while it's out on one, and not once it's going back to a village started
		/// again or when it was only ever traveling
		/// </summary>
		/// <param name="quest">The quest's ID, or ""</param>
		/// <param name="returning">Whether it's going back to a village started again</param>
		/// <param name="expected">Whether its road is a quest's</param>
		[Theory]
		[InlineData("abc123", false, true)]
		[InlineData("abc123", true, false)]
		[InlineData("", false, false)]
		public void KnowsAQuestsRoad(string quest, bool returning, bool expected)
		{
			Assert.Equal(expected, new TravelEntry { QuestId = quest, Returning = returning }.OnQuestRoad);
		}

		/// <summary>
		/// Makes a group with every value set
		/// </summary>
		/// <returns>The group</returns>
		private static TravelEntry Full()
		{
			TravelEntry entry = new TravelEntry();
			entry.Vikings.Add(new byte[] { 1, 2, 3 });
			entry.Vikings.Add(new byte[0]);
			entry.Destination = new Vector3(100f, 30f, -200f);
			entry.Name = "Eikvik";
			entry.Due = 638000000000000000L;
			entry.From = new Vector3(1f, 2f, 3f);
			entry.OriginFire = new Vector3(-5f, 6f, 7f);
			entry.Unloaded = 637999999999999999L;
			entry.Spent = 120.5f;
			entry.Remaining = 800.25f;
			entry.Returning = true;
			entry.FromName = "Hrafnheim";
			entry.Biome = 3;
			entry.BoatBiome = 6;
			entry.Unteleportable = true;
			entry.Excluded.Add(new Vector3(9f, 0f, 9f));
			entry.QuestId = "abc123";
			entry.QuestKind = (int)QuestKind.RaidCrypts;
			entry.QuestDue = 638000000000001234L;
			entry.QuestMembers = 3;
			entry.QuestItem = "IronScrap";
			entry.QuestActive = 300f;
			TravelRoad road = new TravelRoad();
			road.Add(Vector3.zero, TravelLeg.Foot);
			road.Add(new Vector3(100f, 0f, 0f), TravelLeg.Foot);
			entry.Journey = TravelJourney.Along(road, 6f, true);
			entry.Foraged = true;
			entry.Events = TravelEntry.ReroutedEvent | TravelEntry.TurnedHomeEvent;
			entry.QuestPaceThere = 0.8f;
			entry.QuestPaceBack = 0.9f;
			entry.QuestStart = new Vector3(400f, 25f, -60f);
			entry.QuestByNight = true;
			entry.QuestShare = 0.75f;
			entry.QuestStayed = 650f;
			entry.Hooks = true;
			return(entry);
		}

		/// <summary>
		/// Checks that two groups hold the same values
		/// </summary>
		/// <param name="expected">One group</param>
		/// <param name="actual">The other</param>
		private static void AssertSame(TravelEntry expected, TravelEntry actual)
		{
			Assert.Equal(expected.Vikings, actual.Vikings);
			Assert.Equal(expected.Destination, actual.Destination);
			Assert.Equal(expected.Name, actual.Name);
			Assert.Equal(expected.Due, actual.Due);
			Assert.Equal(expected.From, actual.From);
			Assert.Equal(expected.OriginFire, actual.OriginFire);
			Assert.Equal(expected.Unloaded, actual.Unloaded);
			Assert.Equal(expected.Spent, actual.Spent);
			Assert.Equal(expected.Remaining, actual.Remaining);
			Assert.Equal(expected.Returning, actual.Returning);
			Assert.Equal(expected.FromName, actual.FromName);
			Assert.Equal(expected.Biome, actual.Biome);
			Assert.Equal(expected.Excluded, actual.Excluded);
			Assert.Equal(expected.QuestId, actual.QuestId);
			Assert.Equal(expected.QuestKind, actual.QuestKind);
			Assert.Equal(expected.QuestDue, actual.QuestDue);
			Assert.Equal(expected.QuestMembers, actual.QuestMembers);
			Assert.Equal(expected.BoatBiome, actual.BoatBiome);
			Assert.Equal(expected.Unteleportable, actual.Unteleportable);
			Assert.Equal(expected.QuestItem, actual.QuestItem);
			Assert.Equal(expected.QuestActive, actual.QuestActive);
			Assert.Equal(expected.Foraged, actual.Foraged);
			Assert.Equal(expected.Events, actual.Events);
			Assert.Equal(expected.QuestPaceThere, actual.QuestPaceThere);
			Assert.Equal(expected.QuestPaceBack, actual.QuestPaceBack);
			Assert.Equal(expected.QuestStart, actual.QuestStart);
			Assert.Equal(expected.QuestByNight, actual.QuestByNight);
			Assert.Equal(expected.QuestShare, actual.QuestShare);
			Assert.Equal(expected.QuestStayed, actual.QuestStayed);
			Assert.Equal(expected.Hooks, actual.Hooks);
			Assert.Equal(expected.Journey == null, actual.Journey == null);
			if (expected.Journey != null)
			{
				Assert.Equal(expected.Journey.TotalSeconds(), actual.Journey.TotalSeconds(), 3);
			}
		}

		[Fact]
		public void RestartingCountsWhatWasSpentAndIsDueWhenTheNewTripEnds()
		{
			TravelEntry entry = new TravelEntry { Unloaded = 1000L, Spent = 50f, Remaining = 500f, From = Vector3.one };
			TravelRoad road = new TravelRoad();
			road.Add(Vector3.zero, TravelLeg.Foot);
			road.Add(new Vector3(30f, 0f, 0f), TravelLeg.Foot);
			road.Add(new Vector3(30f * 2f, 0f, 0f), TravelLeg.Foot);
			TravelJourney journey = TravelJourney.Along(road, 6f, false);
			entry.Restart(journey, 1000L + 20L * 10L, 10.0, false);
			Assert.Equal(70f, entry.Spent, 3);
			Assert.Equal(60f / TravelTime.Speed, entry.Remaining, 3);
			Assert.Equal(1200L + (long)(60f / TravelTime.Speed * 10f), entry.Due);
			Assert.Equal(new Vector3(30f, 0f, 0f), entry.From);
		}

		[Fact]
		public void GroupIsWhereItsTripHasGot()
		{
			TravelRoad road = new TravelRoad();
			road.Add(Vector3.zero, TravelLeg.Foot);
			road.Add(new Vector3(100f, 0f, 0f), TravelLeg.Foot);
			TravelEntry entry = new TravelEntry { Unloaded = 0L, Remaining = 100f / TravelTime.Speed, From = new Vector3(-1f, 0f, 0f), Journey = TravelJourney.Along(road, 6f, false) };
			Assert.Equal(5f * TravelTime.Speed, entry.Position(50L, 10.0).x, 3);
			entry.Journey = null;
			Assert.Equal(new Vector3(-1f, 0f, 0f), entry.Position(50L, 10.0));
		}

		[Theory]
		[InlineData(1, 3, 100L, false)]
		[InlineData(1, 3, 99L, true)]
		[InlineData(3, 3, 50L, false)]
		[InlineData(1, 0, 50L, false)]
		public void AQuestGroupWaitsForItsStragglersAWhile(int have, int expected, long now, bool waits)
		{
			Assert.Equal(waits, TravelEntry.QuestWaiting(have, expected, now, 40L, 60L));
		}

		/// <summary>
		/// Checks that a quest's trip is planned as the last of its vikings joins the group, or without the rest at PlanBy,
		/// and never for a group not waiting for it
		/// </summary>
		[Fact]
		public void AQuestsTripIsPlannedForTheWholeGroup()
		{
			TravelEntry entry = new TravelEntry { QuestId = "quest", QuestMembers = 2, PlanBy = 105f };
			entry.Vikings.Add(new byte[] { 1 });
			Assert.False(entry.PlansNow(100f));
			Assert.True(entry.PlansNow(105f));
			entry.Vikings.Add(new byte[] { 2 });
			Assert.True(entry.PlansNow(100f));
			entry.PlanBy = -1f;
			Assert.False(entry.PlansNow(200f));
		}

		/// <summary>
		/// Checks that a quest's group read back from the world has its trip planned only when it wasn't yet and the group
		/// is still to come home, and that a group on the road never has
		/// </summary>
		[Fact]
		public void OnlyAnUnplannedQuestIsPlannedAgain()
		{
			TravelEntry entry = new TravelEntry { QuestId = "quest", QuestMembers = 1, Due = 100L, PlanBy = 5f };
			entry.Vikings.Add(new byte[] { 1 });
			TravelEntry read = TravelEntry.Decode(entry.Encode());
			Assert.Equal(-1f, read.PlanBy);
			Assert.True(read.NeedsPlan(99L));
			Assert.False(read.NeedsPlan(100L));
			entry.Journey = new TravelJourney();
			entry.Journey.AddStay(10f);
			Assert.False(TravelEntry.Decode(entry.Encode()).NeedsPlan(50L));
			entry.Journey = null;
			entry.Returning = true;
			Assert.False(entry.NeedsPlan(50L));
			Assert.False(new TravelEntry { Due = 100L }.NeedsPlan(50L));
		}

		[Fact]
		public void EntryWrittenBeforeQuestSizesWaitsForNoOne()
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(3);
			pkg.Write(0);
			pkg.Write(Vector3.zero);
			pkg.Write("");
			pkg.Write(0L);
			pkg.Write(Vector3.zero);
			pkg.Write(Vector3.zero);
			pkg.Write(0L);
			pkg.Write(0f);
			pkg.Write(0f);
			pkg.Write(false);
			pkg.Write("");
			pkg.Write(0);
			pkg.Write(0);
			pkg.Write("q");
			pkg.Write(2);
			pkg.Write(5L);
			TravelEntry read = TravelEntry.Decode(pkg.GetArray());
			Assert.True(read.OnQuest);
			Assert.Equal(0, read.QuestMembers);
		}

		[Fact]
		public void EntryWrittenBeforeQuestsIsOnTheRoad()
		{
			TravelEntry full = Full();
			ZPackage pkg = new ZPackage();
			pkg.Write(2);
			pkg.Write(1);
			pkg.Write(full.Vikings[0]);
			pkg.Write(full.Destination);
			pkg.Write(full.Name);
			pkg.Write(full.Due);
			pkg.Write(full.From);
			pkg.Write(full.OriginFire);
			pkg.Write(full.Unloaded);
			pkg.Write(full.Spent);
			pkg.Write(full.Remaining);
			pkg.Write(full.Returning);
			pkg.Write(full.FromName);
			pkg.Write(full.Biome);
			pkg.Write(0);
			TravelEntry read = TravelEntry.Decode(pkg.GetArray());
			Assert.NotNull(read);
			Assert.Equal("Eikvik", read.Name);
			Assert.False(read.OnQuest);
			// Written before the boat's biome was told apart, it sails by the biome it keeps to
			Assert.Equal(3, read.BoatBiome);
			Assert.False(read.Unteleportable);
		}

		[Fact]
		public void AQuestsRoadStartsWhereItLeftFromPastTheSea()
		{
			TravelEntry entry = new TravelEntry { From = new Vector3(1f, 2f, 3f) };
			Assert.Equal(entry.From, entry.QuestRoadStart);
			entry.QuestStart = new Vector3(400f, 25f, -60f);
			Assert.Equal(entry.QuestStart, entry.QuestRoadStart);
			// It still comes home to where it set out from
			Assert.Equal(new Vector3(1f, 2f, 3f), entry.From);
		}

		[Fact]
		public void EntryWrittenBeforeQuestStartsStartsWhereItComesHome()
		{
			TravelEntry full = Full();
			byte[] bytes = full.Encode();
			// The same entry as version 8 wrote it - its version first, and without the start and what's written after it
			byte[] trimmed = new byte[bytes.Length - 21];
			System.Array.Copy(bytes, trimmed, trimmed.Length);
			trimmed[0] = 8;
			TravelEntry read = TravelEntry.Decode(trimmed);
			Assert.NotNull(read);
			Assert.Equal(Vector3.zero, read.QuestStart);
			Assert.Equal(full.From, read.QuestRoadStart);
		}

		[Fact]
		public void OnlyAQuestIdMakesAQuest()
		{
			Assert.True(Full().OnQuest);
			Assert.False(new TravelEntry().OnQuest);
		}

		[Fact]
		public void EntrySurvivesBeingWrittenAndRead()
		{
			TravelEntry entry = Full();
			AssertSame(entry, TravelEntry.Decode(entry.Encode()));
		}

		[Fact]
		public void ListSurvivesBeingWrittenAndRead()
		{
			List<TravelEntry> entries = new List<TravelEntry> { Full(), new TravelEntry() };
			List<TravelEntry> read = TravelEntry.DecodeAll(TravelEntry.EncodeAll(entries));
			Assert.Equal(2, read.Count);
			AssertSame(entries[0], read[0]);
			AssertSame(entries[1], read[1]);
		}

		/// <summary>
		/// A world save holds the groups on the road and those handed over, but not one whose vikings have all come in
		/// </summary>
		[Fact]
		public void GroupsHandedOverAreSavedWithThoseOnTheRoad()
		{
			TravelEntry onRoad = Full();
			TravelEntry waiting = Full();
			waiting.QuestId = "def456";
			waiting.Vikings.RemoveAt(0);
			List<TravelEntry> queue = new List<TravelEntry> { onRoad };
			List<TravelEntry> read = TravelEntry.DecodeAll(TravelEntry.EncodeAll(TravelEntry.ToSave(queue, new List<TravelEntry> { waiting, new TravelEntry() })));
			Assert.Equal(2, read.Count);
			AssertSame(onRoad, read[0]);
			AssertSame(waiting, read[1]);
			Assert.Single(queue);
		}

		[Fact]
		public void UnreadableBytesGiveNoEntries()
		{
			Assert.Empty(TravelEntry.DecodeAll(null));
			Assert.Empty(TravelEntry.DecodeAll(new byte[] { 5, 0, 0 }));
			Assert.Null(TravelEntry.Decode(new byte[] { 1 }));
		}

		[Fact]
		public void EntryWrittenAnotherWayIsSkipped()
		{
			ZPackage one = new ZPackage();
			one.Write(99);
			ZPackage all = new ZPackage();
			all.Write(2);
			all.Write(one.GetArray());
			all.Write(Full().Encode());
			List<TravelEntry> read = TravelEntry.DecodeAll(all.GetArray());
			Assert.Single(read);
			Assert.Equal("Eikvik", read[0].Name);
		}

		[Fact]
		public void ProgressAddsTheTimeSinceItWentOutOfReach()
		{
			TravelEntry entry = new TravelEntry { Unloaded = 1000L, Spent = 50f, Remaining = 500f };
			Assert.Equal(70f, entry.Progress(1000L + 20L * 10L, 10.0), 3);
		}

		[Fact]
		public void ProgressTakesNoLongerThanTheWholeRoad()
		{
			TravelEntry entry = new TravelEntry { Unloaded = 0L, Spent = 50f, Remaining = 500f };
			Assert.Equal(550f, entry.Progress(1000000L, 10.0), 3);
			Assert.Equal(50f, entry.Progress(-10L, 10.0), 3);
		}
	}
}
