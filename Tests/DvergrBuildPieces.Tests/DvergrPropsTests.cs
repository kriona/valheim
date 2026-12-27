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
			Assert.Equal(2, column.Length);
			Assert.All(column, point => Assert.True(point.x == 0f && point.z == 0f));
			UnityEngine.Vector3 pole = column.Single(point => point.y > 0f) - poleBottom;
			Assert.Equal(6f, pole.y, 3);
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
