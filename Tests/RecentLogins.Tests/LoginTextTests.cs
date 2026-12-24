using System;
using RecentLogins.Logins;
using RecentLogins.Menu;

namespace RecentLogins.Tests
{
	/// <summary>
	/// Tests the text on a login's card and how long ago it says a login was played
	/// </summary>
	public class LoginTextTests
	{
		private static readonly DateTime Now = new DateTime(2026, 12, 13, 12, 0, 0, DateTimeKind.Utc);

		[Fact]
		public void LocalWorldShowsCharacterThenWorld()
		{
			Login login = new Login { CharacterFile = "kriona", CharacterName = "Kriona", WorldFile = "midgard", WorldName = "Midgard" };
			string[] lines = LoginText.Card(login, Now, false).Split('\n');
			Assert.Equal(2, lines.Length);
			Assert.EndsWith("<b><noparse>Kriona</noparse></b>", lines[0]);
			Assert.Contains("<noparse>Midgard</noparse>", lines[1]);
			Assert.DoesNotContain("(", lines[1]);
		}

		[Fact]
		public void EachLineIsLedByItsLabel()
		{
			Login login = new Login { CharacterFile = "kriona", CharacterName = "Kriona", WorldFile = "midgard", WorldName = "Midgard", LastPlayed = Now.AddHours(-3) };
			string[] lines = LoginText.Card(login, Now, false).Split('\n');
			Assert.Equal(3, lines.Length);
			Assert.True(lines[0].IndexOf(LoginText.PlayerLabel) >= 0 && lines[0].IndexOf(LoginText.PlayerLabel) < lines[0].IndexOf("Kriona"));
			Assert.True(lines[1].IndexOf(LoginText.WorldLabel) >= 0 && lines[1].IndexOf(LoginText.WorldLabel) < lines[1].IndexOf("Midgard"));
			Assert.True(lines[2].IndexOf(LoginText.LastPlayedLabel) >= 0 && lines[2].IndexOf(LoginText.LastPlayedLabel) < lines[2].IndexOf("3 hours ago"));
		}

		[Fact]
		public void LocalWorldWithoutANameShowsItsFile()
		{
			Login login = new Login { CharacterFile = "kriona", CharacterName = "Kriona", WorldFile = "midgard" };
			Assert.Contains("<noparse>midgard</noparse>", LoginText.Card(login, Now, false));
		}

		[Fact]
		public void ServerWorldShowsTheServerInPlaceOfTheWorld()
		{
			Login login = new Login { CharacterFile = "kriona", CharacterName = "Kriona", WorldName = "Dedicated", ServerKey = "Dedicated/1.2.3.4:2456", ServerName = "<b>Our Server" };
			string[] lines = LoginText.Card(login, Now, false).Split('\n');
			Assert.Contains("<noparse><b>Our Server</noparse>", lines[1]);
			Assert.True(lines[1].IndexOf(LoginText.ServerLabel) >= 0 && lines[1].IndexOf(LoginText.ServerLabel) < lines[1].IndexOf("Our Server"));
			Assert.DoesNotContain("Dedicated", string.Join("\n", lines));
			Assert.DoesNotContain(LoginText.WorldLabel, string.Join("\n", lines));
			Assert.DoesNotContain(LoginText.ServerIconTag, string.Join("\n", lines));
		}

		/// <summary>
		/// Checks that the server icon stands between a server's label and its name, outside the tags that keep the name
		/// from being read, and never on a card for a world of the player's own
		/// </summary>
		[Fact]
		public void ServerIconLeadsTheServersName()
		{
			Login server = new Login { CharacterFile = "kriona", CharacterName = "Kriona", ServerKey = "Dedicated/1.2.3.4:2456", ServerName = "Our Server" };
			string line = LoginText.Card(server, Now, true).Split('\n')[1];
			int icon = line.IndexOf(LoginText.ServerIconTag);
			Assert.True(line.IndexOf(LoginText.ServerLabel) < icon && icon < line.IndexOf("<noparse>Our Server"));
			Login local = new Login { CharacterFile = "kriona", CharacterName = "Kriona", WorldFile = "midgard", WorldName = "Midgard" };
			Assert.DoesNotContain(LoginText.ServerIconTag, LoginText.Card(local, Now, true));
		}

		/// <summary>
		/// Checks that the question asking whether to remove a login names the character and their world, or the server
		/// for a world on one, keeping tags in the names from being read
		/// </summary>
		[Fact]
		public void RemoveQuestionNamesTheCharacterAndWorldOrServer()
		{
			Login local = new Login { CharacterFile = "kriona", CharacterName = "Kriona", WorldFile = "midgard" };
			Assert.Equal("Remove <noparse>Kriona</noparse> in <noparse>midgard</noparse> from Recent Logins?", LoginText.RemoveQuestion(local));
			Login server = new Login { CharacterFile = "kriona", CharacterName = "Kriona", WorldName = "Dedicated", ServerKey = "Dedicated/1.2.3.4:2456", ServerName = "<b>Our Server" };
			Assert.Equal("Remove <noparse>Kriona</noparse> on <noparse><b>Our Server</noparse> from Recent Logins?", LoginText.RemoveQuestion(server));
		}

