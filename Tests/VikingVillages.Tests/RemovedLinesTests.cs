using System.Collections.Generic;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests taking out lines, talks and names
	/// </summary>
	public class RemovedLinesTests
	{
		/// <summary>
		/// Checks a line is taken out whatever its placeholders are called, and no other line is
		/// </summary>
		[Fact]
		public void ALineIsTakenOutWhateverItsPlaceholdersAreCalled()
		{
			RemovedLines removed = new RemovedLines();
			Assert.Null(removed.Remove(" Hail, {player}! "));
			Assert.True(removed.Has("Hail, {0}!"));
			Assert.True(removed.Has("Hail, {player}!"));
			Assert.False(removed.Has("Hail, Alice!"));
			Assert.False(removed.Has("Hail!"));
			Assert.False(removed.Has(null));
		}

		/// <summary>
		/// Checks what couldn't be one line is turned down
		/// </summary>
		/// <param name="line">The line</param>
		[Theory]
		[InlineData(null)]
		[InlineData(" ")]
		[InlineData("{player}")]
		public void WhatIsntALineIsTurnedDown(string line)
		{
			Assert.NotNull(new RemovedLines().Remove(line));
		}

		/// <summary>
		/// Checks a talk goes by its first line, and every line can be taken out
		/// </summary>
		[Fact]
		public void WhatsLeftIsKept()
		{
			RemovedLines removed = new RemovedLines();
			string[][] talks = { new[] { "Cold, {name}.", "It is." }, new[] { "It is.", "Hm." } };
			Assert.Same(talks, removed.Kept(talks));
			Assert.Null(removed.Remove("Cold, {name}."));
			Assert.Same(talks[1], Assert.Single(removed.Kept(talks)));
			Assert.Null(removed.Remove("It is."));
			Assert.Empty(removed.Kept(talks));
			Assert.Null(removed.Kept((IList<string>)null));
		}

		/// <summary>
		/// Checks a council talk's first line goes by how DIALOG.md has it, without its marks
		/// </summary>
		[Fact]
		public void ACouncilLineGoesWithoutItsMarks()
		{
			Assert.Equal("Greetings, {jarl}.", EnvoyCouncilSpeech.Unmarked("A: " + EnvoyCouncilSpeech.MistlandsMark + "Greetings, {jarl}."));
		}

		/// <summary>
		/// Checks nothing left to pick from is "" for a line, which can be filled in, and nothing for a talk
		/// </summary>
		[Fact]
		public void NothingLeftIsSilence()
		{
			Assert.Equal("", LineMemory.Silence<string>());
			Assert.Null(LineMemory.Silence<string[]>());
			Assert.Equal("", LineMemory.PickBy(new string[0], (int count) => throw new System.InvalidOperationException()));
		}

		/// <summary>
		/// Checks an answer with nothing left to say gives way to the next, which is only worked out when it's needed
		/// </summary>
		[Fact]
		public void TheFirstWithSomethingToSayIsSaid()
		{
			Assert.Equal("Hm.", LineMemory.FirstSaid(() => null, () => "", () => "Hm.", () => throw new System.InvalidOperationException()));
			Assert.Equal("", LineMemory.FirstSaid(() => null, () => ""));
		}

		/// <summary>
		/// Checks a moment's own lines are taken out for those it says, leaving the added ones
		/// </summary>
		[Fact]
		public void AMomentsOwnLinesAreTakenOut()
		{
			AddedLines lines = new AddedLines();
			string[] own = { "Not now!" };
			Assert.Null(lines.Clear(VikingMoment.Busy, VikingSpeakers.PC));
			Assert.Empty(lines.With(VikingMoment.Busy, own, VikingSpeakers.PC));
			Assert.Equal(own, lines.With(VikingMoment.Busy, own, VikingSpeakers.NPC));
			Assert.Equal(own, lines.With(VikingMoment.Sleepy, own, VikingSpeakers.PC));
			Assert.Null(lines.Clear(VikingMoment.Busy, VikingSpeakers.NPC));
			Assert.Null(lines.Add(VikingMoment.Busy, VikingSpeakers.Vikings, "Later!"));
			Assert.Equal(new[] { "Later!" }, lines.With(VikingMoment.Busy, own, VikingSpeakers.Vikings));
			Assert.NotNull(lines.Clear(VikingMoment.Raid, VikingSpeakers.NPC));
			Assert.NotNull(lines.Clear((VikingMoment)99, VikingSpeakers.PC));
			Assert.NotNull(lines.Clear(VikingMoment.Busy, 0));
		}

		/// <summary>
		/// Checks a name taken out is never given, whatever its case and even when it's added, while it's still known as a
		/// woman's or a man's for those who have it
		/// </summary>
		[Fact]
		public void ANameTakenOutIsNeverGiven()
		{
			AddedNames names = new AddedNames();
			string own = VikingNames.FemaleNames[0];
			Assert.Null(names.Remove(" " + own.ToUpperInvariant() + " "));
			Assert.Null(names.Remove("Oswin"));
			Assert.Null(names.Add("Oswin", false));
			Assert.DoesNotContain(own, names.Free(true));
			Assert.Contains(own, names.With(true));
			Assert.DoesNotContain("Oswin", names.Free(false));
			Assert.Equal(VikingNames.FemaleNames.Length - 1, names.Free(true).Count);
			Assert.NotNull(names.Remove(" "));
		}
	}
}
