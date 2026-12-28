using System;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the lines, talks and names other mods and content packs add
	/// </summary>
	public class AddedLinesTests
	{
		/// <summary>
		/// Checks an added line is said at its moment only, by those it's for, with the player filled in the way the mod's
		/// own lines are
		/// </summary>
		[Fact]
		public void AnAddedLineJoinsTheModsOwnForItsMomentAndSpeakers()
		{
			AddedLines added = new AddedLines();
			Assert.Null(added.Add(VikingMoment.ChatDay, VikingSpeakers.NPC, " {village} is quiet, {player}. "));
			string[] own = { "Hm." };
			Assert.Equal(new[] { "Hm.", "{village} is quiet, {0}." }, added.With(VikingMoment.ChatDay, own, VikingSpeakers.NPC));
			Assert.Equal(own, added.With(VikingMoment.ChatDay, own, VikingSpeakers.PC));
			Assert.Equal(own, added.With(VikingMoment.ChatNight, own, VikingSpeakers.NPC));
		}

		/// <summary>
		/// Checks who says something added - with the speaker unknown, only what both kinds of viking say, and one of any
		/// other kind says nothing added
		/// </summary>
		/// <param name="who">Who it was added for</param>
		/// <param name="speaker">What the speaker is</param>
		/// <param name="suits">Whether it's said</param>
		[Theory]
		[InlineData(VikingSpeakers.Everyone, VikingSpeakers.Dvergr, true)]
		[InlineData(VikingSpeakers.Vikings, VikingSpeakers.Dvergr, false)]
		[InlineData(VikingSpeakers.Vikings, VikingSpeakers.Vikings, true)]
		[InlineData(VikingSpeakers.PC, VikingSpeakers.Vikings, false)]
		[InlineData(VikingSpeakers.Everyone, (VikingSpeakers)0, false)]
		public void OnlyThoseALineIsForSayIt(VikingSpeakers who, VikingSpeakers speaker, bool suits)
		{
			Assert.Equal(suits, AddedLines.Suits(who, speaker));
		}

		/// <summary>
		/// Checks a line that couldn't be said is turned down
		/// </summary>
		/// <param name="when">Its moment</param>
		/// <param name="who">Who it's for</param>
		/// <param name="line">The line</param>
		[Theory]
		[InlineData(VikingMoment.Busy, VikingSpeakers.PC, "")]
		[InlineData(VikingMoment.Busy, VikingSpeakers.PC, null)]
		[InlineData(VikingMoment.Busy, VikingSpeakers.PC, "Not\nnow")]
		[InlineData(VikingMoment.Busy, VikingSpeakers.PC, "Not now, {player}")]
		[InlineData(VikingMoment.ChatDay, VikingSpeakers.PC, "Hello, {0}")]
		[InlineData(VikingMoment.ChatDay, VikingSpeakers.PC, "Hello, {player")]
		[InlineData(VikingMoment.ChatDay, VikingSpeakers.PC, "Hello, player}")]
		[InlineData(VikingMoment.ChatDay, VikingSpeakers.PC, "Hello, {{player}}")]
		[InlineData(VikingMoment.ChatDay, VikingSpeakers.PC, "Hello, {Player}")]
		[InlineData(VikingMoment.ChatDay, (VikingSpeakers)0, "Hello")]
		[InlineData(VikingMoment.ChatDay, (VikingSpeakers)8, "Hello")]
		[InlineData(VikingMoment.Raid, VikingSpeakers.NPC, "To arms!")]
		[InlineData(VikingMoment.Mourn, VikingSpeakers.Dvergr, "Rest, {fallen}")]
		[InlineData((VikingMoment)99, VikingSpeakers.PC, "Lost")]
		public void ALineThatCantBeSaidIsLeftOut(VikingMoment when, VikingSpeakers who, string line)
		{
			Assert.NotNull(new AddedLines().Add(when, who, line));
		}

		/// <summary>
		/// Checks every moment takes a line, and one that's too long is turned down
		/// </summary>
		[Fact]
		public void EveryMomentTakesALine()
		{
			foreach (VikingMoment when in Enum.GetValues(typeof(VikingMoment)))
			{
				Assert.Null(new AddedLines().Add(when, VikingSpeakers.Everyone, new string('a', AddedLines.MaxLength)));
				Assert.NotNull(new AddedLines().Add(when, VikingSpeakers.Everyone, new string('a', AddedLines.MaxLength + 1)));
			}
		}

		/// <summary>
		/// Checks every line added for a moment can be filled in by string.Format, as the mod's own are
		/// </summary>
		[Fact]
		public void AnAddedLineIsReadyToFillIn()
		{
			AddedLines added = new AddedLines();
			Assert.Null(added.Add(VikingMoment.Alarm, VikingSpeakers.PC, "{enemy}! {enemy} in {village}!"));
			string line = added.With(VikingMoment.Alarm, new string[0], VikingSpeakers.PC)[0];
			Assert.Equal("Troll! Troll in {Home}!", string.Format(VikingSpeech.WithVillage(line, "{Home}"), "Troll"));
		}

		/// <summary>
		/// Checks a talk is had only when both suit it, and one naming the village only when it has a name
		/// </summary>
		[Fact]
		public void ATalkIsForBothWhoHaveIt()
		{
			AddedLines added = new AddedLines();
			Assert.Null(added.AddTalk(VikingSpeakers.PC, new[] { "Cold, {name}.", "It is." }));
			Assert.Null(added.AddTalk(VikingSpeakers.Everyone, new[] { "I like {village}.", "So do I, {name}." }));
			Assert.Equal(2, added.Talks(VikingSpeakers.PC, VikingSpeakers.PC, true).Count);
			Assert.Single(added.Talks(VikingSpeakers.PC, VikingSpeakers.PC, false));
			Assert.Single(added.Talks(VikingSpeakers.PC, VikingSpeakers.NPC, true));
			Assert.Empty(added.Talks(VikingSpeakers.PC, VikingSpeakers.Dvergr, false));
		}

		/// <summary>
		/// Checks a talk that couldn't be had is turned down
		/// </summary>
		/// <param name="lines">Its lines</param>
		[Theory]
		[InlineData(null)]
		[InlineData(new object[] { new[] { "Alone." } })]
		[InlineData(new object[] { new[] { "1", "2", "3", "4", "5" } })]
		[InlineData(new object[] { new[] { "Hello.", "" } })]
		[InlineData(new object[] { new[] { "Hello, {player}.", "Hm." } })]
		public void ATalkThatCantBeHadIsLeftOut(string[] lines)
		{
			Assert.NotNull(new AddedLines().AddTalk(VikingSpeakers.PC, lines));
		}

		/// <summary>
		/// Checks each of a Dvergr's moments that lines can be added for goes by the right one, greetings by the time of
		/// day
		/// </summary>
		[Fact]
		public void ADvergrSaysAddedLinesAtTheSameMoments()
		{
			Assert.Equal(VikingMoment.GreetDay, VillageDvergrSpeech.AddedMoment(DvergrMoment.Greet, false));
			Assert.Equal(VikingMoment.GreetNight, VillageDvergrSpeech.AddedMoment(DvergrMoment.Greet, true));
			Assert.Equal(VikingMoment.Raid, VillageDvergrSpeech.AddedMoment(DvergrMoment.ToArms, false));
			Assert.Null(VillageDvergrSpeech.AddedMoment(DvergrMoment.Introduce, false));
		}

		/// <summary>
		/// Checks an added name joins the women's or the men's
		/// </summary>
		[Fact]
		public void AnAddedNameJoinsItsList()
		{
			AddedNames names = new AddedNames();
			Assert.Null(names.Add(" Alice ", true));
			Assert.Null(names.Add("Oswin", false));
			Assert.Contains("Alice", names.With(true));
			Assert.DoesNotContain("Alice", names.With(false));
			Assert.Contains("Oswin", names.With(false));
			Assert.Equal(VikingNames.MaleNames.Length + 1, names.With(false).Count);
		}

		/// <summary>
		/// Checks a name no viking could go by, or that's there already, is turned down
		/// </summary>
		/// <param name="name">The name</param>
		[Theory]
		[InlineData(null)]
		[InlineData(" ")]
		[InlineData("Alice the Bold")]
		[InlineData("<b>Alice</b>")]
		[InlineData("Aliceeeeeeeeeeeeeeeeeeeee")]
		[InlineData("jane")]
		[InlineData("elsa")]
		[InlineData("OLAF")]
		public void ANameThatCantBeUsedIsLeftOut(string name)
		{
			AddedNames names = new AddedNames();
			Assert.Null(names.Add("Jane", true));
			Assert.NotNull(names.Add(name, true));
			Assert.NotNull(names.Add(name, false));
		}
	}
}
