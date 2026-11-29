using Xunit;

namespace FlightOfTheValkyrie.Tests
{
	/// <summary>
	/// Tests which hurts have a player call the valkyries for help
	/// </summary>
	public class ValkyrieHelpTests
	{
		[Fact]
		public void APlayerHurtByAMonsterCallsForHelp()
		{
			Assert.True(ValkyrieHelp.CallsForHelp(false, false, Character.Faction.ForestMonsters));
			Assert.True(ValkyrieHelp.CallsForHelp(false, false, Character.Faction.Undead));
		}

		[Fact]
		public void APlayerHurtByAFriendCallsNoOne()
		{
			Assert.False(ValkyrieHelp.CallsForHelp(true, false, Character.Faction.Players));
			Assert.False(ValkyrieHelp.CallsForHelp(false, true, Character.Faction.ForestMonsters));
			Assert.False(ValkyrieHelp.CallsForHelp(false, false, Character.Faction.Dverger));
			Assert.False(ValkyrieHelp.CallsForHelp(false, false, Character.Faction.PlayerSpawned));
		}
	}
}
