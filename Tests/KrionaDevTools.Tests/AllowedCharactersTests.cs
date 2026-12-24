using Xunit;

namespace KrionaDevTools.Tests
{
	/// <summary>
	/// Tests which characters the AllowedCharacters setting lets use the mod
	/// </summary>
	public class AllowedCharactersTests
	{
		/// <summary>
		/// Checks that a list naming nobody allows every character
		/// </summary>
		/// <param name="list">The setting</param>
		[Theory]
		[InlineData("")]
		[InlineData("  ")]
		[InlineData(" , ,")]
		public void AllowsEveryoneWhenNobodyIsNamed(string list)
		{
			Assert.True(AllowedCharacters.Allows(list, "Alice"));
		}

		/// <summary>
		/// Checks that a named character is allowed, whatever the case and the spaces around the commas
		/// </summary>
		/// <param name="list">The setting</param>
		/// <param name="character">The character</param>
		[Theory]
		[InlineData("Alice", "Alice")]
		[InlineData("Alice,Jane", "Jane")]
		[InlineData(" alice , JANE ,", "Jane")]
		[InlineData("Alice, Jane Doe", "Jane Doe")]
		[InlineData("Jane", "Jane ")]
		[InlineData("Jane ,Alice", "Jane ")]
		public void AllowsThoseNamed(string list, string character)
		{
			Assert.True(AllowedCharacters.Allows(list, character));
		}

		/// <summary>
		/// Checks that a character who isn't named in full isn't allowed
		/// </summary>
		/// <param name="list">The setting</param>
		/// <param name="character">The character</param>
		[Theory]
		[InlineData("Alice", "Jane")]
		[InlineData("Alice, Jane Doe", "Jane")]
		[InlineData("Alice", "")]
		public void HoldsBackThoseNotNamed(string list, string character)
		{
			Assert.False(AllowedCharacters.Allows(list, character));
		}
	}
}
