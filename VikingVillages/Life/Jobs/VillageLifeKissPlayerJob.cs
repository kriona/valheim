using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A viking going up to a player who knows it well and leaned in to kiss it, and kissing them back (see KissPlayer and
	/// KissPlayerJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Has the viking go up to a player and kiss them, dropping what it's doing - when it's out of a fight and the
		/// water, not sitting, and they're alive and within ShakeReach
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>True when it set off to</returns>
		private bool KissPlayer(Player player)
		{
			if (player == null || player.IsDead() || ai.m_targetCreature != null || humanoid.IsSwimming() || attachPoint != null || Utils.DistanceXZ(player.transform.position, transform.position) > ShakeReach)
			{
				return(false);
			}
			Interrupt("kissing a player");
			job = new KissPlayerJob(this, player);
			job.Begin();
			return(true);
		}

		/// <summary>
		/// Kissing a player - walking up to within ShakeWalkTo of them, stepping in until they're KissApart from each
		/// other or SpouseKissStepTime has passed, then kissing them (see VikingPoses.Kiss) and telling their client, so
		/// they lean in too (see PartnerEmotes.SendAgree), and standing still facing them while the kiss lasts - giving up
		/// when it hasn't got to them in ShakeGiveUp seconds, or they've gone twice ShakeReach off
		/// </summary>
		private class KissPlayerJob : Job
		{
			private readonly Player player;
			private float giveUpAt;
			private float stepUntil = -1f;
			private float kissedUntil = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="other">The player it kisses</param>
			public KissPlayerJob(VillageLife owner, Player other) : base(owner)
			{
				player = other;
			}

			/// <summary>
			/// Notes when it gives up getting to them
			/// </summary>
			public override void Begin()
			{
				giveUpAt = Time.time + ShakeGiveUp;
			}

			/// <summary>
			/// Finds the player it kisses
			/// </summary>
			/// <returns>Them</returns>
			public override Character Focus()
			{
				return(player);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Who it kisses</returns>
			public override string Describe()
			{
				return("Kiss " + ((player != null) ? player.GetPlayerName() : "a player") + ((kissedUntil < 0f) ? ", on the way" : ""));
			}

			/// <summary>
			/// Walks up to the player and steps in, kisses them, then stands facing them until the kiss is over
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once the kiss is over, or they're gone or it gave up</returns>
			public override bool Tick(float dt)
			{
				if (player == null || player.IsDead())
				{
					return(true);
				}
				if (kissedUntil >= 0f)
				{
					life.ai.StopMoving();
					life.Face(player.transform.position);
					return(Time.time >= kissedUntil);
				}
				float distance = Utils.DistanceXZ(player.transform.position, life.transform.position);
				if (Time.time >= giveUpAt || distance > ShakeReach * 2f)
				{
					return(true);
				}
				if (stepUntil < 0f)
				{
					if (distance > ShakeWalkTo + 0.3f)
					{
						life.Go(dt, player.transform.position, ShakeWalkTo, false);
						if (life.moveFailed)
						{
							life.moveFailed = false;
							return(true);
						}
						return(false);
					}
					stepUntil = Time.time + SpouseKissStepTime;
				}
				if (life.StepIn(player, KissApart, stepUntil, "stepping in to kiss a player"))
				{
					return(false);
				}
				life.ai.StopMoving();
				life.Face(player.transform.position);
				VikingPoses.Kiss(life.humanoid, player);
				PartnerEmotes.SendAgree(life.humanoid, player, PlayerPoses.KissCommand);
				kissedUntil = Time.time + KissPose.Duration;
				Plugin.Log.LogInfo("Emotes: " + life.LogName() + " kisses " + player.GetPlayerName() + ", " + distance.ToString("F2") + "m from them");
				return(false);
			}
		}
	}
}
