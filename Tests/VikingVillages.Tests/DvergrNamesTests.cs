using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the names of the game's Dvergr, the players they know, how their names show and what they say giving them
	/// </summary>
	public class DvergrNamesTests
	{
		/// <summary>
		/// Checks that the names are each listed once, none is one a viking is given or one of the legends, and none is
		/// blank or carries markup
		/// </summary>
		[Fact]
		public void TheNamesAreTheirOwn()
		{
			HashSet<string> seen = new HashSet<string>();
			HashSet<string> vikings = new HashSet<string>(VikingNames.MaleNames);
			vikings.UnionWith(VikingNames.FemaleNames);
			foreach (string name in DvergrNames.Names)
			{
				Assert.True(seen.Add(name), "Listed twice: " + name);
				Assert.DoesNotContain(name, vikings);
				Assert.False(string.IsNullOrWhiteSpace(name));
				Assert.Equal(name.Trim(), name);
				Assert.DoesNotContain("<", name);
				Assert.DoesNotContain("$", name);
				Assert.True(char.IsUpper(name[0]), "Starts lowercase: " + name);
			}
			foreach (string legend in new[] { "Hugin", "Munin", "Alviss", "Andvari", "Fafnir", "Vili", "Nidhogg" })
			{
				Assert.DoesNotContain(legend, DvergrNames.Names);
			}
		}

		/// <summary>
		/// Checks that only the Deep North's imprisoned Dvergr counts as imprisoned, so the other Dvergr are still named
		/// </summary>
		[Fact]
		public void OnlyTheDeepNorthsDvergrAreImprisoned()
		{
			Assert.True(DvergrNames.IsImprisoned("DvergerDeepNorth"));
			Assert.False(DvergrNames.IsImprisoned("Dverger"));
			Assert.False(DvergrNames.IsImprisoned("DvergerAshlands"));
			Assert.False(DvergrNames.IsImprisoned("DvergerMageFire"));
			Assert.False(DvergrNames.IsImprisoned(null));
		}

		/// <summary>
		/// Checks that a name is picked from those not taken, each as likely by the roll, and from them all once every
		/// one is taken
		/// </summary>
		[Fact]
		public void ANameIsPickedFromThoseNotTaken()
		{
			string[] names = { "Brokkr", "Eitri", "Dvalinn", "Durinn" };
			HashSet<string> taken = new HashSet<string> { "Brokkr", "Dvalinn" };
			Assert.Equal("Eitri", DvergrNames.Pick(names, taken, 0f));
			Assert.Equal("Durinn", DvergrNames.Pick(names, taken, 0.99f));
			Assert.Equal("Durinn", DvergrNames.Pick(names, taken, 1f));
			foreach (float roll in new[] { 0f, 0.3f, 0.6f, 0.99f })
			{
				Assert.DoesNotContain(DvergrNames.Pick(names, taken, roll), taken);
			}
			HashSet<string> all = new HashSet<string>(names);
			Assert.Equal("Brokkr", DvergrNames.Pick(names, all, 0f));
			Assert.Equal("Durinn", DvergrNames.Pick(names, all, 0.99f));
		}

		/// <summary>
		/// Checks that a player is added to those known once, and the one met longest ago forgotten once there are more
		/// than the most
		/// </summary>
		[Fact]
		public void KnownPlayersAreCapped()
		{
			List<long> known = new List<long> { 1L, 2L };
			Assert.False(DvergrNames.AddKnown(known, 2L, 3));
			Assert.Equal(new List<long> { 1L, 2L }, known);
			Assert.True(DvergrNames.AddKnown(known, 3L, 3));
			Assert.Equal(new List<long> { 1L, 2L, 3L }, known);
			Assert.True(DvergrNames.AddKnown(known, 4L, 3));
			Assert.Equal(new List<long> { 2L, 3L, 4L }, known);
		}

		/// <summary>
		/// Checks that a known Dvergr shows its name with "(Mage)" or "(Rogue)" after it, every mage prefab counting as a
		/// mage and the rogues, the Ashlands' too, as rogues
		/// </summary>
		[Fact]
		public void AKnownDvergrShowsWhatItIs()
		{
			Assert.Equal("Brokkr (Mage)", DvergrNames.HoverName("Brokkr", true));
			Assert.Equal("Eitri (Rogue)", DvergrNames.HoverName("Eitri", false));
			foreach (string mage in new[] { "DvergerMage", PCDvergrMage.FireMage, PCDvergrMage.IceMage, PCDvergrMage.SupportMage, AshlandsMage.PrefabName })
			{
				Assert.True(DvergrNames.IsMagePrefab(mage), mage);
			}
			foreach (string rogue in new[] { "Dverger", AshlandsMage.RoguePrefab, "DvergerDeepNorth" })
			{
				Assert.False(DvergrNames.IsMagePrefab(rogue), rogue);
			}
		}

		/// <summary>
		/// Checks that every introduction names the Dvergr, filled in with its name, that the Ambassador's fit in a city
		/// and the rest anywhere, and that the answers out in the world have lines for each biome, none speaking of the
		/// mist in the Ashlands
		/// </summary>
		[Fact]
		public void TheLinesFitWhereTheyreSaid()
		{
			foreach (bool ashlands in new[] { false, true })
			{
				string[] introductions = AshlandsDvergrSpeech.For(GameDvergrSpeech.Introductions, ashlands);
				string[] ambassador = AshlandsDvergrSpeech.For(GameDvergrSpeech.AmbassadorIntroductions, ashlands);
				string[] answers = AshlandsDvergrSpeech.For(GameDvergrSpeech.Answers, ashlands);
				Dictionary<string, string> wild = EnvoySpeech.Values("Kari", "", "", "", ashlands);
				Assert.All(introductions, (string intro) => Assert.Contains(GameDvergrSpeech.SelfToken, intro));
				Assert.Contains(introductions, (string intro) => EnvoySpeech.Fits(intro, wild));
				Assert.Contains(answers, (string answer) => EnvoySpeech.Fits(answer, wild));
				Dictionary<string, string> city = EnvoySpeech.Values("Kari", "Ashby", "", "", ashlands);
				Assert.Contains(ambassador, (string intro) => EnvoySpeech.Fits(intro, city));
				foreach (string intro in ambassador)
				{
					string said = EnvoySpeech.Fill(intro, city).Replace(GameDvergrSpeech.SelfToken, "Eitri");
					Assert.Contains("Eitri", said);
					Assert.DoesNotContain("{", said);
				}
				if (ashlands)
				{
					Assert.All(answers, (string answer) => Assert.True(!EnvoySpeech.Fits(answer, wild) || !answer.ToLowerInvariant().Contains("mist"), answer));
				}
			}
		}
	}
}
