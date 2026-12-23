using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Sitting down with a player sitting on the floor, or resting by the village's fire (see SitJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How long a viking sitting with a player stays sitting at least and at most, in seconds, and how far off the
		/// player can get before it gets up, in meters
		/// </summary>
		private const float SitLeast = 5f;
		private const float SitMost = 180f;
		private const float SitLeave = 6f;

		/// <summary>
		/// How far from its spot a viking that can't get there sits down anyway, in meters, and how long it tries to get
		/// there, in seconds
		/// </summary>
		private const float SitNearEnough = 3f;
		private const float SitWalkTimeout = 20f;

		/// <summary>
		/// Walking to a spot by a player and sitting down there on the floor with the player's sit, facing the way they
		/// face or the fire - beside a player sitting on the floor, or by the village's fire with one resting there - and
		/// getting up once they stop
		/// </summary>
		private class SitJob : Job
		{
			private readonly Player player;
			private readonly string emote;
			private readonly Vector3 spot;
			private readonly Vector3 facing;
			private readonly bool known;
			private bool sat;
			private float satAt;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="sitter">The player</param>
			/// <param name="what">The emote the player is doing, which the viking sits through - sit, relax or rest</param>
			/// <param name="at">Where it sits</param>
			/// <param name="toward">What it faces as it sits</param>
			/// <param name="knows">Whether it knows the player</param>
			public SitJob(VillageLife owner, Player sitter, string what, Vector3 at, Vector3 toward, bool knows) : base(owner)
			{
				player = sitter;
				emote = what;
				spot = at;
				facing = toward;
				known = knows;
			}

			/// <summary>
			/// Checks whether the viking is sitting, which rests it by a fire
			/// </summary>
			/// <returns>True once it has sat down</returns>
			public override bool Sitting()
			{
				return(sat);
			}

			/// <summary>
			/// Walks to its spot - or sits where it got to when it can't get there but is within SitNearEnough of it - then
			/// sits facing the way it should, saying something as it does, until the player stops sitting or resting or
			/// leaves, after SitLeast seconds at least and SitMost at most - or by a city's fire, at once when the city
			/// starts gathering in its taverns (see FiresideSpeech.InTaverns)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's done</returns>
			public override bool Tick(float dt)
			{
				if (player == null || player.IsDead() || Utils.DistanceXZ(player.transform.position, life.transform.position) > SitLeave + (sat ? 0f : ComeGiveUp))
				{
					return(true);
				}
				if (emote != "sit" && FiresideSpeech.InTaverns(life.village))
				{
					return(true);
				}
				if (!sat)
				{
					if (!PlayerDoing(player, emote) || Time.time - StartedAt > SitWalkTimeout)
					{
						return(true);
					}
					if (!life.Go(dt, spot, 0.5f, false))
					{
						return(false);
					}
					if (life.moveFailed && Utils.DistanceXZ(life.transform.position, spot) > SitNearEnough)
					{
						return(true);
					}
					life.moveFailed = false;
					life.Face(facing);
					VikingPoses.SetSitting(life.humanoid, true);
					sat = true;
					satAt = Time.time;
					life.SayTo(EmoteSpeech.Pick(((emote == "sit") ? EmoteSpeech.Sit : EmoteSpeech.Rest), known, player.GetPlayerName()));
					return(false);
				}
				life.ai.StopMoving();
				float sitting = Time.time - satAt;
				return(sitting >= SitMost || (sitting >= SitLeast && !PlayerDoing(player, emote)));
			}

			/// <summary>
			/// Gets the viking up off the floor
			/// </summary>
			public override void End()
			{
				if (sat)
				{
					VikingPoses.SetSitting(life.humanoid, false);
				}
			}

			/// <summary>
			/// Describes the job for the debug hover text - walking over, or sitting with the player
			/// </summary>
			/// <returns>The description</returns>
			public override string Describe()
			{
				return("Sit with " + ((player != null) ? player.GetPlayerName() : "a player") + (sat ? "" : ", walking over"));
			}
		}
	}
}
