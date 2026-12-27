using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Lets a player's Staff of Protection shield the PC and NPC Vikings, a Dvergr envoy and a traveler's valkyrie that
	/// aren't their enemies while their hits can't anger them, the same as it shields other players, and has the
	/// Vikings comment on it. The game's area spells take any creature that can be angered as an enemy of the player
	/// who cast them, so a spell for allies passes the Vikings, the Dvergr and the valkyries by (see VikingProtectionPatch), and the
	/// hit it shields them with is turned away while the player's PvP is off (see VikingPvpPatch and TravelerPVPPatch)
	/// </summary>
	internal static class VikingProtection
	{
		/// <summary>
		/// Checks whether a hit only shields what it lands on - a player's, doing no damage and pushing nothing, and
		/// carrying a shield, like the Staff of Protection's
		/// </summary>
		/// <param name="hit">The hit</param>
		/// <returns>True when it does</returns>
		public static bool IsShield(HitData hit)
		{
			if (hit == null || hit.m_statusEffectHash == 0 || hit.GetTotalDamage() > 0f || hit.m_pushForce > 0f || ObjectDB.instance == null)
			{
				return(false);
			}
			if (!(hit.GetAttacker() is Player))
			{
				return(false);
			}
			return(ObjectDB.instance.GetStatusEffect(hit.m_statusEffectHash) is SE_Shield);
		}

		/// <summary>
		/// How long after a Viking on this client comments on a player's shield another stays quiet about one from the
		/// same player, in seconds, so a spell that shields several at once draws one comment
		/// </summary>
		private const float CommentGap = 3f;

		/// <summary>
		/// When a Viking on this client last commented on a shield from each player, by the player's ZDOID, in Time.time
		/// seconds
		/// </summary>
		private static readonly Dictionary<ZDOID, float> commentedAt = new Dictionary<ZDOID, float>();

		/// <summary>
		/// Checks whether a player's spell for allies takes in a creature the game passes by - a PC or NPC Viking, one of
		/// a Dvergr envoy (see Envoy) or a traveler's valkyrie (see TravelerPets.NeedsPVP), that the player's hits can't
		/// anger, their PvP being off (see VikingPvpPatch and TravelerPVPPatch), and that isn't their enemy, angry at
		/// them or, for the valkyrie, with her traveler angry at them. A creature the player's hits can anger, with their
		/// PvP on or a village's Dvergr Vikings, which PvP doesn't spare, is left to the game, which passes it by
		/// </summary>
		/// <param name="caster">The player who cast it</param>
		/// <param name="target">The creature</param>
		/// <returns>True when it does</returns>
		public static bool TakesIn(Player caster, Character target)
		{
			if (caster == null || target == null || target.IsDead() || caster.IsPVPEnabled())
			{
				return(false);
			}
			if (!VikingCore.IsPlayerLikeViking(target) && !Envoy.Is(target) && !TravelerPets.NeedsPVP(target))
			{
				return(false);
			}
			return(!BaseAI.IsEnemy(caster, target));
		}

		/// <summary>
		/// Has a Viking, or one of a Dvergr envoy, just shielded by a player comment on it (see ShieldSpeech) - unless
		/// another on this client has just commented on a shield from the same player, so one cast draws one comment.
		/// A Viking, Dvergr Viking or the envoy's Ambassador thanks the player by name, and the envoy's other Dvergr with
		/// lines of their own, naming no one
		/// </summary>
		/// <param name="target">The creature shielded, owned by this client</param>
		/// <param name="caster">The player who shielded it</param>
		public static void Comment(Character target, Player caster)
		{
			if (target == null || caster == null || !VikingCore.IsLivingViking(target))
			{
				return;
			}
			EnvoyLife envoy = (VillageDvergrSpeech.Is(target) ? target.GetComponent<EnvoyLife>() : null);
			// A PC or NPC Dvergr of no envoy has no words for it, so a viking the same cast shields comments
			if (envoy == null && VillageDvergrSpeech.Is(target))
			{
				return;
			}
			ZDOID id = caster.GetZDOID();
			if (commentedAt.TryGetValue(id, out float at) && Time.time - at < CommentGap)
			{
				return;
			}
			bool dvergr = (envoy != null && !envoy.IsAmbassador());
			string[] lines = (dvergr ? ShieldSpeech.DvergrThanks : ShieldSpeech.Thanks);
			string line = LineMemory.ChooseFor(target, ((envoy != null) ? envoy.Own(lines) : lines));
			if (line == null)
			{
				return;
			}
			commentedAt[id] = Time.time;
			VillageDvergrSpeech.SayLine(target, line.Replace("{0}", caster.GetPlayerName()), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
		}
	}
}
