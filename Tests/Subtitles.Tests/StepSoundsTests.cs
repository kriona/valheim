using System.Collections.Generic;
using UnityEngine;

namespace Subtitles.Tests
{
	/// <summary>
	/// Tests the subtitles of creatures' steps
	/// </summary>
	public class StepSoundsTests
	{
		private const FootStep.MotionType Walking = FootStep.MotionType.Jog | FootStep.MotionType.Run | FootStep.MotionType.Sneak | FootStep.MotionType.Walk;

		[Theory]
		[InlineData(Walking, FootStep.GroundMaterial.Default, "caption_footsteps")]
		[InlineData(Walking, FootStep.GroundMaterial.Water, "caption_wading")]
		[InlineData(Walking, FootStep.GroundMaterial.Tar, "caption_wading")]
		[InlineData(Walking, FootStep.GroundMaterial.Everything, "caption_footsteps")]
		[InlineData(FootStep.MotionType.Swimming, FootStep.GroundMaterial.Water, "caption_swimming")]
		[InlineData(FootStep.MotionType.Land, FootStep.GroundMaterial.Wood, "caption_landing")]
		[InlineData(FootStep.MotionType.Land, FootStep.GroundMaterial.Water, "caption_splashing")]
		public void SaysWhatTheCreatureIsDoing(FootStep.MotionType motion, FootStep.GroundMaterial ground, string phrase)
		{
			Assert.Equal(phrase, StepSounds.PhraseOf(motion, ground));
			Assert.Contains(SubtitleTexts.NamePlace, PoFile.ReadEnglish(TranslationFiles.ReadEmbedded(TranslationFiles.Template))[phrase]);
		}

		[Fact]
		public void EnemiesStepsMakeWayForGeneralSounds()
		{
			SubtitleList list = new SubtitleList();
			list.Add(new Subtitle("Tree falling", SubtitleKind.General, Vector3.zero, false, 1f), Vector3.zero, 0f, 2);
			list.Add(new Subtitle("Troll footsteps", SubtitleKind.Enemy, Vector3.zero, false, 1f, true), Vector3.zero, 1f, 2);
			list.Add(new Subtitle("Troll attacking", SubtitleKind.Enemy, Vector3.zero, false, 1f), Vector3.zero, 2f, 2);
			List<string> texts = new List<string>();
			foreach (Subtitle line in list.Lines)
			{
				texts.Add(line.Text);
			}
			Assert.Equal(new string[] { "Tree falling", "Troll attacking" }, texts);
		}
	}
}
