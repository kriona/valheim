using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Shares a player's forsaken power with the PC, NPC and dvergr vikings near them, the way the game shares it with
	/// the players near them - every one that isn't hostile to the player gets the power's effect too - and has one or
	/// two of the vikings awake thank the player for it
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.ActivateGuardianPower))]
	public static class VikingSharedPowerPatch
	{
		/// <summary>
		/// How far from the player the power reaches, the same as the game's reach to other players
		/// </summary>
		private const float PowerReach = 10f;

		/// <summary>
		/// Notes whether the power is about to be used - it's ready and the player has one - and announces it before the
		/// game gives it to the players near them, so those it reaches see who activated it (see PowerGivers)
		/// </summary>
		/// <param name="__instance">The player</param>
		/// <param name="__state">Whether it's used</param>
		private static void Prefix(Player __instance, out bool __state)
		{
			__state = (__instance.m_guardianPowerCooldown <= 0f && __instance.m_guardianSE != null);
			if (__state && ServerCheck.Active)
			{
				PowerGivers.Announce(__instance, __instance.m_guardianSE.NameHash());
			}
		}

		/// <summary>
		/// Gives the power's effect to the PC, NPC and dvergr vikings within PowerReach that aren't angry at the player
		/// once it's used, on the client that owns each, and has one or two of them thank the player (see Thank). PC and NPC
		/// Dvergr take no powers
		/// </summary>
		/// <param name="__instance">The player</param>
		/// <param name="__state">Whether it was used</param>
		private static void Postfix(Player __instance, bool __state)
		{
			if (!__state || !ServerCheck.Active)
			{
				return;
			}
			int effect = __instance.m_guardianSE.NameHash();
			List<Character> given = new List<Character>();
			foreach (Character character in Character.GetAllCharacters())
			{
				// The living vikings are of the dvergr's faction, which is hostile to the player while it's angry
				if (VikingCore.IsLivingViking(character) && !VikingCore.IsVillageDvergr(character) && !character.IsDead() && !BaseAI.IsEnemy(character, __instance) && Vector3.Distance(character.transform.position, __instance.transform.position) <= PowerReach)
				{
					character.GetSEMan().AddStatusEffect(effect, true, 0, 0f, -1);
					given.Add(character);
				}
			}
			Thank(__instance, given);
		}

		/// <summary>
		/// Has one of the vikings given a player's power thank them for it, or one or two when there are more, picked at
		/// random among those awake - each with a line of its own, from its kind's lines, by the player's name once it
		/// knows them
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="given">The vikings given the power</param>
		private static void Thank(Player player, List<Character> given)
		{
			List<Character> awake = given.FindAll((Character viking) => !VikingSpeech.Asleep(viking));
			if (awake.Count == 0)
			{
				return;
			}
			int count = ((awake.Count >= 2) ? UnityEngine.Random.Range(1, 3) : 1);
			List<Character> speakers = new List<Character>();
			while (speakers.Count < count)
			{
				int picked = UnityEngine.Random.Range(0, awake.Count);
				speakers.Add(awake[picked]);
				awake.RemoveAt(picked);
			}
			string power = Localization.instance.Localize(player.m_guardianSE.m_name);
			List<Character> pcVikings = speakers.FindAll((Character viking) => !VikingCore.IsDvergrViking(viking));
			List<Character> hired = speakers.FindAll((Character viking) => VikingCore.IsDvergrViking(viking));
			SayThanks(pcVikings, VikingSpeech.PowerShared(power, Names(player, pcVikings)));
			SayThanks(hired, DvergrSpeech.PowerShared(power, Names(player, hired)));
		}

		/// <summary>
		/// Lists the name each viking knows a player by - their name once it knows them, or "" while it doesn't
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="vikings">The vikings</param>
		/// <returns>The names, one for each viking</returns>
		private static List<string> Names(Player player, List<Character> vikings)
		{
			return(vikings.ConvertAll((Character viking) => (VikingSpeech.Knows(viking, player.GetPlayerID()) ? player.GetPlayerName() : "")));
		}

		/// <summary>
		/// Has each viking say its line of thanks
		/// </summary>
		/// <param name="speakers">The vikings</param>
		/// <param name="lines">Their lines, one for each, in the same order</param>
		private static void SayThanks(List<Character> speakers, List<string> lines)
		{
			for (int i = 0; i < lines.Count && i < speakers.Count; i++)
			{
				VikingSpeech.Say(speakers[i], lines[i], VikingSpeech.TalkTime, VikingSpeech.TalkCull);
			}
		}
	}

	/// <summary>
	/// Keeps a player with PvP off from hurting a PC viking, or one of a Dvergr envoy (see Envoy), that isn't hostile to
	/// them - by a weapon, an arrow or an area attack - so it isn't angered by accident, the same as PvP keeps players
	/// from hurting each other
	/// </summary>
	/// <remarks>
	/// The game lets a player with PvP off hit a creature that can be angered, like the dvergr and PC vikings, so
	/// the hit is stopped here, where every hit lands. A viking that's already hostile can be fought back, and a hit
	/// the game marks as ignoring PvP, or one that only shields it (see VikingProtection), still lands
	/// </remarks>
	[HarmonyPatch(typeof(Character), nameof(Character.Damage))]
	public static class VikingPvpPatch
	{
		/// <summary>
		/// Skips a hit on a PC viking or one of a Dvergr envoy from a player with PvP off, unless it's hostile or the hit
		/// only shields it
		/// </summary>
		/// <param name="__instance">The creature hit</param>
		/// <param name="hit">The hit</param>
		/// <returns>False to skip the hit</returns>
		private static bool Prefix(Character __instance, HitData hit)
		{
			if (hit == null || hit.m_ignorePVP || __instance == null || (!VikingCore.IsPlayerLikeViking(__instance) && !Envoy.Is(__instance)) || VikingProtection.IsShield(hit))
			{
				return(true);
			}
			Player player = hit.GetAttacker() as Player;
			if (player == null || player.IsPVPEnabled())
			{
				return(true);
			}
			BaseAI ai = __instance.GetBaseAI();
			if (ai != null && ai.IsAggravated())
			{
				return(true);
			}
			VikingPvpTip.Show(player);
			return(false);
		}
	}

	/// <summary>
	/// Spares a PC viking, or one of a Dvergr envoy, from the console's kill commands, and the debug mode's kill key (K)
	/// that runs them, unless it's angry at players or the local player has PvP on, and a village's training dummy unless the local player has
	/// PvP on (see VillageTraining), counting the vikings and dummies spared for VikingKillReportPatch
	/// </summary>
	/// <remarks>
	/// The commands all ask the same check, a function local to the one that sets the console's commands up, which is
	/// found by its name
	/// </remarks>
	[HarmonyPatch]
	public static class VikingKillAllPatch
	{
		/// <summary>
		/// How many PC vikings and village training dummies the command being run has spared
		/// </summary>
		public static int Spared;
		public static int SparedDummies;

		/// <summary>
		/// Skips the patch when the game has no such check, so the other patches still go in
		/// </summary>
		/// <returns>True when it has</returns>
		private static bool Prepare()
		{
			return(TargetMethod() != null);
		}

		/// <summary>
		/// Finds the kill commands' check
		/// </summary>
		/// <returns>The check, or null when the game has none</returns>
		private static System.Reflection.MethodBase TargetMethod()
		{
			foreach (System.Reflection.MethodInfo method in AccessTools.GetDeclaredMethods(typeof(Terminal)))
			{
				if (method.Name.Contains("ShouldKillAll"))
				{
					return(method);
				}
			}
			return(null);
		}

		/// <summary>
		/// Turns the commands down for a PC viking or training dummy they spare (see Spares)
		/// </summary>
		/// <param name="__0">The creature the commands would kill</param>
		/// <param name="__result">Whether they kill it</param>
		private static void Postfix(Character __0, ref bool __result)
		{
			if (__result && Spares(__0))
			{
				__result = false;
				NoteSpared(__0);
			}
		}

		/// <summary>
		/// Checks whether a kill command the local player runs spares a creature (see the other Spares)
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>True when it spares it</returns>
		public static bool Spares(Character character)
		{
			Player player = Player.m_localPlayer;
			return(Spares(character, (player != null && player.IsPVPEnabled())));
		}

		/// <summary>
		/// Checks whether a kill command spares a creature, while the PvP of the player running it is off - a PC viking or
		/// one of a Dvergr envoy that isn't angry at players, or a village's training dummy
		/// </summary>
		/// <param name="character">The creature</param>
		/// <param name="pvp">Whether the player running the command has PvP on</param>
		/// <returns>True when it spares it</returns>
		public static bool Spares(Character character, bool pvp)
		{
			if (character == null || pvp)
			{
				return(false);
			}
			if (VillageTraining.IsDummy(character))
			{
				return(true);
			}
			if (!VikingCore.IsPlayerLikeViking(character) && !Envoy.Is(character))
			{
				return(false);
			}
			BaseAI ai = character.GetBaseAI();
			return(ai == null || !ai.IsAggravated());
		}

		/// <summary>
		/// Counts a creature a kill command spared, as a training dummy or a viking, for VikingKillReportPatch
		/// </summary>
		/// <param name="character">The creature</param>
		public static void NoteSpared(Character character)
		{
			if (VillageTraining.IsDummy(character))
			{
				SparedDummies++;
			}
			else
			{
				Spared++;
			}
		}
	}

	/// <summary>
	/// Spares a PC viking or village training dummy from the deadly hit a kill command deals, for kill commands other
	/// mods put in place of the game's that don't ask its check (see VikingKillAllPatch) - a hit from no one, of at
	/// least KillDamage, while a command with "kill" in it runs (see VikingKillReportPatch)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.Damage))]
	public static class VikingKillHitPatch
	{
		/// <summary>
		/// The least damage a hit from a kill command deals - the commands deal 1E+10
		/// </summary>
		internal const float KillDamage = 1E+9f;

		/// <summary>
		/// Skips the hit for a PC viking or training dummy the command spares
		/// </summary>
		/// <param name="__instance">The creature hit</param>
		/// <param name="hit">The hit</param>
		/// <returns>False to skip the hit</returns>
		private static bool Prefix(Character __instance, HitData hit)
		{
			if (!VikingKillReportPatch.Killing || hit == null || hit.m_damage.m_damage < KillDamage || hit.GetAttacker() != null || !VikingKillAllPatch.Spares(__instance))
			{
				return(true);
			}
			VikingKillAllPatch.NoteSpared(__instance);
			return(false);
		}
	}

	/// <summary>
	/// Spares a PC viking or village training dummy from the deadly hit of a kill command another player ran, on the
	/// machine that owns it, unless that player has PvP on - so the vikings are spared even when the other player's
	/// copy of the mod didn't spare them (see VikingKillAllPatch)
	/// </summary>
	/// <remarks>
	/// Only a kill command's hit is that strong and comes from no one. The player is found by the peer that sent the hit
	/// - their character's ZDO is made by their own session, and a server also knows each peer's character - and one
	/// who can't be found is taken to have PvP off
	/// </remarks>
	[HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
	public static class VikingRemoteKillPatch
	{
		/// <summary>
		/// Skips another player's kill hit on a PC viking or training dummy their command spares
		/// </summary>
		/// <param name="__instance">The creature hit</param>
		/// <param name="sender">The peer that sent the hit</param>
		/// <param name="hit">The hit</param>
		/// <returns>False to skip the hit</returns>
		[HarmonyPriority(Priority.First)]
		private static bool Prefix(Character __instance, long sender, HitData hit)
		{
			if (hit == null || hit.m_damage.m_damage < VikingKillHitPatch.KillDamage || hit.GetAttacker() != null || sender == ZNet.GetUID() || __instance.m_nview == null || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner() || __instance.IsDead())
			{
				return(true);
			}
			bool pvp = SenderPvP(sender, out string name);
			if (!VikingKillAllPatch.Spares(__instance, pvp))
			{
				return(true);
			}
			Plugin.Log.LogInfo("Kill: " + TestLog.Name(__instance) + " at " + Coords.Of(__instance.transform.position) + " is spared from a kill command " + name + " ran with PvP off, which their copy of the mod didn't spare it from");
			return(false);
		}

		/// <summary>
		/// Finds whether the player whose peer sent a hit has PvP on
		/// </summary>
		/// <param name="sender">The peer</param>
		/// <param name="name">The player's name, or the peer's ID when they can't be found</param>
		/// <returns>True when they have PvP on, false when it's off or they can't be found</returns>
		private static bool SenderPvP(long sender, out string name)
		{
			foreach (Player each in Player.GetAllPlayers())
			{
				if (each.GetZDOID().UserID == sender)
				{
					name = each.GetPlayerName();
					return(each.IsPVPEnabled());
				}
			}
			ZNetPeer peer = ((ZNet.instance != null) ? ZNet.instance.GetPeer(sender) : null);
			ZDO zdo = ((peer != null && ZDOMan.instance != null) ? ZDOMan.instance.GetZDO(peer.m_characterID) : null);
			if (zdo != null)
			{
				name = peer.m_playerName;
				return(zdo.GetBool(ZDOVars.s_pvp));
			}
			name = "player " + sender;
			return(false);
		}
	}

	/// <summary>
	/// Notes while a console command with "kill" in it runs, and tells the player how many PC vikings it spared once
	/// it has run, having Hugin explain why the first time (see VikingKillAllPatch)
	/// </summary>
	/// <remarks>
	/// A command can run others, like another mod's alias, so the count starts with the first and is told once it ends
	/// </remarks>
	[HarmonyPatch(typeof(Terminal), nameof(Terminal.TryRunCommand))]
	public static class VikingKillReportPatch
	{
		/// <summary>
		/// Whether a command with "kill" in it is running, and how many commands are running, one inside another
		/// </summary>
		public static bool Killing;
		private static int depth;

		/// <summary>
		/// Starts the count for the first command about to run, and notes whether it's a kill command
		/// </summary>
		/// <param name="text">The command</param>
		private static void Prefix(string text)
		{
			if (depth == 0)
			{
				VikingKillAllPatch.Spared = 0;
				VikingKillAllPatch.SparedDummies = 0;
				Killing = false;
			}
			depth++;
			if (text != null && text.IndexOf("kill", System.StringComparison.OrdinalIgnoreCase) >= 0)
			{
				Killing = true;
			}
		}

		/// <summary>
		/// Tells the player about the vikings and training dummies the commands spared once the first one has run, if
		/// they spared any - even when a command failed
		/// </summary>
		private static void Finalizer()
		{
			depth = Mathf.Max(0, depth - 1);
			if (depth > 0)
			{
				return;
			}
			Killing = false;
			int spared = VikingKillAllPatch.Spared;
			int dummies = VikingKillAllPatch.SparedDummies;
			VikingKillAllPatch.Spared = 0;
			VikingKillAllPatch.SparedDummies = 0;
			Player player = Player.m_localPlayer;
			if ((spared == 0 && dummies == 0) || player == null)
			{
				return;
			}
			player.Message(MessageHud.MessageType.TopLeft, SparedMessage(spared, dummies));
			// Hugin's tip tells of the vikings, so it waits for a command that spares one
			if (spared > 0)
			{
				VikingPvpTip.ShowKill(player);
			}
		}

		/// <summary>
		/// Words what the commands spared, like "Spared 3 Vikings and 1 training dummy"
		/// </summary>
		/// <param name="vikings">How many vikings they spared</param>
		/// <param name="dummies">How many training dummies they spared</param>
		/// <returns>The message</returns>
		internal static string SparedMessage(int vikings, int dummies)
		{
			List<string> parts = new List<string>();
			if (vikings > 0)
			{
				parts.Add(vikings + " " + ((vikings == 1) ? "Viking" : "Vikings"));
			}
			if (dummies > 0)
			{
				parts.Add(dummies + " " + ((dummies == 1) ? "training dummy" : "training dummies"));
			}
			return("Spared " + string.Join(" and ", parts));
		}
	}

	/// <summary>
	/// Makes a living viking's jump as much stronger as a player's for its Jump skill (see VikingCore.JumpSkillBonus),
	/// and raises the skill for each jump it makes, since the game only does both for a creature with skills of its own,
	/// like a player
	/// </summary>
	/// <remarks>
	/// The jump's forces are raised for the jump and put back after it, and the skill is raised only when the jump goes
	/// ahead, as ForceJump is called from it (see VikingJumpedPatch)
	/// </remarks>
	[HarmonyPatch(typeof(Character), nameof(Character.Jump))]
	public static class VikingJumpSkillPatch
	{
		/// <summary>
		/// The viking jumping right now, while its jump runs
		/// </summary>
		public static Character Jumping;

		/// <summary>
		/// Raises the viking's jump forces by its Jump skill for this jump
		/// </summary>
		/// <param name="__instance">The creature jumping</param>
		/// <param name="__state">Its jump forces before they're raised, or null when they aren't</param>
		private static void Prefix(Character __instance, out float[] __state)
		{
			__state = null;
			if (!(__instance is LivingVikingBody) || !__instance.TryGetComponent(out VikingCore viking))
			{
				return;
			}
			Jumping = __instance;
			float level = viking.SkillLevel(Skills.SkillType.Jump);
			if (level <= 0f)
			{
				return;
			}
			__state = new[] { __instance.m_jumpForce, __instance.m_jumpForceForward };
			float boost = VikingCore.SkillBoost(level, VikingCore.JumpSkillBonus);
			__instance.m_jumpForce *= boost;
			__instance.m_jumpForceForward *= boost;
		}

		/// <summary>
		/// Puts the viking's jump forces back
		/// </summary>
		/// <param name="__instance">The creature that jumped</param>
		/// <param name="__state">Its jump forces before they were raised, or null when they weren't</param>
		private static void Postfix(Character __instance, float[] __state)
		{
			if (Jumping == __instance)
			{
				Jumping = null;
			}
			if (__state != null)
			{
				__instance.m_jumpForce = __state[0];
				__instance.m_jumpForceForward = __state[1];
			}
		}
	}

	/// <summary>
	/// Raises a living viking's Jump skill when its jump goes ahead (see VikingJumpSkillPatch)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.ForceJump))]
	public static class VikingJumpedPatch
	{
		/// <summary>
		/// Raises the skill of the viking whose jump this is
		/// </summary>
		/// <param name="__instance">The creature thrown into the air</param>
		private static void Prefix(Character __instance)
		{
			if (VikingJumpSkillPatch.Jumping == __instance && __instance.TryGetComponent(out VikingCore viking))
			{
				viking.RaiseSkill(Skills.SkillType.Jump, 1f);
			}
		}
	}

	/// <summary>
	/// Bends a PC viking's move around the creatures and players in its way, before its AI turns it to move
	/// </summary>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.MoveTowards))]
	public static class VikingSteerPatch
	{
		/// <summary>
		/// Steers the move of a PC viking with village life
		/// </summary>
		/// <param name="__instance">The AI moving</param>
		/// <param name="dir">The way it's moving, bent here</param>
		private static void Prefix(BaseAI __instance, ref Vector3 dir)
		{
			if (__instance is MonsterAI && __instance.TryGetComponent(out VillageLife life) && life.enabled)
			{
				dir = life.Steer(dir.normalized);
			}
		}
	}

	/// <summary>
	/// Notes how long each PC viking's normal swing that starts a combo takes to land after it starts, so a viking with
	/// a two-handed weapon can time its swing at a diving deathsquito (see VikingCore.UpdateDiveDefense) - and each
	/// enemy's attack, so vikings can time their rolls (see AttackTimes)
	/// </summary>
	/// <remarks>
	/// The swing timed at a deathsquito is a normal one that starts a combo. Power attacks and the combo's later swings
	/// take their own time to land, so they aren't noted
	/// </remarks>
	[HarmonyPatch(typeof(Attack), nameof(Attack.OnAttackTrigger))]
	public static class VikingSwingTimePatch
	{
		/// <summary>
		/// Hands the time since the swing started to VikingCore, or an enemy's to AttackTimes, as the swing lands
		/// </summary>
		/// <param name="__instance">The attack landing</param>
		private static void Prefix(Attack __instance)
		{
			if (__instance.m_character is LivingVikingBody)
			{
				if (__instance.m_attackType != Attack.AttackType.Projectile && StartsCombo(__instance))
				{
					VikingCore.NoteSwing(__instance.m_weapon, __instance.m_time);
				}
			}
			else if (__instance.m_character != null && !__instance.m_character.IsPlayer())
			{
				AttackTimes.Note(__instance);
			}
		}

		/// <summary>
		/// Checks whether an attack is its weapon's normal swing at the start of a combo, by its animation, since the
		/// attack is a copy of the weapon's
		/// </summary>
		/// <param name="attack">The attack</param>
		/// <returns>True when it is</returns>
		private static bool StartsCombo(Attack attack)
		{
			return(attack.m_weapon != null && attack.m_currentAttackCainLevel == 0 && attack.m_attackAnimation == attack.m_weapon.m_shared.m_attack.m_attackAnimation);
		}
	}

	/// <summary>
	/// Stops a PC viking short of the lava and the boiling sea when a move would take it there from safe ground, and
	/// turns it aside from a ledge it would be hurt falling from, or stops it when every way off is one - a move the
	/// navmesh doesn't steer, as when its AI moves it straight at something or away from a danger (see DangerousGround
	/// and Ledges)
	/// </summary>
	/// <remarks>
	/// It runs after VikingSteerPatch, so it looks at the move as it's bent
	/// </remarks>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.MoveTowards))]
	public static class VikingDangerStepPatch
	{
		/// <summary>
		/// Turns the viking's move aside from a ledge, or stops it in place, still turning it the way it meant to go,
		/// when its step ahead is dangerous - noting the stop for its village life, to be logged if it's freed (see
		/// VillageLife.FreeIfTrapped)
		/// </summary>
		/// <param name="__instance">The AI moving</param>
		/// <param name="dir">The way it's moving, turned here</param>
		/// <returns>False to skip the move</returns>
		[HarmonyPriority(Priority.Low)]
		private static bool Prefix(BaseAI __instance, ref Vector3 dir)
		{
			Character character = __instance.m_character;
			if (!VikingCore.IsPlayerLikeViking(character))
			{
				return(true);
			}
			if (!DangerousGround.StepsIntoDanger(character, dir))
			{
				if (!(character is LivingVikingBody body))
				{
					return(true);
				}
				Vector3 meant = dir;
				bool safe = Ledges.SafeWay(body, meant, out dir);
				if (!safe || dir != meant)
				{
					Ledges.LogAtLadder(__instance, body, meant, dir, !safe);
				}
				if (safe)
				{
					return(true);
				}
			}
			if (__instance.TryGetComponent(out VillageLife life))
			{
				life.NoteStepStopped();
			}
			__instance.LookTowards(dir.normalized);
			__instance.StopMoving();
			return(false);
		}
	}

	/// <summary>
	/// Hurts a living viking that falls, the way the game hurts a player as it touches the ground - which the game
	/// does only for a player (see LivingVikingBody.Land)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.UpdateGroundContact))]
	public static class VikingFallDamagePatch
	{
		/// <summary>
		/// Notes the fall the viking lands from - how far it fell, where it left the ground and how long it was in the
		/// air - before the game sets the height it fell from and the ground it last touched to where it stands
		/// </summary>
		/// <param name="__instance">The character</param>
		/// <param name="__state">The fall, with a height of 0 when there's none</param>
		private static void Prefix(Character __instance, out LivingVikingBody.Fall __state)
		{
			__state = ((__instance is LivingVikingBody body) ? body.Falling() : new LivingVikingBody.Fall());
		}

		/// <summary>
		/// Hurts the viking for the fall, once the game has noted the ground it landed on
		/// </summary>
		/// <param name="__instance">The character</param>
		/// <param name="__state">The fall, with a height of 0 when there's none</param>
		private static void Postfix(Character __instance, LivingVikingBody.Fall __state)
		{
			if (__state.Height > 0f && __instance is LivingVikingBody body)
			{
				body.Land(__state);
			}
		}
	}

	/// <summary>
	/// Keeps a living viking that's immune to frost immune whatever it wears or has on it (see
	/// LivingVikingBody.FrostImmune) - the game lets armor or an effect that resists frost take the place of an immunity
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.GetDamageModifiers))]
	public static class VikingFrostImmunityPatch
	{
		/// <summary>
		/// Makes the viking's frost modifier Immune once its armor and effects are applied
		/// </summary>
		/// <param name="__instance">The character</param>
		/// <param name="__result">Its damage modifiers</param>
		private static void Postfix(Character __instance, ref HitData.DamageModifiers __result)
		{
			if (__instance is LivingVikingBody body && body.FrostImmune())
			{
				__result.m_frost = HitData.DamageModifier.Immune;
			}
		}
	}

	/// <summary>
	/// Decides which hits land as critical hits, doubling the damage - the game's own, a hit on any staggered character
	/// but a player, except that a living viking never takes one, the same as a player. A viking's blow on its own
	/// village's livestock is always one (see VillageLife.IsOwnLivestockHit)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
	public static class CriticalHitPatch
	{
		/// <summary>
		/// Swaps the damage's Character.IsStaggering call for Crits, handing it the hit too, leaving the method as it is
		/// when the call isn't there
		/// </summary>
		/// <param name="instructions">The method's instructions</param>
		/// <returns>The instructions with the call swapped</returns>
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			MethodInfo staggering = AccessTools.Method(typeof(Character), nameof(Character.IsStaggering));
			MethodInfo crits = AccessTools.Method(typeof(CriticalHitPatch), nameof(Crits));
			List<CodeInstruction> result = new List<CodeInstruction>(instructions);
			int found = 0;
			foreach (CodeInstruction instruction in result)
			{
				if (staggering != null && instruction.Calls(staggering))
				{
					found++;
				}
			}
			if (found != 1)
			{
				Plugin.Log.LogWarning("Expected one Character.IsStaggering call in Character.RPC_Damage but found " + found + " - PC vikings will take critical hits while staggered, and hits on livestock won't always be critical");
				return(result);
			}
			for (int i = 0; i < result.Count; i++)
			{
				if (!result[i].Calls(staggering))
				{
					continue;
				}
				// The character is on the stack already, and RPC_Damage(long sender, HitData hit) has the hit as its
				// second argument after the instance. A branch to the call lands on the hit's load instead
				CodeInstruction hit = new CodeInstruction(OpCodes.Ldarg_2);
				result[i].MoveLabelsTo(hit);
				result[i].opcode = OpCodes.Call;
				result[i].operand = crits;
				result.Insert(i, hit);
				break;
			}
			return(result);
		}

		/// <summary>
		/// Checks whether a hit on a character is a critical hit - for its staggering, but never on a living viking other
		/// than a PC or NPC Dvergr, or a viking's blow on its own village's livestock
		/// </summary>
		/// <param name="character">The character hit</param>
		/// <param name="hit">The hit</param>
		/// <returns>True when it's a critical hit</returns>
		public static bool Crits(Character character, HitData hit)
		{
			return((character.IsStaggering() && !(character is LivingVikingBody body && !body.IsVillageDvergr())) || VillageLife.IsOwnLivestockHit(character, hit));
		}
	}

	/// <summary>
	/// Keeps a monster from getting its sneak attack bonus on a PC or dvergr viking, the same as on a player - the
	/// game multiplies a hit by the weapon's backstab bonus, often 4, on any creature with an AI that isn't alerted, and
	/// a player has no AI
	/// </summary>
	/// <remarks>
	/// The bonus comes before armor, which takes a flat amount off a hit over twice the armor rather than shrinking it
	/// by its square, so on a viking in iron armor a sneak attack would land about ten times as hard
	/// </remarks>
	[HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
	public static class VikingBackstabPatch
	{
		/// <summary>
		/// Takes the backstab bonus off a hit on a living viking, leaving it on one on a PC or NPC Dvergr
		/// </summary>
		/// <param name="__instance">The creature hit</param>
		/// <param name="hit">The hit</param>
		private static void Prefix(Character __instance, HitData hit)
		{
			if (hit != null && VikingCore.IsLivingViking(__instance) && !VikingCore.IsVillageDvergr(__instance))
			{
				hit.m_backstabBonus = 1f;
			}
		}
	}

	/// <summary>
	/// Has the damage a PC or dvergr viking takes land as it does on a player, rather than scaled the way the
	/// game scales the damage a creature takes - by the players nearby, as their enemies' health grows with them, and
	/// by the world's player damage setting
	/// </summary>
	/// <remarks>
	/// Here the game scales a player's damage only by their own damage taken key, which a viking doesn't have, so the
	/// viking's is left as it is - the world's enemy damage setting has already scaled the hit as it was dealt, the
	/// same as a player's. The swap is made in place of the two factors rather than in place of the IsPlayer check,
	/// which would also count the viking's hits in the local player's stats
	/// </remarks>
	[HarmonyPatch(typeof(Character), nameof(Character.ApplyDamage))]
	public static class VikingDamageTakenPatch
	{
		/// <summary>
		/// Swaps the call to Game.GetDifficultyDamageScaleEnemy for EnemyScale and the read of Game.m_playerDamageRate for
		/// PlayerDamageRate, leaving the method as it is unless each is there once
		/// </summary>
		/// <param name="instructions">The method's instructions</param>
		/// <returns>The instructions with both swapped</returns>
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			MethodInfo difficulty = AccessTools.Method(typeof(Game), nameof(Game.GetDifficultyDamageScaleEnemy));
			FieldInfo rate = AccessTools.Field(typeof(Game), nameof(Game.m_playerDamageRate));
			List<CodeInstruction> result = new List<CodeInstruction>(instructions);
			int difficultyAt = -1;
			int rateAt = -1;
			int difficultyCount = 0;
			int rateCount = 0;
			for (int i = 0; i < result.Count; i++)
			{
				if (difficulty != null && result[i].Calls(difficulty))
				{
					difficultyAt = i;
					difficultyCount++;
				}
				else if (rate != null && result[i].LoadsField(rate))
				{
					rateAt = i;
					rateCount++;
				}
			}
			if (difficultyCount != 1 || rateCount != 1)
			{
				Plugin.Log.LogWarning("Expected one Game.GetDifficultyDamageScaleEnemy call and one Game.m_playerDamageRate read in Character.ApplyDamage but found " + difficultyCount + " and " + rateCount + " - PC vikings will take damage scaled like a creature's");
				return(result);
			}
			result[rateAt].opcode = OpCodes.Ldarg_0;
			result[rateAt].operand = null;
			result.Insert(rateAt + 1, CodeInstruction.Call(typeof(VikingDamageTakenPatch), nameof(PlayerDamageRate)));
			result[difficultyAt].opcode = OpCodes.Ldarg_0;
			result[difficultyAt].operand = null;
			result.Insert(difficultyAt + 1, CodeInstruction.Call(typeof(VikingDamageTakenPatch), nameof(EnemyScale)));
			return(result);
		}

		/// <summary>
		/// Gets how the players near a creature scale the damage it takes - not at all for a PC or dvergr viking
		/// </summary>
		/// <param name="game">The game</param>
		/// <param name="position">Where the creature is</param>
		/// <param name="character">The creature hit</param>
		/// <returns>The multiplier</returns>
		public static float EnemyScale(Game game, Vector3 position, Character character)
		{
			return(VikingCore.IsLivingViking(character) ? 1f : game.GetDifficultyDamageScaleEnemy(position));
		}

		/// <summary>
		/// Gets how the world's player damage setting scales the damage a creature takes - not at all for a PC or
		/// dvergr viking
		/// </summary>
		/// <param name="character">The creature hit</param>
		/// <returns>The multiplier</returns>
		public static float PlayerDamageRate(Character character)
		{
			return(VikingCore.IsLivingViking(character) ? 1f : Game.m_playerDamageRate);
		}
	}

	/// <summary>
	/// Spreads the poison a PC viking takes over as long as a player's, so it deals as much each second as it does
	/// to a player - the game only gives a player the longer time (see SE_Poison.AddDamage)
	/// </summary>
	[HarmonyPatch(typeof(SE_Poison), nameof(SE_Poison.AddDamage))]
	public static class VikingPoisonPatch
	{
		/// <summary>
		/// Gives a PC viking's poison effect, its own copy, the time a player's takes for each point of damage
		/// </summary>
		/// <param name="__instance">The poison effect</param>
		private static void Prefix(SE_Poison __instance)
		{
			if (__instance.m_character is LivingVikingBody)
			{
				__instance.m_TTLPerDamage = __instance.m_TTLPerDamagePlayer;
			}
		}
	}
}
