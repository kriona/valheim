using System;
using UnityEngine;

namespace Kriona.Vikings
{
	/// <summary>
	/// What Viking Villages and Zombie Apocalypse ask Flight of the Valkyrie about its valkyries, through its Link class -
	/// with the mod missing, there are none
	/// </summary>
	/// <remarks>
	/// Each method names a Link method that Flight of the Valkyrie keeps for as long as it's released (see ModLink), and
	/// answers its fallback when the installed version doesn't have it
	/// </remarks>
	internal static class ValkyrieLink
	{
		/// <summary>
		/// Flight of the Valkyrie's GUID, which its plugin is found by
		/// </summary>
		public const string Guid = "kriona.FlightOfTheValkyrie";

		/// <summary>
		/// The valkyrie's prefab name, which never changes, since the world's ZDOs hold it
		/// </summary>
		public const string PrefabName = "VikingValkyrie";

		/// <summary>
		/// A search around a point for a spot, answering whether there's one
		/// </summary>
		/// <param name="near">The point</param>
		/// <param name="spot">Set to the spot</param>
		/// <returns>True when there's one</returns>
		private delegate bool SpotFinder(Vector3 near, out Vector3 spot);

		private static readonly int PrefabHash = PrefabName.GetStableHashCode();

		private static readonly ModLink link = new ModLink(Guid, "FlightOfTheValkyrie.Link");

		/// <summary>
		/// Checks whether a creature is a valkyrie - by its ZDO, or as Flight of the Valkyrie says for the kinds of
		/// valkyrie other mods add to it, which have their own prefabs
		/// </summary>
		/// <param name="character">The creature, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsValkyrie(Character character)
		{
			ZNetView view = ((character != null) ? character.m_nview : null);
			if (view == null || !view.IsValid())
			{
				return(false);
			}
			if (view.GetZDO().GetPrefab() == PrefabHash)
			{
				return(true);
			}
			Func<Character, bool> isValkyrie = link.Get<Func<Character, bool>>("IsValkyrie");
			return(isValkyrie != null && isValkyrie(character));
		}

		/// <summary>
		/// The prefab one of Flight of the Valkyrie's creatures rises as when it comes back as a zombie, like a valkyrie
		/// as a Fallen Valkyrie
		/// </summary>
		/// <param name="prefabName">The dying creature's prefab name</param>
		/// <returns>The prefab name it rises as, or null when it rises as itself</returns>
		public static string RisesAs(string prefabName)
		{
			Func<string, string> risesAs = link.Get<Func<string, string>>("RisesAs");
			return(((risesAs != null) ? risesAs(prefabName) : null));
		}

		/// <summary>
		/// Flies a valkyrie toward a destination, for code steering her - call it each update on the client that owns
		/// her, with no one riding her. She takes off, flies there and hovers over it, or with land, comes down on it
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <param name="destination">Where she flies to</param>
		/// <param name="land">Whether she lands once she's over it</param>
		public static void Pilot(Character valkyrie, Vector3 destination, bool land)
		{
			Action<Character, Vector3, bool> pilot = link.Get<Action<Character, Vector3, bool>>("Pilot");
			if (pilot != null)
			{
				pilot(valkyrie, destination, land);
			}
		}

		/// <summary>
		/// Flies a valkyrie at a velocity, for code steering her - call it each update on the client that owns her, with
		/// no one riding her. She takes off if she isn't flying and flies that way as near that speed as she can, facing
		/// the way she flies across the ground, never landing, still climbing over what's in her way
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <param name="velocity">How fast she flies and which way, in meters a second</param>
		/// <returns>True when she's flown, false when the installed version can't or the mod is off</returns>
		public static bool FlyAt(Character valkyrie, Vector3 velocity)
		{
			Func<Character, Vector3, bool> fly = link.Get<Func<Character, Vector3, bool>>("FlyAt");
			return(fly != null && fly(valkyrie, velocity));
		}

		/// <summary>
		/// Checks whether Flight of the Valkyrie is installed and on, in a version that can fly a valkyrie at a velocity
		/// (see FlyAt)
		/// </summary>
		/// <returns>True when it is</returns>
		public static bool IsOn()
		{
			Func<bool> on = link.Get<Func<bool>>("IsOn");
			return(on != null && on() && link.Get<Func<Character, Vector3, bool>>("FlyAt") != null);
		}

		/// <summary>
		/// Checks whether a valkyrie is in the air, on every client
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <returns>True when she is</returns>
		public static bool IsFlying(Character valkyrie)
		{
			Func<Character, bool> flying = link.Get<Func<Character, bool>>("IsFlying");
			return(flying != null && flying(valkyrie));
		}

		/// <summary>
		/// Has a valkyrie fly up to a roof to roost on soon, when she's on the ground in a village, on the client that
		/// owns her
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		public static void RoostSoon(Character valkyrie)
		{
			Action<Character> roost = link.Get<Action<Character>>("RoostSoon");
			if (roost != null)
			{
				roost(valkyrie);
			}
		}

		/// <summary>
		/// Finds the nearest open ground to a point that a valkyrie can land on, clear of anything built, trees and rocks
		/// </summary>
		/// <param name="near">The point</param>
		/// <param name="spot">Set to the spot, or the point when there's none</param>
		/// <returns>True when there's one</returns>
		public static bool FindOpenGround(Vector3 near, out Vector3 spot)
		{
			SpotFinder find = link.Get<SpotFinder>("FindOpenGround");
			if (find == null)
			{
				spot = near;
				return(false);
			}
			return(find(near, out spot));
		}

		/// <summary>
		/// How near a destination a valkyrie flown there comes down, across the ground, in meters
		/// </summary>
		/// <returns>The distance</returns>
		public static float ArriveRadius()
		{
			Func<float> radius = link.Get<Func<float>>("ArriveRadius");
			return(((radius != null) ? radius() : 3f));
		}

		/// <summary>
		/// A valkyrie's own name, whoever knows it
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <returns>The name, or "" when she has none</returns>
		public static string Name(Character valkyrie)
		{
			Func<Character, string> name = link.Get<Func<Character, string>>("Name");
			return(((name != null) ? name(valkyrie) : null) ?? "");
		}

		/// <summary>
		/// Checks whether a befriended valkyrie needs someone to feed her - hurt, hungry and out of food, so she doesn't
		/// heal
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <returns>True when she does, false when the installed version can't tell</returns>
		public static bool NeedsFood(Character valkyrie)
		{
			Func<Character, bool> needs = link.Get<Func<Character, bool>>("NeedsFood");
			return(needs != null && needs(valkyrie));
		}

		/// <summary>
		/// Puts one of a food in a valkyrie's pack for her to eat
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <param name="prefabName">The food's prefab name</param>
		/// <returns>True when it's in her pack, false when she can't take it</returns>
		public static bool GiveFood(Character valkyrie, string prefabName)
		{
			Func<Character, string, bool> give = link.Get<Func<Character, string, bool>>("GiveFood");
			return(give != null && give(valkyrie, prefabName));
		}

		/// <summary>
		/// Has the valkyries this client runs near a call for help take up the attacker, when they're free to
		/// </summary>
		/// <param name="where">Where the call came from</param>
		/// <param name="attacker">Who it's for help against</param>
		public static void AnswerHelp(Vector3 where, Character attacker)
		{
			Action<Vector3, Character> answer = link.Get<Action<Vector3, Character>>("AnswerHelp");
			if (answer != null)
			{
				answer(where, attacker);
			}
		}
	}
}
