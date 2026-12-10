using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests taking the rename line out of a locked portal's hover text
	/// </summary>
	public class PortalLockTests
	{
		/// <summary>
		/// The rename line as the game localizes it in English
		/// </summary>
		private const string UseLine = "[<color=yellow><b>E</b></color>] Set tag";

		/// <summary>
		/// Checks that the rename line and the line break before it are taken out, leaving the name and whether it's
		/// connected
		/// </summary>
		[Fact]
		public void DropsTheRenameLine()
		{
			string text = "Portal Tag:\"Askheim\" [Connected]\n" + UseLine;
			Assert.Equal("Portal Tag:\"Askheim\" [Connected]", PortalLock.WithoutRename(text, UseLine));
		}

		/// <summary>
		/// Checks that the warning shown before the rename line for a censored name is kept
		/// </summary>
		[Fact]
		public void KeepsTheCensoredWarning()
		{
			string text = "Portal Tag:\"***\" [Not connected]\nThis tag is censored\n" + UseLine;
			Assert.Equal("Portal Tag:\"***\" [Not connected]\nThis tag is censored", PortalLock.WithoutRename(text, UseLine));
		}

		/// <summary>
		/// Checks that hover text without the rename line is left as it is
		/// </summary>
		[Fact]
		public void LeavesOtherTextAlone()
		{
			Assert.Equal("Portal", PortalLock.WithoutRename("Portal", UseLine));
			Assert.Null(PortalLock.WithoutRename(null, UseLine));
		}
	}
}
