using System;
using Xunit;

namespace CreatureMarker.Tests
{
	/// <summary>
	/// Tests All Pickables' true/false/treasure value and which items count as treasure
	/// </summary>
	public class PickableModeTests
	{
		[Theory]
		[InlineData("true", "All")]
		[InlineData("False", "Off")]
		[InlineData("Treasure", "Treasure")]
		[InlineData(" treasure ", "Treasure")]
		public void ValuesParseIgnoringCase(string text, string expected)
		{
			Assert.Equal(Enum.Parse<PickableMode>(expected), PickableModes.Parse(text));
		}

		[Theory]
		[InlineData(null)]
		[InlineData("")]
		[InlineData("inherit")]
		[InlineData("gold")]
		public void OtherValuesDontParse(string text)
		{
			Assert.Null(PickableModes.Parse(text));
		}

		[Fact]
		public void EachModeReadsBackAsWritten()
		{
			foreach (PickableMode mode in Enum.GetValues<PickableMode>())
			{
				Assert.Equal(mode, PickableModes.Parse(PickableModes.Format(mode)));
			}
		}

		[Fact]
		public void ModesAreWrittenAsTrueFalseAndTreasure()
		{
			Assert.Equal("true", PickableModes.Format(PickableMode.All));
			Assert.Equal("false", PickableModes.Format(PickableMode.Off));
			Assert.Equal("treasure", PickableModes.Format(PickableMode.Treasure));
		}

		[Theory]
		[InlineData("Coins", 1)]
		[InlineData("Ruby", 20)]
		[InlineData("AmberPearl", 10)]
		[InlineData("SilverNecklace", 30)]
		[InlineData("SurtlingCore", 0)]
		[InlineData("BlackCore", 0)]
		[InlineData("MoltenCore", 0)]
		[InlineData("FrostCore", 0)]
		public void ValuablesAndCoresAreTreasure(string prefabName, int value)
		{
			Assert.True(PickableModes.IsTreasureItem(prefabName, value));
		}

		[Theory]
		[InlineData("Raspberry")]
		[InlineData("Flint")]
		[InlineData("Crystal")]
		[InlineData("BoneFragments")]
		[InlineData(null)]
		public void ItemsWithoutValueArentTreasure(string prefabName)
		{
			Assert.False(PickableModes.IsTreasureItem(prefabName, 0));
		}
	}
}
