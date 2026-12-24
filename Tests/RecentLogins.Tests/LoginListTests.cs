using System;
using System.Collections.Generic;
using RecentLogins.Logins;

namespace RecentLogins.Tests
{
	/// <summary>
	/// Tests adding and removing logins and reading and writing the list
	/// </summary>
	public class LoginListTests
	{
		/// <summary>
		/// A login to a world of the player's own
		/// </summary>
		/// <param name="character">The character's file and name</param>
		/// <param name="world">The world's file and name</param>
		/// <returns>The login</returns>
		private static Login Local(string character, string world)
		{
			return(new Login { CharacterFile = character, CharacterName = character, WorldFile = world, WorldName = world });
		}

		/// <summary>
		/// A login to a world on a server
		/// </summary>
		/// <param name="character">The character's file and name</param>
		/// <param name="world">The world's name</param>
		/// <param name="server">The server's key and name</param>
		/// <returns>The login</returns>
		private static Login OnServer(string character, string world, string server)
		{
			return(new Login { CharacterFile = character, CharacterName = character, WorldName = world, ServerKey = server, ServerName = server });
		}

		[Fact]
		public void AddPutsTheLoginFirst()
		{
			List<Login> logins = new List<Login>();
			LoginList.Add(logins, Local("Kriona", "Midgard"));
			LoginList.Add(logins, Local("Kriona", "Asgard"));
			Assert.Equal(new[] { "Asgard", "Midgard" }, logins.ConvertAll(l => l.WorldFile));
		}

		[Fact]
		public void AddingTheSameCharacterAndWorldMovesItFirst()
		{
			List<Login> logins = new List<Login>();
			LoginList.Add(logins, Local("Kriona", "Midgard"));
			LoginList.Add(logins, Local("Kriona", "Asgard"));
			Assert.True(LoginList.Add(logins, Local("Kriona", "Midgard")));
			Assert.Equal(new[] { "Midgard", "Asgard" }, logins.ConvertAll(l => l.WorldFile));
		}

		[Fact]
		public void TheSameCharacterInOtherWorldsIsKeptForEach()
		{
			List<Login> logins = new List<Login>();
			LoginList.Add(logins, Local("Kriona", "Midgard"));
			LoginList.Add(logins, OnServer("Kriona", "Midgard", "Dedicated/1.2.3.4:2456"));
			LoginList.Add(logins, OnServer("Kriona", "Midgard", "Dedicated/5.6.7.8:2456"));
			LoginList.Add(logins, OnServer("Kriona", "Vanaheim", "Dedicated/5.6.7.8:2456"));
			Assert.Equal(4, logins.Count);
		}

		[Fact]
		public void AddingTheFirstLoginAgainChangesNothing()
		{
			List<Login> logins = new List<Login>();
			LoginList.Add(logins, Local("Kriona", "Midgard"));
			Assert.False(LoginList.Add(logins, Local("Kriona", "Midgard")));
		}

		[Fact]
		public void AddingTheFirstLoginWithANewServerNameUpdatesIt()
		{
			List<Login> logins = new List<Login>();
			LoginList.Add(logins, OnServer("Kriona", "Midgard", "Steam/1"));
			Login renamed = OnServer("Kriona", "Midgard", "Steam/1");
			renamed.ServerName = "Our Server";
			Assert.True(LoginList.Add(logins, renamed));
			Assert.Single(logins);
			Assert.Equal("Our Server", logins[0].ServerName);
		}

		[Fact]
		public void FileNamesMatchIgnoringCase()
		{
			List<Login> logins = new List<Login>();
			LoginList.Add(logins, Local("Kriona", "Midgard"));
			LoginList.Add(logins, Local("kriona", "MIDGARD"));
			Assert.Single(logins);
		}

