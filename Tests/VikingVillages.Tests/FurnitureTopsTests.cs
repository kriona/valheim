using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which furniture a viking can end up stuck on top of, and when it stands on a piece's top
	/// </summary>
	public class FurnitureTopsTests
	{
		/// <summary>
		/// Checks that a viking counts as on top of a piece only with its feet at least Least above the piece's floor -
		/// like Alvar on a piece_bed02's top 0.5m up, but not one standing on the floor beside it, a little above or below
		/// </summary>
		/// <param name="feet">The height of the viking's feet</param>
		/// <param name="floor">The height of the floor the piece stands on</param>
		/// <param name="expected">Whether it's on top</param>
		[Theory]
		[InlineData(45.8f, 45.3f, true)]
		[InlineData(46.1f, 45.3f, true)]
		[InlineData(45.65f, 45.3f, true)]
		[InlineData(45.5f, 45.3f, false)]
		[InlineData(45.3f, 45.3f, false)]
		[InlineData(45.1f, 45.3f, false)]
		public void OnTopOnlyWellAboveItsFloor(float feet, float floor, bool expected)
		{
			Assert.Equal(expected, FurnitureTops.OnTop(feet, floor));
		}

		/// <summary>
		/// Checks that the tables count by their names, but not the crafting stations and other pieces named for one
		/// </summary>
		/// <param name="prefab">The piece's prefab name</param>
		/// <param name="expected">Whether it's a table</param>
		[Theory]
		[InlineData("piece_table", true)]
		[InlineData("piece_table_round", true)]
		[InlineData("piece_table_oak", true)]
		[InlineData("piece_blackmarble_table", true)]
		[InlineData("piece_preptable", false)]
		[InlineData("cauldron_ext3_butchertable", false)]
		[InlineData("piece_cartographytable", false)]
		[InlineData("piece_workbench", false)]
		[InlineData("piece_bench01", false)]
		[InlineData("", false)]
		[InlineData(null, false)]
		public void TablesByName(string prefab, bool expected)
		{
			Assert.Equal(expected, FurnitureTops.TableName(prefab));
		}
	}
}
