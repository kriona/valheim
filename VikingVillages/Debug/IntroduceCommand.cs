using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The vv_introduce console command, for testing - has every PC, NPC and Dvergr viking within the game's
	/// simulation distance of the player (see ZNetScene.InActiveArea) get to know them at once, the way one does when it greets them (see VikingSpeech.Meet), so their names and jobs show
	/// without going round greeting each - and every one of the game's Dvergr there tell them its name, as the first
	/// time they talk to it (see Befriend). One another client runs is told to by a routed RPC to its owner
	/// </summary>
	internal static class IntroduceCommand
	{
		/// <summary>
		/// The command's name
		/// </summary>
		private const string Command = "vv_introduce";

		/// <summary>
		/// The routed RPC that has a viking's or Dvergr's owner note it knows a player, with its ZDO and the player's ID
		/// </summary>
		private const string IntroduceRpc = Plugin.PluginGuid + ".VikingIntroduce";

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "- introduces you to every Viking and Dvergr within the game's simulation distance of you, so they know you", Run, isCheat: true);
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
			int vikings = 0;
			int dvergr = 0;
			int known = 0;
			foreach (Character character in Character.GetAllCharacters())
			{
				bool viking = (character != null && VikingCore.IsLivingViking(character));
				if (character == null || character.IsDead() || (!viking && !DvergrNames.IsGameDvergr(character)) || character.m_nview == null || !character.m_nview.IsValid() || !ZNetScene.InActiveArea(character.transform.position, player.transform.position))
				{
					continue;
				}
				ZDO zdo = character.m_nview.GetZDO();
				if (viking ? VikingSpeech.Knows(character, playerId) : DvergrNames.Knows(zdo, playerId))
				{
					known++;
					continue;
				}
				if (character.m_nview.IsOwner())
				{
					Meet(character, playerId);
				}
				else
				{
					ZRoutedRpc.instance.InvokeRoutedRPC(zdo.GetOwner(), IntroduceRpc, zdo.m_uid, playerId);
				}
				if (viking)
				{
					vikings++;
				}
				else
				{
					dvergr++;
				}
			}
			args.Context.AddString("Introduced you to " + vikings + " Vikings and " + dvergr + " Dvergr within the simulation distance" + ((known > 0) ? ", " + known + " more knew you already" : ""));
		}

		/// <summary>
		/// Has a viking or one of the game's Dvergr this client runs get to know a player - a viking as it does greeting
		/// them (see VikingSpeech.Meet), noted on the city too when it's a city's Ambassador (see
		/// EnvoyAmbassador.NoteKnown), and one of the Dvergr as the first time they talk to it (see Befriend)
		/// </summary>
		/// <param name="character">The viking or Dvergr, owned by this client</param>
		/// <param name="playerId">The player's ID</param>
		private static void Meet(Character character, long playerId)
		{
			if (VikingCore.IsLivingViking(character))
			{
				VikingSpeech.Meet(character, playerId);
				EnvoyLife life = character.GetComponent<EnvoyLife>();
				if (life != null && life.IsAmbassador())
				{
					EnvoyAmbassador.NoteKnown(life.Host(), playerId);
				}
			}
			else if (DvergrNames.IsGameDvergr(character))
			{
				Befriend(character, playerId);
			}
		}

		/// <summary>
		/// Has one of the game's Dvergr this client runs tell a player its name, as the first time they talk to it - given
		/// one when it has none, noting the player knows it
		/// </summary>
		/// <param name="dvergr">The Dvergr, owned by this client</param>
		/// <param name="playerId">The player's ID</param>
		private static void Befriend(Character dvergr, long playerId)
		{
			DvergrNames.GiveName(dvergr);
			DvergrNames.Meet(dvergr.m_nview.GetZDO(), playerId);
		}

		/// <summary>
		/// Has a viking or one of the game's Dvergr this client runs get to know a player (see Meet)
		/// </summary>
		/// <param name="sender">Who sent it</param>
		/// <param name="id">Its ZDO</param>
		/// <param name="playerId">The player's ID</param>
		private static void OnIntroduce(long sender, ZDOID id, long playerId)
		{
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(id) : null);
			Character character = ((found != null) ? found.GetComponent<Character>() : null);
			if (character != null && character.m_nview != null && character.m_nview.IsValid() && character.m_nview.IsOwner())
			{
				Meet(character, playerId);
			}
		}
	}
}
