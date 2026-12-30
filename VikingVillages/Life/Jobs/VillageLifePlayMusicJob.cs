using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Tavernkeepers playing music for the crowd in their taverns (see PlayMusicJob and LOGIC.md's Tavern Music)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// On a viking playing music, until when in ZNet time ticks it plays, renewed as it goes - every client hears the
		/// music from it meanwhile (see CityMusicSource)
		/// </summary>
		private static readonly int PlayingMusicKey = "kriona.VikingVillages.vikingPlayingMusic".GetStableHashCode();

		/// <summary>
		/// How near the spot a sign marks for music a viking plays it, in meters
		/// </summary>
		private const float MusicReach = 2f;

		/// <summary>
		/// The spot for music the viking last couldn't get to, and when, which it passes over for IdleMissWait seconds
		/// </summary>
		private Vector3 musicMissed;
		private float musicMissedAt = float.NegativeInfinity;

		/// <summary>
		/// Checks whether a character is a viking playing music at a spot, on any client
		/// </summary>
		/// <param name="character">The character, or null</param>
		/// <param name="spot">The spot a sign marks for music</param>
		/// <returns>True when it is</returns>
		internal static bool PlaysMusicAt(Character character, Vector3 spot)
		{
			if (character == null || character.IsDead() || character.m_nview == null || !character.m_nview.IsValid() || !VikingCore.IsLivingViking(character))
			{
				return(false);
			}
			return(character.m_nview.GetZDO().GetLong(PlayingMusicKey) > NetTime.Now() && Vector3.Distance(character.transform.position, spot) <= MusicReach);
		}

		/// <summary>
		/// Checks whether the viking waits at its tavern's music spot for the evening's crowd (see
		/// CitySchedule.TavernkeeperWaits)
		/// </summary>
		/// <returns>True when it does</returns>
		private bool WaitsForCrowd()
		{
			return(EnvMan.instance != null && CitySchedule.TavernkeeperWaits(CityCelebration.Of(village), EnvMan.instance.GetDayFraction() * 24f));
		}

		/// <summary>
		/// Checks whether a Tavernkeeper whose work time has come leaves what it was doing in its free time for its tavern -
		/// standing about, strolling, petting an animal, talking or resting by the fire, but not while it's wounded, warming
		/// up or staying up inside for danger
		/// </summary>
		/// <returns>True when it does</returns>
		private bool LeavesForTavern()
		{
			bool idles = (job is IdleJob || job is StrollJob || job is PetJob || job is LookoutJob || job is TalkJob || AtIdleAddedJob() || (job is GatherJob gather && !gather.Warms() && !Wounded()));
			return(idles && CityActivity() == CitySchedule.Activity.Work && CityProfessions.Of(nview.GetZDO()) == CityProfessions.Profession.Tavernkeeper && !StaysUp());
		}

		/// <summary>
		/// Finds music for a Tavernkeeper to play in its tavern, in its work time with no raid on - once there's a crowd
		/// for it (see CityMusicCrowd) or while it waits for the evening's (see WaitsForCrowd), at a spot a sign marks that
		/// no other viking plays at, that the viking didn't lately find no way to, and that's on the navmesh
		/// </summary>
		/// <param name="tavern">Its tavern</param>
		/// <returns>The job, or null when there's none to play</returns>
		private Job FindMusicWork(VillagePaths.House tavern)
		{
			if (CityActivity() != CitySchedule.Activity.Work || VillageRaids.On(village) || (!WaitsForCrowd() && CityMusicCrowd.Count(tavern) < CityMusicCrowd.TavernCrowd))
			{
				return(null);
			}
			foreach (CityMarks.Spot marked in CityMarks.MusicianIn(village, tavern))
			{
				bool missed = (Time.time - musicMissedAt < IdleMissWait && Vector3.Distance(musicMissed, marked.Position) <= CityMarks.SameSpot);
				if (missed || MusicTaken(marked.Position))
				{
					continue;
				}
				Vector3 stand = marked.Position;
				if (Pathfinding.instance != null && !NavmeshPoints.FindValidPoint(out stand, marked.Position, IdleNavmeshReach, Pathfinding.AgentType.Humanoid))
				{
					continue;
				}
				return(new PlayMusicJob(this, tavern, marked, stand));
			}
			return(null);
		}

		/// <summary>
		/// Checks whether another of the city's vikings plays music at a spot or is on its way there to
		/// </summary>
		/// <param name="spot">The spot a sign marks for music</param>
		/// <returns>True when one does</returns>
		private bool MusicTaken(Vector3 spot)
		{
			foreach (VillageLife other in All)
			{
				if (other != this && other != null && other.active && other.job is PlayMusicJob playing && Vector3.Distance(playing.Marked, spot) <= CityMarks.SameSpot)
				{
					return(true);
				}
			}
			return(village.Vikings().Exists((Character other) => other != humanoid && PlaysMusicAt(other, spot)));
		}

		/// <summary>
		/// Playing music in the viking's tavern - walking to the spot its sign marks and playing there while there's a crowd
		/// (see CityMusicCrowd.ShouldPlay), facing the way the sign does, until the crowd has gone, its work time ends or a
		/// raid comes. While the evening's crowd is still to come it waits there, looking around (see WaitsForCrowd)
		/// </summary>
		private class PlayMusicJob : Job
		{
			/// <summary>
			/// How often it counts the crowd, in seconds
			/// </summary>
			private const float CrowdInterval = 1f;

			/// <summary>
			/// How near the spot it gets before it plays, in meters
			/// </summary>
			private const float StandReach = 0.75f;

			private readonly VillagePaths.House tavern;
			private readonly CityMarks.Spot marked;
			private readonly Vector3 stand;

			/// <summary>
			/// Gets the spot its sign marks
			/// </summary>
			public Vector3 Marked => marked.Position;

			/// <summary>
			/// Whether it's at the spot, whether it's playing, when it next renews its mark that it is, and when it next
			/// looks somewhere else while it waits
			/// </summary>
			private bool there;
			private bool playing;
			private float nextRenew;
			private float nextLook;

			/// <summary>
			/// Whether there's a crowd to play for as last counted, when it next counts it, since when the crowd has been too
			/// small, or -1 while it's big enough, and why it stopped, for the log
			/// </summary>
			private bool crowded;
			private float nextCrowd;
			private float shortSince = -1f;
			private string stopped;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="tavern">Its tavern</param>
			/// <param name="marked">The spot the sign marks, and the way it faces</param>
			/// <param name="stand">Where on the navmesh it stands for it</param>
			public PlayMusicJob(VillageLife owner, VillagePaths.House tavern, CityMarks.Spot marked, Vector3 stand) : base(owner)
			{
				this.tavern = tavern;
				this.marked = marked;
				this.stand = stand;
			}

			/// <summary>
			/// Stops the music
			/// </summary>
			public override void End()
			{
				bool played = playing;
				SetPlaying(false);
				string why = stopped ?? life.stoppingFor ?? "the job ended";
				TestLog.Count("Tavern music, by why it stopped", (played ? "" : "before it began, ") + why);
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Music: " + TestLog.Name(life.humanoid, "F1") + (played ? " stops playing in the tavern - " : " doesn't get to play in the tavern - ") + why);
				}
			}

			/// <summary>
			/// Marks the viking as playing, for every client to hear, or as done
			/// </summary>
			/// <param name="now">True while it plays</param>
			private void SetPlaying(bool now)
			{
				if (now || playing)
				{
					life.SetDoing(PlayingMusicKey, now);
				}
				playing = now;
				nextRenew = Time.time + ClaimRenew;
			}

			/// <summary>
			/// Works out whether it's time to stop, counting the crowd every CrowdInterval seconds
			/// </summary>
			/// <returns>Why, for the log, or null while there's music to play or a crowd to wait for</returns>
			private string StopsFor()
			{
				if (life.CityActivity() != CitySchedule.Activity.Work)
				{
					return("work time is over");
				}
				if (VillageRaids.On(life.village))
				{
					return("a raid is on");
				}
				if (Time.time < nextCrowd)
				{
					return(null);
				}
				nextCrowd = Time.time + CrowdInterval;
				int crowd = CityMusicCrowd.Count(tavern);
				if (crowd >= CityMusicCrowd.TavernCrowd)
				{
					shortSince = -1f;
				}
				else if (shortSince < 0f)
				{
					shortSince = Time.time;
				}
				float shortFor = ((shortSince < 0f) ? 0f : Time.time - shortSince);
				bool gathered = crowded;
				crowded = CityMusicCrowd.ShouldPlay(crowded, crowd, CityMusicCrowd.TavernCrowd, shortFor);
				if (crowded || life.WaitsForCrowd())
				{
					return(null);
				}
				return(gathered ? "the crowd has gone" : "no crowd came");
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name, and whether it's on the way or waiting for a crowd</returns>
			public override string Describe()
			{
				return("Play music in the tavern" + (playing ? "" : (there ? ", waiting for a crowd" : ", on the way")));
			}

			/// <summary>
			/// Walks to the spot and plays there while there's a crowd, waiting for one otherwise, and walking back when
			/// something moved it away
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's time to stop, or when it finds no way to the spot</returns>
			public override bool Tick(float dt)
			{
				stopped = StopsFor();
				if (stopped != null)
				{
					return(true);
				}
				if (there && Vector3.Distance(life.transform.position, marked.Position) > MusicReach)
				{
					there = false;
					SetPlaying(false);
				}
				if (!there)
				{
					if (!life.Go(dt, stand, StandReach, false))
					{
						return(false);
					}
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.musicMissed = marked.Position;
						life.musicMissedAt = Time.time;
						stopped = "no way to the spot";
						return(true);
					}
					there = true;
				}
				if (playing != crowded || (playing && Time.time >= nextRenew))
				{
					SetPlaying(crowded);
				}
				life.ai.StopMoving();
				Worked();
				if (playing)
				{
					life.ai.LookTowards(MindShopLook(marked.Yaw, 0f, Vector2.zero));
				}
				else if (Time.time >= nextLook)
				{
					nextLook = Time.time + Random.Range(3f, 6f);
					life.ai.LookTowards(MindShopLook(marked.Yaw, Random.Range(-1f, 1f), Vector2.zero));
				}
				return(false);
			}
		}
	}
}
