using System.Linq;
using UnityEngine;

namespace Subtitles.Tests
{
	/// <summary>
	/// Tests which subtitles share a line, which make way and how they fade, which way their arrows point and how loud
	/// sounds are at a distance
	/// </summary>
	public class SubtitleListTests
	{
		private static readonly Vector3 player = new Vector3(100f, 30f, 100f);

		/// <summary>
		/// Makes a line for a sound with a direction
		/// </summary>
		/// <param name="text">What it says</param>
		/// <param name="offset">Where it is from the player</param>
		/// <param name="kind">Its kind</param>
		/// <returns>The line</returns>
		private static Subtitle Line(string text, Vector3 offset, SubtitleKind kind = SubtitleKind.Enemy)
		{
			return(new Subtitle(text, kind, player + offset, true, 1f));
		}

		[Fact]
		public void TheSameSoundFromTheSameDirectionRenewsItsLine()
		{
			SubtitleList list = new SubtitleList();
			list.Add(Line("Wolf howling", new Vector3(0f, 0f, 20f)), player, 0f, 6);
			list.Add(Line("Wolf howling", new Vector3(5f, 0f, 20f)), player, 3f, 6);
			Subtitle line = Assert.Single(list.Lines);
			Assert.Equal(3f, line.HeardAt);
			Assert.Equal(105f, line.Position.x);
		}

		[Fact]
		public void TheSameSoundFromTheOtherSideGetsItsOwnLine()
		{
			SubtitleList list = new SubtitleList();
			list.Add(Line("Wolf howling", new Vector3(-20f, 0f, 0f)), player, 0f, 6);
			list.Add(Line("Wolf howling", new Vector3(20f, 0f, 0f)), player, 0f, 6);
			Assert.Equal(2, list.Lines.Count);
		}

		[Fact]
		public void OnlyTheClosestTwoOfTheSameSoundAreShown()
		{
			SubtitleList list = new SubtitleList();
			list.Add(Line("Wolf howling", new Vector3(-30f, 0f, 0f)), player, 0f, 6);
			list.Add(Line("Boar grunting", new Vector3(0f, 0f, 50f)), player, 0f, 6);
			list.Add(Line("Wolf howling", new Vector3(20f, 0f, 0f)), player, 1f, 6);
			list.Add(Line("Wolf howling", new Vector3(0f, 0f, 10f)), player, 2f, 6);
			Assert.Equal(new float[] { 50f, 20f, 10f }, list.Lines.Select((Subtitle line) => Vector3.Distance(player, line.Position)));
			list.Add(Line("Wolf howling", new Vector3(0f, 0f, -40f)), player, 3f, 6);
			Assert.Equal(new float[] { 50f, 20f, 10f }, list.Lines.Select((Subtitle line) => Vector3.Distance(player, line.Position)));
		}

		[Fact]
		public void ASoundWithoutADirectionCountsAsTheClosest()
		{
			SubtitleList list = new SubtitleList();
			list.Add(new Subtitle("Eating", SubtitleKind.General, Vector3.zero, false, 1f), player, 0f, 6);
			list.Add(Line("Eating", new Vector3(-20f, 0f, 0f)), player, 0f, 6);
			list.Add(Line("Eating", new Vector3(10f, 0f, 0f)), player, 0f, 6);
			Assert.Equal(new bool[] { false, true }, list.Lines.Select((Subtitle line) => line.HasDirection));
			Assert.Equal(110f, list.Lines[1].Position.x);
		}

		[Fact]
		public void SoundsWithoutADirectionShareALineOnlyWithEachOther()
		{
			SubtitleList list = new SubtitleList();
			list.Add(new Subtitle("Eating", SubtitleKind.General, player, false, 1f), player, 0f, 6);
			list.Add(new Subtitle("Eating", SubtitleKind.General, player + Vector3.left, false, 0.5f), player, 1f, 6);
			Assert.Equal(0.5f, Assert.Single(list.Lines).Volume);
			list.Add(Line("Eating", new Vector3(20f, 0f, 0f), SubtitleKind.General), player, 2f, 6);
			Assert.Equal(2, list.Lines.Count);
		}

		[Fact]
		public void KeepsALineEvenWhenToldToKeepNone()
		{
			SubtitleList list = new SubtitleList();
			list.Add(Line("Wolf", Vector3.forward), player, 0f, 0);
			Assert.Single(list.Lines);
		}

