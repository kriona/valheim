using CraftingSearch.Search;
using Xunit;

namespace CraftingSearch.Tests
{
	/// <summary>
	/// Tests how the search text is compared with a recipe's names
	/// </summary>
	public class RecipeFilterTests
	{
		[Fact]
		public void NormalizeLowersCaseAndTakesOutWhitespace()
		{
			Assert.Equal("ironsword", RecipeFilter.Normalize(" Iron\tSword "));
		}

		[Fact]
		public void NormalizeTurnsNullIntoEmpty()
		{
			Assert.Equal("", RecipeFilter.Normalize(null));
		}

		[Fact]
		public void EmptyTermMatchesEverything()
		{
			Assert.True(RecipeFilter.Matches("", new string[0]));
		}

		[Fact]
		public void TermMatchesAnywhereInAName()
		{
			Assert.True(RecipeFilter.Matches("sword", new[] { "Iron Sword" }));
			Assert.True(RecipeFilter.Matches("onsw", new[] { "Iron Sword" }));
		}

		[Fact]
		public void TermIgnoresSpacesInTheName()
		{
			Assert.True(RecipeFilter.Matches(RecipeFilter.Normalize("iron sword"), new[] { "Iron Sword" }));
			Assert.True(RecipeFilter.Matches(RecipeFilter.Normalize("ironsword"), new[] { "Iron  Sword" }));
		}

		[Fact]
		public void TermMatchesAnyOfTheNames()
		{
			Assert.True(RecipeFilter.Matches("bronze", new[] { "Bronze Axe", "Wood", "Bronze" }));
			Assert.True(RecipeFilter.Matches("wood", new[] { "Club", null, "Wood" }));
		}

		[Fact]
		public void TermThatIsInNoNameDoesNotMatch()
		{
			Assert.False(RecipeFilter.Matches("silver", new[] { "Iron Sword", "Iron", "Leather scraps" }));
			Assert.False(RecipeFilter.Matches("silver", new string[0]));
		}
	}
}
