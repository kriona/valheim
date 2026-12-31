using System;
using System.Linq;
using Kriona.Tests;
using Xunit;

namespace FlightOfTheValkyrie.Tests
{
	/// <summary>
	/// Lists every member other mods are built against. A new member is added to its list here. One that's listed never
	/// changes or goes once it's released, since a mod built against it would stop working
	/// </summary>
	public class ValkyrieApiTests
	{
		[Fact]
		public void TheApiKeepsItsMembers()
		{
			Assert.Equal(new[]
			{
				"Boolean AddColor(String id, String name, Color32 color)",
				"Boolean AddKind(String prefabName, Action<GameObject> change)",
				"Boolean IsValkyrie(Character character)",
				"String PrefabName = VikingValkyrie",
				"Void AddLines(ValkyrieLine when, params String[] lines)",
				"Void AddNames(params String[] names)",
				"event Action<Character, Character> Dropped",
				"event Action<Character, Character> Grabbed",
				"event Action<Character, Player> Befriended",
				"event Action<Character, Player> CaughtRider",
				"event Action<Character, Player> Dismounted",
				"event Action<Character, Player> Mounted",
				"event Action<Character> Landed",
				"event Action<Character> TookOff"
			}, PublicMembers.List(typeof(ValkyrieApi)));
		}

		[Fact]
		public void TheLinkKeepsItsMembers()
		{
			Assert.Equal(new[]
			{
				"Boolean CanFastTravel()",
				"Boolean FindOpenGround(Vector3 near, out Vector3 spot)",
				"Boolean FlyAt(Character valkyrie, Vector3 velocity)",
				"Boolean GiveFood(Character valkyrie, String prefabName)",
				"Boolean IsFlying(Character valkyrie)",
				"Boolean IsOn()",
				"Boolean IsValkyrie(Character character)",
				"Boolean NeedsFood(Character valkyrie)",
				"Boolean SetPerch(Character valkyrie, Vector3 spot, Vector3 facing)",
				"Int32 Color(Character valkyrie)",
				"Int32 PickColor(Character valkyrie, List<Int32> taken)",
				"Single ArriveRadius()",
				"String Name(Character valkyrie)",
				"String RisesAs(String prefabName)",
				"Void AnswerHelp(Vector3 where, Character attacker)",
				"Void Pilot(Character valkyrie, Vector3 destination, Boolean land)",
				"Void RoostSoon(Character valkyrie)"
			}, PublicMembers.List(typeof(Link)));
		}

		[Fact]
		public void EachLineKeepsItsNumber()
		{
			Assert.Equal(new[]
			{
				"WildIntroduction 0", "BefriendedIntroduction 1", "WildAnswer 2", "BefriendedAnswer 3", "TravelerAnswer 4", "HungryAnswer 5",
				"Catch 6", "NotHere 7", "Wave 8", "ComeHere 9", "Point 10"
			}, Enum.GetValues<ValkyrieLine>().Select((ValkyrieLine line) => line + " " + (int)line));
		}
	}
}
