using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the enemies that hold a village back (see QuestHold and VillageLife.HoldsVillageBack) and a city's PC vikings
	/// going after them (see VillageLife.UpdateClearWay)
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
			Assert.True(QuestHold.Holds(false, false, 100f, 100f + patience - 1f));
			Assert.False(QuestHold.Holds(false, false, 100f, 100f + patience));
			Assert.True(QuestHold.Holds(true, false, 100f, 100f + patience * 2f));
			Assert.True(QuestHold.Holds(false, true, 100f, 100f + patience * 2f));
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
	}
}
