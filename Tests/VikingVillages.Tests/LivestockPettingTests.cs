using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a player's use of a village's livestock does and what's said as it's petted
	/// </summary>
	public class LivestockPettingTests
	{
		/// <summary>
		/// Checks that using livestock pets it, and the alternate use, which would rename it, doesn't
		/// </summary>
		[Fact]
		public void UsePetsAndAltWouldRename()
		{
			Assert.Equal(LivestockPetting.Use.Pet, LivestockPetting.UseOf(false, false));
			Assert.Equal(LivestockPetting.Use.Rename, LivestockPetting.UseOf(false, true));
		}

		/// <summary>
		/// Checks that holding the use key down does nothing, the way the game's own interaction ignores it
		/// </summary>
		[Fact]
		public void HoldingDoesNothing()
		{
			Assert.Equal(LivestockPetting.Use.None, LivestockPetting.UseOf(true, false));
			Assert.Equal(LivestockPetting.Use.None, LivestockPetting.UseOf(true, true));
		}

		/// <summary>
		/// Checks that the words go after the animal's name when the name goes first, and alone otherwise
		/// </summary>
		[Fact]
		public void PetMessagePutsTheNameFirstWhenAsked()
		{
			Assert.Equal("Deer $hud_tamelove", LivestockPetting.PetMessage("Deer", "$hud_tamelove", true));
			Assert.Equal("$hud_tamelove", LivestockPetting.PetMessage("Deer", "$hud_tamelove", false));
		}
	}
}