		[Fact]
		public void AddKeepsAtMostMaxKept()
		{
			List<Login> logins = new List<Login>();
			for (int i = 0; i < LoginList.MaxKept + 5; i++)
			{
				LoginList.Add(logins, Local("Kriona", "World" + i));
			}
			Assert.Equal(LoginList.MaxKept, logins.Count);
			Assert.Equal("World" + (LoginList.MaxKept + 4), logins[0].WorldFile);
		}

		/// <summary>
		/// Checks that removing a login takes out only that character in that world, matching file names in any case,
		/// and says when there was nothing to take out
		/// </summary>
		[Fact]
		public void RemoveTakesOutOnlyThatLogin()
		{
			List<Login> logins = new List<Login>();
			LoginList.Add(logins, Local("Kriona", "Midgard"));
			LoginList.Add(logins, Local("Kriona", "Asgard"));
			LoginList.Add(logins, OnServer("Kriona", "Midgard", "Steam/1"));
			Assert.True(LoginList.Remove(logins, Local("kriona", "midgard")));
			Assert.Equal(2, logins.Count);
			Assert.DoesNotContain(logins, l => l.IsLocal && l.WorldFile == "Midgard");
			Assert.False(LoginList.Remove(logins, Local("Kriona", "Midgard")));
			Assert.True(LoginList.Remove(logins, OnServer("Kriona", "Midgard", "Steam/1")));
			Assert.Single(logins);
		}

		[Fact]
		public void RemoveWorldTakesOutOnlyThatLocalWorld()
		{
			List<Login> logins = new List<Login>();
			LoginList.Add(logins, Local("Kriona", "Midgard"));
			LoginList.Add(logins, Local("Hagen", "Midgard"));
			LoginList.Add(logins, Local("Kriona", "Asgard"));
			LoginList.Add(logins, OnServer("Kriona", "Midgard", "Steam/1"));
			Assert.Equal(2, LoginList.RemoveWorld(logins, "midgard"));
			Assert.Equal(2, logins.Count);
			Assert.Contains(logins, l => l.WorldFile == "Asgard");
			Assert.Contains(logins, l => !l.IsLocal && l.WorldName == "Midgard");
		}

		[Fact]
		public void RemoveCharacterTakesOutTheirLoginsInEveryWorld()
		{
			List<Login> logins = new List<Login>();
			LoginList.Add(logins, Local("Kriona", "Midgard"));
			LoginList.Add(logins, OnServer("Kriona", "Midgard", "Steam/1"));
			LoginList.Add(logins, Local("Hagen", "Midgard"));
			Assert.Equal(2, LoginList.RemoveCharacter(logins, "Kriona"));
			Assert.Single(logins);
			Assert.Equal("Hagen", logins[0].CharacterFile);
		}

		[Fact]
		public void WrittenListParsesBack()
		{
			List<Login> logins = new List<Login>();
			LoginList.Add(logins, Local("Kriona", "Midgard"));
			LoginList.Add(logins, OnServer("Hagen", "Vanaheim", "Dedicated/[::1]:2456"));
			List<Login> parsed = LoginList.Parse(LoginList.Write(logins));
			Assert.Equal(2, parsed.Count);
			for (int i = 0; i < logins.Count; i++)
			{
				Assert.True(logins[i].SameShown(parsed[i]));
			}
		}

		/// <summary>
		/// Checks that names keep the tabs, line breaks, quotes and tags in them through the JSON
		/// </summary>
		[Fact]
		public void NamesKeepEveryCharacter()
		{
			Login login = OnServer("Kriona", "Midgard", "Steam/1");
			login.ServerName = "Our\tServer\r\n\"Welcome\" <b>ÆØÅ</b> \\";
			List<Login> parsed = LoginList.Parse(LoginList.Write(new List<Login> { login }));
			Assert.Single(parsed);
			Assert.Equal(login.ServerName, parsed[0].ServerName);
		}

