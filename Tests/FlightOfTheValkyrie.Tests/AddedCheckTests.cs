using Kriona.Modding;
using Xunit;

namespace FlightOfTheValkyrie.Tests
{
	/// <summary>
	/// Tests comparing what other mods add with the server's
	/// </summary>
	public class AddedCheckTests
	{
		[Fact]
		public void TheSameNamesInAnotherOrderLetAPlayerIn()
		{
			Assert.Null(AddedCheck.Difference(new string[0], new string[0]));
			Assert.Null(AddedCheck.Difference(new[] { "Storm", "Frost" }, new[] { "Frost", "Storm" }));
		}

		[Fact]
		public void ANameOnlyOneSideHasIsTold()
		{
			string missing = AddedCheck.Difference(new[] { "Storm", "Frost" }, new[] { "Frost" });
			Assert.Contains("requires", missing);
			Assert.Contains("Storm", missing);
			Assert.DoesNotContain("Frost", missing);
			string extra = AddedCheck.Difference(new string[0], new[] { "Frost" });
			Assert.Contains("doesn't have", extra);
			Assert.Contains("Frost", extra);
			Assert.Equal(2, AddedCheck.Difference(new[] { "Storm" }, new[] { "Frost" }).Split('\n').Length);
		}
	}
}
