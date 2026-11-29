using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The kri_vv_introduce console command, for testing - has every PC, NPC and Dvergr viking within the game's
	/// simulation distance of the player (see ZNetScene.InActiveArea) get to know them at once, the way one does when it greets them (see VikingSpeech.Meet), so their names and jobs show
	/// without going round greeting each. A viking another client runs is told to by a routed RPC to its owner
	/// </summary>
	internal static class IntroduceCommand
	{
		/// <summary>
		/// The command's name
		/// </summary>
		private const string Command = "kri_vv_introduce";

		/// <summary>
		/// The routed RPC that has a viking's owner note it knows a player, with the viking's ZDO and the player's ID
		/// </summary>
		private const string IntroduceRpc = Plugin.PluginGuid + ".VikingIntroduce";

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "- introduces you to every Viking within the game's simulation distance of you, so they know you", Run, isCheat: true);
		}

		/// <summary>
		/// Registers the RPC with a world's routed RPC
		/// </summary>
		public static void RegisterRpc()
		{
			ZRoutedRpc.instance.Register<ZDOID, long>(IntroduceRpc, OnIntroduce);
		}

		/// <summary>
		/// Runs the command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			Player player = Player.m_localPlayer;
			if (player == null || ZRoutedRpc.instance == null)
			{
				args.Context.AddString("Load into a world first");
				return;
			}
			long playerId = player.GetPlayerID();
			int introduced = 0;
			int known = 0;
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character.IsDead() || !VikingCore.IsLivingViking(character) || character.m_nview == null || !character.m_nview.IsValid() || !ZNetScene.InActiveArea(character.transform.position, player.transform.position))
				{
					continue;
				}
				if (VikingSpeech.Knows(character, playerId))
				{
					known++;
					continue;
				}
				ZDO zdo = character.m_nview.GetZDO();
				if (character.m_nview.IsOwner())
				{
					VikingSpeech.Meet(character, playerId);
				}
				else
				{
					ZRoutedRpc.instance.InvokeRoutedRPC(zdo.GetOwner(), IntroduceRpc, zdo.m_uid, playerId);
				}
				introduced++;
			}
			args.Context.AddString("Introduced you to " + introduced + " Vikings within the simulation distance" + ((known > 0) ? ", " + known + " more knew you already" : ""));
		}

		/// <summary>
		/// Has a viking this client runs note it knows a player (see VikingSpeech.Meet)
		/// </summary>
		/// <param name="sender">Who sent it</param>
		/// <param name="id">The viking's ZDO</param>
		/// <param name="playerId">The player's ID</param>
		private static void OnIntroduce(long sender, ZDOID id, long playerId)
		{
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(id) : null);
			Character viking = ((found != null) ? found.GetComponent<Character>() : null);
			if (viking != null)
			{
				VikingSpeech.Meet(viking, playerId);
			}
		}
	}
}