		[Fact]
		public void UnknownLastPlayedLeavesItsLineOut()
		{
			Login login = new Login { CharacterFile = "kriona", CharacterName = "Kriona", WorldFile = "midgard", WorldName = "Midgard" };
			Assert.DoesNotContain(LoginText.LastPlayedLabel, LoginText.Card(login, Now, false));
		}

		[Theory]
		[InlineData(0, "just now")]
		[InlineData(59, "just now")]
		[InlineData(60, "1 minute ago")]
		[InlineData(5 * 60 + 30, "5 minutes ago")]
		[InlineData(60 * 60, "1 hour ago")]
		[InlineData(23 * 60 * 60 + 59 * 60, "23 hours ago")]
		[InlineData(24 * 60 * 60, "yesterday")]
		[InlineData(47 * 60 * 60, "yesterday")]
		[InlineData(48 * 60 * 60, "2 days ago")]
		[InlineData(30 * 24 * 60 * 60, "30 days ago")]
		public void AgoSaysHowLongAgoInWords(int secondsAgo, string expected)
		{
			Assert.Equal(expected, LoginText.Ago(Now.AddSeconds(-secondsAgo), Now));
		}

		[Fact]
		public void AgoGivesTheDateAfterAMonth()
		{
			string text = LoginText.Ago(new DateTime(2026, 3, 4, 12, 0, 0, DateTimeKind.Utc), Now);
			Assert.Contains("2026", text);
			Assert.StartsWith("Mar ", text);
		}

		[Fact]
		public void AgoCountsATimeAheadOfNowAsJustNow()
		{
			Assert.Equal("just now", LoginText.Ago(Now.AddMinutes(5), Now));
		}

		/// <summary>
		/// Checks that a login in dev mode gets its line last, under when it was last played, and one not in it doesn't
		/// </summary>
		[Fact]
		public void DevModeLineGoesUnderLastPlayed()
		{
			Login login = new Login { CharacterFile = "kriona", CharacterName = "Kriona", WorldFile = "midgard", WorldName = "Midgard", LastPlayed = Now.AddHours(-3), DevMode = true };
			string[] lines = LoginText.Card(login, Now, false).Split('\n');
			Assert.Equal(4, lines.Length);
			Assert.Contains(LoginText.LastPlayedLabel, lines[2]);
			Assert.Contains("<b>(Dev Mode)</b>", lines[3]);
			login.DevMode = false;
			Assert.DoesNotContain(LoginText.DevModeLine, LoginText.Card(login, Now, false));
		}

		/// <summary>
		/// Checks that a login in dev mode doesn't get its line while its character can't use dev mode
		/// </summary>
		[Fact]
		public void DevModeLineIsLeftOutWhenNotAllowed()
		{
			Login login = new Login { CharacterFile = "alice", CharacterName = "Alice", WorldFile = "midgard", WorldName = "Midgard", LastPlayed = Now.AddHours(-3), DevMode = true };
			Assert.DoesNotContain(LoginText.DevModeLine, LoginText.Card(login, Now, false, false));
		}

		/// <summary>
		/// Checks that a login with natural spawning off says so, on the same line as dev mode when it has both, and not
		/// while its character can't use Kriona Dev Tools
		/// </summary>
		[Fact]
		public void NoSpawnSharesTheDevModeLine()
		{
			Login login = new Login { CharacterFile = "alice", CharacterName = "Alice", WorldFile = "midgard", WorldName = "Midgard", LastPlayed = Now.AddHours(-3), NoSpawn = true };
			string[] lines = LoginText.Card(login, Now, false).Split('\n');
			Assert.Equal(4, lines.Length);
			Assert.Contains("<b>(No Spawn)</b>", lines[3]);
			Assert.DoesNotContain(LoginText.NoSpawnLine, LoginText.Card(login, Now, false, false));
			login.DevMode = true;
			lines = LoginText.Card(login, Now, false).Split('\n');
			Assert.Equal(4, lines.Length);
			Assert.Contains("<b>(Dev Mode, No Spawn)</b>", lines[3]);
		}

		/// <summary>
		/// Checks that a name's tabs and line breaks show as spaces, so it keeps to its line on the card
		/// </summary>
		[Fact]
		public void NameKeepsToItsLine()
		{
			Assert.Equal("<noparse>Our Server  Welcome</noparse>", LoginText.Plain("Our\tServer\r\nWelcome"));
		}

		[Fact]
		public void EmptyNameStaysEmpty()
		{
			Assert.Equal("", LoginText.Plain(null));
			Assert.Equal("", LoginText.Plain(""));
		}
	}
}
