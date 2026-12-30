using System.Collections.Generic;
using System.Text.RegularExpressions;
using Kriona.Vikings;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the wandering traders who are Dvergr - which of a party are Dvergr by its biome, the names of Dvergr women,
	/// and what they say
	/// </summary>
	public class DvergrTraderTests
	{
		/// <summary>
		/// The tokens a party's lines can hold - a merchant's party's, and "{name}" in talks, which EnvoySpeech.Address
		/// fills in
		/// </summary>
		private static readonly HashSet<string> KnownTokens = new HashSet<string> { "{trader}", "{guard}", "{partner}", "{home}", "{village}", "{player}", "{name}" };

		/// <summary>
		/// Gets a biome's index in VikingGear's tables
		/// </summary>
		/// <param name="biome">The biome</param>
		/// <returns>Its index</returns>
		private static int Index(Heightmap.Biome biome)
		{
			return(VikingGear.IndexOf(biome));
		}

		/// <summary>
		/// Checks that a party from the Meadows to the Plains is all Dvergr or none, by one roll at DvergrPartyChance
		/// </summary>
		[Fact]
		public void AnEasyBiomesPartyIsAllDvergrOrNone()
		{
			foreach (Heightmap.Biome biome in new[] { Heightmap.Biome.Meadows, Heightmap.Biome.BlackForest, Heightmap.Biome.Swamp, Heightmap.Biome.Mountain, Heightmap.Biome.Plains })
			{
				Merchant.DvergrParty dvergr = Merchant.PickDvergr(Index(biome), Merchant.DvergrPartyChance - 0.01f, 0.9f, 0.9f);
				Assert.True(dvergr.Merchant && System.Array.TrueForAll(dvergr.Guards, (bool guard) => guard), biome + " should be all Dvergr");
				Merchant.DvergrParty vikings = Merchant.PickDvergr(Index(biome), Merchant.DvergrPartyChance + 0.01f, 0f, 0f);
				Assert.False(vikings.Merchant || System.Array.Exists(vikings.Guards, (bool guard) => guard), biome + " should be none");
			}
		}

		/// <summary>
		/// Checks that each of a party from the Mistlands, the Ashlands or the Deep North is Dvergr by its own roll, whatever
		/// the party's
		/// </summary>
		[Fact]
		public void EachOfADvergrHomesPartyRollsOnItsOwn()
		{
			foreach (Heightmap.Biome biome in new[] { Heightmap.Biome.Mistlands, Heightmap.Biome.AshLands, Heightmap.Biome.DeepNorth })
			{
				float dvergr = Merchant.DvergrEachChance - 0.01f;
				float viking = Merchant.DvergrEachChance + 0.01f;
				Merchant.DvergrParty trader = Merchant.PickDvergr(Index(biome), 0.99f, dvergr, viking, viking, viking, viking);
				Assert.True(trader.Merchant);
				Assert.Equal(new[] { false, false, false, false }, trader.Guards);
				Merchant.DvergrParty guards = Merchant.PickDvergr(Index(biome), 0f, viking, dvergr, viking, dvergr, viking);
				Assert.False(guards.Merchant);
				Assert.Equal(new[] { true, false, true, false }, guards.Guards);
			}
		}

		/// <summary>
		/// Checks that a party of no biome is never Dvergr
		/// </summary>
		[Fact]
		public void APartyOfNoBiomeIsNeverDvergr()
		{
			Merchant.DvergrParty party = Merchant.PickDvergr(-1, 0f, 0f, 0f);
			Assert.False(party.Merchant || System.Array.Exists(party.Guards, (bool guard) => guard));
		}

		/// <summary>
		/// Checks that the women's names of the Dvergr are each listed once, aren't the men's or a viking's, and carry no
		/// markup
		/// </summary>
		[Fact]
		public void TheWomensNamesAreTheirOwn()
		{
			HashSet<string> taken = new HashSet<string>(DvergrNames.Names);
			taken.UnionWith(VikingNames.MaleNames);
			taken.UnionWith(VikingNames.FemaleNames);
			HashSet<string> seen = new HashSet<string>();
			foreach (string name in DvergrNames.WomenNames)
			{
				Assert.True(seen.Add(name), "Listed twice: " + name);
				Assert.DoesNotContain(name, taken);
				Assert.Equal(name.Trim(), name);
				Assert.DoesNotContain("<", name);
				Assert.True(char.IsUpper(name[0]), "Starts lowercase: " + name);
			}
		}

		/// <summary>
		/// Lists every line and talk line a Dvergr of a trader's party says
		/// </summary>
		/// <returns>The lines</returns>
		private static List<string> EveryLine()
		{
			List<string> lines = new List<string>();
			foreach (string[] set in new[] { DvergrMerchantSpeech.MerchantAnswers, DvergrMerchantSpeech.HaldorAnswers, DvergrMerchantSpeech.HildirAnswers, DvergrMerchantSpeech.MerchantDangerAnswers, DvergrMerchantSpeech.GuardAnswers, DvergrMerchantSpeech.LowFoodMerchantAnswers, DvergrMerchantSpeech.LowFoodGuardAnswers, DvergrMerchantSpeech.FoodGift, DvergrMerchantSpeech.FestivalGift, DvergrMerchantSpeech.FestivalStockedAnswers, DvergrMerchantSpeech.FestivalLowAnswers, DvergrMerchantSpeech.MerchantFarewells, DvergrMerchantSpeech.GuardFarewells, DvergrMerchantSpeech.MerchantMourning, DvergrMerchantSpeech.GuardMourning, DvergrMerchantSpeech.FellowGuardMourning, DvergrMerchantSpeech.MerchantIdleTalk, DvergrMerchantSpeech.GuardIdleTalk, DvergrMerchantSpeech.MerchantGreets, DvergrMerchantSpeech.GuardGreets })
			{
				lines.AddRange(set);
			}
			foreach (string[] talk in EveryTalk())
			{
				lines.AddRange(talk);
			}
			return(lines);
		}

		/// <summary>
		/// Lists every talk a Dvergr of a trader's party has
		/// </summary>
		/// <returns>The talks</returns>
		private static List<string[]> EveryTalk()
		{
			List<string[]> talks = new List<string[]>();
			foreach (string[][] group in new[] { DvergrMerchantSpeech.MerchantTalks, DvergrMerchantSpeech.GuardTalks, DvergrMerchantSpeech.MerchantPartyTalks, DvergrMerchantSpeech.GuardPartyTalks, DvergrMerchantSpeech.FellowGuardTalks, DvergrMerchantSpeech.VillagerMerchantTalks, DvergrMerchantSpeech.VillagerGuardTalks })
			{
				talks.AddRange(group);
			}
			return(talks);
		}

		/// <summary>
		/// Checks that every line holds only tokens that are filled in, the idle lines and greetings none that name the one
		/// spoken to
		/// </summary>
		[Fact]
		public void LinesHoldOnlyKnownTokens()
		{
			foreach (string line in EveryLine())
			{
				foreach (Match token in Regex.Matches(line, "\\{[a-z]+\\}"))
				{
					Assert.True(KnownTokens.Contains(token.Value), "Unknown token " + token.Value + " in: " + line);
				}
			}
			foreach (string[] set in new[] { DvergrMerchantSpeech.MerchantIdleTalk, DvergrMerchantSpeech.GuardIdleTalk, DvergrMerchantSpeech.MerchantGreets, DvergrMerchantSpeech.GuardGreets })
			{
				foreach (string line in set)
				{
					Assert.DoesNotContain("{player}", line);
					Assert.DoesNotContain("{name}", line);
				}
			}
		}

		/// <summary>
		/// Checks that what the trader says giving a city its food names no player, since it says it to no one in
		/// particular, and that no line about a city's food or festival is about the cart, which a party that came through
		/// a portal doesn't have
		/// </summary>
		[Fact]
		public void CityLinesFitAnyParty()
		{
			foreach (string[] set in new[] { DvergrMerchantSpeech.FoodGift, DvergrMerchantSpeech.FestivalGift })
			{
				foreach (string line in set)
				{
					Assert.DoesNotContain("{player}", line);
				}
			}
			foreach (string[] set in new[] { DvergrMerchantSpeech.LowFoodMerchantAnswers, DvergrMerchantSpeech.LowFoodGuardAnswers, DvergrMerchantSpeech.FoodGift, DvergrMerchantSpeech.FestivalGift, DvergrMerchantSpeech.FestivalStockedAnswers, DvergrMerchantSpeech.FestivalLowAnswers })
			{
				Assert.NotEmpty(set);
				Assert.DoesNotContain(set, (string line) => line.Contains("cart"));
			}
		}

		/// <summary>
		/// Checks that every talk has two or three lines, and the party's talks with each other none naming the one spoken
		/// to, which goes by no name to another of the Dvergr
		/// </summary>
		[Fact]
		public void TalksTakeTwoOrThreeTurns()
		{
			foreach (string[] talk in EveryTalk())
			{
				Assert.InRange(talk.Length, 2, 3);
			}
			foreach (string[][] group in new[] { DvergrMerchantSpeech.MerchantPartyTalks, DvergrMerchantSpeech.GuardPartyTalks, DvergrMerchantSpeech.FellowGuardTalks })
			{
				foreach (string[] talk in group)
				{
					Assert.DoesNotContain(talk, (string line) => line.Contains("{name}"));
				}
			}
		}

		/// <summary>
		/// Checks that every line kept from a party that came through a city's portal hub is one of its lines, and that
		/// each is about the cart or the road, so something is left out
		/// </summary>
		[Fact]
		public void CartOnlyLinesAreTheirsAndLeftOutByPortal()
		{
			HashSet<string> every = new HashSet<string>(EveryLine());
			foreach (string line in DvergrMerchantSpeech.CartOnly)
			{
				Assert.True(every.Contains(line), "Not one of the lines: " + line);
			}
			string[] kept = DvergrMerchantSpeech.Keep(DvergrMerchantSpeech.GuardAnswers, true);
			Assert.True(kept.Length < DvergrMerchantSpeech.GuardAnswers.Length);
			Assert.DoesNotContain(kept, (string line) => DvergrMerchantSpeech.CartOnly.Contains(line));
			Assert.Same(DvergrMerchantSpeech.GuardAnswers, DvergrMerchantSpeech.Keep(DvergrMerchantSpeech.GuardAnswers, false));
			string[][] talks = DvergrMerchantSpeech.Keep(DvergrMerchantSpeech.GuardTalks, true);
			Assert.True(talks.Length < DvergrMerchantSpeech.GuardTalks.Length);
			foreach (string[][] group in new[] { DvergrMerchantSpeech.MerchantTalks, DvergrMerchantSpeech.GuardTalks, DvergrMerchantSpeech.MerchantPartyTalks, DvergrMerchantSpeech.GuardPartyTalks, DvergrMerchantSpeech.VillagerMerchantTalks, DvergrMerchantSpeech.VillagerGuardTalks })
			{
				Assert.NotEmpty(DvergrMerchantSpeech.Keep(group, true));
			}
		}

		/// <summary>
		/// Checks that a trader answers with the lines about its likeness only to the one it looks like
		/// </summary>
		[Fact]
		public void TheTraderHearsAboutItsOwnLikeness()
		{
			int mistlands = Index(Heightmap.Biome.Mistlands);
			string[] haldor = DvergrMerchantSpeech.MerchantAnswersFor(PCDvergr.Haldor, false, mistlands);
			string[] hildir = DvergrMerchantSpeech.MerchantAnswersFor(PCDvergr.Hildir, false, mistlands);
			Assert.Contains(DvergrMerchantSpeech.HaldorAnswers[0], haldor);
			Assert.DoesNotContain(DvergrMerchantSpeech.HildirAnswers[0], haldor);
			Assert.Contains(DvergrMerchantSpeech.HildirAnswers[0], hildir);
			Assert.DoesNotContain(DvergrMerchantSpeech.HaldorAnswers[0], hildir);
			Assert.Equal(DvergrMerchantSpeech.MerchantAnswers.Length, DvergrMerchantSpeech.MerchantAnswersFor(PCDvergr.Man, false, mistlands).Length);
			string[] ashlands = DvergrMerchantSpeech.MerchantAnswersFor(PCDvergr.Haldor, false, Index(Heightmap.Biome.AshLands));
			Assert.Equal(AshlandsDvergrSpeech.TraderAnswers.Length + AshlandsDvergrSpeech.HaldorAnswers.Length, ashlands.Length);
			Assert.DoesNotContain(ashlands, (string line) => System.Array.IndexOf(haldor, line) >= 0);
			List<string> north = new List<string>(DeepNorthDvergrSpeech.TraderAnswers);
			north.AddRange(DeepNorthDvergrSpeech.HildirAnswers);
			Assert.Equal(north, DvergrMerchantSpeech.MerchantAnswersFor(PCDvergr.Hildir, false, Index(Heightmap.Biome.DeepNorth)));
		}

		/// <summary>
		/// Checks that a trader or guard from the Deep North has its own lines and talks for everything a party says
		/// </summary>
		[Fact]
		public void TheDeepNorthsPartyHasItsOwnLines()
		{
			foreach (string[] set in new[] { DvergrMerchantSpeech.MerchantAnswers, DvergrMerchantSpeech.HaldorAnswers, DvergrMerchantSpeech.HildirAnswers, DvergrMerchantSpeech.MerchantDangerAnswers, DvergrMerchantSpeech.GuardAnswers, DvergrMerchantSpeech.LowFoodMerchantAnswers, DvergrMerchantSpeech.LowFoodGuardAnswers, DvergrMerchantSpeech.FoodGift, DvergrMerchantSpeech.FestivalGift, DvergrMerchantSpeech.FestivalStockedAnswers, DvergrMerchantSpeech.FestivalLowAnswers, DvergrMerchantSpeech.MerchantFarewells, DvergrMerchantSpeech.GuardFarewells, DvergrMerchantSpeech.MerchantMourning, DvergrMerchantSpeech.GuardMourning, DvergrMerchantSpeech.FellowGuardMourning, DvergrMerchantSpeech.MerchantIdleTalk, DvergrMerchantSpeech.GuardIdleTalk, DvergrMerchantSpeech.MerchantGreets, DvergrMerchantSpeech.GuardGreets })
			{
				Assert.True(DeepNorthDvergrSpeech.Lines.ContainsKey(set), "No Deep North lines for: " + set[0]);
			}
			foreach (string[][] group in new[] { MerchantSpeech.JarlWelcomes, DvergrMerchantSpeech.MerchantTalks, DvergrMerchantSpeech.GuardTalks, DvergrMerchantSpeech.MerchantPartyTalks, DvergrMerchantSpeech.GuardPartyTalks, DvergrMerchantSpeech.FellowGuardTalks, DvergrMerchantSpeech.VillagerMerchantTalks, DvergrMerchantSpeech.VillagerGuardTalks })
			{
				Assert.True(DeepNorthDvergrSpeech.Talks.ContainsKey(group), "No Deep North talks for: " + group[0][0]);
			}
		}
	}
}
