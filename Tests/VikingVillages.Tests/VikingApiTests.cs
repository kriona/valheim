using Kriona.Tests;
using UnityEngine;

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
				"Boolean AddEvent(VikingEvent added)",
				"Boolean AddFemaleName(String name)",
				"Boolean AddLine(VikingMoment when, VikingSpeakers who, String line)",
				"Boolean AddMaleName(String name)",
				"Boolean AddTalk(VikingSpeakers who, params String[] lines)",
				"Boolean IsDvergr(Character character)",
				"Boolean IsNPCViking(Character character)",
				"Boolean IsViking(Character character)",
				"Boolean Knows(Character viking, Player player)",
				"Boolean RemoveBlueprint(String name)",
				"Boolean RemoveLine(String line)",
				"Boolean RemoveLines(VikingMoment when, VikingSpeakers who)",
				"Boolean RemoveName(String name)",
				"List<VikingVillage> LoadedVillages()",
				"String GetName(Character viking)",
				"VikingVillage FindVillage(Vector3 point)",
				"VikingVillage GetVillage(Character viking)",
				"event Action<Character, Player> MetPlayer",
				"event Action<Character, VikingVillage> Died",
				"event Action<Character, VikingVillage> ReturnedFromQuest"
			}, PublicMembers.List(typeof(VikingApi)));
		}

		/// <summary>
		/// Checks VikingVillage's members
		/// </summary>
		[Fact]
		public void AVillageKeepsItsMembers()
		{
			Assert.Equal(new[]
			{
				"Biome Biome { get; }",
				"Boolean Contains(Vector3 point)",
				"Boolean Equals(Object other)",
				"Boolean Equals(VikingVillage other)",
				"Boolean FindOpenSpot(out Vector3 spot)",
				"Boolean IsCity { get; }",
				"Boolean IsLoaded { get; }",
				"Boolean RunsHere { get; }",
				"Fireplace Fire()",
				"Int32 GetHashCode()",
				"List<Character> Vikings()",
				"Single Radius { get; }",
				"String Name { get; }",
				"Vector3 Middle { get; }",
				"Vector3 Position { get; }"
			}, PublicMembers.List(typeof(VikingVillage)));
		}

		/// <summary>
		/// Checks VikingEvent's members
		/// </summary>
		[Fact]
		public void AnEventKeepsItsMembers()
		{
			Assert.Equal(new[]
			{
				"Biome Biomes { get; set; }",
				"Boolean InCities { get; set; }",
				"Boolean InVillages { get; set; }",
				"Func<VikingVillage, Boolean> Start { get; }",
				"Int32 CooldownDays { get; set; }",
				"Single Chance { get; set; }",
				"Single WindowEnd { get; set; }",
				"Single WindowStart { get; set; }",
				"String Id { get; }",
				"String Name { get; }"
			}, PublicMembers.List(typeof(VikingEvent)));
		}

		/// <summary>
		/// Checks two looks at the same village are equal, so a mod can keep villages in a dictionary
		/// </summary>
		[Fact]
		public void TheSameVillageIsEqual()
		{
			VikingVillage village = new VikingVillage(new Vector3(10f, 30f, -5f));
			Assert.Equal(village, new VikingVillage(new Vector3(10f, 30f, -5f)));
			Assert.Equal(village.GetHashCode(), new VikingVillage(new Vector3(10f, 30f, -5f)).GetHashCode());
			Assert.NotEqual(village, new VikingVillage(new Vector3(10f, 30f, 5f)));
			Assert.False(village.Equals(null));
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