		[Fact]
		public void WildlifeMakesWayFirstThenTheOldest()
		{
			SubtitleList list = new SubtitleList();
			list.Add(Line("Boss", Vector3.forward, SubtitleKind.Boss), player, 0f, 3);
			list.Add(Line("Door", Vector3.forward, SubtitleKind.General), player, 1f, 3);
			list.Add(Line("Boar", Vector3.forward, SubtitleKind.Wildlife), player, 2f, 3);
			list.Add(Line("Tree", Vector3.forward, SubtitleKind.General), player, 3f, 3);
			Assert.Equal(new string[] { "Boss", "Door", "Tree" }, list.Lines.Select((Subtitle line) => line.Text));
			list.Add(Line("Wolf", Vector3.forward, SubtitleKind.Enemy), player, 4f, 3);
			Assert.Equal(new string[] { "Boss", "Tree", "Wolf" }, list.Lines.Select((Subtitle line) => line.Text));
		}

		[Fact]
		public void LinesLeaveAfterTheirDuration()
		{
			SubtitleList list = new SubtitleList();
			list.Add(Line("Wolf", Vector3.forward), player, 0f, 6);
			list.RemoveOld(3.9f, 4f);
			Assert.Single(list.Lines);
			list.RemoveOld(4f, 4f);
			Assert.Empty(list.Lines);
		}

		[Fact]
		public void QuietLinesAreFainterAndOldOnesFadeOut()
		{
			Subtitle loud = Line("Wolf", Vector3.forward);
			Subtitle quiet = new Subtitle("Wolf", SubtitleKind.Enemy, player, true, 0f);
			Assert.Equal(1f, SubtitleList.Alpha(loud, 0f, 4f), 3);
			Assert.Equal(0.5f, SubtitleList.Alpha(quiet, 0f, 4f), 3);
			Assert.Equal(0.5f, SubtitleList.Alpha(loud, 3.75f, 4f), 3);
		}

		[Theory]
		[InlineData(0f, 10f, 0f, 1f)]
		[InlineData(10f, 0f, 1f, 0f)]
		[InlineData(-10f, 0f, -1f, 0f)]
		[InlineData(0f, -10f, 0f, -1f)]
		public void ArrowsPointFromThePlayerFacingNorth(float x, float z, float screenX, float screenY)
		{
			Vector2 direction = Bearing.OnScreen(player, player + new Vector3(x, 5f, z), Vector3.right);
			Assert.Equal(screenX, direction.x, 3);
			Assert.Equal(screenY, direction.y, 3);
		}

		[Fact]
		public void ArrowsTurnWithTheCamera()
		{
			// Facing east, the camera's right side is south, so a sound to the north is on the left
			Vector2 direction = Bearing.OnScreen(player, player + new Vector3(0f, 0f, 10f), Vector3.back);
			Assert.Equal(-1f, direction.x, 3);
			Assert.Equal(0f, direction.y, 3);
		}

		[Fact]
		public void ArrowsPointUpAtASoundRightAboveThePlayer()
		{
			Assert.Equal(Vector2.up, Bearing.OnScreen(player, player + new Vector3(0f, 5f, 0f), Vector3.right));
		}

		[Fact]
		public void ACustomFadeWithoutItsCurveOrRangeIsSilent()
		{
			Assert.Equal(0f, SoundVolume.AtDistance(AudioRolloffMode.Custom, 1f, 50f, null, 10f));
			Assert.Equal(0f, SoundVolume.AtDistance(AudioRolloffMode.Custom, 1f, 0f, null, 0f));
		}

		[Fact]
		public void VolumeFallsOffWithDistance()
		{
			Assert.Equal(1f, SoundVolume.AtDistance(AudioRolloffMode.Logarithmic, 3f, 100f, null, 2f), 3);
			Assert.Equal(0.1f, SoundVolume.AtDistance(AudioRolloffMode.Logarithmic, 3f, 100f, null, 30f), 3);
			Assert.Equal(0.5f, SoundVolume.AtDistance(AudioRolloffMode.Linear, 5f, 15f, null, 10f), 3);
			Assert.Equal(0f, SoundVolume.AtDistance(AudioRolloffMode.Linear, 5f, 15f, null, 20f), 3);
		}

		[Fact]
		public void ALogarithmicFadeStopsAtTheEndOfItsRange()
		{
			Assert.Equal(0.125f, SoundVolume.AtDistance(AudioRolloffMode.Logarithmic, 10f, 80f, null, 80f), 3);
			Assert.Equal(0.125f, SoundVolume.AtDistance(AudioRolloffMode.Logarithmic, 10f, 80f, null, 81f), 3);
			Assert.Equal(0.125f, SoundVolume.AtDistance(AudioRolloffMode.Logarithmic, 10f, 80f, null, 200f), 3);
			Assert.Equal(1f, SoundVolume.AtDistance(AudioRolloffMode.Logarithmic, 10f, 5f, null, 200f), 3);
		}
	}
}
