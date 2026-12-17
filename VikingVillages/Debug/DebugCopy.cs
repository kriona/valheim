using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Copies what debug mode shows of a Viking ward, a village's bonfire, a chest, a field's or pen's fence or a viking
	/// the player looks at to the clipboard, as plain text, with CopyKey - what the ward runs (see WardDebug), the
	/// village's summary (see VillageDebug), what the chest is for and why a viking couldn't get to it (see ChestDebug),
	/// the field or pen (see FarmDebug), or the viking's name, where it is and its summary (see VikingCore.DebugSummary)
	/// </summary>
	internal static class DebugCopy
	{
		/// <summary>
		/// The key that copies it - one the game leaves free
		/// </summary>
		public const KeyCode CopyKey = KeyCode.P;

		/// <summary>
		/// Copies what debug mode shows of what the player looks at when the key is pressed (see Describe), saying so at
		/// the top left of the screen - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			Player player = Player.m_localPlayer;
			if (!KeyPressed(player))
			{
				return;
			}
			string text = Describe(player, out string what);
			if (text == null)
			{
				return;
			}
			GUIUtility.systemCopyBuffer = text;
			player.Message(MessageHud.MessageType.TopLeft, "Copied the debug info of " + what);
		}

		/// <summary>
		/// Checks whether the key copies what debug mode shows this frame, so the game leaves the press alone (see
		/// KeyClaims)
		/// </summary>
		/// <returns>True when it does</returns>
		public static bool KeyTaken()
		{
			Player player = Player.m_localPlayer;
			return(KeyPressed(player) && Describe(player, out string _) != null);
		}

		/// <summary>
		/// Checks whether the key was just pressed while debug mode is on and the player takes input
		/// </summary>
		/// <param name="player">The local player, or null</param>
		/// <returns>True when it was</returns>
		private static bool KeyPressed(Player player)
		{
			return(Player.m_debugMode && player != null && KeyClaims.Down(CopyKey) && player.TakeInput());
		}

		/// <summary>
		/// The line the hover text of a viking shows for the key, in debug mode
		/// </summary>
		/// <returns>The line, starting with a line break, or "" out of debug mode</returns>
		public static string HoverLine()
		{
			return(Player.m_debugMode ? "\n" + Prompt("Copy debug info") : "");
		}

		/// <summary>
		/// Formats the key and what it does the way the game's hover text does
		/// </summary>
		/// <param name="action">What it does</param>
		/// <returns>The prompt</returns>
		public static string Prompt(string action)
		{
			return("[<color=yellow><b>" + CopyKey + "</b></color>] " + action);
		}

		/// <summary>
		/// Describes the Viking ward the player looks at, or else the village whose bonfire they look at, or else the chest
		/// they look at when debug mode shows anything of it, or else the field or pen whose fence they look at, or else
		/// the viking they look at
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="what">What's described, for the message</param>
		/// <returns>The plain text, or null when they look at none of them</returns>
		private static string Describe(Player player, out string what)
		{
			GameObject hover = player.GetHoverObject();
			VikingWard ward = ((hover != null) ? hover.GetComponentInParent<VikingWard>() : null);
			if (ward != null)
			{
				what = "the Viking ward";
				ZNetView wardView = ward.GetComponent<ZNetView>();
				string wardId = ((wardView != null && wardView.IsValid()) ? ", " + wardView.GetZDO().m_uid : "");
				return(VikingWard.DisplayName + " at " + Coords.Of(ward.transform.position, "F1") + wardId + "\n" + DebugText.Plain(WardDebug.Describe(ward.transform.position)));
			}
			Fireplace fire =((hover != null) ? hover.GetComponentInParent<Fireplace>() : null);
			Village village = ((fire != null) ? VillageDebug.Of(fire) : null);
			if (village != null)
			{
				string name = VillageNames.Get(village);
				what = ((name.Length > 0) ? name : "the village");
				return(((name.Length > 0) ? name + "\n" : "") + VillageDebug.Describe(village).TrimEnd('\n'));
			}
			Container chest = ((hover != null) ? hover.GetComponentInParent<Container>() : null);
			string chestLines = ((chest != null) ? ChestDebug.Lines(chest, int.MaxValue) : null);
			if (chestLines != null)
			{
				what = "the chest";
				ZNetView chestView = chest.m_nview;
				string chestId = ((chestView != null && chestView.IsValid()) ? ", " + chestView.GetZDO().m_uid : "");
				string chestHeader = Localization.instance.Localize(chest.m_name) + " - " + Utils.GetPrefabName(chest.gameObject) + " at " + Coords.Of(chest.transform.position, "F1") + chestId;
				return(chestHeader + "\n" + DebugText.Plain(chestLines).TrimEnd('\n'));
			}
			Piece piece = ((hover != null) ? hover.GetComponentInParent<Piece>() : null);
			string farm = ((piece != null) ? DebugText.Plain(FarmDebug.Describe(piece)) : "");
			if (farm.Length > 0)
			{
				what = (farm.StartsWith("Field") ? "the field" : "the pen");
				return(farm);
			}
			Character character = player.GetHoverCreature();
			if (character == null && hover != null)
			{
				character = hover.GetComponentInParent<Character>();
			}
			VikingCore core = ((character != null) ? character.GetComponent<VikingCore>() : null);
			if (core == null)
			{
				what = null;
				return(null);
			}
			string shown = DebugText.Plain(character.GetHoverName());
			// In debug mode the name can have the viking's job on a line under it
			what = shown.Split('\n')[0];
			ZNetView view = character.m_nview;
			string run = ((view != null && view.IsValid()) ? ", " + view.GetZDO().m_uid + ", run by " + (view.IsOwner() ? "this client" : "another client") : "");
			string header = shown + " - " + Utils.GetPrefabName(character.gameObject) + " at " + Coords.Of(character.transform.position, "F1") + run;
			return(header + "\n" + DebugText.Plain(core.DebugSummary()).TrimEnd('\n'));
		}
	}
}
