using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace ZombieApocalypse
{
	/// <summary>
	/// The circle of SafeRadius around the world's spawn stones that the dead keep out of - no zombie or other undead
	/// creature spawns or rises in it, hunts anyone inside it, or walks into it
	/// </summary>
	/// <remarks>
	/// Its center is the world's start location, found as the game finds it to spawn a player: from the server's
	/// locations on the server, and from the location icons the server sends on a client. It covers the surface only,
	/// so the undead of a dungeon whose entrance stands inside it are left alone
	/// </remarks>
	internal static class SafeCircle
	{
		/// <summary>
		/// The game's start location, for when Game hasn't named one
		/// </summary>
		private const string DefaultStart = "StartTemple";

		/// <summary>
		/// Seconds between looking for the start location while it hasn't been found, as a client gets the location
		/// icons a little after it joins
		/// </summary>
		private const float FindInterval = 2f;

		/// <summary>
		/// How far outside the edge the dead with nothing to fight turn back, so they don't wander in before turning
		/// </summary>
		public const float TurnBackMargin = 10f;

		/// <summary>
		/// The Dead Raiser's Skelett and the Trollstav's troll, which are dead but aren't in the Undead faction
		/// </summary>
		private static readonly HashSet<int> Summons = new HashSet<int> { "Skeleton_Friendly".GetStableHashCode(), "Troll_Summoned".GetStableHashCode() };

		/// <summary>
		/// The zone system the center was looked for in, which changes with each world
		/// </summary>
		private static ZoneSystem searched;

		private static bool found;
		private static Vector3 center;
		private static float nextFind;

		/// <summary>
		/// The circle's radius in meters, or 0 when it's turned off
		/// </summary>
		public static float Radius
		{
			get
			{
				return(((Plugin.SafeRadius != null) ? Plugin.SafeRadius.Value : 0f));
			}
		}

		/// <summary>
		/// Finds the circle's center - the world's start location - once the world has it
		/// </summary>
		/// <param name="position">The center, at the location's height</param>
		/// <returns>True once it's found</returns>
		public static bool TryGetCenter(out Vector3 position)
		{
			ZoneSystem zones = ZoneSystem.instance;
			if (zones != searched)
			{
				searched = zones;
				found = false;
				nextFind = 0f;
			}
			if (!found && zones != null && ZNet.instance != null && Time.time >= nextFind)
			{
				nextFind = Time.time + FindInterval;
				found = FindStart(zones, out center);
			}
			position = center;
			return(found);
		}

		/// <summary>
		/// Looks for the world's start location among the server's locations, or among the location icons on a client
		/// </summary>
		/// <param name="zones">The world's zone system</param>
		/// <param name="position">Where it stands</param>
		/// <returns>True when it's found</returns>
		private static bool FindStart(ZoneSystem zones, out Vector3 position)
		{
			string start = ((Game.instance != null && !string.IsNullOrEmpty(Game.instance.m_StartLocation)) ? Game.instance.m_StartLocation : DefaultStart);
			if (!ZNet.instance.IsServer())
			{
				return(zones.GetLocationIcon(start, out position));
			}
			foreach (ZoneSystem.LocationInstance instance in zones.m_locationInstances.Values)
			{
				ZoneSystem.ZoneLocation location = instance.m_location;
				string name = ((location != null) ? (!string.IsNullOrEmpty(location.m_prefabName) ? location.m_prefabName : location.m_name) : null);
				if (string.Equals(name, start, System.StringComparison.OrdinalIgnoreCase))
				{
					position = instance.m_position;
					return(true);
				}
			}
			position = Vector3.zero;
			return(false);
		}

		/// <summary>
		/// Checks whether the circle is in the world - turned on, on a server with the mod, and its center found
		/// </summary>
		/// <returns>True when it is</returns>
		public static bool Active()
		{
			return(Radius > 0f && ServerCheck.Active && TryGetCenter(out _));
		}

		/// <summary>
		/// Checks whether a point on the surface is inside the circle
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		public static bool Contains(Vector3 point)
		{
			return(Active() && CircleMath.Within(center, Radius, point));
		}

		/// <summary>
		/// Checks whether a point on the surface is inside the circle or close enough to its edge that the dead with
		/// nothing to fight turn back
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		public static bool TurnsBack(Vector3 point)
		{
			return(Active() && CircleMath.Within(center, Radius + TurnBackMargin, point));
		}

		/// <summary>
		/// Checks whether a creature is one the circle keeps out - a zombie or any other undead creature, unless it's
		/// tamed, or a player's Skelett or summoned troll
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>True when it's kept out</returns>
		public static bool KeepsOut(Character character)
		{
			if (character == null || character.IsPlayer())
			{
				return(false);
			}
			return((character.GetFaction() == Character.Faction.Undead && !character.IsTamed()) || IsSummon(character));
		}

		/// <summary>
		/// Checks whether a creature is a Skelett or troll summoned with a staff
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>True when it is</returns>
		private static bool IsSummon(Character character)
		{
			ZDO zdo = ((character.m_nview != null) ? character.m_nview.GetZDO() : null);
			return(zdo != null && Summons.Contains(zdo.GetPrefab()));
		}

		/// <summary>
		/// Checks whether a prefab spawns a creature the circle keeps out - a zombie viking or any other undead creature
		/// </summary>
		/// <param name="prefab">The prefab</param>
		/// <returns>True when it does</returns>
		public static bool KeepsOut(GameObject prefab)
		{
			Character character = ((prefab != null) ? prefab.GetComponent<Character>() : null);
			return(character != null && character.m_faction == Character.Faction.Undead);
		}

		/// <summary>
		/// Checks whether the circle keeps a creature or a player safe from the dead - true while they're inside it
		/// </summary>
		/// <param name="target">The creature or player</param>
		/// <returns>True when they're safe</returns>
		public static bool Shelters(Character target)
		{
			return(target != null && Contains(target.transform.position));
		}
	}
}
