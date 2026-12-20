using Kriona.Join;
using Xunit;

namespace Kriona.Vikings.Tests
{
	/// <summary>
	/// Tests that the three buttons of the join question fit side by side in its popup
	/// </summary>
	public class JoinPopupLayoutTests
	{
		[Fact]
		public void TheMiddleButtonLeavesAGapToEachSide()
		{
			float sideInner = JoinPopupLayout.SideOffset() - JoinPopupLayout.SideWidth / 2f;
			Assert.Equal(JoinPopupLayout.CenterWidth / 2f + JoinPopupLayout.Gap, sideInner, 3);
		}

		[Fact]
		public void TheOuterButtonsLeaveAMarginToThePopupsSides()
		{
			float sideOuter = JoinPopupLayout.SideOffset() + JoinPopupLayout.SideWidth / 2f;
			Assert.Equal(JoinPopupLayout.PanelWidth() / 2f - JoinPopupLayout.Margin, sideOuter, 3);
		}

		[Fact]
		public void ThePopupIsNoNarrowerThanTheGames()
		{
			Assert.True(JoinPopupLayout.PanelWidth() >= 400f);
		}
	}
}
