using Xunit;

namespace CreatureMarker.Tests
{
	/// <summary>
	/// Tests the name a portal gets from the text of the sign touching it
	/// </summary>
	public class PortalSignsTests
	{
		/// <summary>
		/// Checks that a sign's text becomes a name on one line, with "To" said only once
		/// </summary>
		/// <param name="text">The sign's text</param>
		/// <param name="name">The portal's name, or null for none</param>
		[Theory]
		[InlineData("Home", "To: Home")]
		[InlineData("  Swamp\nCrypts ", "To: Swamp Crypts")]
		[InlineData("To: Home", "To: Home")]
		[InlineData("to Home", "To: Home")]
		[InlineData("TO : Home", "To: Home")]
		[InlineData("Tower", "To: Tower")]
		[InlineData("To:", null)]
		[InlineData(" \n ", null)]
		[InlineData("", null)]
		[InlineData(null, null)]
		public void NamesAPortalAfterItsSign(string text, string name)
		{
			Assert.Equal(name, PortalSigns.FormatName(text));
		}
	}
}
