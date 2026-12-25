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
			Assert.Equal("TreasureChest_dvergrtower", Link.PlacedPrefab("DvergrChest"));
			Assert.Equal("wood_beam", Link.PlacedPrefab("DvergrWoodBeam"));
			Assert.Null(Link.PlacedPrefab("piece_chest_wood"));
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
