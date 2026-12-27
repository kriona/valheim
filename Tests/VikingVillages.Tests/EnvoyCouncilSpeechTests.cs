using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the scripts of the Ambassador's talks with the Jarl in the Jarl's house - that each covers a whole visit
	/// without a line said twice, whatever the visit, how talks are picked and how a script is picked for a visit
	/// </summary>
	public class EnvoyCouncilSpeechTests
	{
		/// <summary>
		/// The names the tokens are filled in with
		/// </summary>
		private static readonly Dictionary<string, string> Names = NamesWith("Ragna");

		/// <summary>
		/// The same for a city that remembers no dead
		/// </summary>
		private static readonly Dictionary<string, string> NoDeadNames = NamesWith("Ragna", "");

		/// <summary>
		/// Makes the names the tokens are filled in with, every shopkeeper given the same name
		/// </summary>
		/// <param name="shopkeeper">The shopkeepers' name, or "" for a city with none loaded</param>
		/// <param name="dead">The city's dead, or "" for none</param>
		/// <returns>The names</returns>
		private static Dictionary<string, string> NamesWith(string shopkeeper, string dead = "Alice, Jane, Ulf and others")
		{
			Dictionary<string, string> names = new Dictionary<string, string>
			{
				{ EnvoyCouncilSpeech.JarlToken, "Astrid" },
				{ EnvoyCouncilSpeech.AmbassadorToken, "Brokkr" },
				{ EnvoyCouncilSpeech.VillageToken, "Ashby" },
				{ EnvoyCouncilSpeech.DeadToken, dead }
			};
			foreach (string role in EnvoyCouncilSpeech.Shopkeepers)
			{
				EnvoyCouncilSpeech.AddShopkeeper(names, role, shopkeeper);
			}
			return(names);
		}

		/// <summary>
		/// Checks that a shopkeeper is named by their work and name the first time a talk names them and by name after,
		/// and by their work alone when the city has none loaded
		/// </summary>
		[Fact]
		public void ShopkeepersAreNamedOnce()
		{
			string[] talk = { "A: Your {merchant} drives a hard bargain.", "S: And {the merchant} respects a fair one." };
			EnvoyCouncilSpeech.Facts facts = new EnvoyCouncilSpeech.Facts { MageMark = "", HasSpouse = true };
			List<EnvoyCouncilSpeech.Line> named = EnvoyCouncilSpeech.Talk(talk, facts, Names);
			Assert.Equal("Your merchant Ragna drives a hard bargain.", named[0].Text);
			Assert.Equal("And Ragna respects a fair one.", named[1].Text);
			List<EnvoyCouncilSpeech.Line> none = EnvoyCouncilSpeech.Talk(talk, facts, NamesWith(""));
			Assert.Equal("Your merchant drives a hard bargain.", none[0].Text);
			Assert.Equal("And the merchant respects a fair one.", none[1].Text);
		}

		/// <summary>
		/// Checks that each script names a shopkeeper in full before calling them by name alone, in every talk
		/// </summary>
		[Fact]
		public void ScriptsNameShopkeepersBeforeCallingThemByName()
		{
			foreach (string[][] script in EveryScript())
			{
				foreach (string[] talk in script)
				{
					HashSet<string> named = new HashSet<string>();
					foreach (string line in talk)
					{
						foreach (string role in EnvoyCouncilSpeech.Shopkeepers)
						{
							if (line.Contains("{the " + role + "}"))
							{
								Assert.Contains(role, named);
							}
							if (line.Contains("{" + role + "}"))
							{
								Assert.True(named.Add(role), "\"" + line + "\" names the " + role + " twice");
							}
						}
					}
				}
			}
		}

		/// <summary>
		/// The longest a line may be once filled in, in characters, to be read in the few seconds it shows
		/// </summary>
		private const int LongestLine = 110;

		/// <summary>
		/// Lists every script, of an Ambassador from the Mistlands and from the Ashlands
		/// </summary>
		/// <returns>The scripts</returns>
		private static List<string[][]> EveryScript()
		{
			List<string[][]> scripts = new List<string[][]>(EnvoyCouncilSpeech.ScriptsFor(false));
			scripts.AddRange(EnvoyCouncilSpeech.ScriptsFor(true));
			return(scripts);
		}

		/// <summary>
		/// Lists every visit a script can be had on with the other mage there - each biome, with a Jarl who is an Elsa
		/// and one who isn't, each kind of Ambassador, and with and without the Jarl's spouse and dead the city remembers
		/// </summary>
		/// <returns>The visits</returns>
		private static List<EnvoyCouncilSpeech.Facts> Visits()
		{
			List<EnvoyCouncilSpeech.Facts> visits = new List<EnvoyCouncilSpeech.Facts>();
			foreach (bool ashlands in new[] { false, true })
			{
				foreach (bool elsa in new[] { false, true })
				{
					foreach (int kind in new[] { PCDvergrMage.Fire, PCDvergrMage.Ice, PCDvergrMage.Support, PCDvergrMage.None })
					{
						foreach (bool spouse in new[] { false, true })
						{
							foreach (bool dead in new[] { false, true })
							{
								visits.Add(new EnvoyCouncilSpeech.Facts { Ashlands = ashlands, Elsa = elsa, HasDead = dead, MageMark = EnvoyCouncilSpeech.MageMarkOf(kind), HasMage = true, HasSpouse = spouse });
							}
						}
					}
				}
			}
			return(visits);
		}

		/// <summary>
		/// Lists every talk of a script had on a visit, in order
		/// </summary>
		/// <param name="script">The script</param>
		/// <param name="facts">The visit</param>
		/// <returns>Each talk's lines</returns>
		private static List<List<EnvoyCouncilSpeech.Line>> Had(int script, EnvoyCouncilSpeech.Facts facts)
		{
			List<List<EnvoyCouncilSpeech.Line>> talks = new List<List<EnvoyCouncilSpeech.Line>>();
			int from = 0;
			while (true)
			{
				int index = EnvoyCouncilSpeech.NextTalk(script, from, facts, (facts.HasDead ? Names : NoDeadNames), out List<EnvoyCouncilSpeech.Line> lines);
				if (index < 0)
				{
					return(talks);
				}
				Assert.True(index >= from);
				talks.Add(lines);
				from = index + 1;
			}
		}

		/// <summary>
		/// Checks that every script, on every visit, has enough talks to last the whole visit - from the envoy arriving
		/// at its earliest to leaving in the afternoon - at the talks' average pace, a line each average turn and an
		/// average pause between talks
		/// </summary>
		[Fact]
		public void EachScriptCoversAWholeVisit()
		{
			float visit = (Envoy.LeaveFraction - EnvoyEvent.ArriveFrom) * 1200f;
			float turn = (EnvoyTalk.TurnTimeMin + EnvoyTalk.TurnTimeMax) / 2f;
			float pause = (EnvoyLife.CouncilPauseMin + EnvoyLife.CouncilPauseMax) / 2f;
			for (int script = 0; script < EnvoyCouncilSpeech.Scripts.Length; script++)
			{
				foreach (EnvoyCouncilSpeech.Facts facts in Visits())
				{
					List<List<EnvoyCouncilSpeech.Line>> talks = Had(script, facts);
					int lines = 0;
					foreach (List<EnvoyCouncilSpeech.Line> talk in talks)
					{
						lines += talk.Count;
					}
					float lasts = lines * turn + talks.Count * pause;
					Assert.True(lasts >= visit, "Script " + script + " lasts " + lasts + " s of a " + visit + " s visit (Ashlands " + facts.Ashlands + ", Elsa " + facts.Elsa + ", " + facts.MageMark + ", spouse " + facts.HasSpouse + ")");
				}
			}
		}

		/// <summary>
		/// Checks that no line is said twice on any visit, nor is one the envoy's Dvergr say elsewhere in the city
		/// </summary>
		[Fact]
		public void NoLineIsSaidTwice()
		{
			HashSet<string> elsewhere = new HashSet<string>(EnvoySpeech.AmbassadorIdleTalk);
			elsewhere.UnionWith(EnvoySpeech.AmbassadorAnswers);
			elsewhere.UnionWith(EnvoySpeech.AmbassadorGreets);
			elsewhere.UnionWith(EnvoySpeech.AmbassadorGoodbyes);
			elsewhere.UnionWith(EnvoySpeech.AmbassadorFarewells);
			elsewhere.UnionWith(EnvoySpeech.DvergrIdleTalk);
			elsewhere.UnionWith(EnvoySpeech.DvergrAnswers);
			foreach (string[] lines in AshlandsDvergrSpeech.Lines.Values)
			{
				elsewhere.UnionWith(lines);
			}
			List<string[][]> groups = new List<string[][]>(AshlandsDvergrSpeech.Talks.Values) { EnvoySpeech.DvergrTalks, EnvoySpeech.MerchantTalks, EnvoySpeech.VillagerAmbassadorTalks, EnvoySpeech.VillagerDvergrTalks };
			foreach (string[][] talks in groups)
			{
				foreach (string[] talk in talks)
				{
					elsewhere.UnionWith(talk);
				}
			}
			for (int script = 0; script < EnvoyCouncilSpeech.Scripts.Length; script++)
			{
				foreach (EnvoyCouncilSpeech.Facts facts in Visits())
				{
					HashSet<string> said = new HashSet<string>();
					foreach (List<EnvoyCouncilSpeech.Line> talk in Had(script, facts))
					{
						foreach (EnvoyCouncilSpeech.Line line in talk)
						{
							Assert.True(said.Add(line.Text), "Script " + script + " says \"" + line.Text + "\" twice");
							Assert.DoesNotContain(line.Text, elsewhere);
						}
					}
				}
			}
		}

		/// <summary>
		/// Checks that every line says who says it, and once filled in leaves no token or mark behind, isn't too long to
		/// read, and keeps to the plain hyphen and three dots
		/// </summary>
		[Fact]
		public void LinesAreWellFormed()
		{
			string speakers = "" + EnvoyCouncilSpeech.Ambassador + EnvoyCouncilSpeech.Mage + EnvoyCouncilSpeech.Jarl + EnvoyCouncilSpeech.Spouse;
			foreach (string[][] script in EveryScript())
			{
				foreach (string[] talk in script)
				{
					Assert.True(talk.Length >= 3, "A talk is too short: " + talk[0]);
					foreach (string line in talk)
					{
						Assert.Matches("^[AMJS]: \\S", line);
						Assert.Contains(line[0], speakers);
						Assert.DoesNotContain("—", line);
						Assert.DoesNotContain("–", line);
						Assert.DoesNotContain("…", line);
						Assert.DoesNotContain("’", line);
					}
				}
			}
			foreach (EnvoyCouncilSpeech.Facts facts in Visits())
			{
				for (int script = 0; script < EnvoyCouncilSpeech.Scripts.Length; script++)
				{
					foreach (List<EnvoyCouncilSpeech.Line> talk in Had(script, facts))
					{
						foreach (EnvoyCouncilSpeech.Line line in talk)
						{
							Assert.DoesNotContain("{", line.Text);
							Assert.True(line.Text.Length <= LongestLine, "\"" + line.Text + "\" is " + line.Text.Length + " characters");
						}
					}
				}
			}
		}

		/// <summary>
		/// Checks that the spouse's lines are asides no one answers - never starting a talk, and always its last line -
		/// so a talk reads the same without them
		/// </summary>
		[Fact]
		public void SpouseLinesAreAsides()
		{
			foreach (string[][] script in EveryScript())
			{
				foreach (string[] talk in script)
				{
					for (int i = 0; i < talk.Length; i++)
					{
						if (talk[i][0] == EnvoyCouncilSpeech.Spouse)
						{
							Assert.Equal(talk.Length - 1, i);
						}
					}
				}
			}
		}

		/// <summary>
		/// Checks that a talk keeps only the lines of those there to say them, leaving out one the other mage starts
		/// while it isn't there, and fills in the names
		/// </summary>
		[Fact]
		public void TalksKeepOnlyThoseThere()
		{
			string[] talk = { "M: Hail, Jarl.", "J: Hail." };
			EnvoyCouncilSpeech.Facts alone = new EnvoyCouncilSpeech.Facts { MageMark = "" };
			Assert.Null(EnvoyCouncilSpeech.Talk(talk, alone, Names));
			string[] withSpouse = { "A: Hail, Jarl {jarl}.", "J: Welcome to {village}, {ambassador}.", "S: Sit, please." };
			List<EnvoyCouncilSpeech.Line> lines = EnvoyCouncilSpeech.Talk(withSpouse, alone, Names);
			Assert.Equal(2, lines.Count);
			Assert.Equal("Hail, Jarl Astrid.", lines[0].Text);
			Assert.Equal(EnvoyCouncilSpeech.Jarl, lines[1].Speaker);
			Assert.Equal("Welcome to Ashby, Brokkr.", lines[1].Text);
			alone.HasSpouse = true;
			Assert.Equal(3, EnvoyCouncilSpeech.Talk(withSpouse, alone, Names).Count);
			Dictionary<string, string> nameless = new Dictionary<string, string>(Names);
			nameless[EnvoyCouncilSpeech.AmbassadorToken] = "";
			Assert.Equal(2, EnvoyCouncilSpeech.Talk(withSpouse, alone, nameless).Count);
		}

		/// <summary>
		/// Checks that a mark on a talk's first line keeps or leaves out the whole talk, and is left out of what's said
		/// </summary>
		[Fact]
		public void MarksPickTheTalks()
		{
			string[] mist = { "A: {mistlands}The mist spreads.", "J: So it does." };
			string[] elsaIce = { "A: {elsa}{icemage}Cold hall.", "J: The cold never bothered me anyway." };
			EnvoyCouncilSpeech.Facts facts = new EnvoyCouncilSpeech.Facts { MageMark = EnvoyCouncilSpeech.IceMageMark, HasMage = true };
			Assert.Equal("The mist spreads.", EnvoyCouncilSpeech.Talk(mist, facts, Names)[0].Text);
			Assert.Null(EnvoyCouncilSpeech.Talk(elsaIce, facts, Names));
			facts.Elsa = true;
			Assert.Equal("Cold hall.", EnvoyCouncilSpeech.Talk(elsaIce, facts, Names)[0].Text);
			facts.MageMark = EnvoyCouncilSpeech.FireMageMark;
			Assert.Null(EnvoyCouncilSpeech.Talk(elsaIce, facts, Names));
			facts.Ashlands = true;
			Assert.Null(EnvoyCouncilSpeech.Talk(mist, facts, Names));
		}

		/// <summary>
		/// Checks that the talk of the dead names those the city remembers, and that a city with none has the other one
		/// instead
		/// </summary>
		[Fact]
		public void DeadAreNamedWhenThereAreAny()
		{
			foreach (EnvoyCouncilSpeech.Facts facts in Visits())
			{
				List<string> firsts = Had(2, facts).ConvertAll((List<EnvoyCouncilSpeech.Line> talk) => talk[0].Text);
				string lost = (facts.Ashlands ? "Ashby remembers its dead this season, Brokkr. We lost Alice, Jane, Ulf and others." : "We lost Alice, Jane, Ulf and others not long ago, Brokkr.");
				string none = (facts.Ashlands ? "I see no fresh runes by your gate, Jarl Astrid. The year has been kind?" : "Has Ashby lost anyone of late, Jarl Astrid?");
				Assert.Equal(facts.HasDead, firsts.Contains(lost));
				Assert.Equal(!facts.HasDead, firsts.Contains(none));
			}
		}

		/// <summary>
		/// Checks that an Ambassador from the Ashlands has as many scripts as one from the Mistlands, sharing no line
		/// </summary>
		[Fact]
		public void TheAshlandsHaveTheirOwnScripts()
		{
			string[][][] mistlands = EnvoyCouncilSpeech.ScriptsFor(false);
			string[][][] ashlands = EnvoyCouncilSpeech.ScriptsFor(true);
			Assert.Equal(mistlands.Length, ashlands.Length);
			HashSet<string> said = new HashSet<string>();
			foreach (string[][] script in mistlands)
			{
				foreach (string[] talk in script)
				{
					said.UnionWith(talk);
				}
			}
			foreach (string[][] script in ashlands)
			{
				foreach (string[] talk in script)
				{
					Assert.All(talk, (string line) => Assert.DoesNotContain(line, said));
				}
			}
		}

		/// <summary>
		/// Checks that the latest dead are named and the rest are "others"
		/// </summary>
		[Fact]
		public void DeadNamesTakesTheLatest()
		{
			Assert.Equal("", EnvoyCouncilSpeech.DeadNames(new List<string>()));
			Assert.Equal("Alice", EnvoyCouncilSpeech.DeadNames(new List<string> { "Alice" }));
			Assert.Equal("Alice, Jane and Ulf", EnvoyCouncilSpeech.DeadNames(new List<string> { "Alice", "Jane", "Ulf" }));
			Assert.Equal("Jane, Ulf, Ragna and others", EnvoyCouncilSpeech.DeadNames(new List<string> { "Alice", "Jane", "Ulf", "Ragna" }));
		}

		/// <summary>
		/// Checks that each kind of Ambassador talks with an Elsa about its own craft in the first script, and only then
		/// </summary>
		[Fact]
		public void ElsaTalksGoByTheAmbassadorsKind()
		{
			foreach (int kind in new[] { PCDvergrMage.Fire, PCDvergrMage.Ice, PCDvergrMage.Support })
			{
				foreach (bool elsa in new[] { false, true })
				{
					EnvoyCouncilSpeech.Facts facts = new EnvoyCouncilSpeech.Facts { Elsa = elsa, MageMark = EnvoyCouncilSpeech.MageMarkOf(kind), HasMage = true, HasSpouse = true };
					List<string> firsts = Had(0, facts).ConvertAll((List<EnvoyCouncilSpeech.Line> talk) => talk[0].Text);
					Assert.Equal(elsa && kind == PCDvergrMage.Fire, firsts.Exists((string line) => line.StartsWith("I am a fire mage")));
					Assert.Equal(elsa && kind == PCDvergrMage.Ice, firsts.Exists((string line) => line.StartsWith("I work with ice")));
					Assert.Equal(elsa && kind == PCDvergrMage.Support, firsts.Exists((string line) => line.StartsWith("I can mend a wound")));
				}
			}
			Assert.Equal("", EnvoyCouncilSpeech.MageMarkOf(PCDvergrMage.None));
		}

		/// <summary>
		/// Checks that a visit never follows the script the city's last visit followed, every other script being picked,
		/// and any script when there was no last visit
		/// </summary>
		[Fact]
		public void PickScriptSkipsTheLastOne()
		{
			int count = EnvoyCouncilSpeech.Scripts.Length;
			Assert.True(count >= 3);
			for (int last = -1; last < count; last++)
			{
				HashSet<int> picked = new HashSet<int>();
				for (int i = 0; i <= 100; i++)
				{
					int script = EnvoyCouncilSpeech.PickScript(last, i / 100f);
					Assert.InRange(script, 0, count - 1);
					Assert.NotEqual(last, script);
					picked.Add(script);
				}
				Assert.Equal(((last < 0) ? count : count - 1), picked.Count);
			}
		}

		/// <summary>
		/// Checks that the next talk is found from a place on, skipping those that don't fit, and none once the script
		/// is done
		/// </summary>
		[Fact]
		public void NextTalkGoesOnAndEnds()
		{
			EnvoyCouncilSpeech.Facts facts = new EnvoyCouncilSpeech.Facts { MageMark = EnvoyCouncilSpeech.FireMageMark, HasMage = true, HasSpouse = true };
			Assert.Equal(0, EnvoyCouncilSpeech.NextTalk(0, 0, facts, Names, out List<EnvoyCouncilSpeech.Line> first));
			Assert.NotNull(first);
			// A talk for an Elsa is skipped with a Jarl who isn't one
			int elsaTalk = System.Array.FindIndex(EnvoyCouncilSpeech.Scripts[0], (string[] talk) => talk[0].Contains(EnvoyCouncilSpeech.ElsaMark));
			Assert.True(EnvoyCouncilSpeech.NextTalk(0, elsaTalk, facts, Names, out List<EnvoyCouncilSpeech.Line> _) > elsaTalk);
			facts.Elsa = true;
			Assert.Equal(elsaTalk, EnvoyCouncilSpeech.NextTalk(0, elsaTalk, facts, Names, out List<EnvoyCouncilSpeech.Line> _));
			Assert.Equal(-1, EnvoyCouncilSpeech.NextTalk(0, EnvoyCouncilSpeech.Scripts[0].Length, facts, Names, out List<EnvoyCouncilSpeech.Line> none));
			Assert.Null(none);
			Assert.Equal(-1, EnvoyCouncilSpeech.NextTalk(-1, 0, facts, Names, out List<EnvoyCouncilSpeech.Line> _));
		}
	}
}
