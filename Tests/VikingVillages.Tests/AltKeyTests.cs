using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the alt key players set shows in hover text and tips
	/// </summary>
	public class AltKeyTests
	{
		/// <summary>
		/// Checks that either side of Ctrl, Shift, Alt and Command shows by its short name, and any other key by its own
		/// </summary>
		[Fact]
		public void KeysShowByShortNames()
		{
			Assert.Equal("Shift", AltKey.Name(KeyCode.LeftShift));
			Assert.Equal("Shift", AltKey.Name(KeyCode.RightShift));
			Assert.Equal("Ctrl", AltKey.Name(KeyCode.LeftControl));
			Assert.Equal("Alt", AltKey.Name(KeyCode.RightAlt));
			Assert.Equal("Cmd", AltKey.Name(KeyCode.LeftCommand));
			Assert.Equal("Z", AltKey.Name(KeyCode.Z));
			Assert.Equal("Mouse3", AltKey.Name(KeyCode.Mouse3));
		}

		/// <summary>
		/// Checks that each modifier key's other side counts with it, and a key with no other side has none
		/// </summary>
		[Fact]
		public void ModifiersCountEitherSide()
		{
			Assert.Equal(KeyCode.RightShift, AltKey.OtherSide(KeyCode.LeftShift));
			Assert.Equal(KeyCode.LeftControl, AltKey.OtherSide(KeyCode.RightControl));
			Assert.Equal(KeyCode.RightAlt, AltKey.OtherSide(KeyCode.LeftAlt));
			Assert.Equal(KeyCode.LeftCommand, AltKey.OtherSide(KeyCode.RightCommand));
			Assert.Equal(KeyCode.None, AltKey.OtherSide(KeyCode.Z));
		}
	}
}
