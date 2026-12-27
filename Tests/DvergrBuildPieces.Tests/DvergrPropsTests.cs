using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace DvergrBuildPieces.Tests
{
	/// <summary>
	/// Tests the table of Dvergr props built as they are - a built prop is known by its game prefab alone, and its copy
	/// on the hammer by its own name
	/// </summary>
	public class DvergrPropsTests
	{
		/// <summary>
		/// The pieces that are game props
		/// </summary>
		/// <returns>The props</returns>
		private static List<DvergrPieces.Kind> Props()
		{
			return(DvergrPieces.Kinds.Where(kind => kind.Prop != null).ToList());
		}

		[Fact]
		public void EachGamePropIsOnePiece()
		{
			List<string> sources = DvergrPieces.Kinds.Where(kind => !kind.Town).Select(kind => kind.Source).ToList();
			foreach (DvergrPieces.Kind prop in Props())
			{
				Assert.Equal(1, sources.Count(source => source == prop.Source));
			}
		}

		[Fact]
		public void EachCopyHasItsOwnNameHoldingDvergr()
		{
			List<string> names = DvergrPieces.Kinds.Select(kind => kind.PrefabName).ToList();
			Assert.Equal(names.Count, names.Distinct().Count());
			foreach (DvergrPieces.Kind prop in Props())
			{
				Assert.True(DvergrCategory.IsDvergr(prop.PrefabName), prop.PrefabName);
			}
		}

		[Fact]
		public void EachPropCostsSomething()
		{
			foreach (DvergrPieces.Kind prop in Props())
			{
				Assert.NotEmpty(prop.Prop.Cost);
				Assert.All(prop.Prop.Cost, price => Assert.True(price.Amount > 0, prop.PrefabName));
			}
		}

		/// <summary>
		/// Checks that a large pole on the tall marble column stands on the center of its top, their snap points together
		/// </summary>
		[Fact]
		public void ALargePoleStandsInTheMiddleOfTheMarbleColumn()
		{
			UnityEngine.Vector3[] column = BorrowedSnapPoints.addedAt["blackmarble_column_3"];
			UnityEngine.Vector3 poleBottom = BorrowedSnapPoints.addedAt["dvergrprops_wood_pole"].Single(point => point.y < 0f);
			UnityEngine.Vector3 center = column.Single(point => point.y > 0f && point.x == 0f && point.z == 0f);
			Assert.Equal(6f, (center - poleBottom).y, 3);
		}

		/// <summary>
		/// Checks that a 2x2x2 black marble block lines up with the tall marble column on top of it and under it, all 4
		/// corners together, and that no corner is near enough the center for a pole to snap to either from one spot
		/// </summary>
		/// <param name="blockMiddle">How high the block's middle is over the column's, in meters</param>
		[Theory]
		[InlineData(5f)]
		[InlineData(-5f)]
		public void AMarbleBlockLinesUpWithTheMarbleColumn(float blockMiddle)
		{
			const float SnapDistance = 0.5f;
			UnityEngine.Vector3[] column = BorrowedSnapPoints.addedAt["blackmarble_column_3"];
			List<UnityEngine.Vector3> corners = column.Where(point => point.x != 0f || point.z != 0f).ToList();
			float face = blockMiddle - System.Math.Sign(blockMiddle);
			foreach (float x in new[] { -1f, 1f })
			{
				foreach (float z in new[] { -1f, 1f })
				{
					Assert.Single(corners, corner => corner == new UnityEngine.Vector3(x, face, z));
				}
			}
			Assert.Equal(8, corners.Count);
			Assert.All(corners, corner => Assert.True(new UnityEngine.Vector2(corner.x, corner.z).magnitude > 2f * SnapDistance));
		}

		/// <summary>
		/// Checks that large beams laid across two others by their snap points make the grid the harbor blueprints use - 1
		/// meter apart and on past the ends of the two, 4.2 meters between the two, resting on them
		/// </summary>
		[Fact]
		public void LargeBeamsLaidAcrossTwoMakeADeck()
		{
			UnityEngine.Vector3[] beam = BorrowedSnapPoints.addedAt["dvergrprops_wood_beam"];
			List<UnityEngine.Vector3> tops = beam.Where(point => point.y > 0f).OrderBy(point => point.x).ToList();
			List<UnityEngine.Vector3> bottoms = beam.Where(point => point.y < 0f).OrderBy(point => point.x).ToList();
			List<UnityEngine.Vector3> ends = beam.Where(point => point.y == 0f).OrderBy(point => point.x).ToList();
			Assert.Equal(6, tops.Count);
			Assert.Equal(2, bottoms.Count);
			Assert.Equal(2, ends.Count);
			Assert.All(beam, point => Assert.Equal(0f, point.z));
			for (int i = 1; i < tops.Count; i++)
			{
				Assert.Equal(1f, tops[i].x - tops[i - 1].x, 3);
			}
			float length = ends[1].x - ends[0].x;
			Assert.Equal(1f, tops[0].x + length - tops[5].x, 3);
			Assert.Equal(4.2f, bottoms[1].x - bottoms[0].x, 3);
			Assert.Equal(0f, bottoms[0].x + bottoms[1].x, 3);
			Assert.All(tops, top => Assert.All(bottoms, bottom => Assert.Equal(0.8f, top.y - bottom.y, 3)));
		}

		/// <summary>
		/// Checks that the tall marble column costs black marble at a stonecutter, and has no Dvergr Town copy
		/// </summary>
		[Fact]
		public void TheMarbleColumnIsBuiltFromMarble()
		{
			DvergrPieces.Kind column = DvergrPieces.Kinds.Single(kind => kind.Source == "blackmarble_column_3");
			DvergrProps.Price price = Assert.Single(column.Prop.Cost);
			Assert.Equal("BlackMarble", price.Item);
			Assert.Equal("piece_stonecutter", column.Prop.Station);
			Assert.False(DvergrPieces.IsDvergrWood(column));
		}

		[Fact]
		public void OnlyTheChairsAndStoolsAreSeats()
		{
			Assert.Equal(new[] { "DvergrTownChair", "DvergrTownStool", "DvergrWoodChair", "DvergrWoodStool" }, Props().Where(kind => kind.Prop.Seat.HasValue).Select(kind => kind.PrefabName).OrderBy(name => name, System.StringComparer.Ordinal));
		}

		[Fact]
		public void HoldsASittersFeetHalfAMeterBelowTheSeat()
		{
			UnityEngine.Vector3 point = PropSeat.Point(0.375f, 0.05f);
			Assert.Equal(-0.125f, point.y, 3);
			Assert.Equal(0.05f, point.z, 3);
		}

		/// <summary>
		/// Checks that only the demisters have a ball, and that one hung from the ceiling of the black marble post's opening
		/// shows all of it - its top under the marble, its bottom over the opening's floor
		/// </summary>
		[Fact]
		public void ADemistersBallShowsInTheMarblePost()
		{
			const float Ceiling = 4.25f;
			const float MarbleCeiling = 4.238f;
			const float MarbleFloor = 3.232f;
			List<DvergrPieces.Kind> demisters = Props().Where(kind => kind.Prop.BallRadius > 0f).ToList();
			Assert.Equal(new[] { "dverger_demister", "dverger_demister_large" }, demisters.Select(kind => kind.Source));
			Assert.All(demisters, kind =>
			{
				float middle = Ceiling - PropBall.Gap - kind.Prop.BallRadius;
				Assert.True(middle + kind.Prop.BallRadius < MarbleCeiling);
				Assert.True(middle - kind.Prop.BallRadius > MarbleFloor);
			});
		}

		/// <summary>
		/// Checks that only the large demister takes another prop's sound, the regular one's, and that it can be heard
		/// </summary>
		[Fact]
		public void TheLargeDemisterSoundsLikeTheRegularOne()
		{
			DvergrPieces.Kind large = Assert.Single(Props(), kind => kind.Prop.SoundFrom != null);
			Assert.Equal("dverger_demister_large", large.Source);
			Assert.Equal("dverger_demister", large.Prop.SoundFrom);
			Assert.InRange(large.Prop.SoundVolume, 0.01f, 1f);
		}

		[Fact]
		public void PayPairsEachItemWithItsAmount()
		{
			DvergrProps.Price[] cost = DvergrPieces.Pay("YggdrasilWood", 8, "ScaleHide", 2);
			Assert.Equal(2, cost.Length);
			Assert.Equal("YggdrasilWood", cost[0].Item);
			Assert.Equal(8, cost[0].Amount);
			Assert.Equal("ScaleHide", cost[1].Item);
			Assert.Equal(2, cost[1].Amount);
		}

		[Fact]
		public void LinkNamesThePrefabACopyPlaces()
		{
			Assert.Equal("TreasureChest_dvergrtower", Link.PlacedPrefab("DvergrWoodChest"));
			Assert.Equal("TreasureChest_dvergrtower", Link.PlacedPrefab("DvergrTownChest"));
			Assert.Equal("wood_beam", Link.PlacedPrefab("DvergrWoodBeam"));
			Assert.Null(Link.PlacedPrefab("piece_chest_wood"));
		}

		/// <summary>
		/// Checks that each painted prop comes as a Dvergr Wood piece and a Dvergr Town one, named to match
		/// </summary>
		[Fact]
		public void PaintedPropsComeInBothWoods()
		{
			List<DvergrPieces.Kind> painted = Props().Where(kind => kind.Prop.BothWoods).ToList();
			string[] names = { "Bed", "Chair", "Stool", "Table", "Shelf", "Barrel", "Crate", "Chest", "Chest (Large)" };
			Assert.Equal(names.Select(name => "Dvergr Wood " + name), painted.Where(kind => !kind.Town).Select(kind => kind.DisplayName));
			Assert.Equal(names.Select(name => "Dvergr Town " + name), painted.Where(kind => kind.Town).Select(kind => kind.DisplayName));
		}

		/// <summary>
		/// Checks that the painted props come after all the other Dvergr wood pieces on the hammer
		/// </summary>
		[Fact]
		public void PaintedPropsFollowTheDvergrWoodPieces()
		{
			List<DvergrPieces.Kind> wood = DvergrPieces.Kinds.Where(DvergrPieces.IsDvergrWood).ToList();
			int first = wood.FindIndex(kind => kind.Prop != null && kind.Prop.BothWoods);
			Assert.True(first > 0);
			Assert.All(wood.Skip(first), kind => Assert.True(kind.Prop != null && kind.Prop.BothWoods, kind.PrefabName));
			Assert.DoesNotContain(wood, kind => kind.PrefabName == "DvergrBanner");
		}

		[Fact]
		public void PiecesKeptForThoseBuiltLeaveTheHammerForAPieceOfTheirName()
		{
			foreach (DvergrPieces.Kind old in DvergrPieces.Kinds.Where(kind => kind.OffHammer))
			{
				Assert.Contains(DvergrPieces.Kinds, kind => !kind.OffHammer && kind.DisplayName == old.DisplayName);
			}
		}
	}
}
