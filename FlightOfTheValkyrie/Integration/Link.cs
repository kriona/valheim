using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// What Flight of the Valkyrie tells Viking Villages, Zombie Apocalypse and Kriona Dev Tools about its valkyries (see
	/// ValkyrieLink and ValkyrieTravel there) - Viking Villages' travelers from the Mistlands fly in on them, Zombie
	/// Apocalypse raises them, and Kriona Dev Tools' teleport leaves their riders on them
	/// </summary>
	/// <remarks>
	/// The other mods find these methods by name and parameters, so each is kept for as long as the mod is released - a
	/// new version can add methods, but never remove one or change its name, parameters or return type, since an older
	/// version of another mod still calls it. While the mod is turned off (see ModSwitch), each answers as if there were
	/// no valkyrie around
	/// </remarks>
	public static class Link
	{
		/// <summary>
		/// Checks whether a creature is a valkyrie, of any kind (see ValkyrieApi.AddKind)
		/// </summary>
		/// <param name="character">The creature, or null</param>
		/// <returns>True when it is, false when it isn't or the mod is off</returns>
		public static bool IsValkyrie(Character character)
		{
			return(ModSwitch.IsOn && ValkyrieApi.IsValkyrie(character));
		}

		/// <summary>
		/// The prefab one of the mod's creatures rises as when it dies and comes back as a zombie - a valkyrie rises as a
		/// Fallen Valkyrie
		/// </summary>
		/// <param name="prefabName">The dying creature's prefab name</param>
		/// <returns>The prefab name it rises as, or null when it rises as itself or the mod is off</returns>
		public static string RisesAs(string prefabName)
		{
			return(((ModSwitch.IsOn && (prefabName == ValkyriePrefab.PrefabName || ValkyriePrefab.Kinds.Has(prefabName))) ? ValkyrieCombat.FallenPrefab : null));
		}

		/// <summary>
		/// Flies a valkyrie toward a destination, for code steering her (see ValkyrieFlight.Pilot)
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <param name="destination">Where she flies to</param>
		/// <param name="land">Whether she lands once she's over it</param>
		public static void Pilot(Character valkyrie, Vector3 destination, bool land)
		{
			if (ModSwitch.IsOn && valkyrie != null && valkyrie.TryGetComponent(out ValkyrieFlight flight))
			{
				flight.Pilot(destination, land);
			}
		}

		/// <summary>
		/// Flies a valkyrie at a velocity, for code steering her (see ValkyrieFlight.FlyAt)
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <param name="velocity">How fast she flies and which way, in meters a second</param>
		/// <returns>True when she's flown, false when she isn't a valkyrie or the mod is off</returns>
		public static bool FlyAt(Character valkyrie, Vector3 velocity)
		{
			if (!ModSwitch.IsOn || valkyrie == null || !valkyrie.TryGetComponent(out ValkyrieFlight flight))
			{
				return(false);
			}
			flight.FlyAt(velocity);
			return(true);
		}

		/// <summary>
		/// Checks whether the mod is on, so its valkyries are in the world (see ModSwitch)
		/// </summary>
		/// <returns>True when it is</returns>
		public static bool IsOn()
		{
			return(ModSwitch.IsOn);
		}

		/// <summary>
		/// Checks whether a valkyrie is in the air, on every client (see ValkyrieFlight.IsFlying)
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <returns>True when she is</returns>
		public static bool IsFlying(Character valkyrie)
		{
			return(ModSwitch.IsOn && valkyrie != null && valkyrie.TryGetComponent(out ValkyrieFlight flight) && flight.IsFlying());
		}

		/// <summary>
		/// Has a valkyrie fly up to a roof to roost on soon (see ValkyrieFlight.RoostSoon)
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		public static void RoostSoon(Character valkyrie)
		{
			if (ModSwitch.IsOn && valkyrie != null && valkyrie.TryGetComponent(out ValkyrieFlight flight))
			{
				flight.RoostSoon();
			}
		}

		/// <summary>
		/// Finds the nearest open ground to a point that a valkyrie can land on (see ValkyrieRoost.FindOpenGround)
		/// </summary>
		/// <param name="near">The point</param>
		/// <param name="spot">Set to the spot, or the point when there's none or the mod is off</param>
		/// <returns>True when there's one</returns>
		public static bool FindOpenGround(Vector3 near, out Vector3 spot)
		{
			if (!ModSwitch.IsOn)
			{
				spot = near;
				return(false);
			}
			return(ValkyrieRoost.FindOpenGround(near, out spot));
		}

		/// <summary>
		/// How near a destination a valkyrie flown there comes down, across the ground, in meters
		/// </summary>
		/// <returns>The distance</returns>
		public static float ArriveRadius()
		{
			return(ValkyrieMotion.ArriveRadius);
		}

		/// <summary>
		/// A valkyrie's own name, whoever knows it (see ValkyrieTalk.Name)
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <returns>The name, or "" when she has none or the mod is off</returns>
		public static string Name(Character valkyrie)
		{
			return(((ModSwitch.IsOn && valkyrie != null && valkyrie.TryGetComponent(out ValkyrieTalk talk)) ? talk.Name() : ""));
		}

		/// <summary>
		/// Checks whether a befriended valkyrie needs someone to feed her - hurt, hungry and out of food (see
		/// ValkyriePack.NeedsFood)
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <returns>True when she does, false when she isn't a valkyrie or the mod is off</returns>
		public static bool NeedsFood(Character valkyrie)
		{
			return(ModSwitch.IsOn && valkyrie != null && valkyrie.TryGetComponent(out ValkyriePack pack) && pack.NeedsFood());
		}

		/// <summary>
		/// Puts one of a food in a valkyrie's pack for her to eat (see ValkyriePack.GiveFood)
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <param name="prefabName">The food's prefab name</param>
		/// <returns>True when it's in her pack, false when she wouldn't eat it or has no room, she isn't a valkyrie or the
		/// mod is off</returns>
		public static bool GiveFood(Character valkyrie, string prefabName)
		{
			return(ModSwitch.IsOn && valkyrie != null && valkyrie.TryGetComponent(out ValkyriePack pack) && pack.GiveFood(prefabName));
		}

		/// <summary>
		/// Gives a valkyrie a home perch, which she flies back to whenever she has nothing to fight, guards the surroundings
		/// of and rests on when she's badly hurt, and which keeps players from riding her (see ValkyriePerch)
		/// </summary>
		/// <param name="valkyrie">The valkyrie, on the client that owns her</param>
		/// <param name="spot">The middle of the perch's top</param>
		/// <param name="facing">Which way she looks from it</param>
		/// <returns>True when she has it, false when she isn't a valkyrie this client owns or the mod is off</returns>
		public static bool SetPerch(Character valkyrie, Vector3 spot, Vector3 facing)
		{
			if (!ModSwitch.IsOn || !ValkyrieApi.IsValkyrie(valkyrie) || valkyrie.m_nview == null || !valkyrie.m_nview.IsValid() || !valkyrie.m_nview.IsOwner())
			{
				return(false);
			}
			ValkyriePerch.Set(valkyrie.m_nview.GetZDO(), spot, facing);
			return(true);
		}

		/// <summary>
		/// Finds a valkyrie's color
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <returns>Its number, for PickColor to leave out, or -1 when she has none or the mod is off</returns>
		public static int Color(Character valkyrie)
		{
			if (!ModSwitch.IsOn || !ValkyrieApi.IsValkyrie(valkyrie) || valkyrie.m_nview == null || !valkyrie.m_nview.IsValid())
			{
				return(-1);
			}
			return(ValkyrieColor.Get(valkyrie.m_nview.GetZDO()));
		}

		/// <summary>
		/// Gives a valkyrie one of the mod's own colors at random, other than those taken - or any of them when they're all
		/// taken
		/// </summary>
		/// <param name="valkyrie">The valkyrie, on the client that owns her</param>
		/// <param name="taken">The numbers of the colors taken (see Color)</param>
		/// <returns>Her color's number, or -1 when she isn't a valkyrie this client owns or the mod is off</returns>
		public static int PickColor(Character valkyrie, List<int> taken)
		{
			if (!ModSwitch.IsOn || !ValkyrieApi.IsValkyrie(valkyrie) || valkyrie.m_nview == null || !valkyrie.m_nview.IsValid() || !valkyrie.m_nview.IsOwner())
			{
				return(-1);
			}
			int color = ValkyrieColors.PickApart(taken, Random.value);
			ValkyrieColor.Set(valkyrie.m_nview.GetZDO(), color);
			return(color);
		}

		/// <summary>
		/// Checks whether the local player can fast travel now, so Kriona Dev Tools' teleport leaves them on the
		/// valkyrie (see FastTravel.CanTravel)
		/// </summary>
		/// <returns>True when they can</returns>
		public static bool CanFastTravel()
		{
			return(FastTravel.CanTravel());
		}

		/// <summary>
		/// Has the valkyries this client runs near a call for help take up the attacker (see ValkyrieHelp.Answer)
		/// </summary>
		/// <param name="where">Where the call came from</param>
		/// <param name="attacker">Who it's for help against</param>
		public static void AnswerHelp(Vector3 where, Character attacker)
		{
			if (ModSwitch.IsOn)
			{
				ValkyrieHelp.Answer(where, attacker);
			}
		}
	}
}
