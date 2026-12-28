using System;
using Xunit;

namespace FlightOfTheValkyrie.Tests
{
	/// <summary>
	/// Tests the lines and names other mods add
	/// </summary>
	public class AddedLinesTests
	{
		[Fact]
		public void AnAddedLineJoinsTheModsOwnForItsMomentOnly()
		{
			AddedLines added = new AddedLines();
			Assert.Null(added.Add(ValkyrieLine.Wave, "Skies be clear."));
			Assert.Equal(new[] { "Friend.", "Skies be clear." }, added.With(ValkyrieLine.Wave, new[] { "Friend." }));
			Assert.Equal(new[] { "Mine." }, added.With(ValkyrieLine.Point, new[] { "Mine." }));
		}

		[Theory]
		[InlineData(ValkyrieLine.Wave, "")]
		[InlineData(ValkyrieLine.Wave, null)]
		[InlineData(ValkyrieLine.WildIntroduction, "I won't say.")]
		[InlineData(ValkyrieLine.BefriendedIntroduction, "Hello.")]
		[InlineData((ValkyrieLine)99, "Lost.")]
		public void ALineSheCantSayIsLeftOut(ValkyrieLine when, string line)
		{
			AddedLines added = new AddedLines();
			Assert.NotNull(added.Add(when, line));
			Assert.Equal(new[] { "Hm." }, added.With(when, new[] { "Hm." }));
		}

		[Fact]
		public void AnIntroductionWithHerNameIsAdded()
		{
			AddedLines added = new AddedLines();
			Assert.Null(added.Add(ValkyrieLine.WildIntroduction, "They call me {0}."));
		}

		[Fact]
		public void AddedNamesJoinTheModsOwn()
		{
			AddedLines added = new AddedLines();
			Assert.Null(added.AddName("Alice"));
			Assert.NotNull(added.AddName(" "));
			Assert.Equal(new[] { "Skuld", "Alice" }, added.WithNames(new[] { "Skuld" }));
		}

		[Fact]
		public void EveryMomentHasLines()
		{
			foreach (ValkyrieLine when in Enum.GetValues<ValkyrieLine>())
			{
				Assert.NotEmpty(ValkyrieLines.Own(when));
			}
		}
	}
}