		/// <summary>
		/// Checks that every field is written under its name, with an unknown last played time as null
		/// </summary>
		[Fact]
		public void WritesEachFieldByName()
		{
			Login login = OnServer("Kriona", "Midgard", "Steam/1");
			login.Boss = Bosses.Moder;
			login.DevMode = true;
			string json = LoginList.Write(new List<Login> { login });
			Assert.Contains("\"logins\": [", json);
			Assert.Contains("\"characterFile\": \"Kriona\"", json);
			Assert.Contains("\"serverKey\": \"Steam/1\"", json);
			Assert.Contains("\"lastPlayed\": null", json);
			Assert.Contains("\"boss\": \"" + Bosses.Moder + "\"", json);
			Assert.Contains("\"devMode\": true", json);
			Assert.Contains("\"noSpawn\": false", json);
		}

		/// <summary>
		/// Checks that logins without a character, repeats and entries that aren't objects are skipped, and that
		/// missing fields or fields of another type read as empty, not known or false
		/// </summary>
		[Fact]
		public void ParseSkipsBrokenLoginsAndRepeats()
		{
			string json = "{ \"logins\": ["
				+ "{ \"characterFile\": \"Kriona\", \"characterName\": \"Kriona\", \"worldFile\": \"Midgard\", \"worldName\": \"Midgard\" },"
				+ "\"not a login\","
				+ "{ \"characterName\": \"No File\", \"worldFile\": \"Asgard\" },"
				+ "{ \"characterFile\": \"Kriona\", \"characterName\": \"Kriona Old\", \"worldFile\": \"Midgard\" },"
				+ "{ \"characterFile\": \"Hagen\", \"characterName\": 7, \"worldName\": \"Vanaheim\", \"serverKey\": \"Steam/1\", \"serverName\": \"Our Server\", \"lastPlayed\": \"yesterday\", \"devMode\": \"yes\" }"
				+ "] }";
			List<Login> logins = LoginList.Parse(json);
			Assert.Equal(2, logins.Count);
			Assert.Equal("Kriona", logins[0].CharacterName);
			Assert.Equal("", logins[1].CharacterName);
			Assert.Equal("Our Server", logins[1].ServerName);
			Assert.Equal(DateTime.MinValue, logins[1].LastPlayed);
			Assert.False(logins[1].DevMode);
		}

		/// <summary>
		/// Checks that JSON without a list of logins reads as none, and that broken JSON throws, so the store can say
		/// it couldn't read it
		/// </summary>
		[Fact]
		public void ParseOfOtherJsonFindsNoLogins()
		{
			Assert.Empty(LoginList.Parse("[]"));
			Assert.Empty(LoginList.Parse("{ \"logins\": 3 }"));
			Assert.Empty(LoginList.Parse("  \n"));
			Assert.ThrowsAny<Exception>(() => LoginList.Parse("{ \"logins\": ["));
		}

		[Fact]
		public void LastPlayedParsesBack()
		{
			Login login = Local("Kriona", "Midgard");
			login.LastPlayed = new DateTime(2026, 12, 13, 18, 45, 12, DateTimeKind.Utc);
			List<Login> parsed = LoginList.Parse(LoginList.Write(new List<Login> { login }));
			Assert.Equal(login.LastPlayed, parsed[0].LastPlayed);
			Assert.Equal(DateTimeKind.Utc, parsed[0].LastPlayed.Kind);
		}

		[Fact]
		public void UnknownLastPlayedParsesBack()
		{
			Login login = Local("Kriona", "Midgard");
			Assert.Equal(DateTime.MinValue, LoginList.Parse(LoginList.Write(new List<Login> { login }))[0].LastPlayed);
		}

		[Fact]
		public void BrokenLastPlayedReadsAsUnknown()
		{
			Assert.Equal(DateTime.MinValue, LoginList.ParseTime("yesterday"));
			Assert.Equal(DateTime.MinValue, LoginList.ParseTime(""));
		}

