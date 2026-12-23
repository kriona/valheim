using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeping a lookout from the village's tower (see LookoutJob and VillageLookout)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How likely keeping a lookout is when the viking picks what to do with no work to do (see the other day jobs'
		/// weights), the least and most it stands up there, how long it has to get up before it gives up, and how long
		/// before it keeps a lookout again, in seconds
		/// </summary>
		private const float LookoutWeight = 10f;
		private const float LookoutTimeMin = 40f;
		private const float LookoutTimeMax = 75f;
		private const float LookoutClimbTime = 45f;
		private const float LookoutRest = 600f;

		/// <summary>
		/// How near the middle of the tower's floor the viking stands, across and how far below it, in meters
		/// </summary>
		private const float LookoutReach = 0.8f;
		private const float LookoutBelow = 0.6f;

		/// <summary>
		/// How far from the tower the viking sees enemies and animals to talk about, in meters, and from what share of the
		/// day it talks about the light going
		/// </summary>
		private const float LookoutSight = 60f;
		private const float LookoutEvening = 0.62f;

		/// <summary>
		/// On a viking, until when in ZNet time ticks it's keeping a lookout, so only one viking of the village is up a
		/// tower at a time (see VikingsPerJob)
		/// </summary>
		internal static readonly int LookoutKey = "kriona.VikingVillages.vikingLookout".GetStableHashCode();

		/// <summary>
		/// When the viking may next keep a lookout, in Time.time
		/// </summary>
		private float lookoutAgainAt;

		/// <summary>
		/// Finds where the viking keeps a lookout in its free time - the floor of one of the village's towers (see
		/// VillageLookout), when it isn't raining, no other viking of the village is up one and it hasn't kept one in the
		/// last LookoutRest seconds
		/// </summary>
		/// <param name="raining">Whether it's raining</param>
		/// <param name="spot">Where it stands</param>
		/// <returns>True when it can keep one</returns>
		private bool FindLookout(bool raining, out Vector3 spot)
		{
			spot = Vector3.zero;
			if (raining || Time.time < lookoutAgainAt || OtherDoing(LookoutKey))
			{
				return(false);
			}
			return(VillageLookout.Pick(village, out spot));
		}

		/// <summary>
		/// Picks what the viking says to a player who talks to it while it keeps a lookout
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <returns>The line, or null when it isn't keeping a lookout</returns>
		private string LookoutAnswer(string player)
		{
			return((job is LookoutJob) ? LookoutSpeech.Answer(player) : null);
		}

		/// <summary>
		/// Works out what the viking sees out past the village from a tower - the nearest enemy within LookoutSight that
		/// fights back, or else the nearest wild animal that doesn't, like a deer or a boar that isn't alerted (see
		/// FightsBack)
		/// </summary>
		/// <param name="from">Where it looks from</param>
		/// <param name="name">The name of what it sees, as the game shows it</param>
		/// <returns>What it sees</returns>
		private LookoutSpeech.Sight LookOut(Vector3 from, out string name)
		{
			name = "";
			Character enemy = null;
			Character animal = null;
			float enemyNear = LookoutSight;
			float animalNear = LookoutSight;
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character.IsDead() || character.IsPlayer() || character.IsTamed() || village.Contains(character.transform.position))
				{
					continue;
				}
				float distance = Vector3.Distance(from, character.transform.position);
				if (distance > LookoutSight)
				{
					continue;
				}
				if (!FightsBack(character))
				{
					if (distance < animalNear)
					{
						animal = character;
						animalNear = distance;
					}
				}
				else if (BaseAI.IsEnemy(humanoid, character) && distance < enemyNear)
				{
					enemy = character;
					enemyNear = distance;
				}
			}
			if (enemy != null)
			{
				name = enemy.GetHoverName();
				return(LookoutSpeech.Sight.Enemy);
			}
			if (animal != null)
			{
				name = animal.GetHoverName();
				return(LookoutSpeech.Sight.Animal);
			}
			return(LookoutSpeech.Sight.Nothing);
		}

		/// <summary>
		/// Climbing one of the village's towers and standing a while on its floor, looking out over the land and saying
		/// what it sees now and then, one viking of the village at a time
		/// </summary>
		private class LookoutJob : Job
		{
			private readonly Vector3 spot;
			private float giveUpAt;
			private float until = -1f;
			private float nextLook;
			private float nextTalk;
			private float nextRenew;
			private bool spoken;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="spot">The middle of the tower's floor</param>
			public LookoutJob(VillageLife owner, Vector3 spot) : base(owner)
			{
				this.spot = spot;
			}

			/// <summary>
			/// Notes that the viking is keeping a lookout, so no other viking of the village starts to
			/// </summary>
			public override void Begin()
			{
				life.SetDoing(LookoutKey, true);
				nextRenew = Time.time + ClaimRenew;
				giveUpAt = Time.time + LookoutClimbTime;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name, and whether it's still on the way up</returns>
			public override string Describe()
			{
				return("Lookout" + ((until < 0f) ? ", on the way up" : ""));
			}

			/// <summary>
			/// Checks whether the viking stands on the tower's floor
			/// </summary>
			/// <returns>True when it does</returns>
			private bool Up()
			{
				Vector3 position = life.transform.position;
				return(Utils.DistanceXZ(position, spot) <= LookoutReach && position.y >= spot.y - LookoutBelow);
			}

			/// <summary>
			/// Climbs up to the tower's floor, then stands there, looking out away from the village's middle and turning
			/// now and then, and saying what it sees
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has stood long enough, or when it can't get up</returns>
			public override bool Tick(float dt)
			{
				if (Time.time >= nextRenew)
				{
					life.SetDoing(LookoutKey, true);
					nextRenew = Time.time + ClaimRenew;
				}
				if (until < 0f)
				{
					if (Up())
					{
						until = Time.time + Random.Range(LookoutTimeMin, LookoutTimeMax);
						nextTalk = Time.time + Random.Range(LookoutSpeech.FirstLineMin, LookoutSpeech.FirstLineMax);
						life.ai.StopMoving();
						return(false);
					}
					if (Time.time >= giveUpAt)
					{
						return(true);
					}
					// Its walking counts it there once it's near the floor seen from above, which it can be standing under
					// the tower, so it goes on walking to the floor itself until it's up
					if (life.Go(dt, spot, 0.3f, false))
					{
						if (life.moveFailed)
						{
							return(true);
						}
						life.ai.MoveTo(dt, spot, 0.3f, false);
					}
					return(false);
				}
				life.ai.StopMoving();
				if (Time.time >= nextLook)
				{
					nextLook = Time.time + Random.Range(4f, 8f);
					Vector3 outward = spot - life.village.Farm;
					outward.y = 0f;
					if (outward.sqrMagnitude < 0.01f)
					{
						outward = Vector3.forward;
					}
					life.ai.LookTowards(Quaternion.Euler(0f, Random.Range(-70f, 70f), 0f) * outward.normalized);
				}
				if (Time.time >= nextTalk)
				{
					nextTalk = Time.time + Random.Range(LookoutSpeech.TalkGapMin, LookoutSpeech.TalkGapMax);
					// Its first line up there it always says, and the rest now and then
					if (!spoken || Random.value < LookoutSpeech.TalkChance)
					{
						spoken = true;
						LookoutSpeech.Sight sight = life.LookOut(spot, out string seen);
						bool evening = (EnvMan.instance != null && EnvMan.instance.GetDayFraction() >= LookoutEvening);
						VikingSpeech.Say(life.humanoid, LookoutSpeech.Talk(sight, seen, evening), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
					}
				}
				return(Time.time >= until);
			}

			/// <summary>
			/// Notes it's no longer keeping a lookout, and when it may keep one again
			/// </summary>
			public override void End()
			{
				life.SetDoing(LookoutKey, false);
				life.lookoutAgainAt = Time.time + LookoutRest;
			}
		}
	}
}
