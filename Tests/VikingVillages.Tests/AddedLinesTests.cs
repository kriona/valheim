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
			Assert.Null(added.Add(VikingMoment.ChatDay, VikingKinds.NPC, " {village} is quiet, {player}. "));
			string[] own = { "Hm." };
			Assert.Equal(new[] { "Hm.", "{village} is quiet, {0}." }, added.With(VikingMoment.ChatDay, own, VikingKinds.NPC));
			Assert.Equal(own, added.With(VikingMoment.ChatDay, own, VikingKinds.PC));
			Assert.Equal(own, added.With(VikingMoment.ChatNight, own, VikingKinds.NPC));
		}

		/// <summary>
		/// Checks who says something added - with the speaker unknown, only what both kinds of viking say, and one of any
		/// other kind says nothing added
		/// </summary>
		/// <param name="who">Who it was added for</param>
		/// <param name="speaker">What the speaker is</param>
		/// <param name="suits">Whether it's said</param>
		[Theory]
		[InlineData(VikingKinds.Everyone, VikingKinds.Dvergr, true)]
		[InlineData(VikingKinds.Vikings, VikingKinds.Dvergr, false)]
		[InlineData(VikingKinds.Vikings, VikingKinds.Vikings, true)]
		[InlineData(VikingKinds.PC, VikingKinds.Vikings, false)]
		[InlineData(VikingKinds.Everyone, (VikingKinds)0, false)]
		public void OnlyThoseALineIsForSayIt(VikingKinds who, VikingKinds speaker, bool suits)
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
		[InlineData(VikingMoment.Busy, VikingKinds.PC, "")]
		[InlineData(VikingMoment.Busy, VikingKinds.PC, null)]
		[InlineData(VikingMoment.Busy, VikingKinds.PC, "Not\nnow")]
		[InlineData(VikingMoment.Busy, VikingKinds.PC, "Not now, {player}")]
		[InlineData(VikingMoment.ChatDay, VikingKinds.PC, "Hello, {0}")]
		[InlineData(VikingMoment.ChatDay, VikingKinds.PC, "Hello, {player")]
		[InlineData(VikingMoment.ChatDay, VikingKinds.PC, "Hello, player}")]
		[InlineData(VikingMoment.ChatDay, VikingKinds.PC, "Hello, {{player}}")]
		[InlineData(VikingMoment.ChatDay, VikingKinds.PC, "Hello, {Player}")]
		[InlineData(VikingMoment.ChatDay, (VikingKinds)0, "Hello")]
		[InlineData(VikingMoment.ChatDay, (VikingKinds)8, "Hello")]
		[InlineData(VikingMoment.Raid, VikingKinds.NPC, "To arms!")]
		[InlineData(VikingMoment.Mourn, VikingKinds.Dvergr, "Rest, {fallen}")]
		[InlineData((VikingMoment)99, VikingKinds.PC, "Lost")]
		public void ALineThatCantBeSaidIsLeftOut(VikingMoment when, VikingKinds who, string line)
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
				Assert.Null(new AddedLines().Add(when, VikingKinds.Everyone, new string('a', AddedLines.MaxLength)));
				Assert.NotNull(new AddedLines().Add(when, VikingKinds.Everyone, new string('a', AddedLines.MaxLength + 1)));
			}
		}

		/// <summary>
		/// Checks every line added for a moment can be filled in by string.Format, as the mod's own are
		/// </summary>
		[Fact]
		public void AnAddedLineIsReadyToFillIn()
		{
			AddedLines added = new AddedLines();
			Assert.Null(added.Add(VikingMoment.Alarm, VikingKinds.PC, "{enemy}! {enemy} in {village}!"));
			string line = added.With(VikingMoment.Alarm, new string[0], VikingKinds.PC)[0];
			Assert.Equal("Troll! Troll in {Home}!", string.Format(VikingSpeech.WithVillage(line, "{Home}"), "Troll"));
		}

		/// <summary>
		/// Checks a talk is had only when both suit it, and one naming the village only when it has a name
		/// </summary>
		[Fact]
		public void ATalkIsForBothWhoHaveIt()
		{
			AddedLines added = new AddedLines();
			Assert.Null(added.AddTalk(VikingKinds.PC, new[] { "Cold, {name}.", "It is." }));
			Assert.Null(added.AddTalk(VikingKinds.Everyone, new[] { "I like {village}.", "So do I, {name}." }));
			Assert.Equal(2, added.Talks(VikingKinds.PC, VikingKinds.PC, true).Count);
			Assert.Single(added.Talks(VikingKinds.PC, VikingKinds.PC, false));
			Assert.Single(added.Talks(VikingKinds.PC, VikingKinds.NPC, true));
			Assert.Empty(added.Talks(VikingKinds.PC, VikingKinds.Dvergr, false));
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
			Assert.NotNull(new AddedLines().AddTalk(VikingKinds.PC, lines));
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
