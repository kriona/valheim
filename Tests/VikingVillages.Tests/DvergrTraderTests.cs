using System.Collections.Generic;
using System.Text.RegularExpressions;
using Kriona.Vikings;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the wandering traders who are the game's Dvergr - which of a party are Dvergr by its biome, their prefabs and
	/// models, the bones a model follows a Dvergr's walk by, the names of a trader wearing Hildir's model, and what they say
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
		/// Checks that a party from the Meadows to the Plains is both Dvergr or neither, by one roll at DvergrPartyChance
		/// </summary>
		[Fact]
		public void AnEasyBiomesPartyIsBothDvergrOrNeither()
		{
			foreach (Heightmap.Biome biome in new[] { Heightmap.Biome.Meadows, Heightmap.Biome.BlackForest, Heightmap.Biome.Swamp, Heightmap.Biome.Mountain, Heightmap.Biome.Plains })
			{
				Merchant.DvergrParty dvergr = Merchant.PickDvergr(Index(biome), Merchant.DvergrPartyChance - 0.01f, 0.9f, 0.9f);
				Assert.True(dvergr.Merchant && dvergr.Guard, biome + " should be both Dvergr");
				Merchant.DvergrParty vikings = Merchant.PickDvergr(Index(biome), Merchant.DvergrPartyChance + 0.01f, 0f, 0f);
				Assert.False(vikings.Merchant || vikings.Guard, biome + " should be neither");
			}
		}

		/// <summary>
		/// Checks that each of a party from the Mistlands or the Ashlands is Dvergr by its own roll, whatever the party's
		/// </summary>
		[Fact]
		public void EachOfADvergrHomesPartyRollsOnItsOwn()
		{
			foreach (Heightmap.Biome biome in new[] { Heightmap.Biome.Mistlands, Heightmap.Biome.AshLands })
			{
				Merchant.DvergrParty trader = Merchant.PickDvergr(Index(biome), 0.99f, Merchant.DvergrEachChance - 0.01f, Merchant.DvergrEachChance + 0.01f);
				Assert.True(trader.Merchant);
				Assert.False(trader.Guard);
				Merchant.DvergrParty guard = Merchant.PickDvergr(Index(biome), 0f, Merchant.DvergrEachChance + 0.01f, Merchant.DvergrEachChance - 0.01f);
				Assert.False(guard.Merchant);
				Assert.True(guard.Guard);
			}
		}

		/// <summary>
		/// Checks that a party from the Deep North, or of no biome, is never Dvergr
		/// </summary>
		[Fact]
		public void TheDeepNorthSendsNoDvergr()
		{
			foreach (int origin in new[] { Index(Heightmap.Biome.DeepNorth), -1 })
			{
				Merchant.DvergrParty party = Merchant.PickDvergr(origin, 0f, 0f, 0f);
				Assert.False(party.Merchant || party.Guard);
			}
		}

		/// <summary>
		/// Checks that a Dvergr guard comes as one of its biome's Dvergr, the Mistlands' for an easier biome, and a Dvergr
		/// trader as its biome's rogue
		/// </summary>
		[Fact]
		public void DvergrComeAsTheirBiomesKind()
		{
			int ashlands = Index(Heightmap.Biome.AshLands);
			Assert.Equal(Envoy.AshlandsRoguePrefab, Merchant.DvergrGuardPrefab(ashlands, 0f, 0f));
			Assert.Equal(Envoy.AshlandsRoguePrefab, Merchant.DvergrMerchantPrefab(ashlands));
			foreach (Heightmap.Biome biome in new[] { Heightmap.Biome.Meadows, Heightmap.Biome.Plains, Heightmap.Biome.Mistlands })
			{
				Assert.Equal(Index(Heightmap.Biome.Mistlands), Merchant.DvergrHomeOf(Index(biome)));
				Assert.Equal(Envoy.RoguePrefab, Merchant.DvergrGuardPrefab(Index(biome), 0.99f, 0f));
				Assert.Contains(Merchant.DvergrGuardPrefab(Index(biome), 0f, 0f), Envoy.MagePrefabs);
				Assert.Equal(Envoy.RoguePrefab, Merchant.DvergrMerchantPrefab(Index(biome)));
			}
			Assert.Equal(ashlands, Merchant.DvergrHomeOf(ashlands));
		}

		/// <summary>
		/// Checks that a Dvergr trader wears Haldor's model or Hildir's, each as likely
		/// </summary>
		[Fact]
		public void TheTraderWearsHaldorOrHildir()
		{
			Assert.Equal(Merchant.HaldorModel, Merchant.PickModel(0f));
			Assert.Equal(Merchant.HaldorModel, Merchant.PickModel(0.49f));
			Assert.Equal(Merchant.HildirModel, Merchant.PickModel(0.5f));
			Assert.Equal(Merchant.HildirModel, Merchant.PickModel(0.99f));
		}

		/// <summary>
		/// Checks that Hildir's model follows every Dvergr bone by its own name, and Haldor's every one but the neck, which
		/// it doesn't have, by its own skeleton's names, each listed once
		/// </summary>
		[Fact]
		public void TheModelsBonesFollowTheDvergrs()
		{
			List<KeyValuePair<string, string>> hildir = DvergrTraderBones.Pairs(Merchant.HildirModel);
			Assert.Equal(DvergrTraderBones.DvergrBones.Length, hildir.Count);
			foreach (KeyValuePair<string, string> pair in hildir)
			{
				Assert.Equal(pair.Key, pair.Value);
			}
			List<KeyValuePair<string, string>> haldor = DvergrTraderBones.Pairs(Merchant.HaldorModel);
			Assert.Equal(DvergrTraderBones.DvergrBones.Length - 1, haldor.Count);
			Assert.DoesNotContain(haldor, (KeyValuePair<string, string> pair) => pair.Key == "neck");
			HashSet<string> seen = new HashSet<string>();
			foreach (KeyValuePair<string, string> pair in haldor)
			{
				Assert.False(string.IsNullOrEmpty(pair.Value));
				Assert.True(seen.Add(pair.Value), "Followed twice: " + pair.Value);
			}
			Assert.Equal(DvergrTraderBones.HipBone, haldor[0].Key);
			Assert.Empty(DvergrTraderBones.Pairs(Merchant.NoModel));
		}

		/// <summary>
		/// Checks that each of a model's prefabs and visual children is named, and none for no model
		/// </summary>
		[Fact]
		public void EachModelHasItsPrefab()
		{
			Assert.Equal("Haldor", DvergrTraderBones.PrefabOf(Merchant.HaldorModel, out string haldor));
			Assert.Equal("HaldorTheTrader", haldor);
			Assert.Equal("Hildir", DvergrTraderBones.PrefabOf(Merchant.HildirModel, out string hildir));
			Assert.Equal("Hildir", hildir);
			Assert.Null(DvergrTraderBones.PrefabOf(Merchant.NoModel, out string _));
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
			foreach (string[] set in new[] { DvergrMerchantSpeech.MerchantAnswers, DvergrMerchantSpeech.HaldorAnswers, DvergrMerchantSpeech.HildirAnswers, DvergrMerchantSpeech.MerchantDangerAnswers, DvergrMerchantSpeech.GuardAnswers, DvergrMerchantSpeech.LowFoodMerchantAnswers, DvergrMerchantSpeech.LowFoodGuardAnswers, DvergrMerchantSpeech.FoodGift, DvergrMerchantSpeech.FestivalGift, DvergrMerchantSpeech.FestivalStockedAnswers, DvergrMerchantSpeech.FestivalLowAnswers, DvergrMerchantSpeech.MerchantFarewells, DvergrMerchantSpeech.GuardFarewells, DvergrMerchantSpeech.MerchantMourning, DvergrMerchantSpeech.GuardMourning, DvergrMerchantSpeech.MerchantIdleTalk, DvergrMerchantSpeech.GuardIdleTalk, DvergrMerchantSpeech.MerchantGreets, DvergrMerchantSpeech.GuardGreets, DvergrMerchantSpeech.Goodbyes })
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
			foreach (string[][] group in new[] { DvergrMerchantSpeech.MerchantTalks, DvergrMerchantSpeech.GuardTalks, DvergrMerchantSpeech.MerchantPartyTalks, DvergrMerchantSpeech.GuardPartyTalks, DvergrMerchantSpeech.VillagerMerchantTalks, DvergrMerchantSpeech.VillagerGuardTalks })
			{
				talks.AddRange(group);
			}
			return(talks);
		}

		/// <summary>
		/// Checks that every line holds only tokens that are filled in, the idle lines, greetings and goodbyes none that
		/// name the one spoken to, since the game says them to whoever is near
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
			foreach (string[] set in new[] { DvergrMerchantSpeech.MerchantIdleTalk, DvergrMerchantSpeech.GuardIdleTalk, DvergrMerchantSpeech.MerchantGreets, DvergrMerchantSpeech.GuardGreets, DvergrMerchantSpeech.Goodbyes })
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
			foreach (string[][] group in new[] { DvergrMerchantSpeech.MerchantPartyTalks, DvergrMerchantSpeech.GuardPartyTalks })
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
		/// Checks that a trader wearing a model answers with the lines about its likeness only to that model
		/// </summary>
		[Fact]
		public void TheTraderHearsAboutItsOwnLikeness()
		{
			string[] haldor = DvergrMerchantSpeech.MerchantAnswersFor(Merchant.HaldorModel, false, false);
			string[] hildir = DvergrMerchantSpeech.MerchantAnswersFor(Merchant.HildirModel, false, false);
			Assert.Contains(DvergrMerchantSpeech.HaldorAnswers[0], haldor);
			Assert.DoesNotContain(DvergrMerchantSpeech.HildirAnswers[0], haldor);
			Assert.Contains(DvergrMerchantSpeech.HildirAnswers[0], hildir);
			Assert.DoesNotContain(DvergrMerchantSpeech.HaldorAnswers[0], hildir);
			Assert.Equal(DvergrMerchantSpeech.MerchantAnswers.Length, DvergrMerchantSpeech.MerchantAnswersFor(Merchant.NoModel, false, false).Length);
			string[] ashlands = DvergrMerchantSpeech.MerchantAnswersFor(Merchant.HaldorModel, false, true);
			Assert.Equal(AshlandsDvergrSpeech.TraderAnswers.Length + AshlandsDvergrSpeech.HaldorAnswers.Length, ashlands.Length);
			Assert.DoesNotContain(ashlands, (string line) => System.Array.IndexOf(haldor, line) >= 0);
		}

		/// <summary>
		/// Checks that the model starts following the Dvergr's walk only once it's well under way, and stops only once it
		/// has stayed slow for a while, so a shuffle or a jittery speed doesn't flick it between poses
		/// </summary>
		[Fact]
		public void TheModelWalksOnlyWhileTheDvergrReallyWalks()
		{
			Assert.False(DvergrTraderPace.Moving(false, 0.4f, 0f));
			Assert.True(DvergrTraderPace.Moving(false, 1.5f, 0f));
			Assert.True(DvergrTraderPace.Moving(true, 0.4f, 0f));
			Assert.True(DvergrTraderPace.Moving(true, 0.1f, DvergrTraderPace.StopHold - 0.1f));
			Assert.False(DvergrTraderPace.Moving(true, 0.1f, DvergrTraderPace.StopHold));
		}
	}
}
