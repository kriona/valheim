using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Lets a player talk to one of the game's Dvergr - a rogue or a mage, anywhere, while it isn't their enemy, but not a
	/// Dvergr viking, whose DvergrLife answers them - with the use key, which the hover text shows (see
	/// DvergrHoverPatch). Its owner answers: the first time, it tells them its name, which shows to them from then on
	/// (see DvergrNames), and after that one of its own lines (see GameDvergrSpeech)
	/// </summary>
	internal class DvergrTalk : MonoBehaviour, Interactable
	{
		/// <summary>
		/// The RPC that asks the creature's owner to answer a player talking to it, with the player
		/// </summary>
		private const string TalkRpc = Plugin.PluginGuid + ".DvergrTalk";

		/// <summary>
		/// The least time between two answers to a player, in seconds
		/// </summary>
		private const float AnswerInterval = 1.5f;

		private Character character;
		private ZNetView nview;
		private MonsterAI ai;

		/// <summary>
		/// When it may next answer a player, in Time.time seconds
		/// </summary>
		private float nextAnswer;

		/// <summary>
		/// Puts it on one of the game's Dvergr, when it hasn't it yet
		/// </summary>
		/// <param name="instance">The creature's game object</param>
		public static void Attach(GameObject instance)
		{
			if (instance != null && instance.GetComponent<LivingVikingBody>() == null && instance.GetComponent<DvergrTalk>() == null)
			{
				instance.AddComponent<DvergrTalk>();
			}
		}

		/// <summary>
		/// Puts it on the game's Dvergr loaded while the mod was off
		/// </summary>
		public static void AddToLoaded()
		{
			foreach (Character character in Character.GetAllCharacters())
			{
				if (DvergrNames.IsGameDvergr(character))
				{
					Attach(character.gameObject);
				}
			}
		}

		/// <summary>
		/// Gives a Dvergr its name when it has none and has it meet a player, on the client that owns it, picking what it
		/// says telling them its name (see GameDvergrSpeech.Introduction)
		/// </summary>
		/// <param name="dvergr">The Dvergr, owned by this client</param>
		/// <param name="playerId">The player's ID</param>
		/// <param name="values">The values the line is filled in with, by token (see EnvoySpeech.Values)</param>
		/// <returns>The line, or null when none fits</returns>
		private static string Introduce(Character dvergr, long playerId, Dictionary<string, string> values)
		{
			DvergrNames.GiveName(dvergr);
			ZDO zdo = dvergr.m_nview.GetZDO();
			DvergrNames.Meet(zdo, playerId);
			bool ashlands = DvergrNames.IsAshlandsPrefab(Utils.GetPrefabName(dvergr.gameObject));
			return(GameDvergrSpeech.Introduction(DvergrNames.Get(zdo), false, ashlands, values));
		}

		/// <summary>
		/// Finds the creature's parts and listens for players talking to it
		/// </summary>
		private void Awake()
		{
			character = GetComponent<Character>();
			nview = GetComponent<ZNetView>();
			ai = GetComponent<MonsterAI>();
			if (nview != null && nview.GetZDO() != null)
			{
				nview.Register<ZDOID>(TalkRpc, RPC_Talk);
			}
		}

		/// <summary>
		/// Has a player talk to it when they can (see CanTalkTo) - its owner answers
		/// </summary>
		/// <param name="user">Who's talking to it</param>
		/// <param name="hold">Whether the key is held</param>
		/// <param name="alt">Whether the alternate key is down</param>
		/// <returns>False, so the player doesn't reach out to it</returns>
		public bool Interact(Humanoid user, bool hold, bool alt)
		{
			if (hold || !CanTalkTo(user as Player))
			{
				return(false);
			}
			nview.InvokeRPC(TalkRpc, user.GetZDOID());
			return(false);
		}

		/// <summary>
		/// Leaves items used on it to the game
		/// </summary>
		/// <param name="user">Who used it</param>
		/// <param name="item">The item</param>
		/// <returns>False</returns>
		public bool UseItem(Humanoid user, ItemDrop.ItemData item)
		{
			return(false);
		}

		/// <summary>
		/// Checks whether a player can talk to it - while the mod is on, it's alive and not their enemy, in a world whose
		/// server has the mod
		/// </summary>
		/// <param name="player">The player, or null</param>
		/// <returns>True when they can</returns>
		public bool CanTalkTo(Player player)
		{
			if (!ModSwitch.IsOn || player == null || character == null || character.IsDead() || nview == null || !nview.IsValid() || BaseAI.IsEnemy(character, player))
			{
				return(false);
			}
			return(ServerCheck.Active);
		}

		/// <summary>
		/// Answers a player talking to it, on its owner
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="playerId">The player's ZDO</param>
		private void RPC_Talk(long sender, ZDOID playerId)
		{
			if (!nview.IsOwner())
			{
				return;
			}
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(playerId) : null);
			Player player = ((found != null) ? found.GetComponent<Player>() : null);
			if (!CanTalkTo(player))
			{
				return;
			}
			AnswerPlayer(player);
		}

		/// <summary>
		/// Answers a player talking to it, on its owner - busy in a fight, telling them its name the
		/// first time (see Introduce), and otherwise a line of their own (see GameDvergrSpeech.Answer)
		/// </summary>
		/// <param name="player">The player</param>
		private void AnswerPlayer(Player player)
		{
			if (Time.time < nextAnswer)
			{
				return;
			}
			nextAnswer = Time.time + AnswerInterval;
			Character before = VikingSpeech.Speaker;
			VikingSpeech.Speaker = character;
			try
			{
				bool ashlands = DvergrNames.IsAshlandsPrefab(Utils.GetPrefabName(gameObject));
				Dictionary<string, string> values = EnvoySpeech.Values(player.GetPlayerName(), "", "", "", ashlands);
				if (Heightmap.FindBiome(transform.position) != Heightmap.Biome.Mistlands)
				{
					// A Mistlands Dvergr in another biome leaves out its lines about the Mistlands around it
					values[EnvoySpeech.MistlandsMark] = "";
				}
				if (ai != null && ai.m_targetCreature != null)
				{
					VikingSpeech.Say(character, EnvoySpeech.Pick(AshlandsDvergrSpeech.For(EnvoySpeech.DvergrBusy, ashlands), values), VikingSpeech.QuickTime, VikingSpeech.TalkCull);
					return;
				}
				long id = player.GetPlayerID();
				string line = (DvergrNames.Knows(nview.GetZDO(), id) ? GameDvergrSpeech.Answer(ashlands, values) : Introduce(character, id, values));
				if (line != null)
				{
					VikingSpeech.Say(character, line, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
				}
			}
			finally
			{
				VikingSpeech.Speaker = before;
			}
		}
	}
}
