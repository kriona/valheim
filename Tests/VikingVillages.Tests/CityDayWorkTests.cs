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
