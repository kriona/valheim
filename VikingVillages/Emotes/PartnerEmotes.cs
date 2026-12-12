using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Talk;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A handshake or kiss a player aims at the one they face, who has to agree to it. A viking answers it on its owner
	/// (see VillageLife.ReactToEmote and DvergrLife.ReactToEmote), one of the game's Dvergr shakes the hand of any player
	/// it isn't against, and another player is asked, agreeing by pressing the use key looking at the one who asked or by
	/// doing the same back at them. The player starts a handshake with another player or one of the Dvergr from their own
	/// client once the two stand close enough (see Update), while the Dvergr holds still facing them (see Drive and
	/// DvergrLife), and each of two players kissing leans in to the other, as does a player a viking kisses
	/// </summary>
	internal static class PartnerEmotes
	{
		/// <summary>
		/// The routed RPCs - asking another player for a handshake or kiss, with who asks and which, agreeing to one, with
		/// who agrees and which, sent to the client of the player who starts it, and holding a Dvergr still facing a player,
		/// with the Dvergr, the player and for how many seconds, sent to the Dvergr's owner
		/// </summary>
		public const string AskRpc = Plugin.PluginGuid + ".PartnerAsk";
		public const string AgreeRpc = Plugin.PluginGuid + ".PartnerAgree";
		public const string HoldRpc = Plugin.PluginGuid + ".PartnerHold";

		/// <summary>
		/// How near someone has to be for a player's handshake or kiss to be aimed at them, in meters
		/// </summary>
		private const float PartnerRange = 5f;

		/// <summary>
		/// How long the one asked has to agree, in seconds - long enough for a viking to walk up to the player
		/// </summary>
		private const float AskTime = 20f;

		/// <summary>
		/// How long the player has to step up to the other once they agree, in seconds
		/// </summary>
		private const float LeadTime = 10f;

		/// <summary>
		/// How much farther apart than they stand to shake hands the two can be for the player to start it, and how near
		/// they have to be to start a kiss, which leans them in the rest of the way (see KissPose), in meters
		/// </summary>
		private const float ShakeSlack = 0.25f;
		private const float KissReach = 0.9f;

		/// <summary>
		/// The most degrees the player can be turned from the other to start it
		/// </summary>
		private const float LeadFace = 60f;

		/// <summary>
		/// How much longer than the handshake a Dvergr holds still for it, in seconds, and how far off the player can go
		/// before it stops, in meters
		/// </summary>
		private const float HoldSlack = 1f;
		private const float HoldReach = 10f;

		/// <summary>
		/// A handshake or kiss another player asked the local player for, and until when they can agree, in Time.time
		/// seconds
		/// </summary>
		private class Ask
		{
			public string Kind;
			public float Until;
		}

		/// <summary>
		/// The handshakes and kisses other players asked the local player for, by the asking player's ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, Ask> asks = new Dictionary<ZDOID, Ask>();

		/// <summary>
		/// Who the local player last aimed a handshake or kiss at, which, and until when the other can agree, in Time.time
		/// seconds
		/// </summary>
		private static ZDOID aimedAt = ZDOID.None;
		private static string aimedKind = "";
		private static float aimedUntil;

		/// <summary>
		/// The handshake or kiss the local player starts once they stand close enough to the other, who with, and until
		/// when they have to, in Time.time seconds
		/// </summary>
		private static string leadKind = "";
		private static Character leadWith;
		private static float leadUntil;

		/// <summary>
		/// One of the game's Dvergr this client runs holding still facing a player, and until when, in Time.time seconds
		/// </summary>
		private class Hold
		{
			public ZDOID Player;
			public float Until;
		}

		/// <summary>
		/// The game's Dvergr this client runs holding still, and for whom
		/// </summary>
		private static readonly Dictionary<Character, Hold> holds = new Dictionary<Character, Hold>();

		/// <summary>
		/// Registers the RPCs with a world's routed RPC, forgetting what was asked and held in the world before
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance.Register<ZDOID, string>(AskRpc, OnAsk);
			ZRoutedRpc.instance.Register<ZDOID, string>(AgreeRpc, OnAgree);
			ZRoutedRpc.instance.Register<ZDOID, ZDOID, float>(HoldRpc, OnHold);
			Clear();
		}

		/// <summary>
		/// Forgets every handshake and kiss asked for, waiting to start or held still for, for a new world or when the mod
		/// is turned off
		/// </summary>
		public static void Clear()
		{
			asks.Clear();
			holds.Clear();
			aimedAt = ZDOID.None;
			leadWith = null;
		}

		/// <summary>
		/// Aims the local player's handshake or kiss at the one they face within PartnerRange - asking another player, or
		/// agreeing to the same they asked for, sending it to a viking for its owner to answer, or for one of the game's
		/// Dvergr, which has no kiss, shaking its hand - or tells them there's no one to aim it at
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="kind">PlayerPoses.ShakeCommand or PlayerPoses.KissCommand</param>
		/// <returns>True when it was aimed at someone</returns>
		public static bool Start(Player player, string kind)
		{
			if (player == null || player.IsDead() || GhostPlayers.Ghost(player) || ZRoutedRpc.instance == null)
			{
				return(false);
			}
			bool shake = (kind == PlayerPoses.ShakeCommand);
			Character partner = Faced(player, shake);
			if (partner == null)
			{
				player.Message(MessageHud.MessageType.Center, (shake ? "There's no one to shake hands with" : "There's no one to kiss"));
				return(false);
			}
			if (partner is Player other)
			{
				AskOrAgree(player, other, kind);
				return(true);
			}
			Aim(partner, kind);
			if (VikingCore.IsLivingViking(partner))
			{
				PlayerEmotes.SendFaced(partner, player, kind);
				return(true);
			}
			BeginLead(player, partner, kind);
			SendHold(partner, player);
			return(true);
		}

		/// <summary>
		/// Finds who a player's handshake or kiss is aimed at among those within PartnerRange (see EmoteAim.Faced) - other
		/// players, the vikings not against them, and for a handshake, the game's Dvergr not against them or fighting
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="shake">Whether it's a handshake rather than a kiss</param>
		/// <returns>Who, or null</returns>
		private static Character Faced(Player player, bool shake)
		{
			List<Character> near = new List<Character>();
			Character.GetCharactersInRange(player.transform.position, PartnerRange, near);
			near.RemoveAll((Character other) => !Aimable(player, other, shake));
			List<Vector3> spots = near.ConvertAll((Character other) => other.transform.position);
			int index = EmoteAim.Faced(player.transform.position, player.GetLookDir(), spots, PartnerRange, EmoteAim.FaceCone);
			return((index >= 0) ? near[index] : null);
		}

		/// <summary>
		/// Checks whether a player's handshake or kiss can be aimed at someone - another living player out of ghost mode,
		/// a living viking not against them, or for a handshake, one of the game's Dvergr not against them or fighting
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="other">Who</param>
		/// <param name="shake">Whether it's a handshake rather than a kiss</param>
		/// <returns>True when it can</returns>
		private static bool Aimable(Player player, Character other, bool shake)
		{
			if (other == null || other == player || other.IsDead() || other.m_nview == null || !other.m_nview.IsValid())
			{
				return(false);
			}
			if (other is Player otherPlayer)
			{
				return(!GhostPlayers.Ghost(otherPlayer));
			}
			if (BaseAI.IsEnemy(other, player))
			{
				return(false);
			}
			if (VikingCore.IsLivingViking(other))
			{
				return(true);
			}
			BaseAI ai = other.GetBaseAI();
			return(shake && DvergrSheathe.IsFor(other) && ai != null && ai.GetTargetCreature() == null);
		}

		/// <summary>
		/// Notes who the local player aimed a handshake or kiss at, so their agreeing is taken up until AskTime has passed
		/// </summary>
		/// <param name="partner">Who</param>
		/// <param name="kind">Which</param>
		private static void Aim(Character partner, string kind)
		{
			aimedAt = partner.GetZDOID();
			aimedKind = kind;
			aimedUntil = Time.time + AskTime;
		}

		/// <summary>
		/// Asks another player for a handshake or kiss - or agrees, when they asked the local player for the same
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="other">The other player</param>
		/// <param name="kind">Which</param>
		private static void AskOrAgree(Player player, Player other, string kind)
		{
			if (asks.TryGetValue(other.GetZDOID(), out Ask ask) && ask.Kind == kind && Time.time < ask.Until)
			{
				Agree(player, other, kind);
				return;
			}
			Aim(other, kind);
			ZRoutedRpc.instance.InvokeRoutedRPC(other.m_nview.GetZDO().GetOwner(), AskRpc, player.GetZDOID(), kind);
			string name = other.GetPlayerName();
			player.Message(MessageHud.MessageType.Center, ((kind == PlayerPoses.ShakeCommand) ? "You hold out your hand to " + name : "You lean in to kiss " + name));
		}

		/// <summary>
		/// Agrees to a handshake or kiss another player asked the local player for - telling their client, which starts it
		/// once the two stand close enough, and for a kiss, kissing them back the same way
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="other">The player who asked</param>
		/// <param name="kind">Which</param>
		private static void Agree(Player player, Player other, string kind)
		{
			asks.Remove(other.GetZDOID());
			ZRoutedRpc.instance.InvokeRoutedRPC(other.m_nview.GetZDO().GetOwner(), AgreeRpc, player.GetZDOID(), kind);
			if (kind == PlayerPoses.KissCommand)
			{
				BeginLead(player, other, kind);
			}
		}

		/// <summary>
		/// Agrees to the handshake or kiss the player who's looked at asked the local player for, as they press the use
		/// key at them (see PartnerEmotesUsePatch)
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="hovered">What they look at</param>
		/// <returns>True when it was a player who asked them</returns>
		public static bool AgreeWith(Player player, GameObject hovered)
		{
			Player other = ((hovered != null) ? hovered.GetComponentInParent<Player>() : null);
			if (other == null || other == player || !AskedBy(other, out string kind))
			{
				return(false);
			}
			Agree(player, other, kind);
			return(true);
		}

		/// <summary>
		/// Checks whether another player asked the local player for a handshake or kiss they can still agree to
		/// </summary>
		/// <param name="other">The other player</param>
		/// <param name="kind">Set to which, or ""</param>
		/// <returns>True when they did</returns>
		public static bool AskedBy(Player other, out string kind)
		{
			kind = "";
			if (asks.Count == 0 || other == null || other.IsDead() || !asks.TryGetValue(other.GetZDOID(), out Ask ask) || Time.time >= ask.Until)
			{
				return(false);
			}
			kind = ask.Kind;
			return(true);
		}

		/// <summary>
		/// Gets what's shown on another player the local player looks at who asked them for a handshake or kiss - the use
		/// key and what it does
		/// </summary>
		/// <param name="other">The other player</param>
		/// <returns>The line, or "" when they didn't ask</returns>
		public static string HoverLine(Player other)
		{
			if (other == null || other == Player.m_localPlayer || !AskedBy(other, out string kind))
			{
				return("");
			}
			return(Localization.instance.Localize("[<color=yellow><b>$KEY_Use</b></color>] ") + ((kind == PlayerPoses.ShakeCommand) ? "Shake hands" : "Kiss"));
		}

		/// <summary>
		/// Notes a handshake or kiss another player asks the local player for, and tells them
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="fromId">The asking player's ZDO</param>
		/// <param name="kind">Which</param>
		private static void OnAsk(long sender, ZDOID fromId, string kind)
		{
			Player player = Player.m_localPlayer;
			Player from = FindCharacter(fromId) as Player;
			if (!ModSwitch.IsOn || player == null || player.IsDead() || from == null || (kind != PlayerPoses.ShakeCommand && kind != PlayerPoses.KissCommand))
			{
				return;
			}
			asks[fromId] = new Ask { Kind = kind, Until = Time.time + AskTime };
			bool shake = (kind == PlayerPoses.ShakeCommand);
			string asked = from.GetPlayerName() + (shake ? " wants to shake your hand" : " wants to kiss you");
			string how = Localization.instance.Localize("Look at them and press [<color=yellow><b>$KEY_Use</b></color>], or ") + (shake ? "shake hands back" : "kiss them back");
			player.Message(MessageHud.MessageType.Center, asked + "\n" + how);
		}

		/// <summary>
		/// Takes up the other's agreeing to the handshake or kiss the local player aimed at them, while it's still in time,
		/// so the local player starts it once the two stand close enough
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="partnerId">The ZDO of who agreed</param>
		/// <param name="kind">Which</param>
		private static void OnAgree(long sender, ZDOID partnerId, string kind)
		{
			Player player = Player.m_localPlayer;
			Character partner = FindCharacter(partnerId);
			if (!ModSwitch.IsOn || player == null || player.IsDead() || partner == null || partner.IsDead())
			{
				return;
			}
			if (partnerId != aimedAt || kind != aimedKind || Time.time >= aimedUntil)
			{
				return;
			}
			aimedAt = ZDOID.None;
			BeginLead(player, partner, kind);
		}

		/// <summary>
		/// Tells a player's client that a viking agrees to the handshake or kiss they aimed at it, for them to start once
		/// the two stand close enough - or for a viking kissing them, to kiss it back
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="player">The player</param>
		/// <param name="kind">Which</param>
		public static void SendAgree(Character viking, Player player, string kind)
		{
			if (ZRoutedRpc.instance == null || viking == null || player == null || player.m_nview == null || !player.m_nview.IsValid())
			{
				return;
			}
			ZRoutedRpc.instance.InvokeRoutedRPC(player.m_nview.GetZDO().GetOwner(), AgreeRpc, viking.GetZDOID(), kind);
		}

		/// <summary>
		/// Has the local player start a handshake or kiss with someone once they stand close enough within LeadTime,
		/// telling them to step up when they're farther off
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="partner">Who with</param>
		/// <param name="kind">Which</param>
		private static void BeginLead(Player player, Character partner, string kind)
		{
			leadKind = kind;
			leadWith = partner;
			leadUntil = Time.time + LeadTime;
			if (!CloseEnough(player, partner, kind))
			{
				player.Message(MessageHud.MessageType.Center, "Step up to " + NameOf(partner) + ((kind == PlayerPoses.ShakeCommand) ? " to shake hands" : " to kiss"));
			}
		}

		/// <summary>
		/// Starts the local player's handshake or kiss once they stand close enough to the other, facing them, or gives it
		/// up once LeadTime has passed or either is gone - call it each frame
		/// </summary>
		public static void Update()
		{
			if (leadWith == null)
			{
				return;
			}
			Player player = Player.m_localPlayer;
			if (player == null || player.IsDead() || leadWith.IsDead() || Time.time >= leadUntil)
			{
				leadWith = null;
				return;
			}
			if (!CloseEnough(player, leadWith, leadKind))
			{
				return;
			}
			Character partner = leadWith;
			leadWith = null;
			if (leadKind == PlayerPoses.KissCommand)
			{
				PlayerPoses.StartKiss(player, partner);
				return;
			}
			if (!player.InAttack())
			{
				player.HideHandItems();
			}
			player.StopEmote();
			PlayerPoses.EndYawnAndStretch(player);
			HandshakePose.Shake(player, partner);
		}

		/// <summary>
		/// Checks whether a player stands close enough to someone, facing them, to start a handshake - as far apart as
		/// their bodies have them stand (see HandshakePose.Apart) and ShakeSlack more - or a kiss, within KissReach
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="partner">Who with</param>
		/// <param name="kind">Which</param>
		/// <returns>True when they do</returns>
		private static bool CloseEnough(Player player, Character partner, string kind)
		{
			Vector3 between = partner.transform.position - player.transform.position;
			between.y = 0f;
			float reach = ((kind == PlayerPoses.ShakeCommand) ? HandshakePose.Apart(player, partner) + ShakeSlack : KissReach);
			return(Reaches(between.magnitude, reach, Vector3.Angle(Flat(player.transform.forward), between), LeadFace));
		}

		/// <summary>
		/// Works out whether someone stands close enough, and turned toward the other, to start a handshake or kiss
		/// </summary>
		/// <param name="distance">How far apart the two stand, level, in meters</param>
		/// <param name="reach">How near they have to be, in meters</param>
		/// <param name="angle">How many degrees they're turned from the other</param>
		/// <param name="most">The most degrees they can be turned</param>
		/// <returns>True when they are</returns>
		internal static bool Reaches(float distance, float reach, float angle, float most)
		{
			return(distance <= reach && (distance < 0.01f || angle <= most));
		}

		/// <summary>
		/// Lays a direction flat on the ground
		/// </summary>
		/// <param name="direction">The direction</param>
		/// <returns>It with no height</returns>
		private static Vector3 Flat(Vector3 direction)
		{
			direction.y = 0f;
			return(direction);
		}

		/// <summary>
		/// Gets the name a player sees for someone - a player's name, or a viking's or Dvergr's
		/// </summary>
		/// <param name="who">Who</param>
		/// <returns>The name</returns>
		private static string NameOf(Character who)
		{
			return((who is Player player) ? player.GetPlayerName() : who.GetHoverName());
		}

		/// <summary>
		/// Finds a loaded character by its ZDO
		/// </summary>
		/// <param name="id">Its ZDO</param>
		/// <returns>The character, or null</returns>
		private static Character FindCharacter(ZDOID id)
		{
			GameObject found = ((id != ZDOID.None && ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(id) : null);
			return((found != null) ? found.GetComponent<Character>() : null);
		}

		/// <summary>
		/// Works out how long one whose hand a player shakes holds still facing them - long enough for the player to step
		/// up and for the handshake, and HoldSlack more
		/// </summary>
		/// <param name="partner">Whose hand they shake</param>
		/// <param name="player">The player</param>
		/// <returns>How long, in seconds</returns>
		public static float HoldTime(Character partner, Player player)
		{
			return(LeadTime + HandshakePose.Lasts(player, partner) + HoldSlack);
		}

		/// <summary>
		/// Has one of the game's Dvergr hold still facing a player for their handshake (see HoldTime), on the client that
		/// runs it
		/// </summary>
		/// <param name="dvergr">The Dvergr</param>
		/// <param name="player">The player</param>
		private static void SendHold(Character dvergr, Player player)
		{
			float seconds = HoldTime(dvergr, player);
			if (dvergr.m_nview.IsOwner())
			{
				holds[dvergr] = new Hold { Player = player.GetZDOID(), Until = Time.time + seconds };
				return;
			}
			ZRoutedRpc.instance.InvokeRoutedRPC(dvergr.m_nview.GetZDO().GetOwner(), HoldRpc, dvergr.GetZDOID(), player.GetZDOID(), seconds);
		}

		/// <summary>
		/// Has a Dvergr this client runs hold still facing a player
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="dvergrId">The Dvergr's ZDO</param>
		/// <param name="playerId">The player's ZDO</param>
		/// <param name="seconds">How long</param>
		private static void OnHold(long sender, ZDOID dvergrId, ZDOID playerId, float seconds)
		{
			Character dvergr = FindCharacter(dvergrId);
			if (!ModSwitch.IsOn || dvergr == null || dvergr.m_nview == null || !dvergr.m_nview.IsOwner())
			{
				return;
			}
			holds[dvergr] = new Hold { Player = playerId, Until = Time.time + seconds };
		}

		/// <summary>
		/// Keeps one of the game's Dvergr holding still for a player's handshake facing them, in place of its AI's update,
		/// on the client that runs it - letting go once its time is up, it has an enemy or was just hurt, or the player is
		/// gone or HoldReach off. One of a Dvergr envoy holds still through its own life (see EnvoyLife.HoldForShake), so
		/// its AI runs on
		/// </summary>
		/// <param name="ai">Its AI</param>
		/// <returns>True when it holds still, so the AI's update is skipped</returns>
		internal static bool Drive(BaseAI ai)
		{
			if (holds.Count == 0 || ai == null || !holds.TryGetValue(ai.m_character, out Hold hold))
			{
				return(false);
			}
			Character dvergr = ai.m_character;
			Character player = FindCharacter(hold.Player);
			bool over = (player == null || player.IsDead() || dvergr.IsDead() || Time.time >= hold.Until || ai.m_nview == null || !ai.m_nview.IsOwner());
			if (over || ai.GetTargetCreature() != null || ai.m_timeSinceHurt < 1f || Utils.DistanceXZ(player.transform.position, dvergr.transform.position) > HoldReach)
			{
				holds.Remove(dvergr);
				return(false);
			}
			EnvoyLife envoy = EnvoyLife.Of(dvergr);
			if (envoy != null)
			{
				envoy.HoldForShake(player);
				return(false);
			}
			ai.StopMoving();
			ai.LookAt(player.GetEyePoint());
			return(true);
		}
	}
}
