using System.Collections.Generic;
using Kriona.Talk;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Sends the local player's emotes to the vikings that see them, from the player's own client - to the viking
	/// they're facing (see EmoteAim.Faced), to those around for an emote a crowd answers, like a cheer, a toast or a
	/// dance, and for a point, to what they point at - each viking's owner answering it (see VillageLife.ReactToEmote
	/// and DvergrLife.ReactToEmote). Flight of the Valkyrie's valkyries answer emotes of their own
	/// </summary>
	internal static class PlayerEmotes
	{
		/// <summary>
		/// The RPC a viking is sent an emote with, with the player's ZDO, the emote and its EmoteContext
		/// </summary>
		public const string EmoteRpc = Plugin.PluginGuid + ".PlayerEmote";

		/// <summary>
		/// How near the vikings answering an emote as a crowd have to be, in meters - those cheering, toasting or dancing
		/// with the player, those mourning with them at a corpse and those coming to their help - and how near the night
		/// watch hears a roar
		/// </summary>
		private const float CrowdRange = 20f;
		private const float MournCallRange = 40f;
		private const float HelpRange = 30f;
		private const float RoarRange = 40f;

		/// <summary>
		/// How near a player cowering has to be to an enemy for the vikings to come to their help, how near a corpse
		/// they have to kneel to mourn it, and how near a gathering fire they have to rest to rest at it, in meters
		/// </summary>
		private const float CowerReach = 20f;
		private const float CorpseReach = 3f;
		private const float FireReach = 8f;

		/// <summary>
		/// How near the vikings that come to sit with a player resting at the fire have to be, in meters, and how many
		/// come
		/// </summary>
		private const float RestCallRange = 25f;
		private const int RestCallers = 2;

		/// <summary>
		/// How near a viking has to be to a damaged piece a player points at to go and repair it, in meters
		/// </summary>
		private const float RepairCallRange = 25f;

		/// <summary>
		/// How long ago a fall or a death of the player's counts as just now for a laugh, in seconds
		/// </summary>
		private const float FellWindow = 15f;
		private const float DiedWindow = 90f;

		/// <summary>
		/// How far ahead of the player a point at nothing is aimed, for a viking to look that way, in meters
		/// </summary>
		private const float LookAhead = 20f;

		/// <summary>
		/// The emotes a crowd of vikings answers besides the one aimed at - cheering after a raid, toasting at the fire,
		/// dancing and catching a yawn (see PlayerPoses)
		/// </summary>
		private static readonly HashSet<string> CrowdEmotes = new HashSet<string> { "cheer", "toast", "dance", "headbang", "vibe", PlayerPoses.YawnCommand };

		/// <summary>
		/// The emotes a tamed valkyrie answers when she's the one aimed at - Flight of the Valkyrie answers them, and she
		/// counts among those an emote can be aimed at, so a viking beside her doesn't answer one meant for her
		/// </summary>
		private static readonly HashSet<string> ValkyrieEmotes = new HashSet<string> { "wave", "comehere" };

		/// <summary>
		/// The fighting skills a player's or viking's best is taken from, as it flexes
		/// </summary>
		internal static readonly Skills.SkillType[] FightingSkills =
		{
			Skills.SkillType.Swords, Skills.SkillType.Knives, Skills.SkillType.Clubs, Skills.SkillType.Polearms, Skills.SkillType.Spears,
			Skills.SkillType.Axes, Skills.SkillType.Bows, Skills.SkillType.Crossbows, Skills.SkillType.Unarmed
		};

		/// <summary>
		/// When the local player last fell hard enough to be hurt, and last died, in Time.time seconds
		/// </summary>
		private static float fellAt = float.MinValue;
		private static float diedAt = float.MinValue;

		/// <summary>
		/// Notes that the local player just fell hard enough to be hurt
		/// </summary>
		public static void NoteFall()
		{
			fellAt = Time.time;
		}

		/// <summary>
		/// Notes that the local player just died
		/// </summary>
		public static void NoteDeath()
		{
			diedAt = Time.time;
		}

		/// <summary>
		/// Sends an emote the local player just started to the vikings that see it - none while they're in ghost mode
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="emote">The emote, as the game names it, like "wave"</param>
		public static void OnEmote(Player player, string emote)
		{
			if (player == null || player.IsDead() || GhostPlayers.Ghost(player) || string.IsNullOrEmpty(emote))
			{
				return;
			}
			// A wave from outside a city's closed gate at night has the guards let the player in
			if (emote == "wave" && CityGates.Waved(player))
			{
				return;
			}
			EmoteContext context = new EmoteContext();
			context.Fell = EmoteRules.Within(fellAt, Time.time, FellWindow);
			context.Died = EmoteRules.Within(diedAt, Time.time, DiedWindow);
			context.Skill = BestSkill(player);
			List<Character> vikings = Listeners(player, false);
			switch (emote)
			{
				case "point":
					SendPoint(player, vikings, context);
					return;
				case "kneel":
					if (SendMourning(player, vikings, context))
					{
						return;
					}
					break;
				case "cower":
					SendCower(player, vikings, context);
					return;
				case "relax":
				case "rest":
					SendRest(player, vikings, emote, context);
					return;
			}
			List<Character> faceable = (ValkyrieEmotes.Contains(emote) ? Listeners(player, true) : vikings);
			Character faced = Faced(player, faceable);
			if (faced != null && !ValkyrieLink.IsValkyrie(faced))
			{
				Send(faced, player, emote, context.For(EmoteRole.Faced, 0, ZDOID.None));
			}
			if (CrowdEmotes.Contains(emote) || emote == "roar")
			{
				SendCrowd(player, vikings, emote, context, faced, ((emote == "roar") ? RoarRange : CrowdRange), ZDOID.None);
			}
		}

		/// <summary>
		/// Sends a point at a viking, an enemy, a damaged piece or nothing - a viking pointed at that's nearest the
		/// player asks what they did, and one pointed at past another has that other name it and come to say hello
		/// (see VillageLife.Introduced); an enemy is set on by the vikings that fight nearby; a
		/// damaged piece of a village goes to the nearest viking to repair; and with nothing, the viking nearest looks
		/// that way
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="vikings">The vikings that could see it</param>
		/// <param name="context">What's known about the emote</param>
		private static void SendPoint(Player player, List<Character> vikings, EmoteContext context)
		{
			Vector3 eye = player.GetEyePoint();
			Vector3 direction = player.GetLookDir();
			context.Point = eye + direction.normalized * LookAhead;
			List<Character> near = new List<Character>();
			Character.GetCharactersInRange(player.transform.position, EmoteAim.PointRange, near);
			near.RemoveAll((Character other) => other == null || other == player || other.IsDead() || other.IsPlayer());
			List<Vector3> centers = near.ConvertAll((Character other) => other.GetCenterPoint());
			int index = EmoteAim.Pointed(eye, direction, centers, EmoteAim.PointRange, EmoteAim.PointWidth, EmoteAim.PointWidthGrowth);
			Character pointed = ((index >= 0) ? near[index] : null);
			if (pointed != null && vikings.Contains(pointed))
			{
				Character witness = Nearest(player.transform.position, vikings, EmoteAim.FaceRange, pointed);
				float pointedDistance = Utils.DistanceXZ(pointed.transform.position, player.transform.position);
				if (witness == null || pointedDistance <= Utils.DistanceXZ(witness.transform.position, player.transform.position))
				{
					if (pointedDistance <= EmoteAim.FaceRange * 2f)
					{
						Send(pointed, player, "point", context.For(EmoteRole.Faced, 0, pointed.GetZDOID()));
					}
					return;
				}
				Send(witness, player, "point", context.For(EmoteRole.Faced, 0, pointed.GetZDOID()));
				Send(pointed, player, "point", context.For(EmoteRole.Pointed, 0, witness.GetZDOID()));
				return;
			}
			if (pointed != null && IsFoe(player, pointed))
			{
				SendHelp(player, "point", context, pointed);
				return;
			}
			WearNTear piece = PointedPiece(eye, direction);
			if (piece != null)
			{
				Character repairer = Nearest(player.transform.position, vikings.FindAll((Character viking) => viking.GetComponent<VillageLife>() != null), RepairCallRange, null);
				if (repairer != null)
				{
					Send(repairer, player, "point", context.For(EmoteRole.Faced, 0, piece.m_nview.GetZDO().m_uid));
					return;
				}
			}
			Character looker = Nearest(player.transform.position, vikings, EmoteAim.FaceRange, null);
			if (looker != null)
			{
				Send(looker, player, "point", context.For(EmoteRole.Faced, 0, ZDOID.None));
			}
		}

		/// <summary>
		/// Finds the damaged piece a player points at, when the first thing along where they point is one
		/// </summary>
		/// <param name="eye">Where the line starts</param>
		/// <param name="direction">Where they point</param>
		/// <returns>The piece, or null</returns>
		private static WearNTear PointedPiece(Vector3 eye, Vector3 direction)
		{
			int mask = LayerMask.GetMask("piece", "piece_nonsolid", "Default", "static_solid", "terrain", "vehicle");
			if (!Physics.Raycast(eye, direction, out RaycastHit hit, EmoteAim.PointRange, mask) || hit.collider == null)
			{
				return(null);
			}
			WearNTear piece = hit.collider.GetComponentInParent<WearNTear>();
			if (piece == null || !VillageRecords.BelowFull(piece))
			{
				return(null);
			}
			return(piece);
		}

		/// <summary>
		/// Sends a kneel at the corpse of one of a village's vikings to the vikings around, who come and mourn it with
		/// the player
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="vikings">The vikings that could see it</param>
		/// <param name="context">What's known about the emote</param>
		/// <returns>True when the player kneels at a corpse</returns>
		private static bool SendMourning(Player player, List<Character> vikings, EmoteContext context)
		{
			foreach (Village village in Village.Loaded())
			{
				Ragdoll corpse = VillageFallen.NearestCorpse(village, player.transform.position, CorpseReach, (Ragdoll candidate) => false);
				if (corpse == null || corpse.m_nview == null || !corpse.m_nview.IsValid())
				{
					continue;
				}
				ZDOID id = corpse.m_nview.GetZDO().m_uid;
				List<Character> mourners = ByDistance(player.transform.position, vikings.FindAll((Character viking) => viking.GetComponent<VillageLife>() != null), MournCallRange);
				for (int i = 0; i < mourners.Count; i++)
				{
					Send(mourners[i], player, "kneel", context.For(EmoteRole.Crowd, i, id));
				}
				return(true);
			}
			return(false);
		}

		/// <summary>
		/// Sends a cower from an enemy near the player to the vikings around that fight, who come to their help
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="vikings">The vikings that could see it</param>
		/// <param name="context">What's known about the emote</param>
		private static void SendCower(Player player, List<Character> vikings, EmoteContext context)
		{
			Character enemy = NearestFoe(player);
			if (enemy != null)
			{
				SendHelp(player, "cower", context, enemy);
			}
		}

		/// <summary>
		/// Sends a rest at one of a village's gathering fires to the vikings nearest, who come and sit by the fire with the
		/// player, and has the village talk by the fire for a while though it's day (see FiresideSpeech.SendRest) - but
		/// does neither in a city gathering in its taverns, whose vikings keep to them (see FiresideSpeech.InTaverns)
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="vikings">The vikings that could see it</param>
		/// <param name="emote">The emote, relax or rest</param>
		/// <param name="context">What's known about the emote</param>
		private static void SendRest(Player player, List<Character> vikings, string emote, EmoteContext context)
		{
			foreach (Village village in Village.Loaded())
			{
				Fireplace fire = village.GatherFires().Find((Fireplace candidate) => candidate != null && Utils.DistanceXZ(candidate.transform.position, player.transform.position) <= FireReach);
				if (fire == null || village.Zdo == null)
				{
					continue;
				}
				if (FiresideSpeech.InTaverns(village))
				{
					return;
				}
				context.Point = fire.transform.position;
				FiresideSpeech.SendRest(village);
				List<Character> callers = ByDistance(player.transform.position, vikings.FindAll((Character viking) => viking.GetComponent<VillageLife>() != null), RestCallRange);
				for (int i = 0; i < callers.Count && i < RestCallers; i++)
				{
					Send(callers[i], player, emote, context.For(EmoteRole.Crowd, i, ZDOID.None));
				}
				return;
			}
		}

		/// <summary>
		/// Sends an emote calling for help against an enemy to the vikings around that fight, nearest first
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="emote">The emote</param>
		/// <param name="context">What's known about the emote</param>
		/// <param name="enemy">The enemy</param>
		private static void SendHelp(Player player, string emote, EmoteContext context, Character enemy)
		{
			List<Character> fighters = ByDistance(player.transform.position, Listeners(player, false).FindAll((Character viking) => VikingCore.IsPCViking(viking) || VikingCore.IsDvergrViking(viking)), HelpRange);
			for (int i = 0; i < fighters.Count; i++)
			{
				Send(fighters[i], player, emote, context.For(EmoteRole.Crowd, i, enemy.GetZDOID()));
			}
		}

		/// <summary>
		/// Sends an emote to the vikings around the player besides the one it's aimed at, nearest first
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="vikings">The vikings that could see it</param>
		/// <param name="emote">The emote</param>
		/// <param name="context">What's known about the emote</param>
		/// <param name="faced">The viking it's aimed at, or null</param>
		/// <param name="range">How near they have to be, in meters</param>
		/// <param name="target">What it's about, or ZDOID.None</param>
		private static void SendCrowd(Player player, List<Character> vikings, string emote, EmoteContext context, Character faced, float range, ZDOID target)
		{
			List<Character> crowd = ByDistance(player.transform.position, vikings, range);
			crowd.Remove(faced);
			for (int i = 0; i < crowd.Count; i++)
			{
				Send(crowd[i], player, emote, context.For(EmoteRole.Crowd, i, target));
			}
		}

		/// <summary>
		/// Sends a handshake or kiss the local player aims at a viking to it alone, for its owner to answer (see
		/// PartnerEmotes)
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="player">The local player</param>
		/// <param name="emote">PlayerPoses.ShakeCommand or PlayerPoses.KissCommand</param>
		public static void SendFaced(Character viking, Player player, string emote)
		{
			EmoteContext context = new EmoteContext();
			context.Skill = BestSkill(player);
			Send(viking, player, emote, context.For(EmoteRole.Faced, 0, ZDOID.None));
		}

		/// <summary>
		/// Sends an emote to a viking, for its owner to answer
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="player">The local player</param>
		/// <param name="emote">The emote</param>
		/// <param name="context">What's known about the emote, for that viking</param>
		private static void Send(Character viking, Player player, string emote, EmoteContext context)
		{
			if (viking != null && viking.m_nview != null && viking.m_nview.IsValid())
			{
				viking.m_nview.InvokeRPC(EmoteRpc, player.GetZDOID(), emote, context.Write());
			}
		}

		/// <summary>
		/// Lists the living vikings loaded near a player that aren't against them, and the tamed valkyries too when asked,
		/// for an emote that could be aimed at one (see ValkyrieEmotes)
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="valkyries">Whether tamed valkyries are listed</param>
		/// <returns>The vikings</returns>
		private static List<Character> Listeners(Player player, bool valkyries)
		{
			List<Character> found = new List<Character>();
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character.IsDead() || character.m_nview == null || !character.m_nview.IsValid() || BaseAI.IsEnemy(character, player))
				{
					continue;
				}
				if (Utils.DistanceXZ(character.transform.position, player.transform.position) > EmoteAim.PointRange)
				{
					continue;
				}
				if (VikingCore.IsLivingViking(character) || (valkyries && character.IsTamed() && ValkyrieLink.IsValkyrie(character)))
				{
					found.Add(character);
				}
			}
			return(found);
		}

		/// <summary>
		/// Finds the viking a player's emote is aimed at (see EmoteAim.Faced)
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="vikings">The vikings that could see it</param>
		/// <returns>The viking, or null</returns>
		private static Character Faced(Player player, List<Character> vikings)
		{
			List<Vector3> spots = vikings.ConvertAll((Character viking) => viking.transform.position);
			int index = EmoteAim.Faced(player.transform.position, player.GetLookDir(), spots, EmoteAim.FaceRange, EmoteAim.FaceCone);
			return(((index >= 0) ? vikings[index] : null));
		}

		/// <summary>
		/// Finds the viking nearest a point within range, leaving one out
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="vikings">The vikings</param>
		/// <param name="range">How near it has to be, in meters</param>
		/// <param name="skip">A viking to leave out, or null</param>
		/// <returns>The viking, or null</returns>
		private static Character Nearest(Vector3 point, List<Character> vikings, float range, Character skip)
		{
			List<Character> sorted = ByDistance(point, vikings, range);
			sorted.Remove(skip);
			return(((sorted.Count > 0) ? sorted[0] : null));
		}

		/// <summary>
		/// Lists the vikings within range of a point, nearest first
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="vikings">The vikings</param>
		/// <param name="range">How near they have to be, in meters</param>
		/// <returns>Those in range</returns>
		private static List<Character> ByDistance(Vector3 point, List<Character> vikings, float range)
		{
			List<Character> sorted = vikings.FindAll((Character viking) => viking != null && Utils.DistanceXZ(viking.transform.position, point) <= range);
			sorted.Sort((Character a, Character b) => Utils.DistanceXZ(a.transform.position, point).CompareTo(Utils.DistanceXZ(b.transform.position, point)));
			return(sorted);
		}

		/// <summary>
		/// Checks whether a creature is one the vikings would fight for a player - against them, not a player, a tamed
		/// creature, a viking or a village's training dummy, which players can hit but the vikings only spar with
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="other">The creature</param>
		/// <returns>True when it is</returns>
		private static bool IsFoe(Player player, Character other)
		{
			return(other != null && !other.IsDead() && !other.IsPlayer() && !other.IsTamed() && !VikingCore.IsLivingViking(other) && !VillageTraining.IsDummy(other) && BaseAI.IsEnemy(player, other));
		}

		/// <summary>
		/// Finds the enemy nearest a player within CowerReach
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The enemy, or null</returns>
		private static Character NearestFoe(Player player)
		{
			List<Character> near = new List<Character>();
			Character.GetCharactersInRange(player.transform.position, CowerReach, near);
			Character nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Character other in near)
			{
				float distance = Vector3.Distance(other.transform.position, player.transform.position);
				if (IsFoe(player, other) && distance < nearestDistance)
				{
					nearest = other;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Gets the best of a player's fighting skills
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The level</returns>
		private static float BestSkill(Player player)
		{
			float best = 0f;
			foreach (Skills.SkillType skill in FightingSkills)
			{
				best = Mathf.Max(best, player.GetSkillLevel(skill));
			}
			return(best);
		}
	}
}
