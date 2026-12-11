using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the lines a merchant's party says at a city in place of the village's
	/// </summary>
	public class MerchantCitySpeechTests
	{
		/// <summary>
		/// Checks that every line only said at a village is one of the village's lines, so none is left out by mistake
		/// </summary>
		[Fact]
		public void VillageOnlyLinesAreTheVillages()
		{
			List<string> lines = new List<string>();
			lines.AddRange(MerchantSpeech.GuardAnswers);
			lines.AddRange(MerchantSpeech.VisitingAnswers);
			lines.AddRange(MerchantSpeech.VisitedAnswers);
			lines.AddRange(MerchantSpeech.MerchantFarewells);
			foreach (string[][] talks in new[] { MerchantSpeech.GuardTalks, MerchantSpeech.VillagerMerchantTalks })
			{
				foreach (string[] talk in talks)
				{
					lines.AddRange(talk);
				}
			}
			foreach (string line in MerchantSpeech.VillageOnly)
			{
				Assert.Contains(line, lines);
			}
		}

		/// <summary>
		/// Checks that a city's lines leave out the village's own and add the city's, and a village's are left as they are
		/// </summary>
		[Fact]
		public void CitiesSayTheirOwnLines()
		{
			string[] city = MerchantSpeech.ForCity(MerchantSpeech.GuardAnswers, MerchantSpeech.CityGuardAnswers, true);
			Assert.DoesNotContain("We'll be off by the afternoon. A trader waits for no one.", city);
			Assert.Contains(MerchantSpeech.CityGuardAnswers[0], city);
			Assert.Same(MerchantSpeech.GuardAnswers, MerchantSpeech.ForCity(MerchantSpeech.GuardAnswers, MerchantSpeech.CityGuardAnswers, false));
			string[][] talks = MerchantSpeech.ForCity(MerchantSpeech.VillagerMerchantTalks, MerchantSpeech.CityVillagerMerchantTalks, true);
			Assert.Equal(MerchantSpeech.VillagerMerchantTalks.Length - 1 + MerchantSpeech.CityVillagerMerchantTalks.Length, talks.Length);
		}

		/// <summary>
		/// Checks that every line only said by a party that came by the road is one of the party's lines, so none is left
		/// out by mistake
		/// </summary>
		[Fact]
		public void CartOnlyLinesAreTheParty()
		{
			List<string> lines = new List<string>();
			foreach (string[] said in new[] { MerchantSpeech.MerchantAnswers, MerchantSpeech.GuardAnswers, MerchantSpeech.CityMerchantAnswers, MerchantSpeech.CityGuardAnswers, MerchantSpeech.GuardFarewells, MerchantSpeech.CityMerchantFarewells })
			{
				lines.AddRange(said);
			}
			foreach (string[][] talks in new[] { MerchantSpeech.GuardTalks, MerchantSpeech.MerchantPartyTalks, MerchantSpeech.GuardPartyTalks, MerchantSpeech.VillagerGuardTalks, MerchantSpeech.VisitingTalks })
			{
				foreach (string[] talk in talks)
				{
					lines.AddRange(talk);
				}
			}
			foreach (string line in MerchantSpeech.CartOnly)
			{
				Assert.Contains(line, lines);
			}
		}

		/// <summary>
		/// Checks that a party that came through a portal leaves out its cart's lines and adds the portal's, and one that
		/// came by the road keeps them all
		/// </summary>
		[Fact]
		public void PortalPartiesSayNothingOfTheCart()
		{
			string[] portal = MerchantSpeech.ForPortal(MerchantSpeech.GuardAnswers, MerchantSpeech.PortalGuardAnswers, true);
			Assert.DoesNotContain("Keep your hands off the cart, friend. The crates are counted.", portal);
			Assert.Contains(MerchantSpeech.PortalGuardAnswers[0], portal);
			Assert.Same(MerchantSpeech.GuardAnswers, MerchantSpeech.ForPortal(MerchantSpeech.GuardAnswers, MerchantSpeech.PortalGuardAnswers, false));
			string[][] talks = MerchantSpeech.ForPortal(MerchantSpeech.GuardPartyTalks, null, true);
			Assert.Equal(MerchantSpeech.GuardPartyTalks.Length - 2, talks.Length);
			Assert.Empty(new List<string>(MerchantSpeech.ForPortal(MerchantSpeech.GuardFarewells, null, true)).FindAll((string line) => line.Contains("Cart")));
		}

		/// <summary>
		/// Checks that the Jarl's welcomes take turns with the merchant and fill in only what a merchant's lines can
		/// </summary>
		[Fact]
		public void JarlWelcomesTakeTurns()
		{
			Assert.NotEmpty(MerchantSpeech.JarlWelcomes);
			foreach (string[] talk in MerchantSpeech.JarlWelcomes)
			{
				Assert.True(talk.Length >= 2);
				foreach (string line in talk)
				{
					Assert.True(MerchantSpeech.Fits(line.Replace("{name}", ""), MerchantSpeech.Values("", "Hof", "Asa", "Bjorn", "Bjorn", "the Plains")));
				}
			}
		}
	}
}