		[Fact]
		public void PlayedSetsTheTimeWithoutMovingTheLogin()
		{
			List<Login> logins = new List<Login>();
			LoginList.Add(logins, Local("Kriona", "Midgard"));
			LoginList.Add(logins, Local("Kriona", "Asgard"));
			DateTime time = new DateTime(2026, 12, 13, 20, 0, 0, DateTimeKind.Utc);
			Assert.True(LoginList.Played(logins, Local("Kriona", "Midgard"), time));
			Assert.Equal("Midgard", logins[1].WorldFile);
			Assert.Equal(time, logins[1].LastPlayed);
			Assert.False(LoginList.Played(logins, Local("Kriona", "Midgard"), time));
		}

		[Fact]
		public void PlayedIgnoresALoginNotInTheList()
		{
			List<Login> logins = new List<Login>();
			LoginList.Add(logins, Local("Kriona", "Midgard"));
			Assert.False(LoginList.Played(logins, Local("Kriona", "Asgard"), DateTime.UtcNow));
		}

		[Fact]
		public void AddingTheFirstLoginAgainWithANewTimeUpdatesIt()
		{
			List<Login> logins = new List<Login>();
			Login first = Local("Kriona", "Midgard");
			first.LastPlayed = new DateTime(2026, 12, 13, 10, 0, 0, DateTimeKind.Utc);
			LoginList.Add(logins, first);
			Login again = Local("Kriona", "Midgard");
			again.LastPlayed = new DateTime(2026, 12, 13, 11, 0, 0, DateTimeKind.Utc);
			Assert.True(LoginList.Add(logins, again));
			Assert.Single(logins);
			Assert.Equal(again.LastPlayed, logins[0].LastPlayed);
		}

		[Fact]
		public void RenameServerNamesEveryLoginOnThatServerOnly()
		{
			List<Login> logins = new List<Login>();
			LoginList.Add(logins, OnServer("Kriona", "Dedicated", "Dedicated/1.2.3.4:2456"));
			LoginList.Add(logins, OnServer("Hagen", "Dedicated", "Dedicated/1.2.3.4:2456"));
			LoginList.Add(logins, OnServer("Kriona", "Dedicated", "Dedicated/5.6.7.8:2456"));
			LoginList.Add(logins, Local("Kriona", "Dedicated/1.2.3.4:2456"));
			Assert.True(LoginList.RenameServer(logins, "Dedicated/1.2.3.4:2456", "Our Server"));
			Assert.Equal(2, logins.FindAll(l => l.ServerName == "Our Server").Count);
			Assert.Equal("Dedicated/5.6.7.8:2456", logins.Find(l => l.ServerKey == "Dedicated/5.6.7.8:2456").ServerName);
			Assert.False(LoginList.RenameServer(logins, "Dedicated/1.2.3.4:2456", "Our Server"));
		}

		[Fact]
		public void ParseHandlesMissingText()
		{
			Assert.Empty(LoginList.Parse(null));
			Assert.Empty(LoginList.Parse(""));
		}

		/// <summary>
		/// Checks that a login's boss is written and read back
		/// </summary>
		[Fact]
		public void BossParsesBack()
		{
			Login login = Local("Kriona", "Midgard");
			login.Boss = Bosses.Moder;
			Assert.Equal(Bosses.Moder, LoginList.Parse(LoginList.Write(new List<Login> { login }))[0].Boss);
		}

		/// <summary>
		/// Checks that raising a character's boss raises every login of theirs and no one else's, and never lowers one
		/// </summary>
		[Fact]
		public void RaiseBossRaisesEveryLoginOfTheCharacterOnly()
		{
			List<Login> logins = new List<Login>();
			LoginList.Add(logins, Local("Kriona", "Midgard"));
			LoginList.Add(logins, Local("Kriona", "Asgard"));
			LoginList.Add(logins, Local("Hagen", "Midgard"));
			Assert.True(LoginList.RaiseBoss(logins, "kriona", Bosses.Bonemass));
			Assert.Equal(2, logins.FindAll(l => l.Boss == Bosses.Bonemass).Count);
			Assert.Equal("", logins.Find(l => l.CharacterFile == "Hagen").Boss);
			Assert.False(LoginList.RaiseBoss(logins, "Kriona", Bosses.Eikthyr));
			Assert.Equal(Bosses.Bonemass, LoginList.CharacterBoss(logins, "Kriona"));
			Assert.Equal("", LoginList.CharacterBoss(logins, "Hagen"));
		}

