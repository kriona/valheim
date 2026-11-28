using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Dancing with a player (see DanceJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The most a viking dances with a player, in seconds, how long after the player stops it stops at most, so the
		/// dancers don't all stop at once, and how far off the player can get before it stops, in meters
		/// </summary>
		private const float DanceMost = 180f;
		private const float DanceLinger = 1.5f;
		private const float DanceLeave = 15f;

		/// <summary>
		/// Dancing where it stands, facing a player dancing, the way they dance, until they stop
		/// </summary>
		private class DanceJob : Job
		{
			private readonly Player player;
			private readonly string kind;
			private float stopAt = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="dancer">The player</param>
			/// <param name="dance">The dance - dance, headbang or vibe</param>
			public DanceJob(VillageLife owner, Player dancer, string dance) : base(owner)
			{
				player = dancer;
				kind = dance;
			}

			/// <summary>
			/// Turns to the player and starts dancing
			/// </summary>
			public override void Begin()
			{
				if (player != null)
				{
					life.Face(player.GetEyePoint());
				}
				VikingPoses.Emote(life.humanoid, kind);
			}

			/// <summary>
			/// Dances on, facing the player, until a moment after they stop, or they leave, or it has danced DanceMost
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it stops</returns>
			public override bool Tick(float dt)
			{
				if (player == null || player.IsDead() || Utils.DistanceXZ(player.transform.position, life.transform.position) > DanceLeave || Time.time - StartedAt > DanceMost)
				{
					return(true);
				}
				// Something else ended its dance, like being bumped into moving
				if (VikingPoses.CurrentEmote(life.humanoid) != kind)
				{
					return(true);
				}
				life.ai.StopMoving();
				if (PlayerDoing(player, kind))
				{
					stopAt = -1f;
					return(false);
				}
				if (stopAt < 0f)
				{
					stopAt = Time.time + Random.Range(0f, DanceLinger);
				}
				return(Time.time >= stopAt);
			}

			/// <summary>
			/// Stops dancing
			/// </summary>
			public override void End()
			{
				VikingPoses.EndEmote(life.humanoid, kind);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>The description</returns>
			public override string Describe()
			{
				return("Dance with " + ((player != null) ? player.GetPlayerName() : "a player"));
			}
		}
	}
}
