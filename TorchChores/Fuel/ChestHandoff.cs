using System.Collections.Generic;
using UnityEngine;

namespace TorchChores.Fuel
{
	/// <summary>
	/// Gets a chest handed to the local player before its inventory or ZDO is changed here, through the request the
	/// game sends when a chest is opened, with the reply kept from opening the chest
	/// </summary>
	/// <remarks>
	/// A ZDO's data is sent whole, and a copy with a higher revision replaces the other, so a chest changed by two
	/// players at once keeps only one player's change - fuel would come back or vanish. Only the owner changes a chest,
	/// and the owner hands it over in RPC_RequestOpen, after sending its latest copy and only while nobody has it open,
	/// which every player's game handles, with the mod or without it. The reply can arrive before the ZDO that names
	/// the new owner, so nothing is changed until the local player is the owner, and then a round of filling runs
	/// straight away
	/// </remarks>
	internal static class ChestHandoff
	{
		/// <summary>
		/// Seconds to wait for a reply, or for the chest to be handed over after a yes, before giving up
		/// </summary>
		private const float Timeout = 5f;

		/// <summary>
		/// A request sent for a chest, and whether the chest is to be made a fuel chest or stop being one once it's
		/// handed over
		/// </summary>
		private class Request
		{
			public float Time;
			public bool Toggle;
		}

		/// <summary>
		/// The requests waiting for a reply, by chest
		/// </summary>
		private static readonly Dictionary<Container, Request> asked = new Dictionary<Container, Request>();

		/// <summary>
		/// The requests that got a yes, waiting for the ZDO that names the local player the owner, by chest - each
		/// one's time is when the yes came
		/// </summary>
		private static readonly Dictionary<Container, Request> granted = new Dictionary<Container, Request>();

		private static readonly List<Container> done = new List<Container>();

		/// <summary>
		/// Whether the local player owns a chest, bringing its inventory up to date with the ZDO when it does - a chest
		/// just handed over may not have loaded the copy that came with it yet
		/// </summary>
		/// <param name="chest">The chest to check</param>
		/// <returns>True when the chest can be changed here</returns>
		public static bool IsOwned(Container chest)
		{
			if (!chest.m_nview.IsOwner())
			{
				return(false);
			}
			chest.Load();
			return(true);
		}

		/// <summary>
		/// Asks the chest's owner to hand it over, unless a request is already waiting
		/// </summary>
		/// <param name="chest">The chest to ask for</param>
		/// <param name="toggle">Whether to make it a fuel chest or stop it being one once it's handed over</param>
		public static void Ask(Container chest, bool toggle)
		{
			if (granted.TryGetValue(chest, out Request waiting) || (asked.TryGetValue(chest, out waiting) && Time.time - waiting.Time < Timeout))
			{
				waiting.Toggle |= toggle;
				return;
			}
			Request request = new Request();
			request.Time = Time.time;
			request.Toggle = toggle;
			asked[chest] = request;
			chest.m_nview.InvokeRPC("RPC_RequestOpen", Game.instance.GetPlayerProfile().GetPlayerID());
		}

		/// <summary>
		/// Handles the owner's reply to a request sent here, telling the player when a chest they wanted to toggle is
		/// open
		/// </summary>
		/// <param name="chest">The chest replied about</param>
		/// <param name="yes">Whether the owner handed it over</param>
		/// <returns>Whether the reply was to a request sent here, so the game shouldn't open the chest</returns>
		public static bool OnReply(Container chest, bool yes)
		{
			if (!asked.TryGetValue(chest, out Request request))
			{
				return(false);
			}
			asked.Remove(chest);
			if (Time.time - request.Time >= Timeout)
			{
				return(false);
			}
			if (yes)
			{
				request.Time = Time.time;
				granted[chest] = request;
			}
			else if (request.Toggle && Player.m_localPlayer != null)
			{
				Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$msg_inuse");
			}
			return(true);
		}

		/// <summary>
		/// Lets the reply to a request open the chest after all, since the player has asked to open it too - the
		/// request still goes ahead if the chest is handed over
		/// </summary>
		/// <param name="chest">The chest the player is opening</param>
		public static void Release(Container chest)
		{
			if (!asked.TryGetValue(chest, out Request request))
			{
				return;
			}
			asked.Remove(chest);
			request.Time = Time.time;
			granted[chest] = request;
		}

		/// <summary>
		/// Drops the chests handed over that haven't been changed yet, when the mod is turned off - the requests still
		/// waiting for a reply are kept, so a reply that comes while it's off doesn't open the chest
		/// </summary>
		public static void Stop()
		{
			granted.Clear();
		}

		/// <summary>
		/// Toggles the chests that have been handed over and runs a round of filling for them, and drops requests that
		/// have waited too long
		/// </summary>
		public static void Update()
		{
			done.Clear();
			foreach (KeyValuePair<Container, Request> request in asked)
			{
				if (request.Key == null || Time.time - request.Value.Time >= Timeout)
				{
					done.Add(request.Key);
				}
			}
			foreach (Container chest in done)
			{
				asked.Remove(chest);
			}
			done.Clear();
			foreach (KeyValuePair<Container, Request> request in granted)
			{
				Container chest = request.Key;
				if (chest == null || !chest.m_nview.IsValid() || Time.time - request.Value.Time >= Timeout)
				{
					done.Add(chest);
				}
				else if (chest.m_nview.IsOwner())
				{
					done.Add(chest);
					if (request.Value.Toggle && Player.m_localPlayer != null)
					{
						FuelChest.ApplyToggle(chest, Player.m_localPlayer);
					}
					Refuel.RunSoon();
				}
			}
			foreach (Container chest in done)
			{
				granted.Remove(chest);
			}
		}
	}
}