		/// <summary>
		/// Checks that a login's dev mode is written and read back
		/// </summary>
		[Fact]
		public void DevModeParsesBack()
		{
			Login login = Local("Kriona", "Midgard");
			login.DevMode = true;
			List<Login> parsed = LoginList.Parse(LoginList.Write(new List<Login> { login, Local("Hagen", "Midgard") }));
			Assert.True(parsed[0].DevMode);
			Assert.False(parsed[1].DevMode);
		}

		/// <summary>
		/// Checks that setting a login's dev mode changes only that login, and that its dev mode is found by its
		/// character and world
		/// </summary>
		[Fact]
		public void SetDevModeChangesOnlyThatLogin()
		{
			List<Login> logins = new List<Login>();
			LoginList.Add(logins, Local("Kriona", "Midgard"));
			LoginList.Add(logins, Local("Kriona", "Asgard"));
			Assert.True(LoginList.SetDevMode(logins, Local("kriona", "midgard"), true));
			Assert.False(LoginList.SetDevMode(logins, Local("Kriona", "Midgard"), true));
			Assert.False(LoginList.SetDevMode(logins, Local("Hagen", "Midgard"), true));
			Assert.True(LoginList.WasDevMode(logins, Local("Kriona", "Midgard")));
			Assert.False(LoginList.WasDevMode(logins, Local("Kriona", "Asgard")));
			Assert.False(LoginList.WasDevMode(logins, Local("Hagen", "Midgard")));
		}

		/// <summary>
		/// Checks that a login's no spawn is written and read back apart from its dev mode
		/// </summary>
		[Fact]
		public void NoSpawnParsesBack()
		{
			Login login = Local("Kriona", "Midgard");
			login.NoSpawn = true;
			List<Login> parsed = LoginList.Parse(LoginList.Write(new List<Login> { login, Local("Hagen", "Midgard") }));
			Assert.True(parsed[0].NoSpawn);
			Assert.False(parsed[0].DevMode);
			Assert.False(parsed[1].NoSpawn);
		}

		/// <summary>
		/// Checks that setting a login's no spawn changes only that login, and that its no spawn is found by its
		/// character and world
		/// </summary>
		[Fact]
		public void SetNoSpawnChangesOnlyThatLogin()
		{
			List<Login> logins = new List<Login>();
			LoginList.Add(logins, Local("Kriona", "Midgard"));
			LoginList.Add(logins, Local("Kriona", "Asgard"));
			Assert.True(LoginList.SetNoSpawn(logins, Local("kriona", "midgard"), true));
			Assert.False(LoginList.SetNoSpawn(logins, Local("Kriona", "Midgard"), true));
			Assert.False(LoginList.SetNoSpawn(logins, Local("Hagen", "Midgard"), true));
			Assert.True(LoginList.WasNoSpawn(logins, Local("Kriona", "Midgard")));
			Assert.False(LoginList.WasNoSpawn(logins, Local("Kriona", "Asgard")));
			Assert.False(LoginList.WasDevMode(logins, Local("Kriona", "Midgard")));
		}

		/// <summary>
		/// Checks that only a command line whose first word is zz_dev counts as running it
		/// </summary>
		[Fact]
		public void FindsTheDevCommand()
		{
			Assert.True(DevMode.IsCommand("zz_dev"));
			Assert.True(DevMode.IsCommand(" ZZ_Dev "));
			Assert.False(DevMode.IsCommand("god on"));
			Assert.False(DevMode.IsCommand("zz_devices"));
			Assert.False(DevMode.IsCommand(""));
			Assert.False(DevMode.IsCommand(null));
		}
	}
}
