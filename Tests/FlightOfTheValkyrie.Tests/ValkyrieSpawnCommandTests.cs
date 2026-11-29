using Xunit;

namespace FlightOfTheValkyrie.Tests
{
	/// <summary>
	/// Tests how the spawn command reads the color it's given
	/// </summary>
	public class ValkyrieSpawnCommandTests
	{
		[Fact]
		public void ColorsAreReadByTheirNamesHoweverWritten()
		{
			string[] names = { "red", "white", "sky blue", "pink" };
			Assert.Equal(0, ValkyrieSpawnCommand.ParseColor("Red", names));
			Assert.Equal(2, ValkyrieSpawnCommand.ParseColor("skyblue", names));
			Assert.Equal(2, ValkyrieSpawnCommand.ParseColor("sky_blue", names));
			Assert.Equal(-1, ValkyrieSpawnCommand.ParseColor("green", names));
		}
	}
}
