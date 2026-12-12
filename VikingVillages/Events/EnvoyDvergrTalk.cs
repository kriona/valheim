using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Lets a player talk to one of a Dvergr envoy's Dvergr - its rogues and mages, but not its Dvergr vikings, whose
	/// DvergrLife answers them - with the use key, which the hover text shows (see EnvoyDvergrHoverPatch). Its owner
	/// answers (see EnvoyLife.AnswerPlayer)
	/// </summary>
	/// <remarks>
	/// While the mod is on, it also gives the game's talk on the creature the envoy's lines for what it says now and
	/// then, as it greets a player and as one walks off (see EnvoySpeech.DvergrIdleTalk), and puts the game's own back
	/// once the mod is off. The game picks from them on every client, so each client swaps them itself
	/// </remarks>
	internal class EnvoyDvergrTalk : MonoBehaviour, Interactable
	{
		/// <summary>
		/// The RPC that asks the creature's owner to answer a player talking to it, with the player
		/// </summary>
		private const string TalkRpc = Plugin.PluginGuid + ".EnvoyDvergrTalk";

		/// <summary>
		/// How often it looks at whether its lines need setting, in seconds - until the village it visits has loaded, its
		/// lines naming the village are left out
		/// </summary>
		private const float LinesCheckInterval = 1f;

		private Character character;
		private ZNetView nview;
		private EnvoyLife life;

		/// <summary>
		/// The game's talk on the creature, and its own lists of lines, kept while the envoy's are in their place
		/// </summary>
		private NpcTalk npcTalk;
		private List<string> gameTalk;
		private List<string> gameTalkInBase;
		private List<string> gameGreets;
		private List<string> gameGoodbyes;

		/// <summary>
		/// Whether the envoy's lines are in place, the village name and the Jarl's name they were filled in with, and when
		/// it next looks at them, in Time.time seconds
		/// </summary>
		private bool linesSet;
		private string linesVillage = "";
		private string linesJarl = "";
		private float nextLinesCheck;

		/// <summary>
		/// Puts it on one of an envoy that isn't a Dvergr viking, when it hasn't it yet
		/// </summary>
		/// <param name="instance">The creature's game object</param>
		public static void Attach(GameObject instance)
		{
			if (instance != null && instance.GetComponent<LivingVikingBody>() == null && instance.GetComponent<EnvoyDvergrTalk>() == null)
			{
				instance.AddComponent<EnvoyDvergrTalk>();
			}
		}

		/// <summary>
		/// Finds the creature's parts and listens for players talking to it
		/// </summary>
		private void Awake()
		{
			character = GetComponent<Character>();
			nview = GetComponent<ZNetView>();
			life = GetComponent<EnvoyLife>();
			if (nview != null && nview.GetZDO() != null)
			{
				nview.Register<ZDOID>(TalkRpc, RPC_Talk);
			}
		}

		/// <summary>
		/// Keeps the envoy's lines in the game's talk while the mod is on, and the game's own there while it's off
		/// </summary>
		private void Update()
		{
			if (!ModSwitch.IsOn)
			{
				if (linesSet)
				{
					PutBackLines();
				}
				return;
			}
			if (Time.time < nextLinesCheck)
			{
				return;
			}
			nextLinesCheck = Time.time + LinesCheckInterval;
			SetLines();
		}

		/// <summary>
		/// Puts the envoy's lines in the game's talk in place of its own, filled in with the village it visits, its biome
		/// and the Ambassador's Jarl - again when the village's or the Jarl's name is found or changes
		/// </summary>
		private void SetLines()
		{
			if (npcTalk == null)
			{
				npcTalk = GetComponent<NpcTalk>();
			}
			if (life == null)
			{
				life = GetComponent<EnvoyLife>();
			}
			if (npcTalk == null || life == null)
			{
				return;
			}
			Village village = life.Host();
			string villageName = ((village != null) ? VillageNames.Get(village) ?? "" : "");
			Dictionary<string, string> values = life.WithJarl(EnvoySpeech.Values("", villageName, "", "", life.FromAshlands()));
			string jarlName = values[EnvoySpeech.JarlToken];
			if (linesSet && villageName == linesVillage && jarlName == linesJarl)
			{
				return;
			}
			if (!linesSet)
			{
				gameTalk = npcTalk.m_randomTalk;
				gameTalkInBase = npcTalk.m_randomTalkInFactionBase;
				gameGreets = npcTalk.m_randomGreets;
				gameGoodbyes = npcTalk.m_randomGoodbye;
			}
			bool ambassador = life.IsAmbassador();
			bool city = (village != null && village.IsCity());
			npcTalk.m_randomTalk = EnvoySpeech.FillAll(CityLines.All((ambassador ? EnvoySpeech.AmbassadorIdleTalk : EnvoySpeech.DvergrIdleTalk), city), values);
			npcTalk.m_randomTalkInFactionBase = npcTalk.m_randomTalk;
			npcTalk.m_randomGreets = EnvoySpeech.FillAll((ambassador ? EnvoySpeech.AmbassadorGreets : EnvoySpeech.DvergrGreets), values);
			npcTalk.m_randomGoodbye = EnvoySpeech.FillAll((ambassador ? EnvoySpeech.AmbassadorGoodbyes : EnvoySpeech.DvergrGoodbyes), values);
			linesSet = true;
			linesVillage = villageName;
			linesJarl = jarlName;
		}

		/// <summary>
		/// Puts the game's own lines back in its talk
		/// </summary>
		private void PutBackLines()
		{
			if (npcTalk != null)
			{
				npcTalk.m_randomTalk = gameTalk;
				npcTalk.m_randomTalkInFactionBase = gameTalkInBase;
				npcTalk.m_randomGreets = gameGreets;
				npcTalk.m_randomGoodbye = gameGoodbyes;
			}
			linesSet = false;
			linesVillage = "";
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
		/// Checks whether a player can talk to it - while the mod is on, it's alive, still with its envoy, and not their
		/// enemy
		/// </summary>
		/// <param name="player">The player, or null</param>
		/// <returns>True when they can</returns>
		public bool CanTalkTo(Player player)
		{
			if (life == null)
			{
				life = GetComponent<EnvoyLife>();
			}
			return(ModSwitch.IsOn && player != null && character != null && !character.IsDead() && nview != null && nview.IsValid() && life != null && !life.Gone() && !BaseAI.IsEnemy(character, player));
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
			if (CanTalkTo(player))
			{
				life.AnswerPlayer(player);
			}
		}
	}
}
