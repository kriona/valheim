using Xunit;

namespace CreatureMarker.Tests
{
	/// <summary>
	/// Tests which portal tags hide a portal's marker
	/// </summary>
	public class PortalListTests
	{
		/// <summary>
		/// Checks that only a tag starting with two underscores hides its portal
		/// </summary>
		/// <param name="tag">The tag</param>
		/// <param name="expected">Whether it hides the portal</param>
		[Theory]
		[InlineData("__", true)]
		[InlineData("__A1B2C3D4", true)]
		[InlineData("_Home", false)]
		[InlineData("Home__", false)]
		[InlineData("", false)]
		[InlineData(null, false)]
		public void TagsStartingWithTwoUnderscoresAreHidden(string tag, bool expected)
		{
			Assert.Equal(expected, WorldPortal.IsHiddenTag(tag));
		}
	}
}
