using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A viking going up to someone and shaking their hand (see ShakeHandsJob and HandshakePose) - a city's Merchant after
	/// a trade, and its Jarl with the Dvergr envoy's Ambassador - and a viking holding still, facing one shaking its hand
	/// (see HoldForShake)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How near someone the viking walks before stepping in to shake their hand, in meters, and the most seconds it
		/// steps in for, until they're as far apart as their bodies have them stand (see HandshakePose.Apart), since
		/// something may keep them farther apart
		/// </summary>
		internal const float ShakeWalkTo = 1.5f;
		internal const float ShakeStepTime = 2f;

		/// <summary>
		/// How far off someone can be for the viking to go and shake their hand, in meters, and how long it tries to get
		/// to them before giving up, in seconds
		/// </summary>
		private const float ShakeReach = 8f;
		private const float ShakeGiveUp = 15f;

		/// <summary>
		/// How long a viking having its hand shaken holds still once it was last told to, in seconds - the one shaking it
		/// tells it every update
		/// </summary>
		private const float ShakeHoldTime = 0.5f;

		/// <summary>
		/// The one going to shake this viking's hand or shaking it, and until when it holds still facing them, in
		/// Time.time seconds
		/// </summary>
		private Character shakenBy;
		private float shakenUntil;

		/// <summary>
		/// Has the viking go up to someone and shake their hand, dropping what it's doing - when it's up on its feet, out of
		/// a fight and the water, and they're alive and within ShakeReach
		/// </summary>
		/// <param name="partner">Who it shakes hands with</param>
		/// <param name="why">What it shakes their hand for, for the log, like "after a trade"</param>
		/// <returns>True when it set off to</returns>
		internal bool ShakeHandsWith(Character partner, string why)
		{
			if (partner == null || partner.IsDead() || humanoid == null || humanoid.IsDead() || nview == null || !nview.IsValid() || !nview.IsOwner())
			{
				return(false);
			}
			if (ai.m_targetCreature != null || humanoid.IsSwimming() || attachPoint != null || Utils.DistanceXZ(partner.transform.position, transform.position) > ShakeReach)
			{
				return(false);
			}
			Interrupt("shaking hands " + why);
			// It stops standing facing a player whose trade it held still for, to go up to them
			if (greeting == partner)
			{
				greeting = null;
			}
			job = new ShakeHandsJob(this, partner, why);
			job.Begin();
			return(true);
		}

		/// <summary>
		/// Checks whether the viking is going to shake hands with someone or shaking them
		/// </summary>
		/// <param name="partner">Who with</param>
		/// <returns>True when it is</returns>
		internal bool ShakesHandsWith(Character partner)
		{
			return(partner != null && job is ShakeHandsJob shaking && shaking.With(partner));
		}

		/// <summary>
		/// Checks whether the viking is going to shake hands with someone, shaking them, having its hand shaken, or going
		/// to kiss a player or kissing them (see KissPlayerJob) - which keeps it where it is rather than walking back into
		/// its village or out of a pen, for the few seconds it takes
		/// </summary>
		/// <returns>True when it is</returns>
		private bool Shaking()
		{
			return(job is ShakeHandsJob || job is KissPlayerJob || (shakenBy != null && Time.time < shakenUntil));
		}

		/// <summary>
		/// Has the viking hold still, facing one going to shake its hand or shaking it, for ShakeHoldTime more
		/// </summary>
		/// <param name="by">The one shaking its hand</param>
		internal void HoldForShake(Character by)
		{
			shakenBy = by;
			shakenUntil = Time.time + ShakeHoldTime;
		}

		/// <summary>
		/// Keeps the viking still, facing the one shaking its hand, in place of its AI and its life - letting go once they
		/// stop telling it to, or it's fighting or swimming
		/// </summary>
		/// <returns>True while it holds still</returns>
		private bool UpdateShaken()
		{
			if (shakenBy == null || Time.time >= shakenUntil || shakenBy.IsDead() || ai.m_targetCreature != null || humanoid.IsSwimming())
			{
				shakenBy = null;
				return(false);
			}
			mover = "having their hand shaken";
			Face(shakenBy.transform.position);
			return(true);
		}

		/// <summary>
		/// Shaking hands with someone - walking up to within ShakeWalkTo of them and stepping in until they're as far apart
		/// as their bodies have them stand (see HandshakePose.Apart), or for ShakeStepTime, then shaking their hand (see HandshakePose) and standing facing them while it lasts - giving up
		/// when it hasn't got to them in ShakeGiveUp seconds, or they've gone twice ShakeReach off. A viking or one of the
		/// Dvergr it goes to holds still facing it from the start (see HoldForShake and EnvoyLife.HoldForShake)
		/// </summary>
		private class ShakeHandsJob : Job
		{
			private readonly Character partner;
			private readonly string why;
			private float giveUpAt;
			private float stepUntil = -1f;
			private float shookUntil = -1f;

			/// <summary>
			/// Whether it has had its first tick, and why it stopped before shaking hands, for the log
			/// </summary>
			private bool ticked;
			private string stoppedFor;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="other">Who it shakes hands with</param>
			/// <param name="reason">What it shakes their hand for, for the log</param>
			public ShakeHandsJob(VillageLife owner, Character other, string reason) : base(owner)
			{
				partner = other;
				why = reason;
			}

			/// <summary>
			/// Notes when it gives up getting to them
			/// </summary>
			public override void Begin()
			{
				giveUpAt = Time.time + ShakeGiveUp;
			}

			/// <summary>
			/// Checks whether it's someone's hand it shakes
			/// </summary>
			/// <param name="other">Who</param>
			/// <returns>True when it is</returns>
			public bool With(Character other)
			{
				return(other == partner);
			}

			/// <summary>
			/// Finds who it shakes hands with
			/// </summary>
			/// <returns>Them</returns>
			public override Character Focus()
			{
				return(partner);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Who it shakes hands with</returns>
			public override string Describe()
			{
				return("Shake hands with " + ((partner != null) ? TestLog.Name(partner) : "someone") + " " + why + ((shookUntil < 0f) ? ", on the way" : ""));
			}

			/// <summary>
			/// Walks up to them and steps in, shakes their hand, then stands facing them until the handshake is over
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once the handshake is over, or they're gone or it gave up</returns>
			public override bool Tick(float dt)
			{
				if (partner == null || partner.IsDead())
				{
					return(Stop("they're gone"));
				}
				if (!ticked)
				{
					ticked = true;
					Plugin.Log.LogInfo("City: " + life.LogName() + " sets off to shake hands with " + TestLog.Name(partner) + " " + why + ", " + Utils.DistanceXZ(partner.transform.position, life.transform.position).ToString("F2") + "m from them");
				}
				HoldPartner();
				if (shookUntil >= 0f)
				{
					life.Face(partner.transform.position);
					return(Time.time >= shookUntil);
				}
				float distance = Utils.DistanceXZ(partner.transform.position, life.transform.position);
				if (Time.time >= giveUpAt)
				{
					return(Stop("it gave up getting to them after " + (Time.time - StartedAt).ToString("F0") + "s, " + distance.ToString("F1") + "m from them"));
				}
				if (distance > ShakeReach * 2f)
				{
					return(Stop("they're " + distance.ToString("F0") + "m off"));
				}
				if (stepUntil < 0f)
				{
					if (distance > ShakeWalkTo + 0.3f)
					{
						life.Go(dt, partner.transform.position, ShakeWalkTo, false);
						if (life.moveFailed)
						{
							life.moveFailed = false;
							return(Stop("it can't get to them, " + distance.ToString("F1") + "m off"));
						}
						return(false);
					}
					stepUntil = Time.time + ShakeStepTime;
				}
				if (life.StepIn(partner, HandshakePose.Apart(life.humanoid, partner), stepUntil, "stepping in to shake hands", true))
				{
					return(false);
				}
				life.Face(partner.transform.position);
				if (!HandshakePose.Shake(life.humanoid, partner))
				{
					return(Stop("it has no handshake pose, or they aren't networked"));
				}
				shookUntil = Time.time + HandshakePose.Lasts(life.humanoid, partner);
				Plugin.Log.LogInfo("City: " + life.LogName() + " shakes hands with " + TestLog.Name(partner) + " " + why + ", " + distance.ToString("F2") + "m from them");
				TestLog.Count("City", "Handshakes");
				return(false);
			}

			/// <summary>
			/// Has a viking or one of the Dvergr it shakes hands with hold still facing it, when this client runs them
			/// </summary>
			private void HoldPartner()
			{
				VillageLife viking = partner.GetComponent<VillageLife>();
				if (viking != null && viking.nview != null && viking.nview.IsValid() && viking.nview.IsOwner())
				{
					viking.HoldForShake(life.humanoid);
				}
				EnvoyLife envoy = EnvoyLife.Of(partner);
				if (envoy != null)
				{
					envoy.HoldForShake(life.humanoid);
				}
			}

			/// <summary>
			/// Notes why it stopped before shaking hands, for the log as it ends
			/// </summary>
			/// <param name="reason">Why</param>
			/// <returns>True, so the job ends</returns>
			private bool Stop(string reason)
			{
				stoppedFor = reason;
				return(true);
			}

			/// <summary>
			/// Ends the handshake on every client, fading it away when it's cut short, and logs why it ended when it ended
			/// before they shook hands
			/// </summary>
			public override void End()
			{
				HandshakePose.End(life.humanoid);
				if (shookUntil < 0f)
				{
					Plugin.Log.LogInfo("City: " + life.LogName() + " stops going to shake hands with " + ((partner != null) ? TestLog.Name(partner) : "someone") + " " + why + " after " + (Time.time - StartedAt).ToString("F1") + "s, " + (ticked ? "" : "before it ever got to it, ") + "for " + (stoppedFor ?? life.stoppingFor ?? "something else"));
				}
			}
		}
	}
}
