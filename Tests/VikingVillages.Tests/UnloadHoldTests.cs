using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a viking held still as the piece under it unloads is let go
	/// </summary>
	public class UnloadHoldTests
	{
		/// <summary>
		/// Checks that a viking stays held while the piece under it is still unloaded and it hasn't been moved, seated
		/// or ridden, for up to 15 seconds
		/// </summary>
		[Fact]
		public void StaysHeldWhileThePieceIsUnloaded()
		{
			Assert.Null(UnloadHold.LetGoReason(0f, 0f, false, true, false));
			Assert.Null(UnloadHold.LetGoReason(14.9f, 0.4f, false, true, false));
		}

		/// <summary>
		/// Checks that a held viking is let go once 15 seconds have passed, so one beside an unloaded piece at the area's
		/// edge, its own zone kept, goes on as it would have
		/// </summary>
		[Fact]
		public void LetGoAfterItsTime()
		{
			Assert.Equal(UnloadHold.LetGoTime, UnloadHold.LetGoReason(15f, 0f, false, true, false));
		}

		/// <summary>
		/// Checks that a held viking moved by anything else, seated or ridden is let go at once, before anything else
		/// lets it go, so the hold never keeps it from where the mod puts it
		/// </summary>
		[Fact]
		public void LetGoWhenMovedSeatedOrRidden()
		{
			Assert.Equal(UnloadHold.LetGoMoved, UnloadHold.LetGoReason(1f, 0.6f, false, true, false));
			Assert.Equal(UnloadHold.LetGoMoved, UnloadHold.LetGoReason(1f, 0f, true, true, false));
			Assert.Equal(UnloadHold.LetGoMoved, UnloadHold.LetGoReason(20f, 3f, false, false, true));
		}

		/// <summary>
		/// Checks that a held viking is let go once the piece it stood on loads again or is gone from the world, taken
		/// down or broken
		/// </summary>
		[Fact]
		public void LetGoWhenThePieceIsBackOrGone()
		{
			Assert.Equal(UnloadHold.LetGoBack, UnloadHold.LetGoReason(1f, 0f, false, false, false));
			Assert.Equal(UnloadHold.LetGoGone, UnloadHold.LetGoReason(1f, 0f, false, false, true));
		}
	}
}
