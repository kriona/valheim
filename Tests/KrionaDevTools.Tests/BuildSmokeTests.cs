using UnityEngine;
using Xunit;

namespace KrionaDevTools.Tests
{
	/// <summary>
	/// Tests which effects count as building smoke and how far their color fades
	/// </summary>
	public class BuildSmokeTests
	{
		/// <summary>
		/// Checks that only the effects for placing a piece are faded
		/// </summary>
		/// <param name="name">The effect's name</param>
		/// <param name="expected">Whether it's faded</param>
		[Theory]
		[InlineData("vfx_Place_wood_wall(Clone)", true)]
		[InlineData("vfx_Place_stone_wall_4x2(Clone)", true)]
		[InlineData("sfx_build_hammer_wood(Clone)", false)]
		[InlineData("vfx_SawDust(Clone)", false)]
		public void KnowsPlaceEffects(string name, bool expected)
		{
			Assert.Equal(expected, BuildSmoke.IsPlaceEffect(name));
		}

		/// <summary>
		/// Checks that the transparency takes away that much of a color's alpha and leaves the rest of it alone
		/// </summary>
		/// <param name="alpha">The color's alpha</param>
		/// <param name="transparency">The setting</param>
		/// <param name="expected">The alpha it gives</param>
		[Theory]
		[InlineData(1f, 0, 1f)]
		[InlineData(1f, 50, 0.5f)]
		[InlineData(0.6f, 50, 0.3f)]
		[InlineData(1f, 100, 0f)]
		public void FadesAlphaOnly(float alpha, int transparency, float expected)
		{
			Color faded = BuildSmoke.Faded(new Color(0.44f, 0.5f, 0.6f, alpha), transparency);
			Assert.Equal(expected, faded.a, 4);
			Assert.Equal(0.44f, faded.r);
			Assert.Equal(0.5f, faded.g);
			Assert.Equal(0.6f, faded.b);
		}
	}
}
