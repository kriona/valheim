using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Watches this game's player for standing on a leviathan, and asks the server for a Sailing ship to sail past them
	/// 10-40 seconds after they first stand on each one (see SailingEvent.AskLeviathan and EVENTS.md)
	/// </summary>
	internal static class SailingLeviathan
	{
		/// <summary>
		/// How often the player is looked at, and how long after they stand on a leviathan the ship is asked for, in
		/// seconds
		/// </summary>
		private const float CheckInterval = 0.5f;
		private const float WaitMin = 10f;
		private const float WaitMax = 40f;

		/// <summary>
		/// The leviathans the player has stood on in this world, so each asks for a ship once
		/// </summary>
		private static readonly HashSet<ZDOID> stoodOn = new HashSet<ZDOID>();

		/// <summary>
		/// When the player is next looked at, and when the ship is asked for, in Time.time seconds, or -1 for none
		/// </summary>
		private static float nextCheck;
		private static float askAt = -1f;

		/// <summary>
		/// Forgets the last world's leviathans, as a world is joined
		/// </summary>
		public static void Forget()
		{
			stoodOn.Clear();
			nextCheck = 0f;
			askAt = -1f;
		}

		/// <summary>
		/// Looks at this game's player every CheckInterval seconds, noting when they first stand on a leviathan, and asks
		/// for the ship once its time comes - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			Player player = Player.m_localPlayer;
			if (!ServerCheck.Active || player == null || player.IsDead() || ZRoutedRpc.instance == null || Time.time < nextCheck)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			if (askAt >= 0f && Time.time >= askAt)
			{
				askAt = -1f;
				SailingEvent.AskLeviathan(player.transform.position, -1, false);
			}
			Leviathan leviathan = StandingOn(player);
			if (leviathan == null || leviathan.m_nview == null || !leviathan.m_nview.IsValid() || !stoodOn.Add(leviathan.m_nview.GetZDO().m_uid))
			{
				return;
			}
			if (askAt < 0f)
			{
				askAt = Time.time + Random.Range(WaitMin, WaitMax);
				Plugin.Log.LogInfo("Sailing: " + player.GetPlayerName() + " stood on a leviathan at " + Coords.Of(player.transform.position) + ", and asks for a ship in " + (askAt - Time.time).ToString("F0") + "s");
			}
		}

		/// <summary>
		/// Asks the server at once for a ship past this game's player, whatever the cooldown and wherever they are, from
		/// the console
		/// </summary>
		/// <param name="biome">The biome its Vikings come from, by VikingGear's order, or -1 to pick one</param>
		public static void Force(int biome)
		{
			Player player = Player.m_localPlayer;
			if (player != null)
			{
				SailingEvent.AskLeviathan(player.transform.position, biome, true);
			}
		}

		/// <summary>
		/// Finds the leviathan a player stands on, the way the game tells it when it carries them along (see
		/// Character.UpdateSinkingPlatform) - out of the water, not sitting, with the leviathan's body the last ground under
		/// them
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The leviathan, or null</returns>
		private static Leviathan StandingOn(Player player)
		{
			if (player.InLiquidSwimDepth() || player.IsAttached() || player.m_lastGroundBody == null)
			{
				return(null);
			}
			return(player.m_lastGroundBody.GetComponent<Leviathan>());
		}
	}
}
