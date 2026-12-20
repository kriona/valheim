using System.Collections.Generic;
using Kriona.Join;
using Xunit;

namespace Kriona.Vikings.Tests
{
	/// <summary>
	/// Tests the wording of the question asked as a player joins a server that requires mods they have turned off
	/// </summary>
	public class JoinPromptTests
	{
		[Fact]
		public void OneModIsAskedAboutByName()
		{
			List<string> mods = new List<string> { "Viking Villages" };
			Assert.Equal("Viking Villages", JoinPrompt.Header(mods));
			Assert.Equal("This server requires Viking Villages, which you have turned off. Turn it on?", JoinPrompt.Question(mods));
		}

		[Fact]
		public void TwoModsAreJoinedWithAnd()
		{
			List<string> mods = new List<string> { "Tweak Stats", "Viking Villages" };
			Assert.Equal(JoinPrompt.SeveralHeader, JoinPrompt.Header(mods));
			Assert.Equal("This server requires Tweak Stats and Viking Villages, which you have turned off. Turn them on?", JoinPrompt.Question(mods));
		}

		[Fact]
		public void ThreeOrMoreModsAreListedWithCommas()
		{
			List<string> mods = new List<string> { "Build Water", "Tweak Stats", "Zombie Apocalypse" };
			Assert.Equal("Build Water, Tweak Stats and Zombie Apocalypse", JoinPrompt.NameList(mods));
		}

		[Fact]
		public void NoModsMakeAnEmptyList()
		{
			Assert.Equal("", JoinPrompt.NameList(new List<string>()));
		}
	}
}
