using RecentLogins.Logins;

namespace RecentLogins.Tests
{
	/// <summary>
	/// Tests splitting a server's key into its kind and address
	/// </summary>
	public class ServerKeyTests
	{
		[Theory]
		[InlineData("Dedicated/1.2.3.4:2456", ServerJoinDataType.Dedicated, "1.2.3.4:2456")]
		[InlineData("Dedicated/[::1]:2456", ServerJoinDataType.Dedicated, "[::1]:2456")]
		[InlineData("Dedicated/valheim.example.com:2456", ServerJoinDataType.Dedicated, "valheim.example.com:2456")]
		[InlineData("SteamUser/76561198000000000", ServerJoinDataType.SteamUser, "76561198000000000")]
		[InlineData("PlayFabUser/ABC/123", ServerJoinDataType.PlayFabUser, "ABC/123")]
		public void SplitsKindFromAddress(string key, ServerJoinDataType type, string address)
		{
			Assert.True(ServerKey.Split(key, out ServerJoinDataType foundType, out string foundAddress));
			Assert.Equal(type, foundType);
			Assert.Equal(address, foundAddress);
		}

		[Theory]
		[InlineData(null)]
		[InlineData("")]
		[InlineData("Dedicated")]
		[InlineData("Dedicated/")]
		[InlineData("/1.2.3.4:2456")]
		[InlineData("None/1.2.3.4:2456")]
		[InlineData("steam/123/1.2.3.4:2456")]
		[InlineData("99/1.2.3.4:2456")]
		public void RefusesKeysTheGameCantJoin(string key)
		{
			Assert.False(ServerKey.Split(key, out _, out _));
		}
	}
}
