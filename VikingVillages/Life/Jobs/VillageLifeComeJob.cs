using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Coming over to a player who waved the viking over, or is crying (see ComeJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How near a viking comes to a player who called it over, how far off it gives up on one who walks away, in
		/// meters, how far off it runs rather than walks, and how long it tries to get there, in seconds
		/// </summary>
		private const float ComeReach = 1.8f;
		private const float ComeGiveUp = 40f;
		private const float ComeRun = 10f;
		private const float ComeTimeout = 20f;

		/// <summary>
		/// Walking over to a player who waved it over and asking what they need - greeting one it doesn't know yet as it
		/// gets there, so it gets to know them - or comforting one crying or in despair, grieving with them for one of
		/// the village who died lately. It stays facing them ComeHold seconds, then goes back to its day
		/// </summary>
		private class ComeJob : Job
		{
			private readonly Player player;
			private readonly string fallen;
			private readonly bool comfort;
			private float until = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="caller">The player</param>
			/// <param name="dead">One of the village who died lately, missed with a player it comforts, or ""</param>
			/// <param name="comforting">True to comfort them, rather than ask what they need</param>
			public ComeJob(VillageLife owner, Player caller, string dead, bool comforting = false) : base(owner)
			{
				player = caller;
				fallen = dead ?? "";
				comfort = comforting;
			}

			/// <summary>
			/// Finds the player it's coming to, which it walks right up to
			/// </summary>
			/// <returns>The player</returns>
			public override Character Focus()
			{
				return(player);
			}

			/// <summary>
			/// Walks over to the player, then faces them for ComeHold seconds once it has said its piece
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has stayed long enough, or the player is gone, too far or out of reach</returns>
			public override bool Tick(float dt)
			{
				if (player == null || player.IsDead() || Utils.DistanceXZ(player.transform.position, life.transform.position) > ComeGiveUp)
				{
					return(true);
				}
				if (until < 0f)
				{
					float distance = Utils.DistanceXZ(player.transform.position, life.transform.position);
					if (distance > ComeReach)
					{
						if (Time.time - StartedAt > ComeTimeout)
						{
							return(true);
						}
						bool far = (distance > ComeRun);
						if (far)
						{
							life.Hurry();
						}
						life.Go(dt, player.transform.position, ComeReach, far);
						if (life.moveFailed)
						{
							return(true);
						}
						return(false);
					}
					until = Time.time + ComeHold;
					Arrive();
				}
				life.Face(player.GetEyePoint());
				return(Time.time >= until);
			}

			/// <summary>
			/// Says its piece as it gets to the player - comforting them, grieving with them for one of the village, or
			/// asking what they need, or greeting them as a stranger
			/// </summary>
			private void Arrive()
			{
				bool known = VikingSpeech.Knows(life.humanoid, player.GetPlayerID());
				playerLastNear[player.GetZDOID()] = Time.time;
				if (comfort)
				{
					if (fallen.Length > 0)
					{
						VikingPoses.Grieve(life.humanoid);
					}
					life.SayTo(life.ComfortLine(player, known, fallen));
					return;
				}
				if (!known)
				{
					life.Greet(player, ComeHold, false);
					return;
				}
				VikingPoses.Emote(life.humanoid, "wave");
				life.SayTo(EmoteSpeech.Pick(EmoteSpeech.ComeArrive, known, player.GetPlayerName()));
			}

			/// <summary>
			/// Describes the job for the debug hover text - walking over to the player, or standing with them
			/// </summary>
			/// <returns>The description</returns>
			public override string Describe()
			{
				string who = ((player != null) ? player.GetPlayerName() : "a player");
				string why = (comfort ? "Comfort " : "Come to ");
				return(why + who + ((until < 0f) ? ", walking over" : ", " + Mathf.Max(0f, until - Time.time).ToString("F0") + "s left"));
			}
		}
	}
}
