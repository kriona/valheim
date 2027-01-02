using Kriona.Shared;
using UnityEngine;

namespace Loadstone.Wards
{
	/// <summary>
	/// Cycles what the ward the local player looks at keeps loaded - Off, then loaded when a player is near, then
	/// loaded through a portal, then always loaded - for its builder and the players it lets in, and shows it in the
	/// ward's hover text
	/// </summary>
	internal static class WardKey
	{
		/// <summary>
		/// Checks whether the key changes a ward this frame, so the game leaves the press alone (see KeyClaims)
		/// </summary>
		/// <returns>True when it does</returns>
		public static bool KeyTaken()
		{
			return(KeyTarget(out Player _, out PrivateArea _));
		}

		/// <summary>
		/// Cycles the ward the local player looks at when the key is pressed - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (KeyTarget(out Player player, out PrivateArea ward))
			{
				Cycle(ward, player);
			}
		}

		/// <summary>
		/// Finds the ward the key changes this frame - none unless it was just pressed, with all of its modifiers held,
		/// while the player takes input and looks at a players' ward
		/// </summary>
		/// <param name="player">The local player, or null</param>
		/// <param name="ward">The ward, or null</param>
		/// <returns>True when there's one</returns>
		private static bool KeyTarget(out Player player, out PrivateArea ward)
		{
			player = Player.m_localPlayer;
			ward = null;
			if (!KeyClaims.Pressed(Plugin.CycleKey.Value) || player == null || !player.TakeInput())
			{
				return(false);
			}
			GameObject hover = player.GetHoverObject();
			ward = ((hover != null) ? hover.GetComponentInParent<PrivateArea>() : null);
			return(ward != null && ward.m_ownerFaction == Character.Faction.Players);
		}

		/// <summary>
		/// Moves a ward on to the next mode (see LoadModes.Next), when the player built it or it lets them in, telling
		/// them what it keeps loaded now and the server that it changed
		/// </summary>
		/// <param name="ward">The ward</param>
		/// <param name="player">The local player</param>
		private static void Cycle(PrivateArea ward, Player player)
		{
			ZNetView view = ward.m_nview;
			if (view == null || !view.IsValid())
			{
				return;
			}
			if (ward.m_piece == null || !ward.HaveLocalAccess())
			{
				player.Message(MessageHud.MessageType.Center, "Only the ward's builder and the players it lets in can change what it keeps loaded");
				return;
			}
			ZDO zdo = view.GetZDO();
			LoadMode mode = LoadModes.Next(LoadstoneWards.ModeOf(zdo));
			view.ClaimOwnership();
			zdo.Set(LoadstoneWards.ModeKey, (int)mode);
			LoadstoneWards.Changed(ward.transform.position, LoadstoneWards.KeptOf(zdo));
			player.Message(MessageHud.MessageType.Center, LoadModes.Describe(mode, ward.IsEnabled()));
		}

		/// <summary>
		/// Tells the server a ward was turned on or off, so it starts or stops keeping its area loaded at once
		/// </summary>
		/// <param name="ward">The ward</param>
		public static void Switched(PrivateArea ward)
		{
			ZNetView view = ward.m_nview;
			if (view != null && view.IsValid() && ward.m_ownerFaction == Character.Faction.Players)
			{
				LoadstoneWards.Changed(ward.transform.position, LoadstoneWards.KeptOf(view.GetZDO()));
			}
		}

		/// <summary>
		/// Builds the ward's hover line - what it keeps loaded, and that it keeps nothing loaded until it's on (see
		/// LoadModes.Describe), behind the key for the players who can change it - its builder and the players it lets in
		/// </summary>
		/// <param name="ward">The ward</param>
		/// <returns>The line, starting with a line break, or an empty string for a ward that isn't the players'</returns>
		public static string HoverLine(PrivateArea ward)
		{
			ZNetView view = ward.m_nview;
			if (ward.m_ownerFaction != Character.Faction.Players || view == null || !view.IsValid())
			{
				return("");
			}
			string name = LoadModes.Describe(LoadstoneWards.ModeOf(view.GetZDO()), ward.IsEnabled());
			if (ward.m_piece == null || !ward.HaveLocalAccess() || Plugin.CycleKey.Value.MainKey == KeyCode.None)
			{
				return("\n" + name);
			}
			return("\n[<color=yellow><b>" + Plugin.CycleKey.Value + "</b></color>] " + name);
		}
	}
}
