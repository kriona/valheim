using RecentLogins.Menu;
using Xunit;

namespace RecentLogins.Tests
{
	public class IconFitTests
	{
		/// <summary>
		/// Checks that the icon, scaled to the font's ascent and then by its character scale, stands CapShare of the
		/// capitals tall with its middle at the middle of the capitals
		/// </summary>
		[Fact]
		public void IconIsCenteredOnTheCapitals()
		{
			float ascent = 80f;
			float cap = 56f;
			float height = 32f;
			// TextMeshPro's scale from the glyph's units to the font's, for a sprite asset with no point size
			float scale = ascent / height * IconFit.CharacterScale(cap, ascent);
			float top = IconFit.BearingY(height) * scale;
			float bottom = top - height * scale;
			Assert.Equal(IconFit.CapShare * cap, top - bottom, 3);
			Assert.Equal(cap / 2f, (top + bottom) / 2f, 3);
		}

		/// <summary>
		/// Checks that a font without a cap line, or with one past its ascent, sizes the icon by the usual share of its
		/// ascent
		/// </summary>
		[Fact]
		public void FontWithoutACapLineUsesTheUsualShare()
		{
			Assert.Equal(IconFit.CapShare * IconFit.DefaultCapShare, IconFit.CharacterScale(0f, 80f), 3);
			Assert.Equal(IconFit.CapShare * IconFit.DefaultCapShare, IconFit.CharacterScale(90f, 80f), 3);
			Assert.Equal(1f, IconFit.CharacterScale(56f, 0f), 3);
		}
	}
}
