using System.Collections.Generic;
using System.Text.RegularExpressions;
using Kriona.Vikings;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the lines the Ashlands' Dvergr say in place of the Mistlands' - that every list a Mistlands Dvergr says has
	/// one, that they share no line, and that each holds only the tokens the list it stands in for is filled in with
	/// </summary>
	public class AshlandsDvergrSpeechTests
	{
		/// <summary>
		/// Lists every line and talk line, the traveler's sets' included but for what's said about it
		/// </summary>
		/// <param name="ashlands">Whether to list the Ashlands' Dvergr's or the Mistlands'</param>
		/// <returns>The lines</returns>
		private static List<string> EveryLine(bool ashlands)
		{
			List<string> lines = new List<string>();
			foreach (KeyValuePair<string[], string[]> pair in AshlandsDvergrSpeech.Lines)
			{
				lines.AddRange(ashlands ? pair.Value : pair.Key);
			}
			List<string[]> talks = new List<string[]>();
			foreach (KeyValuePair<string[][], string[][]> pair in AshlandsDvergrSpeech.Talks)
			{
				talks.AddRange(ashlands ? pair.Value : pair.Key);
			}
			foreach (bool city in new[] { false, true })
			{
				TravelerSpeech.LineSet set = DvergrTravelerSpeech.Lines(city, VikingGear.IndexOf(ashlands ? Heightmap.Biome.AshLands : Heightmap.Biome.Mistlands));
				lines.AddRange(set.DayAnswers);
				lines.AddRange(set.NightAnswers);
				lines.AddRange(set.FarewellLines);
				talks.AddRange(set.TravelerTalks);
				talks.AddRange(set.VillagerTalks);
			}
			foreach (string[] talk in talks)
			{
				lines.AddRange(talk);
			}
			return(lines);
		}

		/// <summary>
		/// Lists the tokens some lines hold
		/// </summary>
		/// <param name="lines">The lines</param>
		/// <returns>The tokens</returns>
		private static HashSet<string> TokensOf(IEnumerable<string> lines)
		{
			HashSet<string> tokens = new HashSet<string>();
			foreach (string line in lines)
			{
				foreach (Match token in Regex.Matches(line, "\\{[a-z0]+\\}"))
				{
					tokens.Add(token.Value);
				}
			}
			return(tokens);
		}

		/// <summary>
		/// Checks that no list is empty, and that none of the Ashlands' lines is one of the Mistlands'
		/// </summary>
		[Fact]
		public void NoLineIsShared()
		{
			Assert.All(AshlandsDvergrSpeech.Lines.Values, (string[] lines) => Assert.NotEmpty(lines));
			Assert.All(AshlandsDvergrSpeech.Talks.Values, (string[][] talks) => Assert.NotEmpty(talks));
			HashSet<string> mistlands = new HashSet<string>(EveryLine(false));
			foreach (string line in EveryLine(true))
			{
				Assert.False(mistlands.Contains(line), "Said by both: " + line);
			}
		}

		/// <summary>
		/// Checks that one of the Deep North's Dvergr picks from its own lists where there are any, and otherwise from the
		/// Ashlands', whose lists don't take the place of the same ones twice
		/// </summary>
		[Fact]
		public void TheDeepNorthFallsBackToTheAshlands()
		{
			int deepNorth = VikingGear.IndexOf(Heightmap.Biome.DeepNorth);
			foreach (KeyValuePair<string[], string[]> pair in AshlandsDvergrSpeech.Lines)
			{
				Assert.Same((DeepNorthDvergrSpeech.Lines.TryGetValue(pair.Key, out string[] own) ? own : pair.Value), AshlandsDvergrSpeech.For(pair.Key, deepNorth));
			}
			foreach (KeyValuePair<string[][], string[][]> pair in AshlandsDvergrSpeech.Talks)
			{
				Assert.Same((DeepNorthDvergrSpeech.Talks.TryGetValue(pair.Key, out string[][] own) ? own : pair.Value), AshlandsDvergrSpeech.For(pair.Key, deepNorth));
			}
			Assert.Same(EnvoySpeech.VikingFarewells, AshlandsDvergrSpeech.For(EnvoySpeech.VikingFarewells, deepNorth));
		}

		/// <summary>
		/// Checks that one of the Ashlands' Dvergr picks from its own lists, one of the Mistlands' from theirs, and that a
		/// list that isn't the game's Dvergr's is left as it is
		/// </summary>
		[Fact]
		public void OnlyTheAshlandsDvergrSayThem()
		{
			Assert.Same(AshlandsDvergrSpeech.EnvoyAnswers, AshlandsDvergrSpeech.For(EnvoySpeech.DvergrAnswers, true));
			Assert.Same(EnvoySpeech.DvergrAnswers, AshlandsDvergrSpeech.For(EnvoySpeech.DvergrAnswers, false));
			Assert.Same(EnvoySpeech.VikingFarewells, AshlandsDvergrSpeech.For(EnvoySpeech.VikingFarewells, true));
			Assert.Same(AshlandsDvergrSpeech.EnvoyTalks, AshlandsDvergrSpeech.For(EnvoySpeech.DvergrTalks, true));
			Assert.Same(EnvoySpeech.DvergrTalks, AshlandsDvergrSpeech.For(EnvoySpeech.DvergrTalks, false));
			Assert.Same(EnvoySpeech.VikingGiftTalks, AshlandsDvergrSpeech.For(EnvoySpeech.VikingGiftTalks, true));
			int ashlands = VikingGear.IndexOf(Heightmap.Biome.AshLands);
			int mistlands = VikingGear.IndexOf(Heightmap.Biome.Mistlands);
			Assert.Same(AshlandsDvergrSpeech.EnvoyAnswers, AshlandsDvergrSpeech.For(EnvoySpeech.DvergrAnswers, ashlands));
			Assert.Same(EnvoySpeech.DvergrAnswers, AshlandsDvergrSpeech.For(EnvoySpeech.DvergrAnswers, mistlands));
			Assert.Same(AshlandsDvergrSpeech.EnvoyTalks, AshlandsDvergrSpeech.For(EnvoySpeech.DvergrTalks, ashlands));
			Assert.Same(EnvoySpeech.DvergrTalks, AshlandsDvergrSpeech.For(EnvoySpeech.DvergrTalks, mistlands));
			Assert.True(DvergrNames.IsAshlandsPrefab(AshlandsMage.RoguePrefab));
			Assert.True(DvergrNames.IsAshlandsPrefab(AshlandsMage.PrefabName));
			Assert.All(new[] { "Dverger", PCDvergrMage.FireMage, PCDvergrMage.IceMage, PCDvergrMage.SupportMage }, (string prefab) => Assert.False(DvergrNames.IsAshlandsPrefab(prefab)));
		}

		/// <summary>
		/// Checks that the lines hold only tokens filled in where they're said - in lists said to no one, no player's or
		/// villager's name, in a deal none at all, and the Jarl's only in the Ambassador's
		/// </summary>
		[Fact]
		public void LinesHoldOnlyTokensFilledIn()
		{
			HashSet<string> envoy = new HashSet<string> { "{village}", "{player}", "{other}", "{name}", "{jarl}", "{self}" };
			HashSet<string> traveler = new HashSet<string> { "{from}", "{to}", "{fromfolk}", "{tofolk}", "{home}", "{traveler}", "{village}", "{player}", "{name}" };
			HashSet<string> party = new HashSet<string> { "{trader}", "{guard}", "{partner}", "{home}", "{village}", "{player}", "{name}" };
			HashSet<string[]> travelers = new HashSet<string[]> { DvergrTravelerSpeech.TradeLines, DvergrTravelerSpeech.IdleTalk, DvergrTravelerSpeech.CityIdleTalk, DvergrTravelerSpeech.Greets };
			HashSet<string[]> parties = new HashSet<string[]> { DvergrMerchantSpeech.MerchantAnswers, DvergrMerchantSpeech.HaldorAnswers, DvergrMerchantSpeech.HildirAnswers, DvergrMerchantSpeech.MerchantDangerAnswers, DvergrMerchantSpeech.GuardAnswers, DvergrMerchantSpeech.LowFoodMerchantAnswers, DvergrMerchantSpeech.LowFoodGuardAnswers, DvergrMerchantSpeech.FoodGift, DvergrMerchantSpeech.FestivalGift, DvergrMerchantSpeech.FestivalStockedAnswers, DvergrMerchantSpeech.FestivalLowAnswers, DvergrMerchantSpeech.MerchantFarewells, DvergrMerchantSpeech.GuardFarewells, DvergrMerchantSpeech.MerchantMourning, DvergrMerchantSpeech.GuardMourning, DvergrMerchantSpeech.FellowGuardMourning, DvergrMerchantSpeech.MerchantIdleTalk, DvergrMerchantSpeech.GuardIdleTalk, DvergrMerchantSpeech.MerchantGreets, DvergrMerchantSpeech.GuardGreets };
			HashSet<string[]> shielded = new HashSet<string[]> { ShieldSpeech.DvergrThanks, ShieldSpeech.Thanks };
			foreach (KeyValuePair<string[], string[]> pair in AshlandsDvergrSpeech.Lines)
			{
				HashSet<string> known = (travelers.Contains(pair.Key) ? traveler : (parties.Contains(pair.Key) ? party : envoy));
				if (shielded.Contains(pair.Key))
				{
					known = new HashSet<string> { "{0}" };
				}
				Assert.Subset(known, TokensOf(pair.Value));
			}
			HashSet<string[][]> parting = new HashSet<string[][]> { MerchantSpeech.JarlWelcomes, DvergrMerchantSpeech.MerchantTalks, DvergrMerchantSpeech.GuardTalks, DvergrMerchantSpeech.MerchantPartyTalks, DvergrMerchantSpeech.GuardPartyTalks, DvergrMerchantSpeech.FellowGuardTalks, DvergrMerchantSpeech.VillagerMerchantTalks, DvergrMerchantSpeech.VillagerGuardTalks };
			foreach (KeyValuePair<string[][], string[][]> pair in AshlandsDvergrSpeech.Talks)
			{
				HashSet<string> known = (parting.Contains(pair.Key) ? party : ((pair.Key == DvergrTravelerSpeech.JarlWelcomes) ? traveler : envoy));
				foreach (string[] talk in pair.Value)
				{
					HashSet<string> tokens = TokensOf(talk);
					Assert.Subset(known, tokens);
					Assert.DoesNotContain("{player}", tokens);
				}
			}
			foreach (bool city in new[] { false, true })
			{
				TravelerSpeech.LineSet set = DvergrTravelerSpeech.Lines(city, VikingGear.IndexOf(Heightmap.Biome.AshLands));
				foreach (string[] lines in new[] { set.DayAnswers, set.NightAnswers, set.FarewellLines })
				{
					Assert.Subset(traveler, TokensOf(lines));
				}
				foreach (string[] talk in new List<string[]>(set.TravelerTalks).ToArray())
				{
					Assert.Subset(traveler, TokensOf(talk));
				}
				foreach (string[] talk in set.VillagerTalks)
				{
					Assert.Subset(traveler, TokensOf(talk));
				}
			}
			foreach (string[][] deal in new[] { AshlandsDvergrSpeech.DealBoth, AshlandsDvergrSpeech.DealBought, AshlandsDvergrSpeech.DealSold, AshlandsDvergrSpeech.DealNone, AshlandsDvergrSpeech.DealGiftBought, AshlandsDvergrSpeech.DealGift })
			{
				Assert.All(deal, (string[] talk) => Assert.Empty(TokensOf(talk)));
			}
			foreach (string[] idle in new[] { AshlandsDvergrSpeech.AboutVikings, AshlandsDvergrSpeech.EnvoyIdleTalk, AshlandsDvergrSpeech.EnvoyGreets, AshlandsDvergrSpeech.EnvoyGoodbyes, AshlandsDvergrSpeech.AmbassadorIdleTalk, AshlandsDvergrSpeech.AmbassadorGreets, AshlandsDvergrSpeech.AmbassadorGoodbyes, AshlandsDvergrSpeech.TravelerIdleTalk, AshlandsDvergrSpeech.TravelerCityIdleTalk, AshlandsDvergrSpeech.TravelerGreets, AshlandsDvergrSpeech.TraderIdleTalk, AshlandsDvergrSpeech.GuardIdleTalk, AshlandsDvergrSpeech.TraderGreets, AshlandsDvergrSpeech.GuardGreets })
			{
				HashSet<string> tokens = TokensOf(idle);
				Assert.DoesNotContain("{player}", tokens);
				Assert.DoesNotContain("{name}", tokens);
			}
			foreach (string[] rogues in new[] { AshlandsDvergrSpeech.EnvoyAnswers, AshlandsDvergrSpeech.EnvoyLowFoodAnswers, AshlandsDvergrSpeech.EnvoyIdleTalk, AshlandsDvergrSpeech.EnvoyFarewells, AshlandsDvergrSpeech.GateCalls })
			{
				Assert.DoesNotContain("{jarl}", TokensOf(rogues));
			}
		}

		/// <summary>
		/// Checks that every talk takes two to four turns, and that those of the party with each other name no one, since
		/// one Dvergr goes by no name to another
		/// </summary>
		[Fact]
		public void TalksTakeTurns()
		{
			foreach (string[][] talks in AshlandsDvergrSpeech.Talks.Values)
			{
				Assert.All(talks, (string[] talk) => Assert.InRange(talk.Length, 2, 4));
			}
			foreach (string[][] talks in new[] { AshlandsDvergrSpeech.TraderPartyTalks, AshlandsDvergrSpeech.GuardPartyTalks, AshlandsDvergrSpeech.FellowGuardTalks })
			{
				Assert.All(talks, (string[] talk) => Assert.DoesNotContain("{name}", TokensOf(talk)));
			}
		}

		/// <summary>
		/// Checks that every line keeps to the plain hyphen, apostrophe and three dots, never calls anyone little, and never
		/// says a biome's mark, which are the Mistlands' lists' alone
		/// </summary>
		[Fact]
		public void LinesAreWellFormed()
		{
			foreach (string line in EveryLine(true))
			{
				Assert.DoesNotMatch("[\u2013\u2014\u2026\u2019]", line);
				Assert.DoesNotMatch("(?i)\\b(little|PC|row|rowing|oars?)\\b", line);
				Assert.DoesNotContain("{ashlands}", line);
				Assert.DoesNotContain("{mistlands}", line);
			}
		}

		/// <summary>
		/// Checks that every line about the cart is one of theirs, and that a party that came through a portal leaves them
		/// out and still has something to say from every list
		/// </summary>
		[Fact]
		public void CartLinesAreLeftOutByPortal()
		{
			HashSet<string> every = new HashSet<string>(EveryLine(true));
			Assert.All(AshlandsDvergrSpeech.CartOnly, (string line) => Assert.True(every.Contains(line), "Not one of the lines: " + line));
			foreach (string[] lines in AshlandsDvergrSpeech.Lines.Values)
			{
				string[] kept = DvergrMerchantSpeech.Keep(lines, true);
				Assert.NotEmpty(kept);
				Assert.DoesNotContain(kept, (string line) => AshlandsDvergrSpeech.CartOnly.Contains(line) || line.Contains("cart"));
			}
			foreach (string[][] talks in AshlandsDvergrSpeech.Talks.Values)
			{
				string[][] kept = DvergrMerchantSpeech.Keep(talks, true);
				Assert.NotEmpty(kept);
				Assert.All(kept, (string[] talk) => Assert.DoesNotContain(talk, (string line) => line.Contains("cart")));
			}
		}
	}
}
