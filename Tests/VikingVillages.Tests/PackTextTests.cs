using System.Collections.Generic;
using System.IO;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests reading a content pack's text files
	/// </summary>
	public class PackTextTests
	{
		/// <summary>
		/// Adds a Lines.txt
		/// </summary>
		/// <param name="lines">Where its lines are added</param>
		/// <param name="text">The file's lines</param>
		/// <returns>What's wrong with it</returns>
		private static List<string> AddLines(AddedLines lines, params string[] text)
		{
			List<string> problems = new List<string>();
			foreach (PackText.Section section in PackText.Read(text))
			{
				ContentPacks.AddLines(section, lines, problems);
			}
			return(problems);
		}

		/// <summary>
		/// Checks headings, comments and blank lines are told apart
		/// </summary>
		[Fact]
		public void LinesGoUnderTheirHeading()
		{
			List<PackText.Section> sections = PackText.Read(new[] { "# Mine", "[ ChatDay : PC, Dvergr ]", "One", "# Not this", "Two", "", "", "  Three  ", "[Talk]" });
			Assert.Equal(2, sections.Count);
			Assert.Equal("ChatDay", sections[0].Title);
			Assert.Equal("PC, Dvergr", sections[0].Who);
			Assert.Equal(2, sections[0].Groups.Count);
			Assert.Equal(new[] { "One", "Two", "Three" }, sections[0].Lines());
			Assert.Equal("Talk", sections[1].Title);
			Assert.Empty(sections[1].Groups);
		}

		/// <summary>
		/// Checks lines and talks are added for who their heading says, or every viking who isn't a Dvergr when it doesn't
		/// </summary>
		[Fact]
		public void LinesAndTalksAreAdded()
		{
			AddedLines lines = new AddedLines();
			Assert.Empty(AddLines(lines, "[chatday]", "Hello, {player}.", "[Busy: npc, dvergr]", "No!", "[Talk]", "Cold.", "It is.", "", "Hungry, {name}?", "Always.", "Me too."));
			Assert.Equal(new[] { "Hello, {0}." }, lines.With(VikingMoment.ChatDay, new string[0], VikingSpeakers.PC));
			Assert.Empty(lines.With(VikingMoment.ChatDay, new string[0], VikingSpeakers.Dvergr));
			Assert.Equal(new[] { "No!" }, lines.With(VikingMoment.Busy, new string[0], VikingSpeakers.Dvergr));
			Assert.Empty(lines.With(VikingMoment.Busy, new string[0], VikingSpeakers.PC));
			List<string[]> talks = lines.Talks(VikingSpeakers.PC, VikingSpeakers.NPC, false);
			Assert.Equal(2, talks.Count);
			Assert.Equal(3, talks[1].Length);
		}

		/// <summary>
		/// Checks each mistake is noted and what's right is still added
		/// </summary>
		[Fact]
		public void MistakesAreNoted()
		{
			AddedLines lines = new AddedLines();
			List<string> problems = AddLines(lines, "Loose line", "[Lunch]", "Hungry.", "[3]", "Hm.", "[Busy: Trolls]", "No!", "[Busy]", "Not now, {player}!", "Not now!", "[Talk]", "Alone.");
			Assert.Equal(6, problems.Count);
			Assert.Equal(new[] { "Not now!" }, lines.With(VikingMoment.Busy, new string[0], VikingSpeakers.PC));
		}

		/// <summary>
		/// Checks names are read a line each or with commas between them
		/// </summary>
		[Fact]
		public void NamesAreAdded()
		{
			AddedNames names = new AddedNames();
			List<string> problems = new List<string>();
			foreach (PackText.Section section in PackText.Read(new[] { "[Female]", "Alice, Jane,", "Maud", "[male]", "Oswin", "Oswin", "[Trolls]", "Ugg" }))
			{
				ContentPacks.AddNames(section, names, problems);
			}
			Assert.Equal(new[] { "Alice", "Jane", "Maud" }, names.With(true).GetRange(VikingNames.FemaleNames.Length, 3));
			Assert.Contains("Oswin", names.With(false));
			Assert.Equal(2, problems.Count);
		}

		/// <summary>
		/// Checks everything in the example pack for other modders to copy can be used
		/// </summary>
		[Fact]
		public void TheExamplePackIsRight()
		{
			string pack = Path.Combine(VillageBlueprintsTests.RepositoryFolder(), "Examples", "ExampleVikingPack", ContentPacks.FolderName);
			AddedNames names = new AddedNames();
			List<string> problems = new List<string>();
			foreach (PackText.Section section in PackText.Read(File.ReadAllLines(Path.Combine(pack, ContentPacks.NamesFile))))
			{
				ContentPacks.AddNames(section, names, problems);
			}
			Assert.Empty(problems);
			AddedLines lines = new AddedLines();
			Assert.Empty(AddLines(lines, File.ReadAllLines(Path.Combine(pack, ContentPacks.LinesFile))));
			Assert.Equal(2, lines.Talks(VikingSpeakers.PC, VikingSpeakers.NPC, true).Count);
		}
	}
}
