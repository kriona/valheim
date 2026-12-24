using System.Collections.Generic;
using UnityEngine;

namespace LockSigns.Locking
{
	/// <summary>
	/// Keeps the signs the local player has locked in the player's custom data, one list per world, so a lock only
	/// affects that player and stays with the character
	/// </summary>
	internal static class SignLock
	{
		/// <summary>
		/// Start of the custom data key holding a world's locked signs, followed by the world's UID
		/// </summary>
		private const string DataKeyPrefix = "kriona.LockSigns.";

		/// <summary>
		/// The player and world the locked signs were read for, so the custom data is only read again when either
		/// changes
		/// </summary>
		private static Player cachedPlayer;
		private static long cachedWorld;
		private static HashSet<string> cachedKeys = new HashSet<string>();

		/// <summary>
		/// Whether the local player has locked a sign
		/// </summary>
		/// <param name="sign">The sign to check</param>
		/// <returns>True when the sign is locked</returns>
		public static bool IsLocked(Sign sign)
		{
			HashSet<string> keys = GetKeys();
			return(keys != null && TryGetKey(sign, out string key) && keys.Contains(key));
		}

		/// <summary>
		/// Locks an unlocked sign or unlocks a locked one for the local player, when the player may edit it under the
		/// game's ward rules
		/// </summary>
		/// <param name="sign">The sign to lock or unlock</param>
		/// <param name="player">The local player, told which way the sign went</param>
		public static void Toggle(Sign sign, Player player)
		{
			HashSet<string> keys = GetKeys();
			if (keys == null || !TryGetKey(sign, out string key) || !PrivateArea.CheckAccess(sign.transform.position))
			{
				return;
			}
			bool locked = keys.Add(key);
			if (!locked)
			{
				keys.Remove(key);
			}
			string dataKey = DataKeyPrefix + cachedWorld;
			if (keys.Count == 0)
			{
				player.m_customData.Remove(dataKey);
			}
			else
			{
				player.m_customData[dataKey] = LockList.Join(keys);
			}
			player.Message(MessageHud.MessageType.Center, (locked ? "Sign locked" : "Sign unlocked"));
		}

		/// <summary>
		/// The name of a sign in the list of locked signs, taken from its ZDO's position
		/// </summary>
		/// <param name="sign">The sign to name</param>
		/// <param name="key">Set to the sign's name</param>
		/// <returns>Whether the sign has a ZDO to name it by</returns>
		private static bool TryGetKey(Sign sign, out string key)
		{
			ZNetView nview = sign.m_nview;
			if (nview == null || !nview.IsValid())
			{
				key = null;
				return(false);
			}
			key = LockList.Key(nview.GetZDO().GetPosition());
			return(true);
		}

		/// <summary>
		/// The local player's locked signs in the current world, read from the player's custom data when the player
		/// or world has changed
		/// </summary>
		/// <returns>The locked signs' names, or null when there is no local player or world</returns>
		private static HashSet<string> GetKeys()
		{
			Player player = Player.m_localPlayer;
			if (player == null || ZNet.instance == null || ZNet.World == null)
			{
				return(null);
			}
			long world = ZNet.instance.GetWorldUID();
			if (player != cachedPlayer || world != cachedWorld)
			{
				player.m_customData.TryGetValue(DataKeyPrefix + world, out string text);
				cachedKeys = LockList.Parse(text);
				cachedPlayer = player;
				cachedWorld = world;
			}
			return(cachedKeys);
		}

		/// <summary>
		/// Builds the hover line for the lock key, formatted like the game's own key hints
		/// </summary>
		/// <param name="locked">Whether the sign is locked, so the line offers to unlock it</param>
		/// <returns>The line, starting with a line break, or an empty string when the key is turned off</returns>
		public static string KeyLine(bool locked)
		{
			if (Plugin.LockKey.Value.MainKey == KeyCode.None)
			{
				return("");
			}
			return("\n[<color=yellow><b>" + Plugin.LockKey.Value + "</b></color>] " + (locked ? "Unlock" : "Lock"));
		}
	}
}
