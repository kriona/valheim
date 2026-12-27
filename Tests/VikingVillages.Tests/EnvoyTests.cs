using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a Dvergr envoy - who comes, who hands over its gift, where each keeps by the fire, when it leaves, its gifts,
	/// and its lines and how they're filled in
	/// </summary>
	public class EnvoyTests
	{
		/// <summary>
		/// A game day's length, in seconds
		/// </summary>
		private const long Day = 1800;

		/// <summary>
		/// The tokens the envoy's lines can hold - those filled in as a line is picked, and "{name}" in talks
		/// </summary>
		private static readonly HashSet<string> KnownTokens = new HashSet<string> { "{village}", "{player}", "{other}", "{envoy}", "{jarl}", "{name}", "{mistlands}", "{ashlands}", "{firemage}", "{icemage}", "{supportmage}", "{self}" };

		/// <summary>
		/// Checks that an envoy from the Mistlands is its Dvergr vikings, a mage and two rogues, and one from the Ashlands,
		/// which have no mage, its Dvergr vikings and three rogues
		/// </summary>
		[Fact]
		public void TheEnvoyIsVikingsAMageAndRogues()
		{
			Assert.Equal(new List<int> { Envoy.VikingRole, Envoy.VikingRole, Envoy.MageRole, Envoy.RogueRole, Envoy.RogueRole }, Envoy.Roles(2, false));
			Assert.Equal(new List<int> { Envoy.VikingRole, Envoy.MageRole, Envoy.RogueRole, Envoy.RogueRole }, Envoy.Roles(1, false));
			Assert.Equal(new List<int> { Envoy.VikingRole, Envoy.VikingRole, Envoy.RogueRole, Envoy.RogueRole, Envoy.RogueRole }, Envoy.Roles(2, true));
			Assert.Equal(new List<int> { Envoy.VikingRole, Envoy.RogueRole, Envoy.RogueRole, Envoy.RogueRole }, Envoy.Roles(1, true));
		}

		/// <summary>
		/// Checks that a city's envoy is its Dvergr vikings, four mages and two rogues, the first two mages keeping with
		/// the Merchant and the other two with the Jarl, the first of those the Ambassador, and the rest strolling the city
		/// </summary>
		[Fact]
		public void ACitysEnvoyKeepsWithTheMerchantAndTheJarl()
		{
			List<int> roles = Envoy.CityRoles(2);
			Assert.Equal(new List<int> { Envoy.VikingRole, Envoy.VikingRole, Envoy.MageRole, Envoy.MageRole, Envoy.MageRole, Envoy.MageRole, Envoy.RogueRole, Envoy.RogueRole }, roles);
			int[] tasks = new int[roles.Count];
			for (int i = 0; i < roles.Count; i++)
			{
				tasks[i] = Envoy.CityTaskOf(roles, i);
			}
			Assert.Equal(new[] { Envoy.CityStroll, Envoy.CityStroll, Envoy.CityMerchant, Envoy.CityMerchant, Envoy.CityJarl, Envoy.CityJarl, Envoy.CityStroll, Envoy.CityStroll }, tasks);
			List<int> ambassadors = new List<int>();
			for (int i = 0; i < roles.Count; i++)
			{
				if (Envoy.CityAmbassador(roles, i))
				{
					ambassadors.Add(i);
				}
			}
			Assert.Equal(new List<int> { 4 }, ambassadors);
			Assert.Equal(Envoy.CityJarl, Envoy.CityTaskOf(Envoy.CityRoles(1), 3));
			Assert.True(Envoy.CityAmbassador(Envoy.CityRoles(1), 3));
		}

		/// <summary>
		/// Checks that a city's Ambassador is the kind of mage kept on the city whatever the roll, its other mages each of
		/// the kind the roll picks, and its rogues and Dvergr vikings no mages
		/// </summary>
		[Fact]
		public void ACitysAmbassadorIsTheCitysKindOfMage()
		{
			List<int> roles = Envoy.CityRoles(2);
			foreach (float roll in new[] { 0f, 0.3f, 0.6f, 0.99f })
			{
				Assert.Equal(PCDvergrMage.Ice, Envoy.MageKind(roles, 4, roll, PCDvergrMage.Ice));
				Assert.Equal(PCDvergrMage.None, Envoy.MageKind(roles, 0, roll, PCDvergrMage.Ice));
				Assert.Equal(PCDvergrMage.None, Envoy.MageKind(roles, 6, roll, PCDvergrMage.Ice));
			}
			Assert.Equal(PCDvergrMage.Fire, Envoy.MageKind(roles, 2, 0f, PCDvergrMage.Ice));
			Assert.Equal(PCDvergrMage.Ice, Envoy.MageKind(roles, 5, 0.5f, PCDvergrMage.Support));
			Assert.Equal(PCDvergrMage.Support, Envoy.MageKind(roles, 3, 0.99f, PCDvergrMage.Fire));
		}

		/// <summary>
		/// Checks that a village's one mage is of the kind the roll picks
		/// </summary>
		[Fact]
		public void AVillagesMageIsOfAnyKind()
		{
			List<int> roles = Envoy.Roles(2, false);
			Assert.Equal(PCDvergrMage.Fire, Envoy.MageKind(roles, 2, 0f, PCDvergrMage.None));
			Assert.Equal(PCDvergrMage.Ice, Envoy.MageKind(roles, 2, 0.5f, PCDvergrMage.None));
			Assert.Equal(PCDvergrMage.Support, Envoy.MageKind(roles, 2, 0.99f, PCDvergrMage.None));
		}

		/// <summary>
		/// Checks that a city keeps its Ambassador's kind of mage once it has one, and that one is picked when it has none
		/// or what it kept isn't one
		/// </summary>
		[Fact]
		public void TheAmbassadorKeepsTheirKindOfMage()
		{
			foreach (int kept in new[] { PCDvergrMage.Fire, PCDvergrMage.Ice, PCDvergrMage.Support })
			{
				foreach (float roll in new[] { 0f, 0.5f, 0.99f })
				{
					Assert.Equal(kept, EnvoyAmbassador.KindOf(kept, roll));
				}
			}
			Assert.Equal(PCDvergrMage.Fire, EnvoyAmbassador.KindOf(PCDvergrMage.None, 0f));
			Assert.Equal(PCDvergrMage.Ice, EnvoyAmbassador.KindOf(PCDvergrMage.None, 0.5f));
			Assert.Equal(PCDvergrMage.Support, EnvoyAmbassador.KindOf(7, 0.99f));
		}

		/// <summary>
		/// Checks that a point counts as near the envoy's road by its distance from the nearest point along it, ends
		/// included, rather than from the line running on past them
		/// </summary>
		[Fact]
		public void RoadNearnessStopsAtItsEnds()
		{
			Vector2 start = new Vector2(0f, 100f);
			Vector2 gate = new Vector2(0f, 20f);
			Assert.True(EnvoyRoad.Near(new Vector2(59f, 60f), start, gate, EnvoyRoad.SpawnClear));
			Assert.False(EnvoyRoad.Near(new Vector2(61f, 60f), start, gate, EnvoyRoad.SpawnClear));
			Assert.True(EnvoyRoad.Near(new Vector2(0f, 159f), start, gate, EnvoyRoad.SpawnClear));
			Assert.False(EnvoyRoad.Near(new Vector2(0f, 161f), start, gate, EnvoyRoad.SpawnClear));
			Assert.False(EnvoyRoad.Near(new Vector2(45f, -25f), start, gate, EnvoyRoad.SpawnClear));
		}

		/// <summary>
		/// Checks that a city's envoy shows "(Ambassador)" after its Ambassador's name and "(Envoy)" after the rest's,
		/// all in the same color
		/// </summary>
		[Fact]
		public void CityEnvoyNamesMarked()
		{
			Assert.Equal("<color=#B366FF>(Ambassador)</color>", Envoy.CityNameMark(true));
			Assert.Equal("<color=#B366FF>(Envoy)</color>", Envoy.CityNameMark(false));
		}

		/// <summary>
		/// Checks that an Ashlands village has an envoy from the Ashlands, and any other village one from the Mistlands
		/// </summary>
		[Fact]
		public void AnAshlandsVillageHasAnEnvoyFromTheAshlands()
		{
			int mistlands = Kriona.Vikings.VikingGear.IndexOf(Heightmap.Biome.Mistlands);
			int ashlands = Kriona.Vikings.VikingGear.IndexOf(Heightmap.Biome.AshLands);
			Assert.Equal(ashlands, Envoy.HomeIndex(ashlands));
			Assert.Equal(mistlands, Envoy.HomeIndex(mistlands));
			Assert.Equal(mistlands, Envoy.HomeIndex(0));
		}

		/// <summary>
		/// Checks that a Mistlands city has an envoy from the Ashlands, a Plains city one from the Mistlands, and a village
		/// the same as by its biome alone
		/// </summary>
		[Fact]
		public void AMistlandsCityHasAnEnvoyFromTheAshlands()
		{
			int mistlands = Kriona.Vikings.VikingGear.IndexOf(Heightmap.Biome.Mistlands);
			int ashlands = Kriona.Vikings.VikingGear.IndexOf(Heightmap.Biome.AshLands);
			int plains = Kriona.Vikings.VikingGear.IndexOf(Heightmap.Biome.Plains);
			Assert.Equal(ashlands, Envoy.HomeIndex(mistlands, true));
			Assert.Equal(mistlands, Envoy.HomeIndex(plains, true));
			Assert.Equal(mistlands, Envoy.HomeIndex(mistlands, false));
			Assert.Equal(ashlands, Envoy.HomeIndex(ashlands, false));
		}

		/// <summary>
		/// Checks that a pick among choices stays among them for every roll
		/// </summary>
		[Fact]
		public void PicksStayAmongTheChoices()
		{
			Assert.Equal(0, Envoy.PickIndex(3, 0f));
			Assert.Equal(1, Envoy.PickIndex(3, 0.5f));
			Assert.Equal(2, Envoy.PickIndex(3, 0.99f));
			Assert.Equal(2, Envoy.PickIndex(3, 1f));
			Assert.Equal(0, Envoy.PickIndex(0, 0.5f));
		}

		/// <summary>
		/// Checks that the first Dvergr viking about hands over the gift, and the first of the rest when no Dvergr viking
		/// is about
		/// </summary>
		[Fact]
		public void TheFirstDvergrVikingGivesTheGift()
		{
			List<KeyValuePair<int, int>> members = new List<KeyValuePair<int, int>>
			{
				new KeyValuePair<int, int>(Envoy.RogueRole, 3),
				new KeyValuePair<int, int>(Envoy.VikingRole, 1),
				new KeyValuePair<int, int>(Envoy.MageRole, 2),
				new KeyValuePair<int, int>(Envoy.VikingRole, 0)
			};
			Assert.Equal(0, Envoy.GiverIndex(members));
			members.RemoveAll((KeyValuePair<int, int> member) => member.Key == Envoy.VikingRole);
			Assert.Equal(2, Envoy.GiverIndex(members));
			Assert.Equal(-1, Envoy.GiverIndex(new List<KeyValuePair<int, int>>()));
		}

		/// <summary>
		/// Checks that a gift counts as handed over only on the visit it was, not on the next envoy's
		/// </summary>
		[Fact]
		public void AGiftCountsForItsOwnVisit()
		{
			Assert.False(Envoy.GiftGiven(0, Day));
			Assert.True(Envoy.GiftGiven(Day, Day));
			Assert.False(Envoy.GiftGiven(Day, Day * 7));
			Assert.False(Envoy.GiftGiven(0, 0));
		}

		/// <summary>
		/// Checks that each of the envoy keeps to its own spot around the fire, the first toward where it came in from
		/// </summary>
		[Fact]
		public void EachKeepsItsOwnSpotAroundTheFire()
		{
			Vector3 fire = new Vector3(100f, 10f, 100f);
			Vector3 from = new Vector3(100f, 10f, 50f);
			Vector3 first = Envoy.RingSpot(fire, from, 0, 5, 6f);
			Assert.Equal(100f, first.x, 3);
			Assert.Equal(94f, first.z, 3);
			List<Vector3> spots = new List<Vector3>();
			for (int i = 0; i < 5; i++)
			{
				Vector3 spot = Envoy.RingSpot(fire, from, i, 5, 6f);
				Assert.Equal(6f, Vector3.Distance(fire, spot), 3);
				foreach (Vector3 other in spots)
				{
					Assert.True(Vector3.Distance(spot, other) > 6f);
				}
				spots.Add(spot);
			}
		}

		/// <summary>
		/// Checks that an envoy arriving in the morning leaves at 15:36 on the clock, 71% of the way through the world's
		/// day, and one sent at 17:00 stays 3 of the clock's hours, until 20:00
		/// </summary>
		[Fact]
		public void LeavesInTheAfternoon()
		{
			Assert.Equal(10 * Day + 0.71 * Day, Envoy.LeaveAt(10 * Day + 0.3 * Day, Day), 2);
			Assert.Equal(10 * Day + 0.9 * Day, Envoy.LeaveAt(10 * Day + DayClock.Unscaled(17f / 24f) * Day, Day), 2);
		}

		/// <summary>
		/// Checks that one of an envoy leaves once it's time or another has died, but never through a raid
		/// </summary>
		/// <param name="raid">Whether a raid is on</param>
		/// <param name="lost">Whether another of the envoy has died</param>
		/// <param name="now">The time, the envoy leaving at 100</param>
		/// <param name="leaves">Whether it leaves</param>
		[Theory]
		[InlineData(false, false, 99L, false)]
		[InlineData(false, false, 100L, true)]
		[InlineData(false, true, 50L, true)]
		[InlineData(true, false, 200L, false)]
		[InlineData(true, true, 200L, false)]
		public void LeavesOnTimeOrWhenOneDiesButNotInARaid(bool raid, bool lost, long now, bool leaves)
		{
			Assert.Equal(leaves, Envoy.TimeToLeave(raid, lost, now, 100L));
		}

		/// <summary>
		/// Checks that a mage walks in after its escort for EscortInMax before going on alone, and that the time doesn't
		/// run before it has started
		/// </summary>
		[Fact]
		public void AMageGivesUpWalkingInWithItsEscort()
		{
			Assert.False(Envoy.EscortInOver(-1f, 10000f));
			Assert.False(Envoy.EscortInOver(0f, Envoy.EscortInMax));
			Assert.False(Envoy.EscortInOver(500f, 500f + Envoy.EscortInMax));
			Assert.True(Envoy.EscortInOver(500f, 501f + Envoy.EscortInMax));
		}

		/// <summary>
		/// Checks that every gift of both biomes is some of an item, and that each biome's envoy leaves its own
		/// </summary>
		[Fact]
		public void EveryGiftIsSomeOfAnItem()
		{
			Assert.Same(Envoy.Gifts, Envoy.GiftsFrom(false));
			Assert.Same(Envoy.AshlandsGifts, Envoy.GiftsFrom(true));
			foreach (Envoy.Gift[] gifts in new[] { Envoy.Gifts, Envoy.AshlandsGifts })
			{
				Assert.NotEmpty(gifts);
				foreach (Envoy.Gift gift in gifts)
				{
					Assert.False(string.IsNullOrEmpty(gift.Prefab));
					Assert.True(gift.Min > 0);
					Assert.True(gift.Max >= gift.Min);
				}
			}
		}

		/// <summary>
		/// Checks that there's a list of a Dvergr viking's lines for each background
		/// </summary>
		[Fact]
		public void EachBackgroundHasItsLines()
		{
			Assert.Equal(Envoy.BackgroundCount, EnvoySpeech.FirstGreetings.Length);
			Assert.Equal(Envoy.BackgroundCount, EnvoySpeech.Answers.Length);
			Assert.Equal(Envoy.BackgroundCount, EnvoySpeech.VikingTalks.Length);
			Assert.Equal(Envoy.BackgroundCount, EnvoySpeech.VillagerVikingTalks.Length);
			for (int i = 0; i < Envoy.BackgroundCount; i++)
			{
				Assert.NotEmpty(EnvoySpeech.FirstGreetings[i]);
				Assert.NotEmpty(EnvoySpeech.Answers[i]);
				Assert.NotEmpty(EnvoySpeech.VikingTalks[i]);
				Assert.NotEmpty(EnvoySpeech.VillagerVikingTalks[i]);
			}
			Assert.Same(EnvoySpeech.Answers[0], EnvoySpeech.ByBackground(EnvoySpeech.Answers, -1));
			Assert.Same(EnvoySpeech.Answers[2], EnvoySpeech.ByBackground(EnvoySpeech.Answers, 7));
		}

		/// <summary>
		/// Lists every line the envoy and the village say about it
		/// </summary>
		/// <returns>The lines</returns>
		private static List<string> EveryLine()
		{
			List<string> lines = new List<string>();
			foreach (string[] list in EnvoySpeech.FirstGreetings)
			{
				lines.AddRange(list);
			}
			foreach (string[] list in EnvoySpeech.Answers)
			{
				lines.AddRange(list);
			}
			lines.AddRange(EnvoySpeech.Greetings);
			lines.AddRange(EnvoySpeech.VikingFarewells);
			lines.AddRange(EnvoySpeech.DvergrFarewells);
			lines.AddRange(EnvoySpeech.DvergrAnswers);
			lines.AddRange(EnvoySpeech.DvergrBusy);
			lines.AddRange(EnvoySpeech.DvergrIdleTalk);
			lines.AddRange(EnvoySpeech.DvergrGreets);
			lines.AddRange(EnvoySpeech.DvergrGoodbyes);
			lines.AddRange(EnvoySpeech.AmbassadorFarewells);
			lines.AddRange(EnvoySpeech.AmbassadorAnswers);
			lines.AddRange(EnvoySpeech.AmbassadorBusy);
			lines.AddRange(EnvoySpeech.AmbassadorIdleTalk);
			lines.AddRange(EnvoySpeech.AmbassadorGreets);
			lines.AddRange(EnvoySpeech.AmbassadorGoodbyes);
			lines.AddRange(EnvoySpeech.LostLines);
			lines.AddRange(EnvoySpeech.VisitingAnswers);
			lines.AddRange(EnvoySpeech.VisitedAnswers);
			lines.AddRange(EnvoySpeech.JarlAwaits);
			lines.AddRange(EnvoySpeech.DvergrGateCalls);
			lines.AddRange(EnvoySpeech.AmbassadorGateCalls);
			lines.AddRange(EnvoySpeech.VikingGateCalls);
			lines.AddRange(GameDvergrSpeech.Introductions);
			lines.AddRange(GameDvergrSpeech.AmbassadorIntroductions);
			lines.AddRange(GameDvergrSpeech.Answers);
			List<string[][]> talks = new List<string[][]> { EnvoySpeech.DvergrTalks, EnvoySpeech.VillagerDvergrTalks, EnvoySpeech.VillagerAmbassadorTalks, EnvoySpeech.VikingGiftTalks, EnvoySpeech.DvergrGiftTalks, EnvoySpeech.VisitingTalks, EnvoySpeech.VisitedTalks, EnvoySpeech.MerchantTalks };
			talks.AddRange(EnvoySpeech.VikingTalks);
			talks.AddRange(EnvoySpeech.VillagerVikingTalks);
			foreach (string[][] list in talks)
			{
				foreach (string[] talk in list)
				{
					Assert.True(talk.Length >= 2);
					lines.AddRange(talk);
				}
			}
			return(lines);
		}

		/// <summary>
		/// Checks that only the Ambassador's lines speak of the Jarl by name, the only ones "{jarl}" is filled in for (see
		/// EnvoyLife.WithJarl), and that they leave out a line with it while the Jarl isn't loaded
		/// </summary>
		[Fact]
		public void OnlyTheAmbassadorNamesTheJarl()
		{
			List<string> ambassador = new List<string>();
			ambassador.AddRange(EnvoySpeech.AmbassadorAnswers);
			ambassador.AddRange(EnvoySpeech.AmbassadorIdleTalk);
			ambassador.AddRange(EnvoySpeech.AmbassadorFarewells);
			ambassador.AddRange(EnvoySpeech.AmbassadorGateCalls);
			foreach (string[] talk in EnvoySpeech.VillagerAmbassadorTalks)
			{
				ambassador.AddRange(talk);
			}
			foreach (string line in EveryLine())
			{
				if (line.Contains(EnvoySpeech.JarlToken))
				{
					Assert.Contains(line, ambassador);
				}
			}
			Dictionary<string, string> values = EnvoySpeech.Values("Ari", "Grenvik", "", "", false);
			values[EnvoySpeech.JarlToken] = "";
			Assert.False(EnvoySpeech.Fits("Tell Jarl {jarl} the Dvergr are pleased.", values));
			values[EnvoySpeech.JarlToken] = "Sigrid";
			Assert.Equal("Tell Jarl Sigrid the Dvergr are pleased.", EnvoySpeech.Fill("Tell Jarl {jarl} the Dvergr are pleased.", values));
		}

		/// <summary>
		/// Checks that every line holds only tokens that are filled in, never calls the Dvergr little, and never says PC
		/// </summary>
		[Fact]
		public void EveryLineHoldsOnlyKnownTokens()
		{
			foreach (string line in EveryLine())
			{
				foreach (Match token in Regex.Matches(line, "\\{[a-z]+\\}"))
				{
					Assert.Contains(token.Value, KnownTokens);
				}
				Assert.DoesNotContain("little", line.ToLowerInvariant());
				Assert.DoesNotMatch("\\bPC\\b", line);
				Assert.DoesNotContain(((char)0x2014).ToString(), line);
				Assert.DoesNotContain(((char)0x2026).ToString(), line);
			}
		}

		/// <summary>
		/// Checks that the Dvergr's own lines, who go by no name, never need one of the village's vikings' names said
		/// back to them
		/// </summary>
		[Fact]
		public void VillagersDontNameTheDvergr()
		{
			List<string[]> villagerTalks = new List<string[]>(EnvoySpeech.VillagerDvergrTalks);
			villagerTalks.AddRange(EnvoySpeech.VillagerAmbassadorTalks);
			foreach (string[] talk in villagerTalks)
			{
				for (int i = 0; i < talk.Length; i += 2)
				{
					Assert.DoesNotContain("{name}", talk[i]);
				}
			}
			foreach (string[] talk in EnvoySpeech.DvergrTalks)
			{
				for (int i = 1; i < talk.Length; i += 2)
				{
					Assert.DoesNotContain("{name}", talk[i]);
				}
			}
		}

		/// <summary>
		/// Checks that a line fits only when every token it holds has something to fill it in, and fills them in once
		/// </summary>
		[Fact]
		public void LinesFitAndFillIn()
		{
			Dictionary<string, string> values = EnvoySpeech.Values("Kari", "Ashby", "", "{village}", false);
			Assert.True(EnvoySpeech.Fits("Hail, {player}! Welcome to {village}.", values));
			Assert.False(EnvoySpeech.Fits("How is {other} doing?", values));
			Assert.Equal("{village} came, Kari - {name}", EnvoySpeech.Fill("{envoy} came, {player} - {name}", values));
		}

		/// <summary>
		/// Checks that a line's tokens are found in the order they come in, leaving out "{name}", which is filled in
		/// later, and found the same when the line is looked at again
		/// </summary>
		[Fact]
		public void LineTokensFoundInOrder()
		{
			string line = "{mistlands}{player}, {name}, {village} sends word to {jarl}.";
			Assert.Equal(new string[] { "{mistlands}", "{player}", "{village}", "{jarl}" }, EnvoySpeech.TokensOf(line));
			Assert.Same(EnvoySpeech.TokensOf(line), EnvoySpeech.TokensOf(line));
			Assert.Empty(EnvoySpeech.TokensOf("Hm. Good fire."));
		}

		/// <summary>
		/// Checks that a line marked for one biome is only said by or about an envoy from it, without its mark
		/// </summary>
		[Fact]
		public void MarkedLinesFitOnlyTheirBiome()
		{
			Dictionary<string, string> mistlands = EnvoySpeech.Values("Kari", "Ashby", "", "", false);
			Dictionary<string, string> ashlands = EnvoySpeech.Values("Kari", "Ashby", "", "", true);
			Assert.True(EnvoySpeech.Fits("{mistlands}Back to the mist.", mistlands));
			Assert.False(EnvoySpeech.Fits("{mistlands}Back to the mist.", ashlands));
			Assert.True(EnvoySpeech.Fits("{ashlands}Back to the tower, {player}.", ashlands));
			Assert.False(EnvoySpeech.Fits("{ashlands}Back to the tower, {player}.", mistlands));
			Assert.True(EnvoySpeech.Fits("Hm. Good fire.", ashlands));
			Assert.Equal("Back to the tower, Kari.", EnvoySpeech.Fill("{ashlands}Back to the tower, {player}.", ashlands));
		}

		/// <summary>
		/// Checks that the envoy's Dvergr, visiting, never tell a player they're far from home
		/// </summary>
		[Fact]
		public void DvergrIdleLinesDontSendPlayersHome()
		{
			List<string> lines = new List<string>(EnvoySpeech.DvergrIdleTalk);
			lines.AddRange(EnvoySpeech.DvergrGreets);
			lines.AddRange(EnvoySpeech.DvergrGoodbyes);
			lines.AddRange(EnvoySpeech.AmbassadorIdleTalk);
			lines.AddRange(EnvoySpeech.AmbassadorGreets);
			lines.AddRange(EnvoySpeech.AmbassadorGoodbyes);
			foreach (string line in lines)
			{
				Assert.DoesNotMatch("(?i)you('ve|'re| are| have)? (come|traveled|travelled) (a long way|far)", line);
				Assert.DoesNotMatch("(?i)you're (a long way|far) from", line);
			}
		}

		/// <summary>
		/// Checks that every list of an envoy's lines and talks has some for each biome, that no line an Ashlands envoy
		/// says or hears speaks of the mist, and that a mark only starts a line or a talk
		/// </summary>
		[Fact]
		public void EachBiomeHasItsLines()
		{
			List<string[][]> talks = new List<string[][]> { EnvoySpeech.DvergrTalks, EnvoySpeech.VillagerDvergrTalks, EnvoySpeech.VillagerAmbassadorTalks, EnvoySpeech.VikingGiftTalks, EnvoySpeech.DvergrGiftTalks, EnvoySpeech.VisitingTalks, EnvoySpeech.VisitedTalks };
			talks.AddRange(EnvoySpeech.VikingTalks);
			talks.AddRange(EnvoySpeech.VillagerVikingTalks);
			List<string[]> lists = new List<string[]> { EnvoySpeech.Greetings, EnvoySpeech.VikingFarewells, EnvoySpeech.DvergrFarewells, EnvoySpeech.DvergrAnswers, EnvoySpeech.DvergrBusy, EnvoySpeech.DvergrIdleTalk, EnvoySpeech.DvergrGreets, EnvoySpeech.DvergrGoodbyes, EnvoySpeech.AmbassadorFarewells, EnvoySpeech.AmbassadorAnswers, EnvoySpeech.AmbassadorBusy, EnvoySpeech.AmbassadorIdleTalk, EnvoySpeech.AmbassadorGreets, EnvoySpeech.AmbassadorGoodbyes, EnvoySpeech.LostLines, EnvoySpeech.VisitingAnswers, EnvoySpeech.VisitedAnswers, EnvoySpeech.DvergrGateCalls, EnvoySpeech.AmbassadorGateCalls, EnvoySpeech.VikingGateCalls };
			lists.AddRange(EnvoySpeech.FirstGreetings);
			lists.AddRange(EnvoySpeech.Answers);
			foreach (bool ashlands in new[] { false, true })
			{
				Dictionary<string, string> values = EnvoySpeech.Values("Kari", "Ashby", "Eir", "Hrafn", ashlands);
				foreach (string[][] list in talks)
				{
					Assert.Contains(list, (string[] talk) => System.Array.TrueForAll(talk, (string line) => EnvoySpeech.Fits(line, values)));
				}
				foreach (string[] list in lists)
				{
					Assert.Contains(list, (string line) => EnvoySpeech.Fits(line, values));
				}
				if (!ashlands)
				{
					continue;
				}
				foreach (string[][] list in talks)
				{
					foreach (string[] talk in list)
					{
						if (System.Array.TrueForAll(talk, (string line) => EnvoySpeech.Fits(line, values)))
						{
							Assert.All(talk, (string line) => Assert.DoesNotContain("mist", line.ToLowerInvariant()));
						}
					}
				}
				foreach (string[] list in lists)
				{
					foreach (string line in list)
					{
						if (EnvoySpeech.Fits(line, values))
						{
							Assert.DoesNotContain("mist", line.ToLowerInvariant());
						}
					}
				}
			}
			foreach (string line in EveryLine())
			{
				string unmarked = line.Replace("{mistlands}", "").Replace("{ashlands}", "");
				Assert.True(unmarked == line || line.StartsWith("{mistlands}") || line.StartsWith("{ashlands}"), "A mark in the middle of: " + line);
			}
		}

		/// <summary>
		/// Checks that "{name}" is filled in with the one spoken to, and left out with its comma for one with no name
		/// </summary>
		[Fact]
		public void TheOneSpokenToIsNamedWhenTheyHaveAName()
		{
			Assert.Equal("Good to see you again, Eir!", EnvoySpeech.Address("Good to see you again, {name}!", "Eir"));
			Assert.Equal("Good to see you again!", EnvoySpeech.Address("Good to see you again, {name}!", ""));
			Assert.Equal("You came back!", EnvoySpeech.Address("{name}! You came back!", ""));
			Assert.Equal("Is that really you?", EnvoySpeech.Address("{name}? Is that really you?", ""));
			Assert.Equal("Hm. Good fire.", EnvoySpeech.Address("Hm. Good fire.", ""));
		}
	}
}
