using Kriona.Tests;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Lists every member other mods are built against. A new member is added to its list here. One that's listed never
	/// changes or goes once it's released, since a mod built against it would stop working
	/// </summary>
	public class VikingApiTests
	{
		/// <summary>
		/// Checks VikingApi's members
		/// </summary>
		[Fact]
		public void TheApiKeepsItsMembers()
		{
			Assert.Equal(new[]
			{
				"Boolean AddBlueprints(String folder)",
				"Boolean AddFemaleName(String name)",
				"Boolean AddLine(VikingMoment when, VikingSpeakers who, String line)",
				"Boolean AddMaleName(String name)",
				"Boolean AddTalk(VikingSpeakers who, params String[] lines)"
			}, PublicMembers.List(typeof(VikingApi)));
		}

		/// <summary>
		/// Checks the moments and speakers keep their numbers, which a mod built against them holds
		/// </summary>
		[Fact]
		public void TheMomentsAndSpeakersKeepTheirNumbers()
		{
			string[] moments = { "FirstMeeting", "GreetDay", "GreetNight", "ChatDay", "ChatNight", "Busy", "Swimming", "Sleepy", "Named", "Goodnight", "Mourn", "Spotted", "Help", "Alarm", "Raid", "Flee", "Cornered" };
			Assert.Equal(moments, System.Enum.GetNames(typeof(VikingMoment)));
			for (int i = 0; i < moments.Length; i++)
			{
				Assert.Equal(moments[i], ((VikingMoment)i).ToString());
			}
			Assert.Equal(1, (int)VikingSpeakers.PC);
			Assert.Equal(2, (int)VikingSpeakers.NPC);
			Assert.Equal(3, (int)VikingSpeakers.Vikings);
			Assert.Equal(4, (int)VikingSpeakers.Dvergr);
			Assert.Equal(7, (int)VikingSpeakers.Everyone);
		}
	}
}
