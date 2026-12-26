using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which barracks chest keeps the arrows a city's Smith crafts, when they take them there, and which chest its
	/// vikings fetch arrows from (see CityArrows)
	/// </summary>
	public class CityArrowsTests
	{
		/// <summary>
		/// Checks that good arrows go to the barracks' arrow chest, practice arrows to its practice chest, and that
		/// silver arrows - crafted apart - and bolts have none of the Smith's
		/// </summary>
		[Fact]
		public void FindsBarracksChest()
		{
			Assert.Equal(CityDesigns.BarracksName + ":1", CityArrows.ChestFor("ArrowNeedle"));
			Assert.Equal(CityDesigns.BarracksName + ":2", CityArrows.ChestFor("ArrowFlint"));
			Assert.Equal(CityDesigns.BarracksName + ":2", CityArrows.ChestFor(CityArrows.AmmoSample));
			Assert.Null(CityArrows.ChestFor("BoltIron"));
			// The same answers once they've been looked up
			Assert.Equal(CityDesigns.BarracksName + ":1", CityArrows.ChestFor("ArrowNeedle"));
			Assert.Null(CityArrows.ChestFor("BoltIron"));
		}

		/// <summary>
		/// Checks that the Smith holds on to the arrows while there's more to craft, and what sends them to the barracks
		/// </summary>
		/// <param name="carried">How many arrows they carry</param>
		/// <param name="raid">Whether a raid is on</param>
		/// <param name="held">How many the barracks' chest holds</param>
		/// <param name="working">Whether it's their work time</param>
		/// <param name="room">How many more they can carry</param>
		/// <param name="practiceStocked">Whether they carry the last arrows the practice chest is short of</param>
		/// <param name="craftingLeft">Whether there may be something left to craft</param>
		/// <param name="expected">What sends them off, by name</param>
		[Theory]
		[InlineData(40, false, 100, true, 500, false, true, "None")]
		[InlineData(40, false, -1, true, 500, false, true, "None")]
		[InlineData(40, false, 100, true, 20, false, true, "None")]
		[InlineData(40, false, 100, true, 500, false, false, "NothingLeft")]
		[InlineData(40, false, 100, false, 500, false, true, "WorkOver")]
		[InlineData(40, false, 100, true, 19, false, true, "Full")]
		[InlineData(40, false, -1, true, 500, true, true, "PracticeStocked")]
		[InlineData(40, false, 0, true, 500, false, true, "BarracksOut")]
		[InlineData(40, true, 100, true, 500, false, true, "Raid")]
		[InlineData(0, true, 0, false, 0, true, false, "None")]
		public void PicksWhenToDeliver(int carried, bool raid, int held, bool working, int room, bool practiceStocked, bool craftingLeft, string expected)
		{
			Assert.Equal(expected, CityArrows.TripFor(carried, raid, held, working, room, 20, practiceStocked, craftingLeft).ToString());
		}

		/// <summary>
		/// Checks that the Smith starts on practice arrows once the chest is a session's worth short, and goes on until
		/// it has one for each training dummy
		/// </summary>
		/// <param name="held">How many the chest holds</param>
		/// <param name="coming">How many are on their way to it</param>
		/// <param name="started">Whether the Smith carries some already</param>
		/// <param name="expected">Whether they craft another batch</param>
		[Theory]
		[InlineData(0, 0, false, true)]
		[InlineData(216, 0, false, true)]
		[InlineData(217, 0, false, false)]
		[InlineData(200, 17, false, false)]
		[InlineData(216, 60, true, true)]
		[InlineData(216, 71, true, true)]
		[InlineData(216, 72, true, false)]
		[InlineData(400, 0, false, false)]
		public void KeepsPracticeArrowsStocked(int held, int coming, bool started, bool expected)
		{
			Assert.Equal(expected, CityArrows.WantsPractice(held, coming, started, 72));
		}

		/// <summary>
		/// Checks that every kind of arrow bound for a chest counts as waiting for it, and nothing else does
		/// </summary>
		[Fact]
		public void CountsArrowsOnTheirWay()
		{
			Dictionary<string, int> carried = new Dictionary<string, int> { { "ArrowNeedle", 40 }, { "ArrowObsidian", 20 }, { "ArrowFlint", 60 }, { "Wood", 10 } };
			Assert.Equal(60, CityArrows.Waiting(CityDesigns.BarracksName + ":1", carried));
			Assert.Equal(60, CityArrows.Waiting(CityDesigns.BarracksName + ":2", carried));
			Assert.Equal(0, CityArrows.Waiting(CityDesigns.BarracksName + ":1", new Dictionary<string, int>()));
		}

		/// <summary>
		/// Checks that arrows on their way take up the chest's room, so no one crafts them twice, and that a chest that
		/// can't be seen wants none
		/// </summary>
		[Fact]
		public void LeavesRoomForArrowsOnTheirWay()
		{
			Assert.True(CityArrows.WantsBatch(100, 80, 20));
			Assert.False(CityArrows.WantsBatch(100, 81, 20));
			Assert.False(CityArrows.WantsBatch(int.MaxValue, 0, 20));
		}

		/// <summary>
		/// Makes a chest holding arrows to fetch
		/// </summary>
		/// <param name="role">The chest's role's name, or "" for none</param>
		/// <param name="distance">How far off it is</param>
		/// <param name="cut">Whether an enemy cuts off the way to it</param>
		/// <returns>The chest</returns>
		private static CityArrows.Source Chest(string role, float distance, bool cut = false)
		{
			return(new CityArrows.Source { Role = role, Distance = distance, Cut = cut });
		}

		/// <summary>
		/// Checks that arrows come from the barracks however near another chest is, its good arrows before its practice
		/// arrows, then from the nearest other chest
		/// </summary>
		[Fact]
		public void FetchesFromTheBarracksFirst()
		{
			string good = CityDesigns.BarracksName + ":1";
			string practice = CityDesigns.BarracksName + ":2";
			Assert.Equal(2, CityArrows.PickChest(new List<CityArrows.Source> { Chest("", 2f), Chest(practice, 80f), Chest(good, 90f) }));
			Assert.Equal(1, CityArrows.PickChest(new List<CityArrows.Source> { Chest("", 2f), Chest(practice, 80f) }));
			Assert.Equal(1, CityArrows.PickChest(new List<CityArrows.Source> { Chest("", 20f), Chest(CityDesigns.BarracksName + ":3", 10f) }));
			Assert.Equal(-1, CityArrows.PickChest(new List<CityArrows.Source>()));
		}

		/// <summary>
		/// Checks that a barracks an enemy cuts off is passed over for another chest, but used when every way is cut off
		/// and it's the nearest
		/// </summary>
		[Fact]
		public void PassesOverChestsCutOff()
		{
			string good = CityDesigns.BarracksName + ":1";
			Assert.Equal(1, CityArrows.PickChest(new List<CityArrows.Source> { Chest(good, 30f, true), Chest("", 60f) }));
			Assert.Equal(0, CityArrows.PickChest(new List<CityArrows.Source> { Chest(good, 30f, true), Chest("", 60f, true) }));
			Assert.Equal(0, CityArrows.PickChest(new List<CityArrows.Source> { Chest(good, 30f, true) }));
		}

		/// <summary>
		/// Checks that only an enemy near the way to a chest cuts it off, not one behind the viking or past the chest
		/// </summary>
		[Fact]
		public void CutsOffOnlyTheWay()
		{
			Vector2 chest = new Vector2(100f, 0f);
			Assert.True(CityArrows.WayCut(Vector2.zero, chest, new List<Vector2> { new Vector2(50f, CityArrows.CutReach - 1f) }));
			Assert.False(CityArrows.WayCut(Vector2.zero, chest, new List<Vector2> { new Vector2(50f, CityArrows.CutReach + 1f), new Vector2(-CityArrows.CutReach - 1f, 0f), new Vector2(101f + CityArrows.CutReach, 0f) }));
			Assert.False(CityArrows.WayCut(Vector2.zero, chest, new List<Vector2>()));
		}

		/// <summary>
		/// Checks that a stack others are on their way to take isn't fetched twice, that what they leave is, and that
		/// what's left still has to be better than the archer's own when it only wants better
		/// </summary>
		[Fact]
		public void LeavesArrowsSpokenFor()
		{
			Assert.True(CityArrows.LeavesArrows(Stacks(), 0, float.MinValue));
			Assert.True(CityArrows.LeavesArrows(Stacks(), 149, float.MinValue));
			Assert.False(CityArrows.LeavesArrows(Stacks(), 150, float.MinValue));
			Assert.True(CityArrows.LeavesArrows(Stacks(), 99, 30f));
			Assert.False(CityArrows.LeavesArrows(Stacks(), 100, 30f));
		}

		/// <summary>
		/// Checks that of the practice arrows the Merchant buys only wooden ones, and of the rest only those the city
		/// doesn't have plenty as strong as, with silver arrows weighed only against silver ones
		/// </summary>
		[Fact]
		public void BuysOnlyArrowsItsArchersWouldUse()
		{
			List<CityArrows.Stored> stored = new List<CityArrows.Stored>
			{
				new CityArrows.Stored { Damage = 62f, Count = 4800 },
				new CityArrows.Stored { Damage = 72f, Silver = true, Count = CityArrows.Plenty - 1 }
			};
			Assert.True(CityArrows.Buys("ArrowWood", 22f, false, stored));
			Assert.False(CityArrows.Buys("ArrowFlint", 27f, false, stored));
			Assert.False(CityArrows.Buys("ArrowBronze", 32f, false, new List<CityArrows.Stored>()));
			Assert.False(CityArrows.Buys("ArrowFire", 33f, false, stored));
			Assert.False(CityArrows.Buys("ArrowIron", 42f, false, stored));
			Assert.False(CityArrows.Buys("ArrowNeedle", 62f, false, stored));
			Assert.True(CityArrows.Buys("ArrowPoison", 78f, false, stored));
			Assert.True(CityArrows.Buys("ArrowSilver", 72f, true, stored));
			stored.Add(new CityArrows.Stored { Damage = 72f, Silver = true, Count = 1 });
			Assert.False(CityArrows.Buys("ArrowSilver", 72f, true, stored));
			Assert.True(CityArrows.Buys("ArrowIron", 42f, false, new List<CityArrows.Stored>()));
		}

		/// <summary>
		/// Makes a chest's arrows, 50 weak ones and 100 strong ones
		/// </summary>
		/// <returns>The arrows</returns>
		private static List<VillageLife.ArrowStack> Stacks()
		{
			return(new List<VillageLife.ArrowStack> { new VillageLife.ArrowStack(null, 22f, false, 50), new VillageLife.ArrowStack(null, 62f, false, 100) });
		}
	}
}
