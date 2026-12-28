using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;

namespace FlightOfTheValkyrie.Tests
{
	/// <summary>
	/// Lists every member other mods are built against. A new member is added to its list here. One that's listed never
	/// changes or goes once it's released, since a mod built against it would stop working
	/// </summary>
	public class ValkyrieApiTests
	{
		private const BindingFlags Members = BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;

		/// <summary>
		/// Writes a type the way code does
		/// </summary>
		/// <param name="type">The type</param>
		/// <returns>Its name, with the types it's made with</returns>
		private static string Name(Type type)
		{
			if (!type.IsGenericType)
			{
				return(type.Name.TrimEnd('&'));
			}
			return(type.Name.Substring(0, type.Name.IndexOf('`')) + "<" + string.Join(", ", type.GetGenericArguments().Select(Name)) + ">");
		}

		/// <summary>
		/// Writes a parameter the way code does
		/// </summary>
		/// <param name="parameter">The parameter</param>
		/// <returns>Its type and name</returns>
		private static string Describe(ParameterInfo parameter)
		{
			string kind = (parameter.IsOut ? "out " : (parameter.IsDefined(typeof(ParamArrayAttribute)) ? "params " : ""));
			return(kind + Name(parameter.ParameterType) + " " + parameter.Name);
		}

		/// <summary>
		/// Lists a class's public members
		/// </summary>
		/// <param name="type">The class</param>
		/// <returns>The members, sorted</returns>
		private static List<string> List(Type type)
		{
			List<string> members = new List<string>();
			members.AddRange(type.GetFields(Members).Select((FieldInfo field) => Name(field.FieldType) + " " + field.Name + " = " + field.GetRawConstantValue()));
			members.AddRange(type.GetEvents(Members).Select((EventInfo one) => "event " + Name(one.EventHandlerType) + " " + one.Name));
			members.AddRange(type.GetMethods(Members).Where((MethodInfo method) => !method.IsSpecialName).Select((MethodInfo method) => Name(method.ReturnType) + " " + method.Name + "(" + string.Join(", ", method.GetParameters().Select(Describe)) + ")"));
			members.Sort(StringComparer.Ordinal);
			return(members);
		}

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
			}, List(typeof(ValkyrieApi)));
		}

		[Fact]
		public void TheLinkKeepsItsMembers()
		{
			Assert.Equal(new[]
			{
				"Boolean CanFastTravel()",
				"Boolean FindOpenGround(Vector3 near, out Vector3 spot)",
				"Boolean FlyAt(Character valkyrie, Vector3 velocity)",
				"Boolean IsFlying(Character valkyrie)",
				"Boolean IsOn()",
				"Boolean IsValkyrie(Character character)",
				"Single ArriveRadius()",
				"String Name(Character valkyrie)",
				"String RisesAs(String prefabName)",
				"Void AnswerHelp(Vector3 where, Character attacker)",
				"Void Pilot(Character valkyrie, Vector3 destination, Boolean land)",
				"Void RoostSoon(Character valkyrie)"
			}, List(typeof(Link)));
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
