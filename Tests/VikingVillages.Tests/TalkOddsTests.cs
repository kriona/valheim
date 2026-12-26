using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how likely vikings are to go and talk to each other (see TalkOdds)
	/// </summary>
	public class TalkOddsTests
	{
		/// <summary>
		/// About how long each free time job takes, in seconds, as averaged over the test logs' city workdays
		/// </summary>
		private const float TalkTime = 19f;
		private const float StrollTime = 29f;
		private const float IdleTime = 8f;
		private const float PetTime = 45f;
		private const float TrainTime = 200f;

		/// <summary>
		/// Works out how many talks a viking starts in a second of free time in the dry, with someone always near to talk to
		/// </summary>
		/// <param name="talk">How likely talking is</param>
		/// <param name="pets">Whether there's an animal to pet</param>
		/// <param name="trains">Whether it can train</param>
		/// <returns>The talks a second</returns>
		private static float TalksPerSecond(float talk, bool pets, bool trains)
		{
			float pet = (pets ? VillageLife.PetWeight : 0f);
			float train = (trains ? VillageLife.TrainWeight : 0f);
			return(talk / (talk * TalkTime + VillageLife.StrollWeight * StrollTime + VillageLife.IdleWeight * IdleTime + pet * PetTime + train * TrainTime));
		}

		/// <summary>
		/// Checks that only a city's Jarl is likelier to talk, and a village's vikings, with no profession, aren't, and
		/// that a Dvergr is less likely to than any of them
		/// </summary>
		[Fact]
		public void OnlyTheJarlTalksMore()
		{
			foreach (CityProfessions.Profession profession in System.Enum.GetValues(typeof(CityProfessions.Profession)))
			{
				float expected = ((profession == CityProfessions.Profession.Jarl) ? TalkOdds.JarlWeight : TalkOdds.Weight);
				Assert.Equal(expected, TalkOdds.WeightFor(profession, false));
				Assert.True(TalkOdds.WeightFor(profession, true) < expected);
			}
		}

		/// <summary>
		/// Checks that a Jarl starts about twice as many talks as another viking with the same free time, an NPC Jarl,
		/// who never trains, and a PC Jarl alike
		/// </summary>
		/// <param name="pets">Whether there's an animal to pet</param>
		/// <param name="trains">Whether they can train</param>
		[Theory]
		[InlineData(false, false)]
		[InlineData(true, false)]
		[InlineData(true, true)]
		public void JarlStartsAboutTwiceAsManyTalks(bool pets, bool trains)
		{
			float times = TalksPerSecond(TalkOdds.JarlWeight, pets, trains) / TalksPerSecond(TalkOdds.Weight, pets, trains);
			Assert.InRange(times, 1.75f, 2.35f);
		}
	}
}
