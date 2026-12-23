using System.Collections.Generic;

namespace Subtitles.Tests
{
	/// <summary>
	/// Tests reading PO files, and that the translations the mod comes with fit its template
	/// </summary>
	public class PoFileTests
	{
		private const string Header = "\uFEFFmsgid \"\"\r\nmsgstr \"\"\r\n\"Language: de\\n\"\r\n\r\n";

		[Fact]
		public void ReadsBothTextsByToken()
		{
			string file = Header + "#. A note - \"Wolf howling\"\r\nmsgctxt \"caption_howling\"\r\nmsgid \"{name} howling\"\r\nmsgstr \"{name} heult\"\r\n";
			Assert.Equal("{name} heult", Assert.Single(PoFile.ReadTranslations(file)).Value);
			Assert.Equal("{name} howling", PoFile.ReadEnglish(file)["CAPTION_HOWLING"]);
		}

		[Fact]
		public void LeavesOutEmptyFuzzyAndRemovedTranslations()
		{
			string file = Header + "msgctxt \"a\"\nmsgid \"A\"\nmsgstr \"\"\n\n#, fuzzy\nmsgctxt \"b\"\nmsgid \"B\"\nmsgstr \"Bb\"\n\nmsgctxt \"c\"\nmsgid \"C\"\nmsgstr \"Cc\"\n\n#~ msgctxt \"d\"\n#~ msgid \"D\"\n#~ msgstr \"Dd\"\n";
			Assert.Equal("Cc", Assert.Single(PoFile.ReadTranslations(file)).Value);
			Assert.Equal(3, PoFile.ReadEnglish(file).Count);
		}

		[Fact]
		public void JoinsSplitTextsAndReadsEscapes()
		{
			string file = "msgctxt \"a\"\nmsgid \"A\"\nmsgstr \"\"\n\"one \"\n\"\\\"two\\\" \\\\\"\nmsgctxt \"b\"\nmsgid \"B\"\nmsgstr \"Bb\"";
			Dictionary<string, string> texts = PoFile.ReadTranslations(file);
			Assert.Equal("one \"two\" \\", texts["a"]);
			Assert.Equal("Bb", texts["b"]);
		}

		[Fact]
		public void AnEmptyFileHasNoTexts()
		{
			Assert.Empty(PoFile.ReadTranslations(""));
		}

		[Fact]
		public void EveryTranslationFitsTheTemplate()
		{
			Dictionary<string, string> english = PoFile.ReadEnglish(TranslationFiles.ReadEmbedded(TranslationFiles.Template));
			int languages = 0;
			foreach (string name in typeof(Plugin).Assembly.GetManifestResourceNames())
			{
				if (!name.EndsWith(".po"))
				{
					continue;
				}
				languages++;
				Dictionary<string, string> translated = PoFile.ReadTranslations(TranslationFiles.ReadEmbedded(name));
				Assert.NotEmpty(translated);
				foreach (KeyValuePair<string, string> text in translated)
				{
					Assert.True(english.TryGetValue(text.Key, out string source), name + " has " + text.Key + ", which isn't in the template");
					Assert.True(source.Contains(SubtitleTexts.NamePlace) == text.Value.Contains(SubtitleTexts.NamePlace), name + " doesn't match the template's {name} in " + text.Key);
				}
			}
			Assert.True(languages > 0);
		}
	}
}
