using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How a tamed valkyrie answers a player's emotes (see PlayerEmotes) - a word to a wave, flying over to land by a
	/// player who waves her over, and going after an enemy a player points out, the way she answers a call for help
	/// (see ValkyrieHelp) - on the client that owns her
	/// </summary>
	internal partial class ValkyrieTalk
	{
		/// <summary>
		/// The least time between her answers to the same emote, how long she tries to get to a player who waved her
		/// over, in seconds, and how near them she lands, in meters
		/// </summary>
		private const float EmoteGap = 10f;
		private const float ComeTime = 20f;
		private const float ComeReach = 4f;

		/// <summary>
		/// When she last answered each emote, in Time.time seconds
		/// </summary>
		private readonly Dictionary<string, float> emoteAnsweredAt = new Dictionary<string, float>();

		/// <summary>
		/// The player who waved her over, and until when she flies to them, in Time.time seconds
		/// </summary>
		private Player comeTo;
		private float comeUntil;

		/// <summary>
		/// Answers a player's emote, on the client that owns her, once she's tamed (see ReactToEmote)
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="playerId">The player's ZDO</param>
		/// <param name="emote">The emote</param>
		/// <param name="data">Its EmoteContext</param>
		private void RPC_Emote(long sender, ZDOID playerId, string emote, ZPackage data)
		{
			if (!nview.IsOwner() || character == null || !character.IsTamed())
			{
				return;
			}
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(playerId) : null);
			Player player = ((found != null) ? found.GetComponent<Player>() : null);
			if (!CanTalk(player) || player.IsDead() || !EmoteRules.Ready(emoteAnsweredAt, emote, Time.time, EmoteGap))
			{
				return;
			}
			ReactToEmote(player, emote, EmoteContext.Read(data));
		}

		/// <summary>
		/// Answers a wave with a word, flies over to a player waving her over when she's free to (see ValkyrieFlight.Free),
		/// and goes after an enemy a player points out when she's free and has nothing to fight already
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="emote">The emote</param>
		/// <param name="context">What the player's client knew about it</param>
		private void ReactToEmote(Player player, string emote, EmoteContext context)
		{
			ValkyrieFlight flight = GetComponent<ValkyrieFlight>();
			switch (emote)
			{
				case "wave":
					SayEmote(ValkyrieLines.WaveLines);
					return;
				case "comehere":
					if (flight != null && flight.Free())
					{
						comeTo = player;
						comeUntil = Time.time + ComeTime;
						SayEmote(ValkyrieLines.ComeLines);
					}
					return;
				case "point":
					MonsterAI ai = character.GetBaseAI() as MonsterAI;
					GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(context.Target) : null);
					Character enemy = ((found != null) ? found.GetComponent<Character>() : null);
					if (flight == null || !flight.Free() || ai == null || ai.m_targetCreature != null || enemy == null || enemy.IsDead() || !BaseAI.IsEnemy(character, enemy))
					{
						return;
					}
					// The game's own taking up of an attacker, as ValkyrieHelp does
					ai.SetAlerted(true);
					ai.SetTarget(enemy);
					ai.m_timeSinceSensedTargetCreature = 0f;
					SayEmote(ValkyrieLines.PointLines);
					return;
			}
		}

		/// <summary>
		/// Says one of her lines for an emote
		/// </summary>
		/// <param name="lines">The lines</param>
		private void SayEmote(string[] lines)
		{
			VikingSpeech.Say(character, ValkyrieLines.Emote(lines, Random.value), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
		}

		/// <summary>
		/// Flies her to a player who waved her over, landing beside them, on the client that owns her - giving up after
		/// ComeTime, once someone rides her, or once she's there
		/// </summary>
		private void Update()
		{
			if (comeTo == null || nview == null || !nview.IsValid() || !nview.IsOwner())
			{
				return;
			}
			ValkyrieFlight flight = GetComponent<ValkyrieFlight>();
			bool there = (Utils.DistanceXZ(comeTo.transform.position, transform.position) <= ComeReach && (flight == null || !flight.IsFlying()));
			if (Time.time >= comeUntil || comeTo.IsDead() || flight == null || flight.Ridden() || there)
			{
				comeTo = null;
				return;
			}
			Vector3 beside = comeTo.transform.position - comeTo.transform.forward * 2f + comeTo.transform.right * 2f;
			flight.Pilot(beside, true);
		}
	}
}
