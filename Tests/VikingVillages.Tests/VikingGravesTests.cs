namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a viking's tombstone goes, the way an item on the ground would
	/// </summary>
	public class VikingGravesTests
	{
		/// <summary>
		/// Checks that a tombstone stays for the hour an item on the ground lasts, and goes after
		/// </summary>
		[Fact]
		public void GoesAfterAnHour()
		{
			Assert.False(VikingGraves.Expires(3599.0, false, false, false));
			Assert.True(VikingGraves.Expires(3600.0, false, false, false));
		}

		/// <summary>
		/// Checks that a player's base, a player near or tar keeps a tombstone past the hour
		/// </summary>
		[Fact]
		public void BasePlayerOrTarKeepsIt()
		{
			Assert.False(VikingGraves.Expires(7200.0, true, false, false));
			Assert.False(VikingGraves.Expires(7200.0, false, true, false));
			Assert.False(VikingGraves.Expires(7200.0, false, false, true));
		}
	}
}
