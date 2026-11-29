using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace CreatureMarker.Tests
{
	/// <summary>
	/// Tests where the red ! goes beside a provoked creature's arrow, how a name of more than one line is split for its
	/// label, when a speech bubble already names its speaker, the order markers are drawn over each other in and which
	/// of them are darkened for having another drawn over them
	/// </summary>
	public class MarkerHudTests
	{
		[Fact]
		public void AlarmGoesJustRightOfTheArrowLevelWithItsMiddle()
		{
			Vector2 spot = MarkerHud.AlarmSpot(new Rect(100f, 200f, 24f, 32f), new Vector2(6f, 15f), 2f, 1920f);
			Assert.Equal(new Vector2(132f, 216f), spot);
		}

		[Fact]
		public void AlarmGoesLeftOfAnArrowWithNoRoomOnItsRight()
		{
			Vector2 spot = MarkerHud.AlarmSpot(new Rect(1880f, 500f, 32f, 24f), new Vector2(6f, 15f), 2f, 1920f);
			Assert.Equal(new Vector2(1872f, 512f), spot);
		}

		[Fact]
		public void AlarmThatJustFitsStaysOnTheRight()
		{
			Vector2 spot = MarkerHud.AlarmSpot(new Rect(1882f, 0f, 24f, 32f), new Vector2(6f, 15f), 2f, 1920f);
			Assert.Equal(1914f, spot.x);
		}

		[Fact]
		public void NameOfOneLineIsAllFirstLine()
		{
			Assert.Equal("Greydwarf", MarkerHud.FirstLine("Greydwarf", out string rest));
			Assert.Equal("", rest);
		}

		[Fact]
		public void NameOfMoreLinesSplitsAtTheFirstBreak()
		{
			Assert.Equal("Astrid", MarkerHud.FirstLine("Astrid\n<color=#C0C0C0>Chopping wood</color>\nmore", out string rest));
			Assert.Equal("\n<color=#C0C0C0>Chopping wood</color>\nmore", rest);
		}

		[Fact]
		public void ABubbleThatStartsWithTheNameNamesTheSpeaker()
		{
			Assert.True(MarkerHud.NamesSpeaker("<color=orange>Vebjorn Stormcloak</color>\nDid you see that?", "Vebjorn Stormcloak"));
			Assert.True(MarkerHud.NamesSpeaker("Haldor", "Haldor"));
		}

		[Fact]
		public void ANameWithItsJobUnderItIsMatchedByItsFirstLine()
		{
			Assert.True(MarkerHud.NamesSpeaker("<color=orange>Astrid</color>\nHello!", "Astrid\n<color=#C0C0C0>Chopping wood</color>"));
		}

		[Fact]
		public void ABubbleThatOnlyMentionsTheNameDoesntNameTheSpeaker()
		{
			Assert.False(MarkerHud.NamesSpeaker("Did you see that?", "Vebjorn Stormcloak"));
			Assert.False(MarkerHud.NamesSpeaker("Vebjorn Stormcloak is a fine archer.", "Vebjorn Stormcloak"));
			Assert.False(MarkerHud.NamesSpeaker("<color=orange>Åsa</color>\nVebjorn Stormcloak!", "Vebjorn Stormcloak"));
			Assert.False(MarkerHud.NamesSpeaker(null, "Astrid"));
			Assert.False(MarkerHud.NamesSpeaker("Astrid", ""));
		}

		/// <summary>
		/// Checks that markers are drawn farthest first, so the nearest is drawn over the rest
		/// </summary>
		[Fact]
		public void MarkersAreDrawnFarthestFirst()
		{
			List<int> order = new List<int>();
			MarkerHud.DrawOrder(new List<float> { 25f, 400f, 1f, 100f }, order);
			Assert.Equal(new List<int> { 1, 3, 0, 2 }, order);
		}

		/// <summary>
		/// Checks that markers as near as each other keep the order they're listed in, so they don't swap places
		/// </summary>
		[Fact]
		public void MarkersAsNearAsEachOtherKeepTheirOrder()
		{
			List<int> order = new List<int>();
			MarkerHud.DrawOrder(new List<float> { 9f, 4f, 9f, 4f }, order);
			Assert.Equal(new List<int> { 0, 2, 1, 3 }, order);
		}

		/// <summary>
		/// Checks that a talking creature's marker counts as nearer than any other, even one right at the camera
		/// </summary>
		[Fact]
		public void ATalkingCreaturesMarkerIsDrawnOverTheRest()
		{
			List<int> order = new List<int>();
			MarkerHud.DrawOrder(new List<float> { MarkerHud.LayerKey(0f, false), MarkerHud.LayerKey(2500f, true), MarkerHud.LayerKey(16f, false) }, order);
			Assert.Equal(new List<int> { 2, 0, 1 }, order);
		}

		/// <summary>
		/// Checks that an empty list of markers draws nothing, clearing what the order held before
		/// </summary>
		[Fact]
		public void NoMarkersDrawNothing()
		{
			List<int> order = new List<int> { 3, 1 };
			MarkerHud.DrawOrder(new List<float>(), order);
			Assert.Empty(order);
		}

		/// <summary>
		/// Checks that of two overlapping markers only the one drawn first is covered, whichever order they're listed in
		/// </summary>
		[Fact]
		public void TheMarkerDrawnFirstIsCovered()
		{
			List<Rect> parts = new List<Rect> { new Rect(0f, 0f, 24f, 32f), new Rect(10f, 10f, 24f, 32f) };
			List<int> owners = new List<int> { 0, 1 };
			List<bool> covered = new List<bool>();
			MarkerHud.FindCovered(parts, owners, new List<long> { 5L, 2L }, covered);
			Assert.Equal(new List<bool> { false, true }, covered);
		}

		/// <summary>
		/// Checks that markers apart from each other aren't covered, and that a marker's own label over its arrow
		/// doesn't cover it
		/// </summary>
		[Fact]
		public void MarkersApartAndTheirOwnPartsDontCover()
		{
			List<Rect> parts = new List<Rect> { new Rect(0f, 0f, 24f, 32f), new Rect(-20f, 30f, 64f, 20f), new Rect(100f, 0f, 24f, 32f) };
			List<int> owners = new List<int> { 0, 0, 1 };
			List<bool> covered = new List<bool> { true, true, true };
			MarkerHud.FindCovered(parts, owners, new List<long> { 0L, 1L }, covered);
			Assert.Equal(new List<bool> { false, false }, covered);
		}

		/// <summary>
		/// Checks that a label drawn over another marker's arrow covers that marker, and that the marker on top of a
		/// pile stays uncovered while those under it are
		/// </summary>
		[Fact]
		public void ALabelCoversTheMarkersUnderIt()
		{
			List<Rect> parts = new List<Rect> { new Rect(0f, 0f, 24f, 32f), new Rect(200f, 0f, 24f, 32f), new Rect(-10f, 20f, 300f, 20f), new Rect(150f, 10f, 24f, 32f) };
			List<int> owners = new List<int> { 0, 1, 1, 2 };
			List<bool> covered = new List<bool>();
			MarkerHud.FindCovered(parts, owners, new List<long> { 0L, (1L << 32) | 1L, 2L }, covered);
			Assert.Equal(new List<bool> { true, false, true }, covered);
		}

		/// <summary>
		/// Checks that a covered marker's color is darkened, keeping its alpha, and an uncovered one's left as it is
		/// </summary>
		[Fact]
		public void ACoveredMarkerIsDarkened()
		{
			Color color = new Color(1f, 0.8f, 0.2f, 0.9f);
			Assert.Equal(color, MarkerHud.Shade(color, false));
			Color shaded = MarkerHud.Shade(color, true);
			Assert.True(shaded.r < color.r && shaded.g < color.g && shaded.b < color.b);
			Assert.Equal(color.a, shaded.a);
		}

		/// <summary>
		/// Checks that a name's color tags are darkened, like a Viking Villages Viking's job and mark, keeping the rest
		/// of the name and its other tags as they are
		/// </summary>
		[Fact]
		public void ColorTagsInANameAreDarkened()
		{
			string name = "Astrid <color=#FFD700>(Merchant)</color>\n<color=#C0C0C0>sleep</color>";
			Assert.Equal("Astrid <color=#4C4000>(Merchant)</color>\n<color=#3A3A3A>sleep</color>", MarkerHud.ShadeColorTags(name, 0.3f));
			Assert.Equal("<b>Otkel</b>", MarkerHud.ShadeColorTags("<b>Otkel</b>", 0.3f));
		}

		/// <summary>
		/// Checks that short, quoted, alpha and named colors are darkened, keeping their alpha, and that a tag that
		/// isn't a color is left alone
		/// </summary>
		[Fact]
		public void EveryKindOfColorTagIsDarkened()
		{
			Assert.Equal("<color=#808080>a", MarkerHud.ShadeColorTags("<color=#FFF>a", 0.5f));
			Assert.Equal("<color=#80808088>a", MarkerHud.ShadeColorTags("<color=#FFF8>a", 0.5f));
			Assert.Equal("<color=#800000>a", MarkerHud.ShadeColorTags("<color=\"#FF0000\">a", 0.5f));
			Assert.Equal("<color=#00008040>a", MarkerHud.ShadeColorTags("<#0000FF40>a", 0.5f));
			Assert.Equal("<color=#804000>a", MarkerHud.ShadeColorTags("<color=Orange>a", 0.5f));
			Assert.Equal("<color=nosuch>a", MarkerHud.ShadeColorTags("<color=nosuch>a", 0.5f));
			Assert.Equal("<color=#12345>a", MarkerHud.ShadeColorTags("<color=#12345>a", 0.5f));
		}

		/// <summary>
		/// Checks that an off-screen label keeps only a name's first line, with its color tags, and a name of one line
		/// whole
		/// </summary>
		[Fact]
		public void OffScreenNameKeepsItsFirstLine()
		{
			Assert.Equal("Astrid <color=#FFD700>(Merchant)</color>", MarkerHud.FirstLine("Astrid <color=#FFD700>(Merchant)</color>\n<color=#C0C0C0>trade</color>"));
			Assert.Equal("Greydwarf", MarkerHud.FirstLine("Greydwarf"));
			Assert.Equal("", MarkerHud.FirstLine(""));
		}
	}
}
