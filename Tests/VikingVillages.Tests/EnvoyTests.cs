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
		private static readonly HashSet<string> KnownTokens = new HashSet<string> { "{village}", "{player}", "{other}", "{envoy}", "{name}" };

		/// <summary>
		/// Checks that one or two Dvergr vikings come, each as likely
		/// </summary>
		[Fact]
		public void OneOrTwoDvergrVikingsCome()
		{
			Assert.Equal(1, Envoy.VikingCount(0f));
			Assert.Equal(1, Envoy.VikingCount(0.49f));
			Assert.Equal(2, Envoy.VikingCount(0.5f));
			Assert.Equal(2, Envoy.VikingCount(1f));
		}

		/// <summary>
		/// Checks that the envoy is its Dvergr vikings, a mage and two rogues
		/// </summary>
		[Fact]
		public void TheEnvoyIsVikingsAMageAndTwoRogues()
		{
			Assert.Equal(new List<int> { Envoy.VikingRole, Envoy.VikingRole, Envoy.MageRole, Envoy.RogueRole, Envoy.RogueRole }, Envoy.Roles(2));
			Assert.Equal(new List<int> { Envoy.VikingRole, Envoy.MageRole, Envoy.RogueRole, Envoy.RogueRole }, Envoy.Roles(1));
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
		/// Checks that an envoy arriving in the morning leaves in the afternoon, and one sent late stays a few game hours
		/// </summary>
		[Fact]
		public void LeavesInTheAfternoon()
		{
			Assert.Equal(10 * Day + 0.65 * Day, Envoy.LeaveAt(10 * Day + 0.3 * Day, Day), 3);
			double evening = 10 * Day + 0.7 * Day;
			Assert.Equal(evening + 3.0 / 24.0 * Day, Envoy.LeaveAt(evening, Day), 3);
		}

		/// <summary>
		/// Checks that every gift is some of an item
		/// </summary>
		[Fact]
		public void EveryGiftIsSomeOfAnItem()
		{
			Assert.NotEmpty(Envoy.Gifts);
			foreach (Envoy.Gift gift in Envoy.Gifts)
			{
				Assert.False(string.IsNullOrEmpty(gift.Prefab));
				Assert.True(gift.Min > 0);
				Assert.True(gift.Max >= gift.Min);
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
			lines.AddRange(EnvoySpeech.LostLines);
			lines.AddRange(EnvoySpeech.VisitingAnswers);
			lines.AddRange(EnvoySpeech.VisitedAnswers);
			List<string[][]> talks = new List<string[][]> { EnvoySpeech.DvergrTalks, EnvoySpeech.VillagerDvergrTalks, EnvoySpeech.VikingGiftTalks, EnvoySpeech.DvergrGiftTalks, EnvoySpeech.VisitingTalks, EnvoySpeech.VisitedTalks };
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
			foreach (string[] talk in EnvoySpeech.VillagerDvergrTalks)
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
			Dictionary<string, string> values = EnvoySpeech.Values("Kari", "Ashby", "", "{village}");
			Assert.True(EnvoySpeech.Fits("Hail, {player}! Welcome to {village}.", values));
			Assert.False(EnvoySpeech.Fits("How is {other} doing?", values));
			Assert.Equal("{village} came, Kari - {name}", EnvoySpeech.Fill("{envoy} came, {player} - {name}", values));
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
