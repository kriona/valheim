using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the enemies that hold a village back (see QuestHold, VillageLife.HoldsVillageBack and CityGates.OnWayIn) and
	/// a city's PC vikings going after them (see VillageLife.UpdateClearWay)
	/// </summary>
	public class CityClearWayTests
	{
		/// <summary>
		/// Checks that those who took up Farmer for the day go after an enemy keeping the Farmers in in their work time,
		/// the Adventurers and those picked for a waiting quest in their work or free time, and none leaving on a quest
		/// </summary>
		[Fact]
		public void FarmersWayClearedByHelpersAndThoseStaying()
		{
			Assert.True(VillageLife.ClearsFarmersWay(true, false, false, false));
			Assert.True(VillageLife.ClearsFarmersWay(false, true, false, true));
			Assert.False(VillageLife.ClearsFarmersWay(false, true, false, false));
			Assert.False(VillageLife.ClearsFarmersWay(false, false, false, true));
			Assert.False(VillageLife.ClearsFarmersWay(true, true, true, true));
		}

		/// <summary>
		/// Checks that only the Adventurers and those picked for a waiting quest go after an enemy holding back the
		/// quests, in their work or free time, and none leaving on a quest or who only took up Farmer for the day
		/// </summary>
		[Fact]
		public void QuestsWayClearedByThoseStaying()
		{
			Assert.True(VillageLife.ClearsQuestsWay(true, false, true));
			Assert.False(VillageLife.ClearsQuestsWay(true, false, false));
			Assert.False(VillageLife.ClearsQuestsWay(true, true, true));
			Assert.False(VillageLife.ClearsQuestsWay(false, false, true));
		}

		/// <summary>
		/// Checks that a village's PC viking goes after an enemy holding back the quests only by day, at home, while not
		/// leaving on a quest, hurt or running home
		/// </summary>
		[Fact]
		public void VillageQuestsWayClearedByThoseHomeAndFit()
		{
			Assert.True(VillageLife.ClearsVillageWay(true, true, false, false));
			Assert.False(VillageLife.ClearsVillageWay(false, true, false, false));
			Assert.False(VillageLife.ClearsVillageWay(true, false, false, false));
			Assert.False(VillageLife.ClearsVillageWay(true, true, true, false));
			Assert.False(VillageLife.ClearsVillageWay(true, true, false, true));
		}

		/// <summary>
		/// Checks that a monster hitting a city's piece out past where a call for help is heard is gone after by a Farm
		/// Guard in its work time and by those who clear the Farmers' way, and by none leaving on a quest
		/// </summary>
		[Fact]
		public void CityPiecesDefendedByFarmGuardsAndThoseClearingTheWay()
		{
			Assert.True(VillageLife.DefendsCityPiece(true, false, false, false, false));
			Assert.True(VillageLife.DefendsCityPiece(false, true, false, false, false));
			Assert.True(VillageLife.DefendsCityPiece(false, false, true, false, true));
			Assert.False(VillageLife.DefendsCityPiece(false, false, true, false, false));
			Assert.False(VillageLife.DefendsCityPiece(false, false, false, false, true));
			Assert.False(VillageLife.DefendsCityPiece(true, true, true, true, true));
		}

		/// <summary>
		/// Checks that a monster that throws vikings far is only gone after by a viking with a bow, and any other by
		/// anyone
		/// </summary>
		[Fact]
		public void FlingersLeftToArchers()
		{
			Assert.True(VillageLife.GoesAfterHolder(false, false));
			Assert.True(VillageLife.GoesAfterHolder(false, true));
			Assert.True(VillageLife.GoesAfterHolder(true, true));
			Assert.False(VillageLife.GoesAfterHolder(true, false));
		}

		/// <summary>
		/// Checks that an archer a monster that throws vikings far outruns is of use against it only once it's weak enough
		/// to charge, and one it doesn't outrun always is
		/// </summary>
		[Fact]
		public void OutrunArchersOnlyGoToCharge()
		{
			Assert.True(VillageLife.ShootsOrCharges(false, false));
			Assert.True(VillageLife.ShootsOrCharges(false, true));
			Assert.False(VillageLife.ShootsOrCharges(true, false));
			Assert.True(VillageLife.ShootsOrCharges(true, true));
		}

		/// <summary>
		/// Checks how far past the village's edge a viking follows an enemy - 40 m, 70 m with a grudge, not past the edge
		/// at all for one that throws vikings far, and 80 m for a hunter's prey, even one that throws them
		/// </summary>
		[Fact]
		public void LeashesByGrudgeFlingAndHunt()
		{
			Assert.Equal(40f, VillageLife.Leash(false, false, false));
			Assert.Equal(70f, VillageLife.Leash(true, false, false));
			Assert.Equal(0f, VillageLife.Leash(true, true, false));
			Assert.Equal(80f, VillageLife.Leash(false, false, true));
			Assert.Equal(80f, VillageLife.Leash(false, true, true));
		}

		/// <summary>
		/// Checks that only an enemy the PC vikings would fight and can get at holds a village back
		/// </summary>
		[Fact]
		public void HeldBackOnlyByWhatTheVikingsFight()
		{
			Assert.True(VillageLife.HoldsVillageBack(true, false, false));
			Assert.False(VillageLife.HoldsVillageBack(false, false, false));
			Assert.False(VillageLife.HoldsVillageBack(true, true, false));
			Assert.False(VillageLife.HoldsVillageBack(true, false, true));
		}

		/// <summary>
		/// Checks that an idle monster out on a city's farms doesn't call the Adventurers to the gate guards, where only
		/// the walls count, while one inside them does, and that elsewhere the village's ground counts
		/// </summary>
		[Fact]
		public void IdleOnTheFarmsLeftToTheClearWay()
		{
			bool onFarms = VillageLife.CountsAsInVillage(true, false, true);
			Assert.False(onFarms);
			Assert.False(VillageLife.CountsAsThreat(false, onFarms, false, false, false, false));
			Assert.True(VillageLife.CountsAsThreat(false, onFarms, false, true, false, false));
			Assert.True(VillageLife.CountsAsInVillage(true, true, false));
			Assert.True(VillageLife.CountsAsInVillage(false, false, true));
			Assert.False(VillageLife.CountsAsInVillage(false, true, false));
		}

		/// <summary>
		/// Checks that an enemy after no one outside the walls stops holding back the quests once it has for
		/// EnemyPatience, while one after someone or inside the walls always holds them
		/// </summary>
		[Fact]
		public void IdleEnemyOutsideWaitedOut()
		{
			float patience = VillageRespawn.EnemyPatience;
			Assert.True(QuestHold.Holds(false, false, true, 100f, 100f + patience - 1f));
			Assert.False(QuestHold.Holds(false, false, true, 100f, 100f + patience));
			Assert.True(QuestHold.Holds(true, false, true, 100f, 100f + patience * 2f));
			Assert.True(QuestHold.Holds(false, true, true, 100f, 100f + patience * 2f));
		}

		/// <summary>
		/// Checks that an enemy after no one holds back the quests of a village without walls only within 10 meters of its
		/// edge, while one after someone does from farther off and one by a city's gate does wherever it's weighed
		/// </summary>
		[Fact]
		public void IdleEnemyHoldsOnlyNearTheEdge()
		{
			Assert.True(QuestHold.IdleNear(false, 10f));
			Assert.False(QuestHold.IdleNear(false, 11f));
			Assert.True(QuestHold.IdleNear(true, 25f));
			Assert.True(QuestHold.Holds(false, false, QuestHold.IdleNear(false, 10f), 100f, 101f));
			Assert.False(QuestHold.Holds(false, false, QuestHold.IdleNear(false, 25f), 100f, 101f));
			Assert.True(QuestHold.Holds(true, false, QuestHold.IdleNear(false, 25f), 100f, 101f));
			Assert.True(QuestHold.Holds(false, false, QuestHold.IdleNear(true, 25f), 100f, 101f));
		}

		/// <summary>
		/// Checks that an idle enemy a look doesn't find keeps its time and whether it waited out EnemyPatience, while one
		/// gone or after someone is forgotten and one the look found keeps what the look noted
		/// </summary>
		[Fact]
		public void IdleEnemyOutOfReachKeepsItsTime()
		{
			Dictionary<int, float> notedSince = new Dictionary<int, float> { { 1, 100f }, { 2, 110f }, { 3, 120f }, { 4, 130f }, { 5, 140f } };
			HashSet<int> notedOut = new HashSet<int> { 2, 3, 5 };
			Dictionary<int, float> idleSince = new Dictionary<int, float> { { 4, 900f }, { 5, 900f } };
			HashSet<int> waitedOut = new HashSet<int>();
			QuestHold.CarryOver(notedSince, notedOut, idleSince, waitedOut, (int enemy) => enemy != 3);
			Assert.Equal(new Dictionary<int, float> { { 1, 100f }, { 2, 110f }, { 4, 900f }, { 5, 900f } }, idleSince);
			Assert.Equal(new HashSet<int> { 2 }, waitedOut);
		}

		/// <summary>
		/// Checks that the log lists only the first few of the enemies holding back a quest, counting the rest
		/// </summary>
		[Fact]
		public void EnemiesHoldingListedFirstFew()
		{
			System.Converter<int, string> describe = (int enemy) => "enemy " + enemy;
			Assert.Equal("", VillageQuests.FirstFew(new List<int>(), describe, 3));
			Assert.Equal("enemy 1", VillageQuests.FirstFew(new List<int> { 1 }, describe, 3));
			Assert.Equal("enemy 1; enemy 2; enemy 3", VillageQuests.FirstFew(new List<int> { 1, 2, 3 }, describe, 3));
			Assert.Equal("enemy 1; enemy 2; enemy 3; and 2 more", VillageQuests.FirstFew(new List<int> { 1, 2, 3, 4, 5 }, describe, 3));
		}

		/// <summary>
		/// Checks that a look at a village's enemies, or a quest held back by them, counts for two of its looks
		/// </summary>
		[Fact]
		public void HoldNotedForTwoLooks()
		{
			Assert.True(QuestHold.Fresh(10f, 10f + QuestHold.Keep));
			Assert.False(QuestHold.Fresh(10f, 10f + QuestHold.Keep + 0.1f));
			Assert.False(QuestHold.Fresh(float.MinValue, 10f));
		}

		/// <summary>
		/// Checks that an enemy holds a city's way in from a spot outside only near the gate it goes through or near the
		/// way there - not off to the side, behind the spot or by another gate
		/// </summary>
		[Fact]
		public void WayInHeldNearGateOrWay()
		{
			Vector2 spot = new Vector2(0f, 150f);
			Vector2 gate = new Vector2(0f, 40f);
			float reach = CityGates.WayGateReach;
			float clear = CityGates.WayClear;
			Assert.True(CityGates.OnWayIn(spot, gate, new Vector2(25f, 45f), reach, clear));
			Assert.True(CityGates.OnWayIn(spot, gate, new Vector2(15f, 100f), reach, clear));
			Assert.True(CityGates.OnWayIn(spot, gate, new Vector2(0f, 165f), reach, clear));
			Assert.False(CityGates.OnWayIn(spot, gate, new Vector2(25f, 100f), reach, clear));
			Assert.False(CityGates.OnWayIn(spot, gate, new Vector2(0f, 175f), reach, clear));
			Assert.False(CityGates.OnWayIn(spot, gate, new Vector2(50f, 0f), reach, clear));
			Assert.True(CityGates.OnWayIn(gate, gate, new Vector2(10f, 40f), 0f, clear));
		}

		/// <summary>
		/// Checks that a city's quests are held back by enemies outside its walls only while every gate has one holding
		/// them, and never for a city with no gates
		/// </summary>
		[Fact]
		public void QuestsHeldOnlyWithEveryGateHeld()
		{
			System.Predicate<int> holds = (int enemy) => enemy != 3;
			List<List<int>> allHeld = new List<List<int>> { new List<int> { 1 }, new List<int> { 2, 3 } };
			List<List<int>> oneWaitedOut = new List<List<int>> { new List<int> { 1 }, new List<int> { 3 } };
			List<List<int>> oneClear = new List<List<int>> { new List<int> { 1 }, new List<int>() };
			Assert.True(QuestHold.EveryGateHeld(allHeld, holds));
			Assert.False(QuestHold.EveryGateHeld(oneWaitedOut, holds));
			Assert.False(QuestHold.EveryGateHeld(oneClear, holds));
			Assert.False(QuestHold.EveryGateHeld(new List<List<int>>(), holds));
		}

		/// <summary>
		/// Checks that every enemy holding back a city's quests holds one going by the road, while only those inside the
		/// walls hold one leaving through a portal there
		/// </summary>
		[Fact]
		public void PortalQuestsHeldOnlyFromInside()
		{
			System.Predicate<int> inside = (int enemy) => enemy >= 10;
			List<int> atGates = new List<int> { 1, 2 };
			List<int> both = new List<int> { 1, 12, 2 };
			Assert.Equal(atGates, QuestHold.HoldingBack(atGates, inside, false));
			Assert.Empty(QuestHold.HoldingBack(atGates, inside, true));
			Assert.Equal(both, QuestHold.HoldingBack(both, inside, false));
			Assert.Equal(new List<int> { 12 }, QuestHold.HoldingBack(both, inside, true));
			Assert.Empty(QuestHold.HoldingBack(new List<int>(), inside, false));
		}
	}
}
