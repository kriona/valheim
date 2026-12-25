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
	/// (see DvergrNames), and after that one of a Dvergr envoy answers with the envoy's lines (see EnvoyLife.AnswerPlayer)
	/// and any other with its own (see GameDvergrSpeech)
	/// </summary>
	/// <remarks>
	/// While the mod is on, it also gives the game's talk on one of an envoy the envoy's lines for what it says now and
	/// then, as it greets a player and as one walks off (see EnvoySpeech.DvergrIdleTalk), and puts the game's own back
	/// once the mod is off. The game picks from them on every client, so each client swaps them itself
	/// </remarks>
	internal class DvergrTalk : MonoBehaviour, Interactable
	{
		/// <summary>
		/// The RPC that asks the creature's owner to answer a player talking to it, with the player
		/// </summary>
		private const string TalkRpc = Plugin.PluginGuid + ".DvergrTalk";

		/// <summary>
		/// The least time between two answers to a player from one out in the world, in seconds
		/// </summary>
		private const float AnswerInterval = 1.5f;

		/// <summary>
		/// How often it looks at whether an envoy's lines need setting, in seconds - until the village it visits has
		/// loaded, its lines naming the village are left out
		/// </summary>
		private const float LinesCheckInterval = 1f;

		private Character character;
		private ZNetView nview;
		private MonsterAI ai;
		private EnvoyLife life;

		/// <summary>
		/// When one out in the world may next answer a player, in Time.time seconds
		/// </summary>
		private float nextAnswer;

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
		/// Puts it on one of the game's Dvergr, or on one of an envoy that isn't a Dvergr viking, when it hasn't it yet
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
		/// <param name="ambassador">Whether it's a city's Ambassador</param>
		/// <param name="values">The values the line is filled in with, by token (see EnvoySpeech.Values)</param>
		/// <returns>The line, or null when none fits</returns>
		public static string Introduce(Character dvergr, long playerId, bool ambassador, Dictionary<string, string> values)
		{
			DvergrNames.GiveName(dvergr);
			ZDO zdo = dvergr.m_nview.GetZDO();
			DvergrNames.Meet(zdo, playerId);
			return(GameDvergrSpeech.Introduction(DvergrNames.Get(zdo), ambassador, values));
		}

		/// <summary>
		/// Finds the creature's parts and listens for players talking to it
		/// </summary>
		private void Awake()
		{
			character = GetComponent<Character>();
			nview = GetComponent<ZNetView>();
			ai = GetComponent<MonsterAI>();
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
		/// Gets the creature's envoy life, looked up again until it has one - a Dvergr's is put on just after it loads
		/// </summary>
		/// <returns>The life, or null for one that isn't of an envoy</returns>
		private EnvoyLife Life()
		{
			if (life == null)
			{
				life = GetComponent<EnvoyLife>();
			}
			return(life);
		}

		/// <summary>
		/// Puts the envoy's lines in the game's talk on one of an envoy in place of its own, filled in with the village it
		/// visits, its biome and the Ambassador's Jarl - again when the village's or the Jarl's name is found or changes -
		/// and a Dvergr traveler's own (see DvergrTravelerSpeech)
		/// </summary>
		private void SetLines()
		{
			if (Life() == null)
			{
				return;
			}
			if (npcTalk == null)
			{
				npcTalk = GetComponent<NpcTalk>();
			}
			if (npcTalk == null)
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
			linesSet = true;
			linesVillage = villageName;
			linesJarl = jarlName;
			if (life.InMerchantParty())
			{
				Dictionary<string, string> party = life.PartyLineValues();
				bool trader = life.IsPartyTrader();
				bool portal = life.PartyByPortal();
				npcTalk.m_randomTalk = DvergrTravelerSpeech.FillAll(CityLines.All(DvergrMerchantSpeech.Keep((trader ? DvergrMerchantSpeech.MerchantIdleTalk : DvergrMerchantSpeech.GuardIdleTalk), portal), city), party);
				npcTalk.m_randomTalkInFactionBase = npcTalk.m_randomTalk;
				npcTalk.m_randomGreets = DvergrTravelerSpeech.FillAll(DvergrMerchantSpeech.Keep((trader ? DvergrMerchantSpeech.MerchantGreets : DvergrMerchantSpeech.GuardGreets), portal), party);
				npcTalk.m_randomGoodbye = DvergrTravelerSpeech.FillAll(DvergrMerchantSpeech.Goodbyes, party);
				return;
			}
			if (life.IsTraveler())
			{
				Dictionary<string, string> travel = life.TravelerValues("");
				npcTalk.m_randomTalk = DvergrTravelerSpeech.FillAll((city ? DvergrTravelerSpeech.CityIdleTalk : DvergrTravelerSpeech.IdleTalk), travel);
				npcTalk.m_randomTalkInFactionBase = npcTalk.m_randomTalk;
				npcTalk.m_randomGreets = DvergrTravelerSpeech.FillAll(DvergrTravelerSpeech.Greets, travel);
				npcTalk.m_randomGoodbye = DvergrTravelerSpeech.FillAll(DvergrTravelerSpeech.Goodbyes, travel);
				return;
			}
			npcTalk.m_randomTalk = EnvoySpeech.FillAll(CityLines.All((ambassador ? EnvoySpeech.AmbassadorIdleTalk : EnvoySpeech.DvergrIdleTalk), city), values);
			npcTalk.m_randomTalkInFactionBase = npcTalk.m_randomTalk;
			npcTalk.m_randomGreets = EnvoySpeech.FillAll((ambassador ? EnvoySpeech.AmbassadorGreets : EnvoySpeech.DvergrGreets), values);
			npcTalk.m_randomGoodbye = EnvoySpeech.FillAll((ambassador ? EnvoySpeech.AmbassadorGoodbyes : EnvoySpeech.DvergrGoodbyes), values);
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
		/// Has a player talk to it when they can (see CanTalkTo) - its owner answers, and a wandering trader opens its
		/// wares as it answers while it trades (see EnvoyLife.TradesNow)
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
			if (user == Player.m_localPlayer && Life() != null && life.IsPartyTrader() && life.TradesNow())
			{
				TraderWindow.Open(life);
			}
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
		/// Checks whether a player can talk to it - while the mod is on, it's alive and not their enemy, and either still
		/// with its envoy or, out in the world, in a world whose server has the mod
		/// </summary>
		/// <param name="player">The player, or null</param>
		/// <returns>True when they can</returns>
		public bool CanTalkTo(Player player)
		{
			if (!ModSwitch.IsOn || player == null || character == null || character.IsDead() || nview == null || !nview.IsValid() || BaseAI.IsEnemy(character, player))
			{
				return(false);
			}
			return((Life() != null) ? !life.Gone() : ServerCheck.Active);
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
			if (life != null)
			{
				life.AnswerPlayer(player);
				return;
			}
			AnswerPlayer(player);
		}

		/// <summary>
		/// Answers a player talking to it out in the world, on its owner - busy in a fight, telling them its name the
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
				Dictionary<string, string> values = EnvoySpeech.Values(player.GetPlayerName(), "", "", "", FromAshlands());
				if (Heightmap.FindBiome(transform.position) != Heightmap.Biome.Mistlands)
				{
					// Out in the world, one in another biome, like the Deep North, says neither biome's lines
					values[EnvoySpeech.MistlandsMark] = "";
				}
				if (ai != null && ai.m_targetCreature != null)
				{
					VikingSpeech.Say(character, EnvoySpeech.Pick(EnvoySpeech.DvergrBusy, values), VikingSpeech.QuickTime, VikingSpeech.TalkCull);
					return;
				}
				long id = player.GetPlayerID();
				string line = (DvergrNames.Knows(nview.GetZDO(), id) ? GameDvergrSpeech.Answer(values) : Introduce(character, id, false, values));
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

		/// <summary>
		/// Checks whether it's of the Ashlands - the Ashlands' rogue or mage, or one standing there - for its lines
		/// </summary>
		/// <returns>True when it is</returns>
		private bool FromAshlands()
		{
			string prefab = Utils.GetPrefabName(gameObject);
			return(prefab == Envoy.AshlandsRoguePrefab || prefab == AshlandsMage.PrefabName || Heightmap.FindBiome(transform.position) == Heightmap.Biome.AshLands);
		}
	}
}
