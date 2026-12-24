using System.Collections.Generic;
using System.IO;

namespace Subtitles.Tests
{
	/// <summary>
	/// Tests reading the files other mods give their sounds' subtitles in
	/// </summary>
	public class ModFileTests
	{
		private static readonly Dictionary<string, string> none = new Dictionary<string, string>();

		[Theory]
		[InlineData("MyMod.Subtitles.Sounds.txt", "Sounds.txt")]
		[InlineData("Subtitles/German.po", "German.po")]
		[InlineData("My.Mod.Subtitles.Subtitles.pot", "Subtitles.pot")]
		[InlineData("MyMod.Subtitles.Portuguese_Brazilian.po", "Portuguese_Brazilian.po")]
		[InlineData("MyMod.Sounds.txt", null)]
		[InlineData("MyMod.Subtitles.pot", null)]
		[InlineData("MyMod.MySubtitles.Sounds.txt", null)]
		[InlineData("MyMod.Subtitles.icon.png", null)]
		public void FindsTheFilesOfASubtitlesFolder(string resource, string name)
		{
			Assert.Equal(name, ModFile.NameOf(resource));
		}

		[Fact]
		public void ReadsOnlyTheSubtitleFilesOfAFolder()
		{
			string folder = Directory.CreateTempSubdirectory("SubtitlesTests").FullName;
			try
			{
				File.WriteAllText(Path.Combine(folder, "Sounds.txt"), "sfx_a = general $a");
				File.WriteAllText(Path.Combine(folder, "German.po"), "msgctxt \"a\"");
				File.WriteAllText(Path.Combine(folder, "notes.md"), "Not a subtitle file");
				List<ModFile> files = new List<ModFile>();
				ModFiles.AddFolder(files, "My Mod", folder);
				Assert.Equal(2, files.Count);
				Assert.All(files, (ModFile file) => Assert.Equal("My Mod", file.Mod));
				Assert.Equal("sfx_a = general $a", files.Find((ModFile file) => file.Name == "Sounds.txt").Contents);
				Assert.Equal("msgctxt \"a\"", files.Find((ModFile file) => file.Name == "German.po").Contents);
			}
			finally
			{
				Directory.Delete(folder, true);
			}
		}

		[Theory]
		[InlineData("$enemy_deer", "enemy_deer")]
		[InlineData("Big Troll", SubtitleTexts.Plain + "Big Troll")]
		[InlineData("", null)]
		[InlineData(null, null)]
		public void ReadsACaptionAsATokenOrPlainWords(string caption, string token)
		{
			Assert.Equal(token, SoundListener.Token(caption));
		}

		[Fact]
		public void AddsAModsRulesAndSkipsBadLines()
		{
			SoundRules rules = new SoundRules("sfx_a = general $caption_a\n$x = $y");
			List<string> bad = new List<string>();
			rules.AddMod("sfx_a = general $my_a\nsfx_b = nonsense\nmy_* = enemy $my_name $my_phrase\n$x = $z\ncreature MyTroll = $my_troll", bad.Add);
			Assert.Equal("my_a", rules.Find("sfx_a").Phrase);
			Assert.Equal("my_name", rules.Find("my_roar").Name);
			Assert.Null(rules.Find("sfx_b"));
			Assert.Single(bad);
			Assert.Equal("y", rules.Resolve("x"));
			Assert.Equal("my_troll", rules.NameOf("MyTroll", "$enemy_troll"));
		}

		[Fact]
		public void NamesACreatureByItsTokenOrItsPlainName()
		{
			SoundRules rules = new SoundRules("");
			Assert.Equal("enemy_troll", rules.NameOf("Troll", "$enemy_troll"));
			Assert.Equal(SubtitleTexts.Plain + "Big Troll", rules.NameOf("BigTroll", "Big Troll"));
			Assert.Null(rules.NameOf("Nameless", ""));
		}

		[Fact]
		public void PutsPlainWordsInASubtitle()
		{
			Dictionary<string, string> english = TextLines.Parse("caption_howling = {name} howling");
			SubtitleTexts texts = new SubtitleTexts(none, english, (string token) => null, null);
			Assert.Equal("Big Troll howling", texts.Compose(SubtitleTexts.Plain + "Big Troll", "caption_howling"));
			Assert.Equal("Big Troll humming", texts.Compose(SubtitleTexts.Plain + "Big Troll", SubtitleTexts.Plain + "humming"));
			Assert.Equal("Humming", texts.Compose(null, SubtitleTexts.Plain + "humming"));
		}

		[Fact]
		public void AModsTextsDontReplaceTheSubtitlesOwn()
		{
			Dictionary<string, string> own = TextLines.Parse("caption_howling = {name} howling");
			ModFile[] files = new ModFile[]
			{
				new ModFile("A", "Subtitles.pot", "msgctxt \"caption_howling\"\nmsgid \"wrong\"\nmsgstr \"\"\n\nmsgctxt \"my_troll\"\nmsgid \"My Troll\"\nmsgstr \"\"\n"),
				new ModFile("B", "German.po", "msgctxt \"my_troll\"\nmsgid \"My Troll\"\nmsgstr \"Mein Troll\"\n")
			};
			TranslationFiles.AddMissing(own, files, "Subtitles.pot", PoFile.ReadEnglish);
			Assert.Equal("{name} howling", own["caption_howling"]);
			Assert.Equal("My Troll", own["my_troll"]);
			Dictionary<string, string> german = new Dictionary<string, string>();
			TranslationFiles.AddMissing(german, files, "German.po", PoFile.ReadTranslations);
			Assert.Equal("Mein Troll", german["my_troll"]);
		}
	}
}
