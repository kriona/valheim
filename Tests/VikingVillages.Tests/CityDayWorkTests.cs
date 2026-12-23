using System.Linq;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which professions a city's PC viking takes up for the day, and the range it keeps (see CityDayWork)
	/// </summary>
	public class CityDayWorkTests
	{
		/// <summary>
		/// Checks that NPC vikings and professions whose work doesn't come and go take up nothing
		/// </summary>
		[Fact]
		public void LeavesOthersOut()
		{
			Assert.Empty(CityDayWork.Candidates(CityProfessions.Profession.Adventurer, true, false, 1, 1));
			Assert.Empty(CityDayWork.Candidates(CityProfessions.Profession.Watch, false, false, 1, 1));
			Assert.Empty(CityDayWork.Candidates(CityProfessions.Profession.Smith, false, false, 1, 1));
		}

		/// <summary>
		/// Checks that an Adventurer takes up only Hunter, then Farmer, when food is very low, a Forager or Woodcutter
		/// tries those first and then the rest, while a Hunter still looks at every needed profession
		/// </summary>
		[Fact]
		public void PutsFoodFirstWhenVeryLow()
		{
			Assert.Equal(new[] { CityProfessions.Profession.Hunter, CityProfessions.Profession.Farmer }, CityDayWork.Candidates(CityProfessions.Profession.Adventurer, false, true, 1, 1));
			Assert.Equal(4, CityDayWork.Candidates(CityProfessions.Profession.Hunter, false, true, 1, 1).Length);
			foreach (CityProfessions.Profession own in new[] { CityProfessions.Profession.Forager, CityProfessions.Profession.Woodcutter })
			{
				for (int day = 1; day <= 5; day++)
				{
					CityProfessions.Profession[] order = CityDayWork.Candidates(own, false, true, 7, day);
					Assert.Equal(4, order.Length);
					Assert.Equal(CityProfessions.Profession.Hunter, order[0]);
					Assert.Equal(CityProfessions.Profession.Farmer, order[1]);
					Assert.DoesNotContain(own, order);
				}
			}
		}

		/// <summary>
		/// Checks that an Adventurer tries Farmer first when food is very low and the city is shortest of what the fields
		/// grow, and that it makes no difference to anyone else or while food isn't very low
		/// </summary>
		[Fact]
		public void TriesFarmerFirstWhenShortestOfCrops()
		{
			Assert.Equal(new[] { CityProfessions.Profession.Farmer, CityProfessions.Profession.Hunter }, CityDayWork.Candidates(CityProfessions.Profession.Adventurer, false, true, 1, 1, true));
			Assert.Equal(new[] { CityProfessions.Profession.Hunter, CityProfessions.Profession.Farmer }, CityDayWork.Candidates(CityProfessions.Profession.Adventurer, false, true, 1, 1));
			Assert.Equal(CityDayWork.Candidates(CityProfessions.Profession.Adventurer, false, false, 7, 3), CityDayWork.Candidates(CityProfessions.Profession.Adventurer, false, false, 7, 3, true));
			Assert.Equal(CityDayWork.Candidates(CityProfessions.Profession.Forager, false, true, 7, 3), CityDayWork.Candidates(CityProfessions.Profession.Forager, false, true, 7, 3, true));
		}

		/// <summary>
		/// Checks that only an Adventurer takes up Hunter with no chore for it, and only when food is very low and the
		/// city needs a hunt
		/// </summary>
		[Fact]
		public void TakesUpHunterForAHunt()
		{
			Assert.True(CityDayWork.TakesUpHunt(CityProfessions.Profession.Adventurer, CityProfessions.Profession.Hunter, true, 40));
			Assert.False(CityDayWork.TakesUpHunt(CityProfessions.Profession.Adventurer, CityProfessions.Profession.Hunter, true, 0));
			Assert.False(CityDayWork.TakesUpHunt(CityProfessions.Profession.Adventurer, CityProfessions.Profession.Hunter, false, 40));
			Assert.False(CityDayWork.TakesUpHunt(CityProfessions.Profession.Adventurer, CityProfessions.Profession.Farmer, true, 40));
			Assert.False(CityDayWork.TakesUpHunt(CityProfessions.Profession.Woodcutter, CityProfessions.Profession.Hunter, true, 40));
		}

		/// <summary>
		/// Checks that only a Woodcutter keeps free for the city's quest for wood, while it wants one and it can still go
		/// </summary>
		[Fact]
		public void WoodcuttersWaitForTheTrees()
		{
			Assert.True(CityDayWork.WaitsForTrees(CityProfessions.Profession.Woodcutter, true, 0.3f));
			Assert.False(CityDayWork.WaitsForTrees(CityProfessions.Profession.Woodcutter, true, QuestRules.StartCutoff));
			Assert.False(CityDayWork.WaitsForTrees(CityProfessions.Profession.Woodcutter, false, 0.3f));
			Assert.False(CityDayWork.WaitsForTrees(CityProfessions.Profession.Adventurer, true, 0.3f));
		}

		/// <summary>
		/// Checks that only an Adventurer who took up Hunter helps with other chores while it waits for a hunt
		/// </summary>
		[Fact]
		public void HelpsWhileWaitingForAHunt()
		{
			Assert.Equal(new[] { CityProfessions.Profession.Hunter, CityProfessions.Profession.Farmer, CityProfessions.Profession.MaintenanceWorker }, CityDayWork.HelpsWaiting(CityProfessions.Profession.Adventurer, CityProfessions.Profession.Hunter));
			Assert.Empty(CityDayWork.HelpsWaiting(CityProfessions.Profession.Adventurer, CityProfessions.Profession.Farmer));
			Assert.Empty(CityDayWork.HelpsWaiting(CityProfessions.Profession.Adventurer, CityProfessions.Profession.None));
			Assert.Empty(CityDayWork.HelpsWaiting(CityProfessions.Profession.Woodcutter, CityProfessions.Profession.Hunter));
		}

		/// <summary>
		/// Checks that a viking tries every needed profession but its own, the same order all day, and a different
		/// order on some other day or for some other viking
		/// </summary>
		[Fact]
		public void ShufflesNeededProfessions()
		{
			CityProfessions.Profession[] order = CityDayWork.Candidates(CityProfessions.Profession.Woodcutter, false, false, 7, 3);
			Assert.Equal(4, order.Length);
			Assert.DoesNotContain(CityProfessions.Profession.Woodcutter, order);
			Assert.Equal(order.Length, order.Distinct().Count());
			Assert.Equal(order, CityDayWork.Candidates(CityProfessions.Profession.Woodcutter, false, false, 7, 3));
			bool differs = false;
			for (int day = 4; day < 20 && !differs; day++)
			{
				differs = !order.SequenceEqual(CityDayWork.Candidates(CityProfessions.Profession.Woodcutter, false, false, 7, day));
			}
			Assert.True(differs);
			Assert.Equal(5, CityDayWork.Candidates(CityProfessions.Profession.Adventurer, false, false, 7, 3).Length);
		}

		/// <summary>
		/// Checks that a viking's jobs keep to the wider of its own profession's range and the one it took up
		/// </summary>
		[Fact]
		public void KeepsWiderRange()
		{
			Assert.Equal(CityProfessions.Profession.Hunter, CityDayWork.RangeOf(CityProfessions.Profession.Adventurer, CityProfessions.Profession.Hunter));
			Assert.Equal(CityProfessions.Profession.Farmer, CityDayWork.RangeOf(CityProfessions.Profession.Adventurer, CityProfessions.Profession.Farmer));
			Assert.Equal(CityProfessions.Profession.Hunter, CityDayWork.RangeOf(CityProfessions.Profession.Hunter, CityProfessions.Profession.Farmer));
			Assert.Equal(CityProfessions.Profession.Adventurer, CityDayWork.RangeOf(CityProfessions.Profession.Adventurer, CityProfessions.Profession.None));
		}
	}
}
