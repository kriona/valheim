using System.Reflection;
using System.Text.RegularExpressions;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the dvergr vikings' lines - plain text, with only the tokens each table fills in
	/// </summary>
	public class DvergrSpeechTests
	{
		/// <summary>
		/// The tables said wherever a viking was hired that have lines of their own for the Mistlands and the Ashlands
		/// beside them, whose lines are counted with those (see EachBiomeHasLinesOfItsOwn)
		/// </summary>
		private static readonly System.Collections.Generic.HashSet<string> SplitTables = new System.Collections.Generic.HashSet<string> { "DayFirstGreetings", "NightFirstGreetings", "DayGreetings", "NightGreetings", "DayChat", "NightChat", "SpotLines" };

		/// <summary>
		/// The tables of lines, with the most format arguments each fills in - none for lines said as they are
		/// </summary>
		public static TheoryData<string, int> Tables()
		{
			return(new TheoryData<string, int>
			{
				{ "DayFirstGreetings", 0 },
				{ "MistDayFirstGreetings", 0 },
				{ "AshDayFirstGreetings", 0 },
				{ "NightFirstGreetings", 0 },
				{ "MistNightFirstGreetings", 0 },
				{ "AshNightFirstGreetings", 0 },
				{ "Introductions", 1 },
				{ "DayGreetings", 1 },
				{ "MistDayGreetings", 1 },
				{ "AshDayGreetings", 1 },
				{ "NightGreetings", 1 },
				{ "MistNightGreetings", 1 },
				{ "AshNightGreetings", 1 },
				{ "DayChat", 1 },
				{ "MistDayChat", 1 },
				{ "AshDayChat", 1 },
				{ "NightChat", 1 },
				{ "MistNightChat", 1 },
				{ "AshNightChat", 1 },
				{ "BusyChat", 0 },
				{ "SpotLines", 1 },
				{ "MistSpotLines", 1 },
				{ "AshSpotLines", 1 },
				{ "HelpLines", 0 },
				{ "ProudLines", 2 },
				{ "PowerUseLines", 1 },
				{ "PowerLines", 2 }
			});
		}

		/// <summary>
		/// Checks that every line of a table is plain text, with no dash but the hyphen and no ellipsis character, fills
		/// in only the arguments the table has, and formats without throwing - and that a table has at least 3 lines,
		/// but for one counted with the lines of its biome
		/// </summary>
		/// <param name="name">The table's field name</param>
		/// <param name="arguments">How many arguments it fills in</param>
		[Theory]
		[MemberData(nameof(Tables))]
		public void LinesAreCleanAndFormat(string name, int arguments)
		{
			string[] lines = Table(name);
			bool split = (SplitTables.Contains(name) || name.StartsWith("Mist") || name.StartsWith("Ash"));
			Assert.NotEmpty(lines);
			Assert.True(split || lines.Length >= 3, name + " has fewer than 3 lines");
			Regex token = new Regex("\\{([^}]*)\\}");
			foreach (string line in lines)
			{
				foreach (char c in line)
				{
					Assert.True(c < 128, name + " has a character that isn't plain text: " + line);
				}
				foreach (Match match in token.Matches(line))
				{
					Assert.True(int.TryParse(match.Groups[1].Value, out int index) && index < arguments, name + " fills in " + match.Value + ": " + line);
				}
				if (arguments > 0)
				{
					string formatted = string.Format(line, "Astrid", "Forsaken");
					Assert.DoesNotContain("{", formatted);
				}
			}
		}

		/// <summary>
		/// Gets one of the tables of lines by its field name
		/// </summary>
		/// <param name="name">The table's field name</param>
		/// <returns>Its lines</returns>
		private static string[] Table(string name)
		{
			FieldInfo field = typeof(DvergrSpeech).GetField(name, BindingFlags.NonPublic | BindingFlags.Static);
			Assert.NotNull(field);
			return((string[])field.GetValue(null));
		}

		/// <summary>
		/// Checks that a viking hired in the Mistlands and one hired in the Ashlands each have at least 3 lines to pick
		/// from in every list that has lines of its own for each, with only its own biome's among them
		/// </summary>
		/// <param name="name">The list's field name, the lines said wherever it was hired</param>
		[Theory]
		[InlineData("DayFirstGreetings")]
		[InlineData("NightFirstGreetings")]
		[InlineData("DayGreetings")]
		[InlineData("NightGreetings")]
		[InlineData("DayChat")]
		[InlineData("NightChat")]
		[InlineData("SpotLines")]
		public void EachBiomeHasLinesOfItsOwn(string name)
		{
			string[] shared = Table(name);
			string[] mist = Table("Mist" + name);
			string[] ash = Table("Ash" + name);
			string[] mistlands = DvergrSpeech.Lines(shared, mist, ash, false);
			string[] ashlands = DvergrSpeech.Lines(shared, mist, ash, true);
			Assert.True(mistlands.Length >= 3, name + " has fewer than 3 lines in the Mistlands");
			Assert.True(ashlands.Length >= 3, name + " has fewer than 3 lines in the Ashlands");
			foreach (string line in ash)
			{
				Assert.DoesNotContain(line, mistlands);
				Assert.Contains(line, ashlands);
			}
			foreach (string line in mist)
			{
				Assert.DoesNotContain(line, ashlands);
			}
			foreach (string line in ashlands)
			{
				Assert.DoesNotContain("mist", line.ToLowerInvariant());
				Assert.DoesNotContain("seeker", line.ToLowerInvariant());
				Assert.DoesNotContain("wisp", line.ToLowerInvariant());
				Assert.DoesNotContain("fog", line.ToLowerInvariant());
			}
		}

		/// <summary>
		/// Checks that every introduction a viking adds to a stranger's greeting gives its name
		/// </summary>
		[Fact]
		public void IntroductionsNameTheViking()
		{
			FieldInfo field = typeof(DvergrSpeech).GetField("Introductions", BindingFlags.NonPublic | BindingFlags.Static);
			string[] introductions = (string[])field.GetValue(null);
			foreach (string line in introductions)
			{
				Assert.Contains("{0}", line);
			}
		}
	}
}
