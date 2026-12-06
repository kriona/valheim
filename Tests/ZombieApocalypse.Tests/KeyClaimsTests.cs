using Kriona.Shared;
using Xunit;

namespace ZombieApocalypse.Tests
{
	/// <summary>
	/// Tests how long a game button bound to a key the mod acted on is kept from the game
	/// </summary>
	public class KeyClaimsTests
	{
		/// <summary>
		/// Checks that a button's press is kept in the frame the mod acted on its key and the one after, which a button's
		/// press can lag into, and not past that or before it
		/// </summary>
		/// <param name="acted">The frame the mod acted on the key</param>
		/// <param name="frame">The frame now</param>
		/// <param name="expected">Whether the press is kept</param>
		[Theory]
		[InlineData(100, 100, true)]
		[InlineData(100, 101, true)]
		[InlineData(100, 102, false)]
		[InlineData(100, 99, false)]
		public void KeepsAButtonForTheFrameAfter(int acted, int frame, bool expected)
		{
			Assert.Equal(expected, KeyClaims.HoldsPress(acted, frame));
		}
	}
}
