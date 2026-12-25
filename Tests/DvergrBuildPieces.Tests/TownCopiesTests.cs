using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace DvergrBuildPieces.Tests
{
	/// <summary>
	/// Tests the tan Dvergr Town copies of the Dvergr wood pieces
	/// </summary>
	public class TownCopiesTests
	{
		/// <summary>
		/// Checks that every wall and roof cross that isn't curved has its icon drawn from its model, in both woods, and
		/// nothing else does
		/// </summary>
		[Fact]
		public void FlatWallsAreWallsAndRoofCrosses()
		{
			foreach (DvergrPieces.Kind kind in DvergrPieces.Kinds)
			{
				bool named = (kind.DisplayName != null && kind.Prop == null && kind.CurveSide == 0 && (kind.DisplayName.Contains(" Wall") || kind.DisplayName.Contains(" Roof Cross ")));
				Assert.Equal(named, DvergrPieces.IsFlatWall(kind));
			}
		}

		/// <summary>
		/// The Dvergr Town copies
		/// </summary>
		/// <returns>The copies</returns>
		private static List<DvergrPieces.Kind> Copies()
		{
			return(DvergrPieces.Kinds.Where(kind => kind.Town).ToList());
		}

		/// <summary>
		/// Checks that a curved wall's two ways of facing share one copy, named without either, for each height
		/// </summary>
		[Fact]
		public void CurvedWallsHaveOneCopyForBothFacings()
		{
			List<DvergrPieces.Kind> walls = Copies().Where(kind => kind.CurveSide != 0 && !kind.Beam).ToList();
			Assert.Equal(new[] { "DvergrTownWallCurved", "DvergrTownWallHalfCurved", "DvergrTownWallQuarterCurved" }, walls.Select(kind => kind.PrefabName));
			Assert.Equal(new[] { "Dvergr Town Wall Curved", "Dvergr Town Wall Half Curved", "Dvergr Town Wall Quarter Curved" }, walls.Select(kind => kind.DisplayName));
			Assert.All(DvergrPieces.Kinds.Where(kind => kind.CurveSide < 0), kind => Assert.False(kind.Town));
		}

		[Fact]
		public void EveryDvergrWoodPieceHasATanOne()
		{
			List<string> names = DvergrPieces.Kinds.Select(kind => kind.DisplayName).ToList();
			foreach (DvergrPieces.Kind kind in DvergrPieces.Kinds.Where(kind => !kind.OffHammer && kind.Group != DvergrPieces.TanGroup && kind.PrefabName.StartsWith("DvergrWood")))
			{
				Assert.True(kind.TownPiece != null || names.Contains(kind.DisplayName.Replace("Dvergr Wood", "Dvergr Town").Replace(" (Smooth Inside)", "").Replace(" (Smooth Outside)", "")), kind.PrefabName);
			}
		}

		[Fact]
		public void PiecesTheGameHasInTanGetNoCopy()
		{
			List<string> copied = Copies().Select(kind => kind.PrefabName).ToList();
			Assert.DoesNotContain("DvergrTownWall", copied);
			Assert.DoesNotContain("DvergrTownPole2", copied);
			Assert.DoesNotContain("DvergrTownHexagonalGate", copied);
			Assert.DoesNotContain("DvergrTownSpiralStairsLeft", copied);
			Assert.DoesNotContain("DvergrTownSpiralStairsRight", copied);
			Assert.Contains("DvergrTownSpiralStairsBaseLeft", copied);
			Assert.Contains("DvergrTownStairs", copied);
		}

		[Fact]
		public void CopiesLeaveWoodOutOfTheirNames()
		{
			foreach (DvergrPieces.Kind copy in Copies())
			{
				Assert.StartsWith("Dvergr Town ", copy.DisplayName);
				Assert.DoesNotContain("Wood", copy.DisplayName);
				Assert.DoesNotContain("Wood", copy.PrefabName);
			}
		}

		[Fact]
		public void EachSkinOfAGamePieceIsOnePiece()
		{
			List<string> marks = new List<string>();
			foreach (DvergrPieces.Kind kind in DvergrPieces.Kinds.Where(kind => !kind.OffHammer))
			{
				marks.Add(kind.Source + " " + kind.Skin);
				if (kind.CurveSide != 0)
				{
					// A curved wall's second half is marked with the next skin
					marks.Add(kind.Source + " " + (kind.Skin + 1));
				}
			}
			Assert.Equal(marks.Count, marks.Distinct().Count());
		}

		[Fact]
		public void SkinsStayWhatWorldsHold()
		{
			Assert.Equal(101, DvergrPieces.Kinds.Single(kind => kind.PrefabName == "DvergrTownBeam").Skin);
			Assert.Equal(110, DvergrPieces.Kinds.Single(kind => kind.PrefabName == "DvergrTownWallCurved").Skin);
			Assert.Equal(172, DvergrPieces.Kinds.Single(kind => kind.PrefabName == "DvergrTownSpiralStairsBaseRight").Skin);
			Assert.All(DvergrPieces.Kinds.Where(kind => !kind.Town), kind => Assert.True(kind.Skin + 1 < TownCopies.SkinOffset, kind.PrefabName));
		}

		[Fact]
		public void TanPiecesFollowTheDvergrWoodOrderWithTheRestLast()
		{
			List<string> order = TownCopies.Order(DvergrPieces.Kinds, DvergrPieces.TanGamePieces);
			List<string> matching = DvergrPieces.Kinds.Where(kind => !kind.OffHammer && kind.Group != DvergrPieces.TanGroup && kind.CurveSide >= 0 && kind.PrefabName.StartsWith("DvergrWood")).Select(kind => kind.TownPiece ?? kind.PrefabName.Replace("DvergrWood", "DvergrTown").Replace("Inside", "")).ToList();
			Assert.Equal(matching, order.Take(matching.Count));
			Assert.Equal(new[] { "DvergrWoodWall4x4", "DvergrWoodPoleLarge", "DvergrWoodBeamLarge", "piece_dvergr_stake_wall", "piece_dvergr_sharpstakes" }, order.Skip(matching.Count));
			Assert.Equal(order.IndexOf("DvergrTownStairs") + 1, order.IndexOf("piece_dvergr_spiralstair"));
			Assert.Equal(order.IndexOf("DvergrTownGate") + 1, order.IndexOf("piece_hexagonal_door"));
		}

		[Fact]
		public void TheGamesTanPiecesTakeTheirCopysPlace()
		{
			List<string> names = DvergrPieces.Kinds.Select(kind => kind.PrefabName).ToList();
			Assert.Equal(names.IndexOf("DvergrTownPole") + 1, names.IndexOf("DvergrPole"));
			Assert.Equal(names.IndexOf("DvergrTownWallHalf") + 1, names.IndexOf("DvergrWall"));
		}
	}
}
