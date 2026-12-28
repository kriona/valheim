using UnityEngine;
using Xunit;

namespace FlightOfTheValkyrie.Tests
{
	/// <summary>
	/// Tests the colors other mods add and how a valkyrie's saved color finds them
	/// </summary>
	public class AddedColorsTests
	{
		/// <summary>
		/// Adds two colors
		/// </summary>
		/// <returns>The colors</returns>
		private static AddedColors TealAndGold()
		{
			AddedColors colors = new AddedColors();
			Assert.Null(colors.Add("mymod.teal", "teal", new Color32(0, 160, 150, 255)));
			Assert.Null(colors.Add("othermod.gold", "gold", new Color32(255, 200, 40, 255)));
			return(colors);
		}

		[Fact]
		public void AddedColorsAreKept()
		{
			AddedColors colors = TealAndGold();
			Assert.Equal(2, colors.Count);
			Assert.Equal("gold", colors.Name(1));
			Assert.Equal("othermod.gold", colors.Id(1));
			Assert.Equal(200, colors.Target(1).g);
		}

		[Theory]
		[InlineData("mymod.teal", "other teal")]
		[InlineData("", "nameless")]
		[InlineData(null, "nameless")]
		[InlineData("mymod.blank", " ")]
		public void AColorNeedsItsOwnIdAndAName(string id, string name)
		{
			AddedColors colors = TealAndGold();
			Assert.NotNull(colors.Add(id, name, new Color32(1, 2, 3, 255)));
			Assert.Equal(2, colors.Count);
		}

		[Fact]
		public void TwoModsColorsCanShareAName()
		{
			AddedColors colors = TealAndGold();
			Assert.Null(colors.Add("othermod.teal", "teal", new Color32(1, 2, 3, 255)));
		}

		[Fact]
		public void AnAddedColorIsFoundByItsIdInWhateverOrderTheModsLoad()
		{
			AddedColors other = new AddedColors();
			other.Add("othermod.gold", "gold", new Color32(255, 200, 40, 255));
			int own = ValkyrieColors.Targets.Length;
			Assert.Equal(own + 1, ValkyrieColors.Resolve(3, "othermod.gold", TealAndGold()));
			Assert.Equal(own, ValkyrieColors.Resolve(3, "othermod.gold", other));
		}

		[Fact]
		public void WithoutItsModTheColorSavedBesideItShows()
		{
			Assert.Equal(3, ValkyrieColors.Resolve(3, "mymod.teal", new AddedColors()));
			Assert.Equal(3, ValkyrieColors.Resolve(3, "", TealAndGold()));
			Assert.Equal(3, ValkyrieColors.Resolve(3, null, TealAndGold()));
		}

		[Fact]
		public void NoSavedColorIsNone()
		{
			Assert.Equal(-1, ValkyrieColors.Resolve(-1, "", TealAndGold()));
			Assert.Equal(-1, ValkyrieColors.Resolve(ValkyrieColors.Targets.Length, "", TealAndGold()));
		}
	}
}
