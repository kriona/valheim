using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// Has valkyries answer a call for help - when a player is hurt by a monster, and with Viking Villages, whenever its
	/// Vikings call for help (see Link.AnswerHelp) - so one comes to a fight beyond the little she sees and hears herself,
	/// without taking up wildlife no one's fighting
	/// </summary>
	internal static class ValkyrieHelp
	{
		/// <summary>
		/// How near a call for help a valkyrie has to be to answer it, in meters
		/// </summary>
		internal const float Reach = 40f;

		/// <summary>
		/// The routed RPC a player's client calls for help with, to every client, since each answers for the valkyries it
		/// runs - with where the player was and the attacker's ZDO
		/// </summary>
		private const string DistressRpc = Plugin.PluginGuid + ".Distress";

		/// <summary>
		/// The least time between two calls for help from the same player, in seconds
		/// </summary>
		private const float CallGap = 1f;

		/// <summary>
		/// When the local player last called for help, in Time.time seconds
		/// </summary>
		private static float lastCall = float.MinValue;

		/// <summary>
		/// Listens for calls for help in a world, once its routed RPC is up
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance?.Register<Vector3, ZDOID>(DistressRpc, OnDistress);
			lastCall = float.MinValue;
		}

		/// <summary>
		/// Calls for help when the local player is hurt by a monster - one that isn't a player, tamed, one of the dvergr or
		/// something a player summoned - once every CallGap seconds at most
		/// </summary>
		/// <param name="victim">Who was hurt, owned by this client</param>
		/// <param name="attacker">Who hurt them, or null</param>
		public static void OnHurt(Character victim, Character attacker)
		{
			if (victim == null || victim != Player.m_localPlayer || attacker == null || attacker.IsDead() || ZRoutedRpc.instance == null || !ServerCheck.Active)
			{
				return;
			}
			if (!CallsForHelp(attacker.IsPlayer(), attacker.IsTamed(), attacker.GetFaction()) || Time.time - lastCall < CallGap)
			{
				return;
			}
			lastCall = Time.time;
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, DistressRpc, victim.transform.position, attacker.GetZDOID());
		}

		/// <summary>
		/// Checks whether a player hurt calls for help - hurt by a monster, rather than by a player, a tamed creature, one
		/// of the dvergr or something a player summoned
		/// </summary>
		/// <param name="attackerPlayer">Whether who hurt them is a player</param>
		/// <param name="attackerTamed">Whether who hurt them is tamed</param>
		/// <param name="attackerFaction">The faction of who hurt them</param>
		/// <returns>True when they call</returns>
		internal static bool CallsForHelp(bool attackerPlayer, bool attackerTamed, Character.Faction attackerFaction)
		{
			return(!attackerPlayer && !attackerTamed && attackerFaction != Character.Faction.Dverger && attackerFaction != Character.Faction.PlayerSpawned);
		}

		/// <summary>
		/// Hands a call for help to the valkyries this client runs, while the mod is on
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="where">Where the player was</param>
		/// <param name="attackerId">The attacker's ZDO</param>
		private static void OnDistress(long sender, Vector3 where, ZDOID attackerId)
		{
			if (!ModSwitch.IsOn)
			{
				return;
			}
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(attackerId) : null);
			Answer(where, ((found != null) ? found.GetComponent<Character>() : null));
		}

		/// <summary>
		/// Checks whether a valkyrie is near enough a call for help to answer it - within Reach of it, or anywhere at her
		/// home when that's where the call comes from (see ValkyriePerch.Guards)
		/// </summary>
		/// <param name="position">Where she is</param>
		/// <param name="perch">Her home perch, or null when she has none</param>
		/// <param name="where">Where the call came from</param>
		/// <returns>True when she is</returns>
		internal static bool Hears(Vector3 position, Vector3? perch, Vector3 where)
		{
			if ((position - where).sqrMagnitude < Reach * Reach)
			{
				return(true);
			}
			return(perch != null && ValkyriePerch.Guards(perch.Value, position) && ValkyriePerch.Guards(perch.Value, where));
		}

		/// <summary>
		/// Has every valkyrie this client runs near a call for help take up the attacker - when she's free (see
		/// ValkyrieFlight.Free), has nothing to fight already, and would fight it - resting badly hurt in a city, only
		/// when it's inside the walls (see ValkyrieDefense.Allows)
		/// </summary>
		/// <param name="where">Where the call came from</param>
		/// <param name="attacker">Who it's for help against</param>
		public static void Answer(Vector3 where, Character attacker)
		{
			if (attacker == null || attacker.IsDead() || attacker.IsPlayer())
			{
				return;
			}
			foreach (Character valkyrie in new List<Character>(Character.GetAllCharacters()))
			{
				if (valkyrie == null || valkyrie.IsDead() || valkyrie.m_nview == null || !valkyrie.m_nview.IsValid() || !valkyrie.m_nview.IsOwner() || !valkyrie.TryGetComponent(out ValkyrieFlight flight) || !flight.Free())
				{
					continue;
				}
				bool perched = ValkyriePerch.Find(valkyrie.m_nview, out Vector3 perch, out Vector3 _);
				if (!Hears(valkyrie.transform.position, (perched ? perch : (Vector3?)null), where))
				{
					continue;
				}
				MonsterAI ai = valkyrie.GetBaseAI() as MonsterAI;
				if (ai == null || ai.m_targetCreature != null || !BaseAI.IsEnemy(valkyrie, attacker))
				{
					continue;
				}
				if (valkyrie.TryGetComponent(out ValkyrieDefense defense) && !defense.Allows(attacker))
				{
					continue;
				}
				// The game's own taking up of an attacker, as when she's hit, noting where it was for her to go to - and
				// sensed just now, so she isn't given up on it before she's had time to get there
				ai.SetAlerted(true);
				ai.SetTarget(attacker);
				ai.m_timeSinceSensedTargetCreature = 0f;
			}
		}
	}
}
