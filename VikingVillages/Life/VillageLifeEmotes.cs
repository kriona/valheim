using System;
using System.Collections.Generic;
using Kriona.Talk;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How a PC or NPC viking answers a player's emotes (see PlayerEmotes) - doing the same back, a word, or something
	/// more, like coming over, sitting down beside them, dancing with them or going after an enemy they point out. A
	/// viking in its free time stops to answer, turning to the player, and one at work says its word and works on (see
	/// FreeForEmotes)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The least time between a viking's answers to the same emote, in seconds, so a player doing it over and over
		/// isn't answered every time - and to a point, which is shorter
		/// </summary>
		private const float EmoteGap = 30f;
		private const float PointGap = 5f;

		/// <summary>
		/// How long a viking that stopped to answer an emote stands facing the player, in seconds
		/// </summary>
		private const float EmoteFaceTime = 4f;

		/// <summary>
		/// How long a viking that came over to a player stays facing them before going back to its day, in seconds
		/// </summary>
		private const float ComeHold = 10f;

		/// <summary>
		/// How long ago a piece of work a viking finished counts for a thumbs up, how long ago being hurt counts for a
		/// player laughing at it, and how long ago answering a player counts for their shrug, in seconds
		/// </summary>
		private const float WorkPraiseWindow = 10f;
		private const float HurtLaughWindow = 15f;
		private const float AnsweredWindow = 20f;

		/// <summary>
		/// How long after a raid ends its vikings cheer and toast it with a player, in seconds, and how long after a quest
		/// comes home
		/// </summary>
		private const float RaidCheerWindow = 300f;
		private const float QuestHomeWindow = 600f;

		/// <summary>
		/// How long a viking leaves a kind of work a player told it no to, in seconds
		/// </summary>
		private const float RefuseTime = 300f;

		/// <summary>
		/// How long a viking looks where a player pointed at nothing it can see, in seconds
		/// </summary>
		private const float PointLookTime = 3f;

		/// <summary>
		/// How long after a player points at a viking past another it says hello, while the other names it, in seconds
		/// </summary>
		private const float IntroducedDelay = 1.5f;

		/// <summary>
		/// How near a gathering fire a player has to be toasting for a round of toasts there, in meters
		/// </summary>
		private const float ToastFireReach = 10f;

		/// <summary>
		/// How long a viking keeps looking at whether to join a dance it sees, in seconds, and how near the dancers it
		/// counts are, in meters
		/// </summary>
		private const float DanceSpreadTime = 30f;
		private const float DancerReach = 10f;

		/// <summary>
		/// How long after a player's yawn a viking catching it yawns, in seconds, and how much later for each nearer one
		/// catching it among those around
		/// </summary>
		private const float YawnCatchDelayMin = 1f;
		private const float YawnCatchDelayMax = 2.5f;
		private const float YawnCatchStagger = 0.6f;

		/// <summary>
		/// The emotes that are dances, which a viking joins in with
		/// </summary>
		private static readonly HashSet<string> Dances = new HashSet<string> { "dance", "headbang", "vibe" };

		/// <summary>
		/// On a viking, the player who last gave it a thumbs up for its work, what they liked (see EmoteSpeech.RepairWork)
		/// and when, in ZNet time ticks - talked about at the fire later that day (see FiresideSpeech)
		/// </summary>
		internal static readonly int PraiseByKey = "kriona.VikingVillages.vikingPraiseBy".GetStableHashCode();
		internal static readonly int PraiseWorkKey = "kriona.VikingVillages.vikingPraiseWork".GetStableHashCode();
		internal static readonly int PraiseAtKey = "kriona.VikingVillages.vikingPraiseAt".GetStableHashCode();

		/// <summary>
		/// When the viking last answered each emote, in Time.time seconds (see EmoteGap)
		/// </summary>
		private readonly Dictionary<string, float> emoteAnsweredAt = new Dictionary<string, float>();

		/// <summary>
		/// The player the viking last answered when they talked to it, and when, in Time.time seconds
		/// </summary>
		private ZDOID answeredPlayer = ZDOID.None;
		private float answeredAt = float.MinValue;

		/// <summary>
		/// When the last raid on the village that the viking noticed started, in ZNet time ticks, and ended, in Time.time
		/// seconds (see UpdateRaid)
		/// </summary>
		private long raidStartedAt;
		private float raidEndedAt = float.MinValue;

		/// <summary>
		/// The last piece of work the viking finished, as it says it (see EmoteSpeech.RepairWork), and when, in Time.time
		/// seconds
		/// </summary>
		private string lastWork = "";
		private float lastWorkAt = float.MinValue;

		/// <summary>
		/// Until when the viking leaves each kind of job a player told it no to, by the job's name, in Time.time seconds
		/// </summary>
		private readonly Dictionary<string, float> refusedJobs = new Dictionary<string, float>();

		/// <summary>
		/// A damaged piece a player pointed out that the viking repairs once it's done with what it's doing, or
		/// ZDOID.None
		/// </summary>
		private ZDOID pointedPiece = ZDOID.None;

		/// <summary>
		/// Where the viking looks while it looks where a player pointed, and until when, in Time.time seconds
		/// </summary>
		private Vector3 pointLookAt;
		private float pointLookUntil;

		/// <summary>
		/// What the viking does a little after it answers an emote, and when, in Time.time seconds - a viking pointed at
		/// saying hello, or its turn in a round of toasts
		/// </summary>
		private readonly List<KeyValuePair<float, Action>> later = new List<KeyValuePair<float, Action>>();

		/// <summary>
		/// The player dancing near the viking that it's looking at whether to join, their dance, until when it looks and
		/// when it looks next, in Time.time seconds
		/// </summary>
		private Player danceSeen;
		private string danceSeenKind = "";
		private float danceSeenUntil;
		private float nextDanceLook;

		/// <summary>
		/// Answers a player's emote, on the viking's owner (see ReactToEmote)
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="playerId">The player's ZDO</param>
		/// <param name="emote">The emote</param>
		/// <param name="data">Its EmoteContext</param>
		private void RPC_Emote(long sender, ZDOID playerId, string emote, ZPackage data)
		{
			if (!nview.IsOwner() || humanoid == null || humanoid.IsDead())
			{
				return;
			}
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(playerId) : null);
			Player player = ((found != null) ? found.GetComponent<Player>() : null);
			if (player == null || player.IsDead() || BaseAI.IsEnemy(humanoid, player))
			{
				return;
			}
			EmoteContext context = EmoteContext.Read(data);
			// What it says is picked for it, so an NPC viking only says what NPC vikings say (see VikingSpeech.Says)
			Character speaker = VikingSpeech.Speaker;
			VikingSpeech.Speaker = humanoid;
			try
			{
				ReactToEmote(player, emote, context);
			}
			finally
			{
				VikingSpeech.Speaker = speaker;
			}
		}

		/// <summary>
		/// Answers a player's emote - going to their help against an enemy first, and otherwise only awake, out of the
		/// water, not in a fight and not having answered the same emote in the last EmoteGap seconds. One on the road
		/// only waves back as it goes, and one of a Dvergr envoy only waves back or shakes a player's hand
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="emote">The emote</param>
		/// <param name="context">What the player's client knew about it</param>
		private void ReactToEmote(Player player, string emote, EmoteContext context)
		{
			if (inBed || dulled || (job != null && job.Resting()) || humanoid.IsSwimming())
			{
				return;
			}
			if (context.Role == EmoteRole.Crowd && (emote == "cower" || emote == "point"))
			{
				HelpPlayer(player, emote, context);
				return;
			}
			// A point is a word to do something, which a player may well give again soon after
			float gap = ((emote == "point") ? PointGap : EmoteGap);
			if (ai.m_targetCreature != null || !EmoteAim.Ready(emoteAnsweredAt, emote + context.Role, Time.time, gap))
			{
				return;
			}
			bool known = VikingSpeech.Knows(humanoid, player.GetPlayerID());
			if (OfEnvoy() && emote == PlayerPoses.ShakeCommand && context.Role == EmoteRole.Faced)
			{
				EnvoyDay()?.ShakeWith(player);
				return;
			}
			if (!active)
			{
				if (emote == "wave" && context.Role == EmoteRole.Faced)
				{
					VikingPoses.Wave(humanoid);
					SayTo(EmoteSpeech.Pick(EmoteSpeech.RoadWave, known, player.GetPlayerName()));
				}
				return;
			}
			if (context.Role == EmoteRole.Pointed)
			{
				Introduced(player);
				return;
			}
			if (context.Role == EmoteRole.Crowd)
			{
				CrowdEmote(player, emote, context, known);
				return;
			}
			FacedEmote(player, emote, context, known);
		}

		/// <summary>
		/// Answers an emote aimed at the viking
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="emote">The emote</param>
		/// <param name="context">What the player's client knew about it</param>
		/// <param name="known">Whether the viking knows the player</param>
		private void FacedEmote(Player player, string emote, EmoteContext context, bool known)
		{
			string name = player.GetPlayerName();
			string villageName = VillageNames.Get(village);
			bool free = FreeForEmotes();
			switch (emote)
			{
				case "wave":
					WaveBack(player, known, free);
					return;
				case "comehere":
					ComeHere(player, known, free);
					return;
				case "point":
					PointedOut(player, context, known, free);
					return;
				case "thumbsup":
					ThumbsUpBack(player, known, free);
					return;
				case "nonono":
					ToldNo(player, known, free);
					return;
				case "laugh":
					LaughBack(player, context, known, free);
					return;
				case "shrug":
					ShrugBack(player, known, free);
					return;
				case "cheer":
					CheerBack(player, known, free, true);
					return;
				case "roar":
					RoarBack(player, known, free);
					HearRoar(player);
					return;
				case "challenge":
					Answer(player, EmoteSpeech.Pick((Peaceful() ? EmoteSpeech.ChallengeNPC : EmoteSpeech.Challenge), known, name), (Peaceful() ? "cower" : "laugh"), free);
					return;
				case "flex":
					FlexBack(player, context, known, free);
					return;
				case "bow":
					Answer(player, EmoteSpeech.Pick(EmoteSpeech.Bow, known, name), "bow", free);
					return;
				case "kneel":
					Answer(player, EmoteSpeech.Pick(EmoteSpeech.Kneel, known, name), null, free);
					return;
				case "cry":
				case "despair":
					Comfort(player, known, free);
					return;
				case "blowkiss":
				case "loveyou":
					BlownKissBack(player, known, free);
					return;
				case "toast":
					if (ToastsTheDay(player))
					{
						RoundOfToasts(0);
						return;
					}
					Answer(player, EmoteSpeech.Pick((HasMead() ? EmoteSpeech.Toast : EmoteSpeech.ToastNoMead), known, name, "", villageName), (HasMead() ? "toast" : null), free);
					return;
				case "dance":
				case "headbang":
				case "vibe":
					if (free)
					{
						JoinDance(player, emote, known);
					}
					else
					{
						SayTo(EmoteSpeech.Pick(EmoteSpeech.DanceBusy, known, name));
					}
					return;
				case PlayerPoses.YawnCommand:
					CatchYawn(player, true, 0);
					return;
				case PlayerPoses.ShakeCommand:
					ShakeBack(player, known, free);
					return;
				case PlayerPoses.KissCommand:
					KissBack(player, known, free);
					return;
				case "sit":
					if (free)
					{
						Interrupt("sitting with a player");
						job = new SitJob(this, player, emote, SitBeside(player), player.transform.position + player.transform.forward * 5f, known);
						job.Begin();
					}
					return;
			}
		}

		/// <summary>
		/// Answers an emote seen among those around the player - cheering with them after a raid or a quest home,
		/// toasting the day with them at the fire, joining their dance, mourning with them at a corpse, coming to rest
		/// with them at the fire, and for the night watch, coming to look at a roar
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="emote">The emote</param>
		/// <param name="context">What the player's client knew about it</param>
		/// <param name="known">Whether the viking knows the player</param>
		private void CrowdEmote(Player player, string emote, EmoteContext context, bool known)
		{
			switch (emote)
			{
				case "cheer":
					if (RaidJustOver() || HomeFromQuest())
					{
						Later(context.Rank * 0.3f + UnityEngine.Random.Range(0f, 0.5f), () => CheerBack(player, known, FreeForEmotes(), UnityEngine.Random.value < 0.5f));
					}
					return;
				case "toast":
					if (ToastsTheDay(player))
					{
						RoundOfToasts(context.Rank + 1);
					}
					return;
				case "dance":
				case "headbang":
				case "vibe":
					if (FreeForEmotes())
					{
						danceSeen = player;
						danceSeenKind = emote;
						danceSeenUntil = Time.time + DanceSpreadTime;
						nextDanceLook = Time.time + UnityEngine.Random.Range(1f, 4f);
					}
					return;
				case "kneel":
					MournWithPlayer(context.Target);
					return;
				case "relax":
				case "rest":
					RestWithPlayer(player, emote, context, known);
					return;
				case "roar":
					HearRoar(player);
					return;
				case PlayerPoses.YawnCommand:
					CatchYawn(player, false, context.Rank);
					return;
			}
		}

		/// <summary>
		/// Yawns a moment after seeing a player yawn, now and then - the likelier the nearer it is, and likeliest when
		/// the player faces it (see EmoteRules.YawnChance) - those around catching it one after another
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="faced">Whether the player faces it</param>
		/// <param name="rank">Where it comes among those around, nearest first</param>
		private void CatchYawn(Player player, bool faced, int rank)
		{
			float distance = Utils.DistanceXZ(player.transform.position, transform.position);
			if (UnityEngine.Random.value >= EmoteRules.YawnChance(faced, distance))
			{
				return;
			}
			Later(UnityEngine.Random.Range(YawnCatchDelayMin, YawnCatchDelayMax) + rank * YawnCatchStagger, () => VikingPoses.Yawn(humanoid));
		}

		/// <summary>
		/// Goes up to a player holding out their hand to shake it, when it's free (see ShakeHandsWith) - or greets them
		/// from its seat, or from the floor while it needs the fire's warmth, as it does one who waves (see WaveBack), or
		/// says it's busy
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="known">Whether it knows them</param>
		/// <param name="free">Whether it's free to stop</param>
		private void ShakeBack(Player player, bool known, bool free)
		{
			string name = player.GetPlayerName();
			if (free && ShakeHandsWith(player, "with a player who held out their hand"))
			{
				SayTo(EmoteSpeech.Pick(EmoteSpeech.Shake, known, name));
				return;
			}
			if (Seated())
			{
				WaveBack(player, known, free);
				return;
			}
			SayTo(EmoteSpeech.Pick(EmoteSpeech.ShakeBusy, known, name));
		}

		/// <summary>
		/// Checks whether the viking sits in a seat, in a saddle or on the floor, or lies on a bed
		/// </summary>
		/// <returns>True when it does</returns>
		private bool Seated()
		{
			// A rider in a saddle is attached, but not in a chair's or the floor's pose
			return(attachPoint != null || VikingPoses.SettledDown(humanoid, out bool _));
		}

		/// <summary>
		/// Answers a player blowing it a kiss or saying they love it, blowing one back or laughing when it's free
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="known">Whether it knows them</param>
		/// <param name="free">Whether it's free to stop</param>
		private void BlownKissBack(Player player, bool known, bool free)
		{
			Answer(player, EmoteSpeech.Pick(EmoteSpeech.Kiss, known, player.GetPlayerName()), ((UnityEngine.Random.value < 0.4f) ? "blowkiss" : "laugh"), free);
		}

		/// <summary>
		/// Goes up to a player leaning in to kiss it and kisses them, when it knows them well (see VikingIdentity.OldFriends)
		/// and it's free (see KissPlayerJob) - or answers from its seat as it does a blown kiss (see BlownKissBack), or
		/// says it's busy. One that doesn't know them well, or a PC or NPC Dvergr, laughs it off
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="known">Whether it knows them</param>
		/// <param name="free">Whether it's free to stop</param>
		private void KissBack(Player player, bool known, bool free)
		{
			string name = player.GetPlayerName();
			if (IsDvergr() || !VikingIdentity.OldFriends(nview, player.GetPlayerID()))
			{
				Answer(player, EmoteSpeech.Pick(EmoteSpeech.Kiss, known, name), "laugh", free);
				return;
			}
			if (free && KissPlayer(player))
			{
				SayTo(EmoteSpeech.Pick(EmoteSpeech.KissBack, known, name));
				return;
			}
			if (Seated())
			{
				BlownKissBack(player, known, free);
				return;
			}
			SayTo(EmoteSpeech.Pick(EmoteSpeech.KissBusy, known, name));
		}

		/// <summary>
		/// Does what's waiting to be done after an emote, and looks at whether to join a dance it sees, on its owner -
		/// call it each AI update
		/// </summary>
		private void UpdateEmotes()
		{
			for (int i = later.Count - 1; i >= 0; i--)
			{
				if (Time.time >= later[i].Key)
				{
					Action action = later[i].Value;
					later.RemoveAt(i);
					action();
				}
			}
			if (danceSeen == null || Time.time < nextDanceLook)
			{
				return;
			}
			if (Time.time >= danceSeenUntil || !PlayerDoing(danceSeen, danceSeenKind) || ai.m_targetCreature != null)
			{
				danceSeen = null;
				return;
			}
			nextDanceLook = Time.time + UnityEngine.Random.Range(2f, 5f);
			if (FreeForEmotes() && UnityEngine.Random.value < EmoteRules.DanceChance(DancersNear()))
			{
				JoinDance(danceSeen, danceSeenKind, VikingSpeech.Knows(humanoid, danceSeen.GetPlayerID()));
				danceSeen = null;
			}
		}

		/// <summary>
		/// Does something a little later, on the viking's owner (see UpdateEmotes)
		/// </summary>
		/// <param name="delay">How long from now, in seconds</param>
		/// <param name="action">What it does</param>
		private void Later(float delay, Action action)
		{
			later.Add(new KeyValuePair<float, Action>(Time.time + delay, action));
		}

		/// <summary>
		/// Checks whether the viking is free to stop and answer an emote - in its free time, strolling, standing about,
		/// petting an animal, talking, by the fire without needing its warmth, or answering another emote - and not keeping
		/// watch
		/// </summary>
		/// <returns>True when it is</returns>
		private bool FreeForEmotes()
		{
			if (!active || IsWatch() || ai.m_targetCreature != null)
			{
				return(false);
			}
			return(job == null || job is IdleJob || job is StrollJob || job is PetJob || job is LookoutJob || AtIdleAddedJob() || job is TalkJob || job is ComeJob || job is SitJob || job is DanceJob || (job is GatherJob gather && !gather.Heals() && !gather.Warms()));
		}

		/// <summary>
		/// Answers a player with a word, and when it's free, by turning to them for EmoteFaceTime and doing an emote back
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="line">What it says, or ""</param>
		/// <param name="emote">The emote it does back, or null for none</param>
		/// <param name="free">Whether it's free to stop (see FreeForEmotes)</param>
		private void Answer(Player player, string line, string emote, bool free)
		{
			if (free)
			{
				greeting = player;
				greetUntil = Mathf.Max(greetUntil, Time.time + EmoteFaceTime);
				if (emote != null)
				{
					VikingPoses.Emote(humanoid, emote);
				}
			}
			SayTo(line);
		}

		/// <summary>
		/// Says a line to a player, when there's one
		/// </summary>
		/// <param name="line">The line, or ""</param>
		private void SayTo(string line)
		{
			if (!string.IsNullOrEmpty(line))
			{
				VikingSpeech.Say(humanoid, line, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
			}
		}

		/// <summary>
		/// Waves back at a player - greeting one it doesn't know yet, or hasn't seen for GreetAwayTime, as it would on
		/// seeing them arrive (see Greet), so it gets to know them
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="known">Whether it knows them</param>
		/// <param name="free">Whether it's free to stop</param>
		private void WaveBack(Player player, bool known, bool free)
		{
			ZDOID id = player.GetZDOID();
			bool away = (!playerLastNear.TryGetValue(id, out float last) || Time.time - last > GreetAwayTime);
			playerLastNear[id] = Time.time;
			if (!known || away)
			{
				Greet(player, GreetFaceTime, false);
				return;
			}
			if (VillageDvergrSpeech.Say(humanoid, DvergrMoment.Wave, VikingSpeech.TalkTime, VikingSpeech.TalkCull, false, player.GetPlayerName()))
			{
				Answer(player, "", "wave", free);
				return;
			}
			Answer(player, EmoteSpeech.Pick(EmoteSpeech.Wave, known, player.GetPlayerName()), "wave", free);
		}

		/// <summary>
		/// Says why the viking won't come to a player or go to their help - its village doesn't welcome them (see
		/// VillageFavor)
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>Why, or null when it will</returns>
		private string WontHelp(Player player)
		{
			return(VillageFavor.WhyNot(VillageFavor.HomeOf(humanoid), player));
		}

		/// <summary>
		/// Comes over to a player who waves it over, when it's free, it isn't night and its village welcomes them (see
		/// ComeJob) - telling them why not when it doesn't
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="known">Whether it knows them</param>
		/// <param name="free">Whether it's free to stop</param>
		private void ComeHere(Player player, bool known, bool free)
		{
			string why = WontHelp(player);
			if (why != null)
			{
				player.Message(MessageHud.MessageType.Center, why);
				return;
			}
			string name = player.GetPlayerName();
			if (IsNight())
			{
				SayTo(EmoteSpeech.Pick(EmoteSpeech.ComeNight, known, name));
				return;
			}
			if (!free)
			{
				SayTo(EmoteSpeech.Pick(EmoteSpeech.ComeBusy, known, name));
				return;
			}
			Interrupt("called over by a player");
			job = new ComeJob(this, player, "");
			job.Begin();
		}

		/// <summary>
		/// Answers a player pointing - at the viking itself, at another viking, which it names for them, at a damaged
		/// piece of the village, which it goes to repair, or at nothing it can see, when it looks that way
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="context">What the player's client knew about it</param>
		/// <param name="known">Whether it knows them</param>
		/// <param name="free">Whether it's free to stop</param>
		private void PointedOut(Player player, EmoteContext context, bool known, bool free)
		{
			string name = player.GetPlayerName();
			if (context.Target == nview.GetZDO().m_uid)
			{
				Answer(player, EmoteSpeech.Pick(EmoteSpeech.PointMe, known, name), "shrug", free);
				return;
			}
			GameObject found = ((context.Target != ZDOID.None && ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(context.Target) : null);
			Character other = ((found != null) ? found.GetComponent<Character>() : null);
			if (other != null)
			{
				string otherName = VikingNames.Get(other);
				EmoteSpeech.Lines lines = ((otherName.Length == 0) ? EmoteSpeech.PointIntroduceNameless : (VikingSpeech.Knows(other, player.GetPlayerID()) ? EmoteSpeech.PointIntroduceKnown : EmoteSpeech.PointIntroduce));
				Answer(player, EmoteSpeech.Pick(lines, known, name, otherName), "point", free);
				return;
			}
			WearNTear piece = ((found != null) ? found.GetComponent<WearNTear>() : null);
			if (piece != null && Repairable(piece))
			{
				if (free && StartRepair(piece))
				{
					SayTo(EmoteSpeech.Pick(EmoteSpeech.PointRepair, known, name));
					return;
				}
				pointedPiece = context.Target;
				SayTo(EmoteSpeech.Pick(EmoteSpeech.PointRepairLater, known, name));
				return;
			}
			if (free)
			{
				pointLookAt = context.Point;
				pointLookUntil = Time.time + PointLookTime;
			}
			SayTo(EmoteSpeech.Pick(EmoteSpeech.PointLook, known, name));
		}

		/// <summary>
		/// Says hello to a player who pointed at it while another viking named it for them - greeting one it doesn't know
		/// yet as it would on seeing them arrive, so it gets to know them, or waving to one it does - a moment after
		/// </summary>
		/// <param name="player">The player</param>
		private void Introduced(Player player)
		{
			Later(IntroducedDelay, () =>
			{
				if (player == null || player.IsDead() || ai.m_targetCreature != null || inBed)
				{
					return;
				}
				playerLastNear[player.GetZDOID()] = Time.time;
				if (!VikingSpeech.Knows(humanoid, player.GetPlayerID()))
				{
					Greet(player, GreetFaceTime, false);
					return;
				}
				Answer(player, EmoteSpeech.Pick(EmoteSpeech.Wave, true, player.GetPlayerName()), "wave", FreeForEmotes());
			});
		}

		/// <summary>
		/// Checks whether a damaged piece is one the viking repairs - its village's, outside any ward, damaged, and
		/// not one it has given up on (see VillageRecords.Damaged), while it has a hammer that works (see HasHammer)
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <returns>True when it is</returns>
		private bool Repairable(WearNTear piece)
		{
			if (piece == null || village == null || !VillageRecords.BelowFull(piece) || !HasHammer())
			{
				return(false);
			}
			Vector3 position = piece.transform.position;
			return(village.OwnsPiece(position) && !Warded(position) && !HammerAvoided(piece.m_nview.GetZDO().m_uid));
		}

		/// <summary>
		/// Starts repairing a piece a player pointed out, claiming it the way the viking does any repair it picks (see
		/// ChooseJob)
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <returns>True when it does</returns>
		private bool StartRepair(WearNTear piece)
		{
			ZDOID id = piece.m_nview.GetZDO().m_uid;
			Interrupt("a player pointed out a repair");
			if (!ClaimWork(id))
			{
				return(false);
			}
			job = new RepairJob(this, piece, id, true);
			job.Begin();
			return(true);
		}

		/// <summary>
		/// Gets the repair of a piece a player pointed out while the viking was busy, once it's done with what it was
		/// doing, forgetting it either way
		/// </summary>
		/// <returns>The job, or null when there's none to do</returns>
		private Job PointedRepair()
		{
			if (pointedPiece == ZDOID.None)
			{
				return(null);
			}
			ZDOID id = pointedPiece;
			pointedPiece = ZDOID.None;
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(id) : null);
			WearNTear piece = ((found != null) ? found.GetComponent<WearNTear>() : null);
			if (!Repairable(piece) || !ClaimWork(id))
			{
				return(null);
			}
			return(new RepairJob(this, piece, id, true));
		}

		/// <summary>
		/// Notes a piece of work the viking just finished, for a player's thumbs up
		/// </summary>
		/// <param name="work">What it calls the work (see EmoteSpeech.RepairWork)</param>
		private void NoteWorkDone(string work)
		{
			lastWork = work;
			lastWorkAt = Time.time;
		}

		/// <summary>
		/// Gives a thumbs up back - glad of it just after finishing a piece of work or coming home from a quest, which it
		/// remembers to talk about at the fire later when it knows the player (see FiresideSpeech)
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="known">Whether it knows them</param>
		/// <param name="free">Whether it's free to stop</param>
		private void ThumbsUpBack(Player player, bool known, bool free)
		{
			string name = player.GetPlayerName();
			string work = (EmoteRules.Within(lastWorkAt, Time.time, WorkPraiseWindow) ? lastWork : (EmoteRules.Lately(nview.GetZDO().GetLong(VillageQuests.BackAtKey), NetTime.Now(), NetTime.Ticks(WorkPraiseWindow * 6f)) ? EmoteSpeech.QuestWork : ""));
			if (work.Length == 0)
			{
				Answer(player, EmoteSpeech.Pick(EmoteSpeech.ThumbsUp, known, name), "thumbsup", free);
				return;
			}
			Answer(player, EmoteSpeech.Pick(EmoteSpeech.ThumbsUpWork, known, name), "thumbsup", free);
			// Praise from a stranger it can't name to the others
			if (!known)
			{
				return;
			}
			ZDO zdo = nview.GetZDO();
			zdo.Set(PraiseByKey, name);
			zdo.Set(PraiseWorkKey, work);
			zdo.Set(PraiseAtKey, NetTime.Now());
		}

		/// <summary>
		/// Reads what a viking was last praised for by a player that game day, for a talk at the fire about it
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="player">Set to who praised it</param>
		/// <param name="work">Set to what they liked</param>
		/// <param name="at">Set to when, in ZNet time ticks</param>
		/// <returns>True when it was praised in the last game day</returns>
		internal static bool Praised(Character viking, out string player, out string work, out long at)
		{
			ZDO zdo = ((viking != null && viking.m_nview != null && viking.m_nview.IsValid()) ? viking.m_nview.GetZDO() : null);
			player = ((zdo != null) ? zdo.GetString(PraiseByKey) : "");
			work = ((zdo != null) ? zdo.GetString(PraiseWorkKey) : "");
			at = ((zdo != null) ? zdo.GetLong(PraiseAtKey) : 0L);
			float day = ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : 1800f);
			return(player.Length > 0 && work.Length > 0 && EmoteRules.Lately(at, NetTime.Now(), NetTime.Ticks(day)));
		}

		/// <summary>
		/// Answers a player telling it no - dropping the work it's doing and leaving that kind of work for RefuseTime, or
		/// protesting it did nothing when it's doing none
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="known">Whether it knows them</param>
		/// <param name="free">Whether it's free to stop</param>
		private void ToldNo(Player player, bool known, bool free)
		{
			string name = player.GetPlayerName();
			if (job == null || free || !Refusable(job))
			{
				Answer(player, EmoteSpeech.Pick(EmoteSpeech.NoIdle, known, name), "shrug", free);
				return;
			}
			refusedJobs[JobName(job)] = Time.time + RefuseTime;
			Interrupt("told no by a player");
			Answer(player, EmoteSpeech.Pick(EmoteSpeech.NoStop, known, name), "nonono", true);
		}

		/// <summary>
		/// Checks whether a job is work a player can tell the viking no to - not keeping watch or guard, picking wisps on
		/// watch, mourning, eating, resting, its free time, setting out on a quest, a traveler's or the merchant's own jobs, or answering an emote
		/// </summary>
		/// <param name="work">The job</param>
		/// <returns>True when it is</returns>
		private static bool Refusable(Job work)
		{
			return(!(work is WatchJob || work is WispJob || work is GuardJob || work is MournJob || work is PartnerMournJob || work is EatJob || work is RestJob || work is GatherJob || work is TalkJob || work is IdleJob || work is StrollJob || work is PetJob || work is LookoutJob || work is TeachJob || work is QuestLeaveJob || work is QuestLootJob || work is TradeJob || work is LeaveJob || work is MerchantTradeJob || work is KeepByJob || work is PartyArriveJob || work is PartyLeaveJob || work is UnburdenJob || work is ComeJob || work is SitJob || work is DanceJob));
		}

		/// <summary>
		/// Has the viking stroll instead of a job of a kind a player told it no to in the last RefuseTime seconds, on its
		/// owner, forgetting those it no longer leaves - call it each update after the job is picked
		/// </summary>
		private void RefuseJob()
		{
			if (refusedJobs.Count == 0 || job == null)
			{
				return;
			}
			List<string> over = new List<string>();
			foreach (KeyValuePair<string, float> refused in refusedJobs)
			{
				if (Time.time >= refused.Value)
				{
					over.Add(refused.Key);
				}
			}
			foreach (string kind in over)
			{
				refusedJobs.Remove(kind);
			}
			if (refusedJobs.ContainsKey(JobName(job)))
			{
				StopJobFor("a player telling it no");
				job = (AtOutpost() ? (Job)new IdleJob(this, WorkCheckInterval) : new StrollJob(this));
				job.Begin();
			}
		}

		/// <summary>
		/// Laughs back - at a player laughing off a fall or a death of their own, or not at all when the player laughs just
		/// after it was hurt or ran from a fight
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="context">What the player's client knew about it</param>
		/// <param name="known">Whether it knows them</param>
		/// <param name="free">Whether it's free to stop</param>
		private void LaughBack(Player player, EmoteContext context, bool known, bool free)
		{
			string name = player.GetPlayerName();
			if (context.Died || context.Fell)
			{
				Answer(player, EmoteSpeech.Pick((context.Died ? EmoteSpeech.LaughDied : EmoteSpeech.LaughFell), known, name), "laugh", free);
				return;
			}
			if (ai.m_timeSinceHurt < HurtLaughWindow || (Peaceful() && EmoteRules.Within(lastFightAt, Time.time, HurtLaughWindow)))
			{
				Answer(player, EmoteSpeech.Pick(EmoteSpeech.LaughHurt, known, name), null, free);
				return;
			}
			Answer(player, EmoteSpeech.Pick(EmoteSpeech.Laugh, known, name), "laugh", free);
		}

		/// <summary>
		/// Shrugs back - passing on some gossip about another of its village, or its news of the player, to one who
		/// shrugs just after it answered them
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="known">Whether it knows them</param>
		/// <param name="free">Whether it's free to stop</param>
		private void ShrugBack(Player player, bool known, bool free)
		{
			string name = player.GetPlayerName();
			if (answeredPlayer == player.GetZDOID() && EmoteRules.Within(answeredAt, Time.time, AnsweredWindow))
			{
				answeredAt = float.MinValue;
				string other = GossipAbout();
				string gossip = ((other.Length > 0) ? EmoteSpeech.Pick(EmoteSpeech.ShrugGossip, known, name, other) : VikingNewsStore.Tell(humanoid, player, NewsBiome()));
				if (!string.IsNullOrEmpty(gossip))
				{
					Answer(player, gossip, "shrug", free);
					return;
				}
			}
			Answer(player, EmoteSpeech.Pick(EmoteSpeech.Shrug, known, name), "shrug", free);
		}

		/// <summary>
		/// Picks another viking of the village with a name to gossip about, by what the village calls it
		/// </summary>
		/// <returns>Its name, or "" when there's none</returns>
		private string GossipAbout()
		{
			List<string> names = new List<string>();
			foreach (Character other in village.Vikings())
			{
				string otherName = ((other != null && other != humanoid && !other.IsDead()) ? VikingNames.CallName(other) : "");
				if (otherName.Length > 0)
				{
					names.Add(otherName);
				}
			}
			return(((names.Count > 0) ? names[UnityEngine.Random.Range(0, names.Count)] : ""));
		}

		/// <summary>
		/// Cheers back - about the raid just over, or coming home from a quest
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="known">Whether it knows them</param>
		/// <param name="free">Whether it's free to stop</param>
		/// <param name="speaks">Whether it says something as it cheers</param>
		private void CheerBack(Player player, bool known, bool free, bool speaks)
		{
			string name = player.GetPlayerName();
			EmoteSpeech.Lines lines = (RaidJustOver() ? (Peaceful() ? EmoteSpeech.CheerRaidSheltered : EmoteSpeech.CheerRaid) : (HomeFromQuest() ? EmoteSpeech.CheerHome : EmoteSpeech.Cheer));
			Answer(player, (speaks ? EmoteSpeech.Pick(lines, known, name, "", VillageNames.Get(village)) : ""), "cheer", free);
		}

		/// <summary>
		/// Checks whether a raid the viking noticed on its village ended in the last RaidCheerWindow seconds
		/// </summary>
		/// <returns>True when one did</returns>
		private bool RaidJustOver()
		{
			return(EmoteRules.Within(raidEndedAt, Time.time, RaidCheerWindow));
		}

		/// <summary>
		/// Checks whether the viking came home from a quest in the last QuestHomeWindow seconds
		/// </summary>
		/// <returns>True when it did</returns>
		private bool HomeFromQuest()
		{
			return(EmoteRules.Lately(nview.GetZDO().GetLong(VillageQuests.BackAtKey), NetTime.Now(), NetTime.Ticks(QuestHomeWindow)));
		}

		/// <summary>
		/// Answers a roar - roaring back, with its war cry, or jumping at it, for an NPC viking
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="known">Whether it knows them</param>
		/// <param name="free">Whether it's free to stop</param>
		private void RoarBack(Player player, bool known, bool free)
		{
			string name = player.GetPlayerName();
			if (Peaceful())
			{
				humanoid.Jump();
				Answer(player, EmoteSpeech.Pick(EmoteSpeech.RoarStartled, known, name), null, free);
				return;
			}
			if (free)
			{
				VikingPoses.Roar(humanoid);
			}
			Answer(player, EmoteSpeech.Pick(EmoteSpeech.Roar, known, name), null, free);
		}

		/// <summary>
		/// Has the night watch hear a player roaring in the night and come to look (see WatchJob.Hear)
		/// </summary>
		/// <param name="player">The player</param>
		private void HearRoar(Player player)
		{
			if (IsNight() && job is WatchJob watch)
			{
				watch.Hear(player);
			}
		}

		/// <summary>
		/// Flexes back - saying how it measures up against the player, by the best of each one's fighting skills, or
		/// for an NPC viking, which doesn't fight, admiring them
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="context">What the player's client knew about it</param>
		/// <param name="known">Whether it knows them</param>
		/// <param name="free">Whether it's free to stop</param>
		private void FlexBack(Player player, EmoteContext context, bool known, bool free)
		{
			string name = player.GetPlayerName();
			if (Peaceful())
			{
				Answer(player, EmoteSpeech.Pick(EmoteSpeech.FlexNPC, known, name), "thumbsup", free);
				return;
			}
			bool stronger = EmoteRules.Stronger(BestSkill(), context.Skill);
			Answer(player, EmoteSpeech.Pick((stronger ? EmoteSpeech.FlexStronger : EmoteSpeech.FlexWeaker), known, name), "flex", free);
		}

		/// <summary>
		/// Gets the best of the viking's fighting skills
		/// </summary>
		/// <returns>The level</returns>
		private float BestSkill()
		{
			float best = 0f;
			if (viking == null)
			{
				return(best);
			}
			foreach (Skills.SkillType skill in PlayerEmotes.FightingSkills)
			{
				best = Mathf.Max(best, viking.SkillLevel(skill));
			}
			return(best);
		}

		/// <summary>
		/// Comes over to comfort a player crying or in despair, when it's free, missing with them any of the village who
		/// died in the last game day (see ComeJob) - or says its word from where it is, when it isn't
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="known">Whether it knows them</param>
		/// <param name="free">Whether it's free to stop</param>
		private void Comfort(Player player, bool known, bool free)
		{
			float day = ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : 1800f);
			List<string> dead = FallenMemory.Known(humanoid, village, VillageFallen.DiedSince(village, NetTime.Now() - NetTime.Ticks(day)));
			string fallen = ((dead.Count > 0) ? dead[dead.Count - 1] : "");
			if (!free)
			{
				SayTo(ComfortLine(player, known, fallen));
				return;
			}
			Interrupt("comforting a player");
			job = new ComeJob(this, player, fallen, true);
			job.Begin();
		}

		/// <summary>
		/// Picks what the viking says comforting a player
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="known">Whether it knows them</param>
		/// <param name="fallen">One of the village who died in the last game day, or ""</param>
		/// <returns>The line</returns>
		private string ComfortLine(Player player, bool known, string fallen)
		{
			return(EmoteSpeech.Pick(((fallen.Length > 0) ? EmoteSpeech.ComfortFallen : EmoteSpeech.Comfort), known, player.GetPlayerName(), fallen));
		}

		/// <summary>
		/// Goes to a player's help against an enemy they point out or cower from - a viking that fights and has no
		/// fight already goes after it, the way it answers another viking's distress (see OnDistress), the nearest
		/// calling out as it goes - unless its village doesn't welcome them, when the nearest tells them why
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="emote">The emote, point or cower</param>
		/// <param name="context">What the player's client knew about it</param>
		private void HelpPlayer(Player player, string emote, EmoteContext context)
		{
			if (!active || Peaceful() || ai.m_targetCreature != null || !EmoteAim.Ready(emoteAnsweredAt, "help", Time.time, 5f))
			{
				return;
			}
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(context.Target) : null);
			Character enemy = ((found != null) ? found.GetComponent<Character>() : null);
			if (enemy == null || enemy.IsDead() || !BaseAI.IsEnemy(humanoid, enemy))
			{
				return;
			}
			string why = WontHelp(player);
			if (why != null)
			{
				if (context.Rank == 0)
				{
					player.Message(MessageHud.MessageType.Center, why);
				}
				return;
			}
			Interrupt("helping a player");
			grudge = enemy;
			grudgeUntil = Time.time + GrudgeTime;
			Engage(enemy);
			if (context.Rank == 0 && !VillageDvergrSpeech.SayFirst(humanoid, DvergrMoment.Spotted, VikingSpeech.CallTime, VikingSpeech.CallCull, enemy.GetHoverName()))
			{
				bool known = VikingSpeech.Knows(humanoid, player.GetPlayerID());
				string what = NightFightSpeech.EnemyPhrase(enemy.GetHoverName(), false);
				VikingSpeech.SayFirst(humanoid, EmoteSpeech.Pick(((emote == "cower") ? EmoteSpeech.Cower : EmoteSpeech.PointEnemy), known, player.GetPlayerName(), what), VikingSpeech.CallTime, VikingSpeech.CallCull);
			}
		}

		/// <summary>
		/// Comes to mourn one of its village's dead with a player kneeling at its corpse (see MournJob), when it would drop
		/// what it's doing to mourn (see YieldsToMourning) and the corpse isn't afloat (see CorpseAfloat)
		/// </summary>
		/// <param name="corpseId">The corpse's ZDO</param>
		private void MournWithPlayer(ZDOID corpseId)
		{
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(corpseId) : null);
			Ragdoll corpse = ((found != null) ? found.GetComponent<Ragdoll>() : null);
			if (corpse == null || corpse.m_nview == null || !corpse.m_nview.IsValid() || !VillageFallen.IsOf(corpse.m_nview.GetZDO(), village))
			{
				return;
			}
			// It drops what it's doing for this as it would to mourn on its own, and a visitor mourns none of the village's dead
			if (!YieldsToMourning() || IsTraveler() || CorpseAfloat(corpse))
			{
				return;
			}
			Interrupt("mourning with a player");
			job = new MournJob(this, corpse);
			job.Begin();
		}

		/// <summary>
		/// Comes to sit by the village's fire with a player resting at it, when it's free (see SitJob) - and its
		/// village's own fire
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="emote">The emote, relax or rest</param>
		/// <param name="context">What the player's client knew about it, with the fire's place</param>
		/// <param name="known">Whether it knows them</param>
		private void RestWithPlayer(Player player, string emote, EmoteContext context, bool known)
		{
			if (!FreeForEmotes() || !village.GatherFires().Exists((Fireplace fire) => fire != null && Utils.DistanceXZ(fire.transform.position, context.Point) < 1f))
			{
				return;
			}
			Vector3 spot = EmoteRules.FireSpot(context.Point, player.transform.position, context.Rank, GatherSpacing);
			Interrupt("resting with a player");
			job = new SitJob(this, player, emote, spot, context.Point, known);
			job.Begin();
		}

		/// <summary>
		/// Works out where the viking sits down beside a player sitting on the floor - to whichever side of them it's on
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The spot</returns>
		private Vector3 SitBeside(Player player)
		{
			Vector3 side = player.transform.right;
			if (Vector3.Dot(transform.position - player.transform.position, side) < 0f)
			{
				side = -side;
			}
			return(player.transform.position + side * 1.1f);
		}

		/// <summary>
		/// Starts dancing with a player, saying something as it joins in (see DanceJob)
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="kind">The dance - dance, headbang or vibe</param>
		/// <param name="known">Whether it knows them</param>
		private void JoinDance(Player player, string kind, bool known)
		{
			Interrupt("dancing with a player");
			job = new DanceJob(this, player, kind);
			job.Begin();
			SayTo(EmoteSpeech.Pick(EmoteSpeech.Dance, known, player.GetPlayerName()));
		}

		/// <summary>
		/// Counts the players and vikings dancing within DancerReach of the viking
		/// </summary>
		/// <returns>How many</returns>
		private int DancersNear()
		{
			int count = 0;
			foreach (Character other in Character.GetAllCharacters())
			{
				if (other == null || other == humanoid || other.IsDead() || Vector3.Distance(other.transform.position, transform.position) > DancerReach)
				{
					continue;
				}
				string emote = ((other is Player dancer) ? PlayerEmote(dancer) : VikingPoses.CurrentEmote(other));
				if (Dances.Contains(emote))
				{
					count++;
				}
			}
			return(count);
		}

		/// <summary>
		/// Gets the emote a player last started, as every client sees it
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The emote, or "" for none</returns>
		private static string PlayerEmote(Player player)
		{
			return(((player != null && player.m_nview != null && player.m_nview.IsValid()) ? player.m_nview.GetZDO().GetString(ZDOVars.s_emote) : ""));
		}

		/// <summary>
		/// Checks whether a player is still doing an emote that goes on, like sitting, resting or dancing - it's the last
		/// they started, and they haven't moved out of it
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="emote">The emote</param>
		/// <returns>True while they are</returns>
		private static bool PlayerDoing(Player player, string emote)
		{
			return(player != null && !player.IsDead() && PlayerEmote(player) == emote);
		}

		/// <summary>
		/// Checks whether a player toasts the day at the village's fire - within ToastFireReach of one of its gathering
		/// fires, just after a raid on it or a quest of its came home
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>True when they do</returns>
		private bool ToastsTheDay(Player player)
		{
			if (!village.GatherFires().Exists((Fireplace fire) => fire != null && Utils.DistanceXZ(fire.transform.position, player.transform.position) <= ToastFireReach))
			{
				return(false);
			}
			return(RaidJustOver() || QuestHomecomers().Count > 0);
		}

		/// <summary>
		/// Lists what the village calls those of it who came home from a quest in the last QuestHomeWindow seconds
		/// </summary>
		/// <returns>Their names</returns>
		private List<string> QuestHomecomers()
		{
			List<string> names = new List<string>();
			long now = NetTime.Now();
			foreach (Character other in village.Vikings())
			{
				ZDO zdo = ((other != null && other.m_nview != null && other.m_nview.IsValid()) ? other.m_nview.GetZDO() : null);
				if (zdo != null && EmoteRules.Lately(zdo.GetLong(VillageQuests.BackAtKey), now, NetTime.Ticks(QuestHomeWindow)))
				{
					string otherName = VikingNames.CallName(other);
					if (otherName.Length > 0)
					{
						names.Add(otherName);
					}
				}
			}
			return(names);
		}

		/// <summary>
		/// Has the viking take its turn in a round of toasts at the fire - to the raid just over and those of the village
		/// who died in it, or to those home from a quest - a moment apart from the others by its place in the round
		/// </summary>
		/// <param name="turn">Its place in the round, from 0</param>
		private void RoundOfToasts(int turn)
		{
			Later(1f + turn * 1.6f, () =>
			{
				if (ai.m_targetCreature != null || inBed)
				{
					return;
				}
				string villageName = VillageNames.Get(village);
				string line;
				if (RaidJustOver())
				{
					List<string> dead = FallenMemory.Known(humanoid, village, VillageFallen.DiedSince(village, raidStartedAt));
					line = ((dead.Count > 0 && UnityEngine.Random.value < 0.5f) ? EmoteSpeech.Pick(EmoteSpeech.ToastFallen, true, "", dead[UnityEngine.Random.Range(0, dead.Count)], villageName) : EmoteSpeech.Pick(EmoteSpeech.ToastRaid, true, "", "", villageName));
				}
				else
				{
					List<string> home = QuestHomecomers();
					line = EmoteSpeech.Pick(EmoteSpeech.ToastQuest, true, "", ((home.Count > 0) ? home[UnityEngine.Random.Range(0, home.Count)] : ""), villageName);
				}
				VikingPoses.Emote(humanoid, "toast");
				SayTo(line);
			});
		}

		/// <summary>
		/// Checks whether the viking has any mead with it
		/// </summary>
		/// <returns>True when it does</returns>
		private bool HasMead()
		{
			return(humanoid.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => item != null && item.m_dropPrefab != null && item.m_dropPrefab.name.StartsWith("Mead") && item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable));
		}
	}
}
