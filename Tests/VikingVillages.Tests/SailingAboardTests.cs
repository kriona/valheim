using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a Sailing ship works out for the players on board - the biome their armor keeps them safe in, the
	/// points along its way it looks for land from - and that its Vikings' lines fill in
	/// </summary>
	public class SailingAboardTests
	{
		/// <summary>
		/// Checks that a piece of armor belongs to the first biome whose Vikings wear it, or to one the gear tables leave
		/// out, and to none when it's no armor of any biome
		/// </summary>
		/// <param name="prefab">The piece's prefab name</param>
		/// <param name="expected">Its biome, by VikingGear's order</param>
		[Theory]
		[InlineData("ArmorLeatherChest", 0)]
		[InlineData("CapeTrollHide", 1)]
		[InlineData("HelmetRoot", 2)]
		[InlineData("ArmorFenringLegs", 3)]
		[InlineData("CapeWolf", 3)]
		[InlineData("CapeLox", 4)]
		[InlineData("ArmorMageChest", 5)]
		[InlineData("CapeFeather", 5)]
		[InlineData("HelmetFlametal", 6)]
		[InlineData("CapeDeepNorth", 7)]
		[InlineData("HelmetYule", -1)]
		[InlineData("", -1)]
		public void ArmorBelongsToItsBiome(string prefab, int expected)
		{
			Assert.Equal(expected, SailingRules.ArmorBiome(prefab));
		}

		/// <summary>
		/// Checks that a player is safe up to the biome of their best piece of armor, and in the Meadows wearing none
		/// </summary>
		[Fact]
		public void SafeByTheBestPiece()
		{
			Assert.Equal(0, SailingRules.SafeBiome(new string[0]));
			Assert.Equal(0, SailingRules.SafeBiome(new[] { "HelmetYule" }));
			Assert.Equal(4, SailingRules.SafeBiome(new[] { "ArmorLeatherChest", "CapeLox", "HelmetRoot" }));
			Assert.Equal(3, SailingRules.SafeBiome(new[] { "ArmorBronzeLegs", "CapeWolf" }));
		}

		/// <summary>
		/// Checks that the points along a way come every step, with how far along each is, from its first point to its last
		/// </summary>
		[Fact]
		public void PointsAlongAWay()
		{
			List<Vector3> way = new List<Vector3> { new Vector3(0f, 30f, 0f), new Vector3(250f, 30f, 0f), new Vector3(250f, 30f, 120f) };
			List<KeyValuePair<float, Vector3>> points = SailingRules.Along(way, 100f);
			Assert.Equal(new[] { 0f, 100f, 200f, 300f, 370f }, points.ConvertAll((KeyValuePair<float, Vector3> point) => point.Key).ToArray());
			Assert.Equal(new Vector3(0f, 0f, 0f), points[0].Value);
			Assert.Equal(new Vector3(250f, 0f, 50f), points[3].Value);
			Assert.Equal(new Vector3(250f, 0f, 120f), points[4].Value);
		}

		/// <summary>
		/// Checks that a way of one point is just that point, and no way has no points
		/// </summary>
		[Fact]
		public void PointsAlongNoWay()
		{
			Assert.Empty(SailingRules.Along(new List<Vector3>(), 100f));
			Assert.Single(SailingRules.Along(new List<Vector3> { new Vector3(5f, 0f, 5f) }, 100f));
		}

		/// <summary>
		/// Checks that every line of a Sailing ship's Vikings fills in with a player's name and what else it names
		/// </summary>
		[Fact]
		public void LinesFillIn()
		{
			string[][] tables =
			{
				SailingSpeech.PassingLines, SailingSpeech.ClimbAboardLines, SailingSpeech.WelcomeLines, SailingSpeech.BossLines,
				SailingSpeech.VillageLines, SailingSpeech.CityLines, SailingSpeech.VoyageLines, SailingSpeech.LastLandLines,
				SailingSpeech.NoLandLines, SailingSpeech.AshoreLines, SailingSpeech.LuckLines, SailingSpeech.SailOnLines,
				SailingSpeech.ValhallaLines, SailingSpeech.OverboardLines, SailingSpeech.AskRescueLines,
				SailingSpeech.WelfareLines, SailingSpeech.GiveUpLines, SailingSpeech.LeviathanLines,
				SailingSpeech.KnownGreetings, SailingSpeech.WreckGreetings, SailingSpeech.WreckAnswers,
				SailingSpeech.StrangerGreetings, SailingSpeech.WreckStrangerGreetings, SailingSpeech.RebuildLines
			};
			foreach (string[] lines in tables)
			{
				Assert.NotEmpty(lines);
				foreach (string line in lines)
				{
					string filled = SailingSpeech.Fill(line, "Ragna", "Skalavik");
					Assert.DoesNotContain("{", filled);
				}
			}
		}

		/// <summary>
		/// Checks that no line a crew says to a player names them when the one saying it doesn't know them, calling them a
		/// traveler instead
		/// </summary>
		[Fact]
		public void StrangersAreNotNamed()
		{
			string[][] tables =
			{
				SailingSpeech.ClimbAboardLines, SailingSpeech.WelcomeLines, SailingSpeech.BossLines, SailingSpeech.VillageLines,
				SailingSpeech.CityLines, SailingSpeech.VoyageLines, SailingSpeech.LastLandLines, SailingSpeech.NoLandLines,
				SailingSpeech.AshoreLines, SailingSpeech.LuckLines, SailingSpeech.OverboardLines, SailingSpeech.AskRescueLines,
				SailingSpeech.WelfareLines, SailingSpeech.GiveUpLines, SailingSpeech.LeviathanLines, SailingSpeech.WreckAnswers
			};
			foreach (string[] lines in tables)
			{
				foreach (string line in lines)
				{
					string filled = SailingSpeech.Fill(line, "Ragna", "Skalavik", false);
					Assert.DoesNotContain("Ragna", filled);
					Assert.DoesNotContain("{", filled);
					if (line.Contains("{0}"))
					{
						Assert.Contains(VikingSpeech.Stranger, filled, System.StringComparison.OrdinalIgnoreCase);
					}
				}
			}
		}

		/// <summary>
		/// Checks that a crew's greetings to a player they know name them, and those to a stranger don't, since they don't
		/// know it yet
		/// </summary>
		[Fact]
		public void GreetingsNameOnlyKnownPlayers()
		{
			foreach (string[] lines in new[] { SailingSpeech.KnownGreetings, SailingSpeech.WreckGreetings, SailingSpeech.WreckAnswers })
			{
				foreach (string line in lines)
				{
					Assert.Contains("{0}", line);
				}
			}
			foreach (string[] lines in new[] { SailingSpeech.StrangerGreetings, SailingSpeech.WreckStrangerGreetings })
			{
				foreach (string line in lines)
				{
					Assert.DoesNotContain("{", line);
				}
			}
		}

		/// <summary>
		/// Checks that every line about a boss, a village or a city names it
		/// </summary>
		[Fact]
		public void TopicLinesNameTheirTopic()
		{
			foreach (string[] lines in new[] { SailingSpeech.BossLines, SailingSpeech.VillageLines, SailingSpeech.CityLines })
			{
				Assert.All(lines, (string line) => Assert.Contains("{1}", line));
			}
		}
	}
}
