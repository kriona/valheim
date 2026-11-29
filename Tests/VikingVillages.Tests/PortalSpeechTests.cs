using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Kriona.Vikings;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what vikings say walking past a portal and as someone comes through one - which lines they pick, which
	/// tokens the lines use and how they read once filled in - and how long a portal goes before it's talked about again
	/// </summary>
	public class PortalSpeechTests
	{
		/// <summary>
		/// Any token in a line
		/// </summary>
		private static readonly Regex Token = new Regex("\\{[^}]*\\}");

		/// <summary>
		/// Lists every line said walking past a portal
		/// </summary>
		/// <returns>The lines</returns>
		private static List<string> WalkLines()
		{
			List<string> lines = new List<string>(PortalSpeech.WalkLines);
			lines.AddRange(PortalSpeech.SameBiomeLines);
			lines.AddRange(PortalSpeech.LinkedLines);
			lines.AddRange(PortalSpeech.BiomeLines.Values.SelectMany((string[] own) => own));
			return(lines);
		}

		/// <summary>
		/// Lists every line said as someone comes through a portal
		/// </summary>
		/// <returns>The lines</returns>
		private static List<string> ArrivalLines()
		{
			return(PortalSpeech.KnownArrivalLines.Concat(PortalSpeech.StrangerArrivalLines).Concat(PortalSpeech.VikingArrivalLines).ToList());
		}

		/// <summary>
		/// Checks that the lines use only the tokens they're filled in at, never start with one, and the lines naming a
		/// village or a player always do
		/// </summary>
		[Fact]
		public void LinesUseOnlyTheirTokens()
		{
			foreach (string line in WalkLines())
			{
				foreach (Match token in Token.Matches(line))
				{
					Assert.True(token.Value == PortalSpeech.BiomeToken || token.Value == PortalSpeech.LinkedToken, "\"" + line + "\" has " + token.Value);
				}
				Assert.False(line.StartsWith("{"), line);
			}
			foreach (string line in ArrivalLines())
			{
				foreach (Match token in Token.Matches(line))
				{
					Assert.Equal(PortalSpeech.PlayerToken, token.Value);
				}
			}
			Assert.All(PortalSpeech.LinkedLines, (string line) => Assert.Contains(PortalSpeech.LinkedToken, line));
			Assert.All(PortalSpeech.KnownArrivalLines, (string line) => Assert.Contains(PortalSpeech.PlayerToken, line));
			Assert.All(PortalSpeech.WalkLines.Concat(PortalSpeech.SameBiomeLines), (string line) => Assert.Contains(PortalSpeech.BiomeToken, line));
		}

		/// <summary>
		/// Checks that every biome a portal can lead to has lines of its own
		/// </summary>
		[Fact]
		public void EveryBiomeHasLines()
		{
			foreach (Heightmap.Biome biome in new[] { Heightmap.Biome.Meadows, Heightmap.Biome.BlackForest, Heightmap.Biome.Swamp, Heightmap.Biome.Mountain, Heightmap.Biome.Plains, Heightmap.Biome.Mistlands, Heightmap.Biome.AshLands, Heightmap.Biome.DeepNorth, Heightmap.Biome.Ocean })
			{
				Assert.True(PortalSpeech.BiomeLines.ContainsKey(biome) && PortalSpeech.BiomeLines[biome].Length > 0, biome + " has no lines");
			}
		}

		/// <summary>
		/// Checks that walking past its village's own portal, a viking names the village on its other side on a low
		/// roll, and talks about the biome otherwise - a line of the biome's own or any portal's by the roll, or one about
		/// staying in the same biome when it leads there
		/// </summary>
		[Fact]
		public void WalkByPicksByTheRolls()
		{
			string linked = PortalSpeech.WalkBy(Heightmap.Biome.AshLands, Heightmap.Biome.Plains, "Eikvik", 0f, 0f);
			Assert.Contains("Eikvik", linked);
			Assert.DoesNotContain("{", linked);
			string own = PortalSpeech.WalkBy(Heightmap.Biome.AshLands, Heightmap.Biome.Plains, "Eikvik", PortalSpeech.LinkedChance, 0f);
			Assert.Contains(own, PortalSpeech.BiomeLines[Heightmap.Biome.AshLands]);
			string any = PortalSpeech.WalkBy(Heightmap.Biome.AshLands, Heightmap.Biome.Plains, "", PortalSpeech.BiomeChance, 0f);
			Assert.Equal(PortalSpeech.WalkLines[0].Replace(PortalSpeech.BiomeToken, "the Ashlands"), any);
			string same = PortalSpeech.WalkBy(Heightmap.Biome.Plains, Heightmap.Biome.Plains, "", 0.99f, 0f);
			Assert.Equal(PortalSpeech.SameBiomeLines[0].Replace(PortalSpeech.BiomeToken, "the Plains"), same);
		}

		/// <summary>
		/// Checks that a player the viking knows is named as they come through, a stranger isn't, and vikings coming
		/// through get their own lines
		/// </summary>
		[Fact]
		public void ArrivalsNameWhoTheyKnow()
		{
			string known = PortalSpeech.Arrival(false, "Astrid", 0f);
			Assert.Contains("Astrid", known);
			Assert.DoesNotContain("{", known);
			Assert.Contains(PortalSpeech.Arrival(false, "", 0.5f), PortalSpeech.StrangerArrivalLines);
			Assert.Contains(PortalSpeech.Arrival(true, "Astrid", 0.99f), PortalSpeech.VikingArrivalLines);
		}

		/// <summary>
		/// Checks that a name that reads like a token is said as it was given
		/// </summary>
		[Fact]
		public void NamesLikeTokensAreSaidAsGiven()
		{
			Assert.Equal("Strange to think {player} is just the other side of that.", PortalSpeech.Fill("Strange to think {linked} is just the other side of that.", "the Plains", "{player}", "Bo"));
			Assert.Equal("{biome}! Back through the portal, are you?", PortalSpeech.Fill("{player}! Back through the portal, are you?", "", "", "{biome}"));
		}

		/// <summary>
		/// Checks that a portal isn't talked about again until Cooldown seconds after it last was, and one never talked
		/// about can be
		/// </summary>
		[Fact]
		public void PortalCoolsDownForAMinute()
		{
			long now = NetTime.Ticks(1000f);
			Assert.True(PortalRemarks.Cooled(0L, now));
			Assert.False(PortalRemarks.Cooled(now - NetTime.Ticks(PortalRemarks.Cooldown - 1f), now));
			Assert.True(PortalRemarks.Cooled(now - NetTime.Ticks(PortalRemarks.Cooldown), now));
		}
	}
}
