using System.Collections.Generic;
using Xunit;

namespace DvergrBuildPieces.Tests
{
	/// <summary>
	/// Tests how the Ranks setting is read and which rank a piece gets from it
	/// </summary>
	public class DepthRanksTests
	{
		/// <summary>
		/// Reads ranks, failing the test when any entry couldn't be read
		/// </summary>
		/// <param name="text">The setting's text</param>
		/// <returns>The ranks</returns>
		private static DepthRanks Read(string text)
		{
			List<string> problems = new List<string>();
			DepthRanks ranks = DepthRanks.Parse(text, problems);
			Assert.Empty(problems);
			return(ranks);
		}

		/// <summary>
		/// Checks that an empty setting leaves every piece at rank 0
		/// </summary>
		[Fact]
		public void EmptyLeavesEveryPieceAtZero()
		{
			Assert.Equal(0, Read("").RankOf("wood_beam"));
			Assert.Equal(0, Read(null).RankOf("wood_beam"));
		}

		/// <summary>
		/// Checks that named pieces get their ranks, whatever the case and with colons or equals signs, and others get 0
		/// </summary>
		[Fact]
		public void NamedPiecesGetTheirRanks()
		{
			DepthRanks ranks = Read("piece_dvergr_pole:2, wood_beam = 1; stone_wall_2x1:3");
			Assert.Equal(2, ranks.RankOf("piece_dvergr_pole"));
			Assert.Equal(1, ranks.RankOf("WOOD_BEAM"));
			Assert.Equal(3, ranks.RankOf("stone_wall_2x1"));
			Assert.Equal(0, ranks.RankOf("wood_floor"));
		}

		/// <summary>
		/// Checks that a name ending in * covers every prefab starting with what comes before it, the longest match
		/// winning, and that a piece's own name wins over any of them
		/// </summary>
		[Fact]
		public void StarsCoverPrefabsStartingAlike()
		{
			DepthRanks ranks = Read("darkwood*:1, darkwood_beam*:2, darkwood_beam_26:4");
			Assert.Equal(1, ranks.RankOf("darkwood_wall"));
			Assert.Equal(2, ranks.RankOf("darkwood_beam_45"));
			Assert.Equal(4, ranks.RankOf("darkwood_beam_26"));
			Assert.Equal(0, ranks.RankOf("wood_beam"));
		}

		/// <summary>
		/// Checks that entries on lines of their own are read too, a later entry for the same name taking its place
		/// </summary>
		[Fact]
		public void LaterEntriesWin()
		{
			DepthRanks ranks = Read("wood_beam:1\nwood_beam:3\r\nwood*:1\nwood*:2");
			Assert.Equal(3, ranks.RankOf("wood_beam"));
			Assert.Equal(2, ranks.RankOf("wood_floor"));
		}

		/// <summary>
		/// Checks that entries that can't be read are reported and left out, while the rest are still read
		/// </summary>
		[Fact]
		public void BadEntriesAreReportedAndLeftOut()
		{
			List<string> problems = new List<string>();
			DepthRanks ranks = DepthRanks.Parse("wood_beam, :2, *:1, wood_wall:high, stone_wall_2x1:2", problems);
			Assert.Equal(4, problems.Count);
			Assert.Equal(0, ranks.RankOf("wood_beam"));
			Assert.Equal(0, ranks.RankOf("wood_wall"));
			Assert.Equal(2, ranks.RankOf("stone_wall_2x1"));
		}

		/// <summary>
		/// Checks that a rank outside 0 to MaxRank is reported and kept to the nearest end
		/// </summary>
		[Fact]
		public void RanksOutOfRangeAreKeptInRange()
		{
			List<string> problems = new List<string>();
			DepthRanks ranks = DepthRanks.Parse("wood_beam:-1, wood_wall:99", problems);
			Assert.Equal(2, problems.Count);
			Assert.Equal(0, ranks.RankOf("wood_beam"));
			Assert.Equal(DepthRanks.MaxRank, ranks.RankOf("wood_wall"));
		}
	}
}
