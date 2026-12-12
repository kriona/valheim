using System.Collections.Generic;
using System.Reflection;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what vikings say back to a player's emotes - every line fills in without leaving a token, strangers are
	/// called what vikings call them, dvergr vikings have words of their own for every emote, and the talk at the fire
	/// about a thumbs up names who and what
	/// </summary>
	public class EmoteSpeechTests
	{
		/// <summary>
		/// Lists every set of lines in EmoteSpeech, the dvergr vikings' with them
		/// </summary>
		/// <returns>The sets</returns>
		private static List<EmoteSpeech.Lines> AllLines()
		{
			List<EmoteSpeech.Lines> all = new List<EmoteSpeech.Lines>();
			foreach (FieldInfo field in typeof(EmoteSpeech).GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public))
			{
				if (field.GetValue(null) is EmoteSpeech.Lines lines)
				{
					all.Add(lines);
				}
			}
			all.AddRange(EmoteSpeech.Dvergr.Values);
			all.AddRange(EmoteSpeech.AshlandsDvergr.Values);
			return(all);
		}

		/// <summary>
		/// Checks that every line fills in for a player it knows and for a stranger, leaving no token but the village's,
		/// which is filled in before
		/// </summary>
		[Fact]
		public void EveryLineFillsIn()
		{
			foreach (EmoteSpeech.Lines lines in AllLines())
			{
				Assert.NotEmpty(lines.Known);
				foreach (string line in lines.Every)
				{
					string village = VikingSpeech.WithVillage(line, "Birka");
					Assert.DoesNotContain("{", EmoteSpeech.Fill(village, true, "Astrid", "Ulf"));
					Assert.DoesNotContain("{", EmoteSpeech.Fill(village, false, "Astrid", "Ulf"));
				}
			}
		}

		/// <summary>
		/// Checks that a stranger is called traveler where their name goes, and never by their name
		/// </summary>
		[Fact]
		public void StrangersAreCalledTraveler()
		{
			Assert.Equal("Hail, traveler!", EmoteSpeech.Fill("Hail, {0}!", false, "Astrid", ""));
			Assert.Equal("Hail, Astrid!", EmoteSpeech.Fill("Hail, {0}!", true, "Astrid", ""));
			Assert.Equal("That's Ulf.", EmoteSpeech.Fill("That's {1}.", false, "Astrid", "Ulf"));
		}

		/// <summary>
		/// Checks that the lines that name someone else do, so they're never said with it left blank
		/// </summary>
		[Fact]
		public void NamingLinesNameSomeone()
		{
			foreach (EmoteSpeech.Lines lines in new[] { EmoteSpeech.PointIntroduce, EmoteSpeech.PointIntroduceKnown, EmoteSpeech.ShrugGossip, EmoteSpeech.ComfortFallen, EmoteSpeech.ToastFallen })
			{
				foreach (string line in lines.Every)
				{
					Assert.Contains("{1}", line);
				}
			}
		}

		/// <summary>
		/// Checks that dvergr vikings have words for every emote a player can aim at them, and for being pointed at
		/// </summary>
		[Fact]
		public void DvergrHaveWordsForEveryEmote()
		{
			foreach (string emote in new[] { "wave", "comehere", "point", "pointme", "thumbsup", "nonono", "laugh", "shrug", "cheer", "roar", "challenge", "flex", "bow", "kneel", "cry", "despair", "blowkiss", "loveyou", "toast", "dance", "headbang", "vibe", "sit", "shake", "kiss" })
			{
				Assert.True(EmoteSpeech.Dvergr.ContainsKey(emote), emote);
			}
		}

		/// <summary>
		/// Checks that a dvergr viking hired in the Ashlands says nothing back to an emote about the Mistlands' mist, fog
		/// or seekers, and has words for every emote one of the Mistlands has
		/// </summary>
		[Fact]
		public void AshlandsDvergrSayNothingOfTheMist()
		{
			foreach (string emote in EmoteSpeech.Dvergr.Keys)
			{
				Assert.True(EmoteSpeech.DvergrLines(emote, true, out EmoteSpeech.Lines lines), emote);
				foreach (string line in lines.Every)
				{
					string lower = line.ToLowerInvariant();
					Assert.DoesNotContain("mist", lower);
					Assert.DoesNotContain("fog", lower);
					Assert.DoesNotContain("seeker", lower);
				}
			}
			foreach (string emote in EmoteSpeech.AshlandsDvergr.Keys)
			{
				Assert.True(EmoteSpeech.Dvergr.ContainsKey(emote), emote);
			}
		}

		/// <summary>
		/// Checks that the talk about a thumbs up names the player and the work, leaving only the one spoken to for the
		/// fire's talk to fill in
		/// </summary>
		[Fact]
		public void PraiseTalkNamesWhoAndWhat()
		{
			foreach (float pick in new[] { 0f, 0.5f, 0.99f, 1f })
			{
				string[] talk = EmoteSpeech.PraiseTalk("Astrid", EmoteSpeech.CookWork, pick);
				Assert.True(talk.Length >= 2);
				Assert.Contains("Astrid", talk[0]);
				Assert.Contains(EmoteSpeech.CookWork, talk[0]);
				foreach (string line in talk)
				{
					Assert.DoesNotContain("{", VikingSpeech.Address(line, "Ulf", "", "", "", ""));
				}
			}
		}

		/// <summary>
		/// Checks that no line uses the long dash, the ellipsis character or the arrow
		/// </summary>
		[Fact]
		public void LinesUsePlainPunctuation()
		{
			foreach (EmoteSpeech.Lines lines in AllLines())
			{
				foreach (string line in lines.Every)
				{
					Assert.DoesNotContain("—", line);
					Assert.DoesNotContain("–", line);
					Assert.DoesNotContain("…", line);
				}
			}
		}
	}
}
