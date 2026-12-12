using System.Collections.Generic;
using Kriona.Talk;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How a dvergr viking answers a player's emotes (see PlayerEmotes) - in words of its own (see EmoteSpeech.Dvergr),
	/// some of them the Ashlands' for one hired there (see EmoteSpeech.DvergrLines), staying at its post, and going after
	/// an enemy they point out or cower from
	/// </summary>
	internal partial class DvergrLife
	{
		/// <summary>
		/// The least time between the viking's answers to the same emote, in seconds, how long it faces the player
		/// answering one, and how long after a player points at it past another viking it says hello
		/// </summary>
		private const float EmoteGap = 30f;
		private const float EmoteFaceTime = 4f;
		private const float IntroducedDelay = 1.5f;

		/// <summary>
		/// When the viking last answered each emote, in Time.time seconds
		/// </summary>
		private readonly Dictionary<string, float> emoteAnsweredAt = new Dictionary<string, float>();

		/// <summary>
		/// Answers a player's emote, on the viking's owner (see ReactToEmote)
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="playerId">The player's ZDO</param>
		/// <param name="emote">The emote</param>
		/// <param name="data">Its EmoteContext</param>
		private void RPC_Emote(long sender, ZDOID playerId, string emote, ZPackage data)
		{
			if (!nview.IsOwner())
			{
				return;
			}
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(playerId) : null);
			Player player = ((found != null) ? found.GetComponent<Player>() : null);
			if (!CanTalkTo(player) || player.IsDead())
			{
				return;
			}
			// What it says is picked for it, so it doesn't say the same as last time (see LineMemory)
			Character before = VikingSpeech.Speaker;
			VikingSpeech.Speaker = body;
			try
			{
				ReactToEmote(player, emote, EmoteContext.Read(data));
			}
			finally
			{
				VikingSpeech.Speaker = before;
			}
		}

		/// <summary>
		/// Answers a player's emote - going after an enemy they point out or cower from when it has no fight already,
		/// saying hello once another viking has named it for them, and otherwise, out of a fight and the water, a word of
		/// its own, with the same emote back for some (see EmoteSpeech.Mirrored), or greeting a player it doesn't know
		/// yet, or hasn't seen for GreetAwayTime, who waves. It holds still facing a player holding out their hand for them
		/// to shake it (see PartnerEmotes), and never kisses one
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="emote">The emote</param>
		/// <param name="context">What the player's client knew about it</param>
		private void ReactToEmote(Player player, string emote, EmoteContext context)
		{
			if (context.Role == EmoteRole.Crowd)
			{
				if (emote == "cower" || emote == "point")
				{
					HelpPlayer(context.Target);
				}
				return;
			}
			if (ai.GetTargetCreature() != null || body.IsSwimming() || !EmoteAim.Ready(emoteAnsweredAt, emote + context.Role, Time.time, EmoteGap))
			{
				return;
			}
			long id = player.GetPlayerID();
			bool known = VikingSpeech.Knows(body, id);
			string name = player.GetPlayerName();
			if (context.Role == EmoteRole.Pointed)
			{
				StartCoroutine(SayHelloLater(player));
				return;
			}
			if (emote == "wave")
			{
				ZDOID playerZdo = player.GetZDOID();
				bool away = (!playerLastNear.TryGetValue(playerZdo, out float last) || Time.time - last > GreetAwayTime);
				playerLastNear[playerZdo] = Time.time;
				if (!known || away)
				{
					Greet(player, GreetFaceTime, false);
					return;
				}
			}
			EmoteSpeech.Lines lines = null;
			string other = "";
			if (emote == "point")
			{
				GameObject found = ((context.Target != ZDOID.None && ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(context.Target) : null);
				Character pointed = ((found != null) ? found.GetComponent<Character>() : null);
				if (context.Target == nview.GetZDO().m_uid)
				{
					lines = EmoteSpeech.Dvergr["pointme"];
				}
				else if (pointed != null)
				{
					other = VikingNames.Get(pointed);
					lines = ((other.Length == 0) ? EmoteSpeech.PointIntroduceNameless : (VikingSpeech.Knows(pointed, id) ? EmoteSpeech.PointIntroduceKnown : EmoteSpeech.PointIntroduce));
				}
			}
			if (lines == null && !EmoteSpeech.DvergrLines(emote, OfAshlands(), out lines))
			{
				return;
			}
			// It holds its hand out at its post for a player's handshake, which the player starts as they step up
			if (emote == PlayerPoses.ShakeCommand)
			{
				Face(player, PartnerEmotes.HoldTime(body, player));
				PartnerEmotes.SendAgree(body, player, emote);
			}
			else
			{
				Face(player, EmoteFaceTime);
			}
			if (EmoteSpeech.Mirrored.Contains(emote))
			{
				VikingPoses.Emote(body, emote);
			}
			string line = EmoteSpeech.Pick(lines, known, name, other);
			if (line.Length > 0)
			{
				VikingSpeech.Say(body, line, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
			}
		}

		/// <summary>
		/// Says hello to a player a moment after another viking named it for them - greeting one it doesn't know yet, so
		/// it gets to know them, or waving to one it does
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The wait</returns>
		private IEnumerator<WaitForSeconds> SayHelloLater(Player player)
		{
			yield return new WaitForSeconds(IntroducedDelay);
			if (player == null || player.IsDead() || nview == null || !nview.IsValid() || !nview.IsOwner() || ai.GetTargetCreature() != null)
			{
				yield break;
			}
			playerLastNear[player.GetZDOID()] = Time.time;
			Character before = VikingSpeech.Speaker;
			VikingSpeech.Speaker = body;
			try
			{
				if (!VikingSpeech.Knows(body, player.GetPlayerID()))
				{
					Greet(player, GreetFaceTime, false);
				}
				else
				{
					Face(player, EmoteFaceTime);
					VikingPoses.Wave(body);
					VikingSpeech.Say(body, EmoteSpeech.Pick(EmoteSpeech.Dvergr["wave"], true, player.GetPlayerName()), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
				}
			}
			finally
			{
				VikingSpeech.Speaker = before;
			}
		}

		/// <summary>
		/// Goes after an enemy a player pointed out or cowered from, when it has no fight already, the way the game takes
		/// up an attacker
		/// </summary>
		/// <param name="enemyId">The enemy's ZDO</param>
		private void HelpPlayer(ZDOID enemyId)
		{
			if (ai == null || ai.GetTargetCreature() != null)
			{
				return;
			}
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(enemyId) : null);
			Character enemy = ((found != null) ? found.GetComponent<Character>() : null);
			if (enemy == null || enemy.IsDead() || !BaseAI.IsEnemy(body, enemy))
			{
				return;
			}
			ai.SetAlerted(true);
			ai.SetTarget(enemy);
			ai.m_timeSinceSensedTargetCreature = 0f;
		}
	}
}
