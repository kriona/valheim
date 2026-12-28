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
				"Boolean AddJob(VikingJob added)",
				"Boolean AddLine(VikingMoment when, VikingKinds who, String line)",
				"Boolean AddMaleName(String name)",
				"Boolean AddProfession(VikingProfession added)",
				"Boolean AddTalk(VikingKinds who, params String[] lines)",
				"Boolean IsDvergr(Character character)",
				"Boolean IsNPCViking(Character character)",
				"Boolean IsViking(Character character)",
				"Boolean Knows(Character viking, Player player)",
				"Boolean RemoveBlueprint(String name)",
				"Boolean RemoveLine(String line)",
				"Boolean RemoveLines(VikingMoment when, VikingKinds who)",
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
				"Boolean FindBuilding(String name, out Vector3 middle)",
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
		/// Checks VikingJob's members
		/// </summary>
		[Fact]
		public void AJobKeepsItsMembers()
		{
			Assert.Equal(new[]
			{
				"Action<VikingWorker> Ended { get; set; }",
				"Biome Biomes { get; set; }",
				"Boolean InCities { get; set; }",
				"Boolean InVillages { get; set; }",
				"Func<VikingWorker, Boolean> Find { get; }",
				"Func<VikingWorker, Boolean> Work { get; }",
				"Single Chance { get; set; }",
				"Single Longest { get; set; }",
				"Single Pause { get; set; }",
				"String Id { get; }",
				"String Name { get; }",
				"String Profession { get; set; }",
				"VikingJobTime When { get; set; }",
				"VikingKinds Who { get; set; }"
			}, PublicMembers.List(typeof(VikingJob)));
		}

		/// <summary>
		/// Checks VikingProfession's members
		/// </summary>
		[Fact]
		public void AProfessionKeepsItsMembers()
		{
			Assert.Equal(new[]
			{
				"Boolean RisesEarly { get; set; }",
				"Int32 Count { get; set; }",
				"String Building { get; set; }",
				"String Id { get; }",
				"String Name { get; }",
				"VikingChores Chores { get; set; }",
				"VikingKinds Who { get; set; }",
				"VikingRange Range { get; set; }"
			}, PublicMembers.List(typeof(VikingProfession)));
		}

		/// <summary>
		/// Checks a profession's ranges and chores keep their numbers, which a mod built against them holds
		/// </summary>
		[Fact]
		public void TheRangesAndChoresKeepTheirNumbers()
		{
			Assert.Equal(new[] { "City", "CityAndFarms", "Anywhere" }, System.Enum.GetNames(typeof(VikingRange)));
			Assert.Equal(0, (int)VikingRange.City);
			Assert.Equal(1, (int)VikingRange.CityAndFarms);
			Assert.Equal(2, (int)VikingRange.Anywhere);
			Assert.Equal(new[] { "None", "Repairs", "Fires", "Lights", "Chests" }, System.Enum.GetNames(typeof(VikingChores)));
			Assert.Equal(0, (int)VikingChores.None);
			Assert.Equal(1, (int)VikingChores.Repairs);
			Assert.Equal(2, (int)VikingChores.Fires);
			Assert.Equal(4, (int)VikingChores.Lights);
			Assert.Equal(8, (int)VikingChores.Chests);
		}

		/// <summary>
		/// Checks VikingWorker's members
		/// </summary>
		[Fact]
		public void AWorkerKeepsItsMembers()
		{
			Assert.Equal(new[]
			{
				"Boolean Claim(GameObject thing)",
				"Boolean Claim(String name)",
				"Boolean Use(String item, Int32 count)",
				"Boolean WorksAt(Vector3 spot)",
				"Character Viking { get; }",
				"Container FindChestWith(String item)",
				"Int32 Carried(String item)",
				"Int32 Carry(String item, Int32 count)",
				"Object Data { get; set; }",
				"Single WorkedFor { get; }",
				"VikingStep PutIn(Container chest, String item, Int32 count)",
				"VikingStep SitOn(Chair seat)",
				"VikingStep TakeFrom(Container chest, String item, Int32 count)",
				"VikingStep WalkTo(GameObject thing)",
				"VikingStep WalkTo(Vector3 spot, Single within, Boolean run)",
				"VikingVillage Village { get; }",
				"Void Emote(String emote)",
				"Void Face(Vector3 spot)",
				"Void Hold(String item)",
				"Void Interact()",
				"Void Say(String line)",
				"Void Sit()",
				"Void StandUp()",
				"Void Swing()"
			}, PublicMembers.List(typeof(VikingWorker)));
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
		/// Checks when a job is done and how a step of it goes keep their numbers, which a mod built against them holds
		/// </summary>
		[Fact]
		public void TheJobTimesAndStepsKeepTheirNumbers()
		{
			Assert.Equal(new[] { "BeforeChores", "AfterChores", "WhenIdle" }, System.Enum.GetNames(typeof(VikingJobTime)));
			Assert.Equal(0, (int)VikingJobTime.BeforeChores);
			Assert.Equal(1, (int)VikingJobTime.AfterChores);
			Assert.Equal(2, (int)VikingJobTime.WhenIdle);
			Assert.Equal(new[] { "Going", "Done", "Failed" }, System.Enum.GetNames(typeof(VikingStep)));
			Assert.Equal(0, (int)VikingStep.Going);
			Assert.Equal(1, (int)VikingStep.Done);
			Assert.Equal(2, (int)VikingStep.Failed);
		}

		/// <summary>
		/// Checks the moments and kinds of Vikings keep their numbers, which a mod built against them holds
		/// </summary>
		[Fact]
		public void TheMomentsAndKindsKeepTheirNumbers()
		{
			string[] moments = { "FirstMeeting", "GreetDay", "GreetNight", "ChatDay", "ChatNight", "Busy", "Swimming", "Sleepy", "Named", "Goodnight", "Mourn", "Spotted", "Help", "Alarm", "Raid", "Flee", "Cornered" };
			Assert.Equal(moments, System.Enum.GetNames(typeof(VikingMoment)));
			for (int i = 0; i < moments.Length; i++)
			{
				Assert.Equal(moments[i], ((VikingMoment)i).ToString());
			}
			Assert.Equal(1, (int)VikingKinds.PC);
			Assert.Equal(2, (int)VikingKinds.NPC);
			Assert.Equal(3, (int)VikingKinds.Vikings);
			Assert.Equal(4, (int)VikingKinds.Dvergr);
			Assert.Equal(7, (int)VikingKinds.Everyone);
		}
	}
}
