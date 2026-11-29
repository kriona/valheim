namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the skill bars under a viking's health bar - how long a bar shows and fades, how full it is, and which
	/// skills show in what order
	/// </summary>
	public class VikingSkillBarsTests
	{
		/// <summary>
		/// Checks that a bar shows fully for ShowSeconds after its skill was trained, then fades out over FadeSeconds
		/// </summary>
		[Fact]
		public void BarShowsThenFades()
		{
			Assert.Equal(1f, VikingSkillBars.Alpha(0f));
			Assert.Equal(1f, VikingSkillBars.Alpha(VikingSkillBars.ShowSeconds - 0.01f));
			Assert.Equal(0.5f, VikingSkillBars.Alpha(VikingSkillBars.ShowSeconds + VikingSkillBars.FadeSeconds / 2f), 3);
			Assert.Equal(0f, VikingSkillBars.Alpha(VikingSkillBars.ShowSeconds + VikingSkillBars.FadeSeconds + 1f));
		}

		/// <summary>
		/// Checks that a bar is as full as the skill has come toward its next level, and full at the top level
		/// </summary>
		[Theory]
		[InlineData(12f, 0f)]
		[InlineData(12.25f, 0.25f)]
		[InlineData(99.9f, 0.9f)]
		[InlineData(100f, 1f)]
		public void BarFillsTowardTheNextLevel(float level, float expected)
		{
			Assert.Equal(expected, VikingSkillBars.Progress(level), 3);
		}

		/// <summary>
		/// Checks that skills keep the order their bars started showing in, a skill trained again keeping its place
		/// </summary>
		[Fact]
		public void SkillsKeepTheirOrder()
		{
			VikingSkillBars.Trail trail = new VikingSkillBars.Trail();
			trail.Note((int)Skills.SkillType.Swords, 20.1f, 10f);
			trail.Note((int)Skills.SkillType.Blocking, 15.5f, 11f);
			trail.Note((int)Skills.SkillType.Swords, 20.2f, 12f);
			Assert.Equal(2, trail.Shown.Count);
			Assert.Equal((int)Skills.SkillType.Swords, trail.Shown[0].Skill);
			Assert.Equal(20.2f, trail.Shown[0].Level, 3);
			Assert.Equal(12f, trail.Shown[0].At, 3);
			Assert.Equal((int)Skills.SkillType.Blocking, trail.Shown[1].Skill);
		}

		/// <summary>
		/// Checks that a skill's bar goes once it has faded out, and at once when the skill reaches the top level
		/// </summary>
		[Fact]
		public void FadedAndMaxedSkillsGo()
		{
			VikingSkillBars.Trail trail = new VikingSkillBars.Trail();
			trail.Note((int)Skills.SkillType.Swords, 20f, 0f);
			trail.Note((int)Skills.SkillType.Blocking, 15f, 3f);
			trail.Note((int)Skills.SkillType.Run, VikingSkillBars.MaxLevel, 3f);
			trail.Expire(VikingSkillBars.ShowSeconds + VikingSkillBars.FadeSeconds + 0.1f);
			Assert.Single(trail.Shown);
			Assert.Equal((int)Skills.SkillType.Blocking, trail.Shown[0].Skill);
		}
	}
}
