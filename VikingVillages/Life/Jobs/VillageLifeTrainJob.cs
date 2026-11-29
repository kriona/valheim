using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Training on the village's training dummy (see TrainJob and VillageTraining)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How likely training is when the viking picks what to do with no work to do (see the other day jobs' weights),
		/// how long it trains, and how long before it trains again, in seconds
		/// </summary>
		private const float TrainWeight = 15f;
		private const float TrainSeconds = 180f;
		private const float TrainRest = 600f;

		/// <summary>
		/// How far in front of the dummy the viking stands to train, how near that spot it starts, how far from the dummy
		/// it can be and still swing at it, in meters, and the least and most it waits between one swing ending and the
		/// next, in seconds
		/// </summary>
		private const float TrainStand = 1.5f;
		private const float TrainFront = 0.6f;
		private const float TrainReach = 2.5f;
		private const float SwingGapMin = 0.4f;
		private const float SwingGapMax = 1.5f;

		/// <summary>
		/// The training dummy the viking spars with while it trains, or null
		/// </summary>
		private Character sparring;

		/// <summary>
		/// When the viking may next train, in Time.time
		/// </summary>
		private float trainAgainAt;

		/// <summary>
		/// Gets the training dummy the viking spars with, which it wields its melee weapon against and blocks the blows of
		/// (see VikingCore.SparringWeapon)
		/// </summary>
		/// <returns>The dummy, or null while it isn't training</returns>
		public Character SparringPartner()
		{
			return((sparring != null && !sparring.IsDead()) ? sparring : null);
		}

		/// <summary>
		/// Finds the village's training dummy for a PC viking to train on in its free time - when it isn't a peaceful
		/// NPC viking or a visitor, isn't wounded, hasn't trained in the last TrainRest seconds and no other viking of the
		/// village is training
		/// </summary>
		/// <returns>The dummy, or null when it doesn't train now</returns>
		private Character FindTrainingDummy()
		{
			if (Peaceful() || IsTraveler() || Wounded() || Time.time < trainAgainAt || OtherDoing(TrainingKey))
			{
				return(null);
			}
			return(VillageTraining.DummyOf(village));
		}

		/// <summary>
		/// Training on the village's training dummy - walking to the spot TrainStand in front of it, then sparring with it
		/// for TrainSeconds with the melee weapon it would fight it with, walking back in front of it should it be knocked
		/// past TrainReach, swinging whenever it's within TrainReach and its
		/// last swing is done, and raising its shield against the dummy's blows, as each swing raises the weapon's skill and
		/// each block its Blocking. One viking trains at a time, by day, stopping at dusk, once it's wounded or when the
		/// dummy is gone
		/// </summary>
		private class TrainJob : Job
		{
			private readonly Character dummy;
			private float until = -1f;
			private float nextSwing;
			private float nextRenew;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="target">The village's dummy</param>
			public TrainJob(VillageLife owner, Character target) : base(owner)
			{
				dummy = target;
			}

			/// <summary>
			/// Finds the dummy it trains on
			/// </summary>
			/// <returns>The dummy</returns>
			public override Character Focus()
			{
				return(dummy);
			}

			/// <summary>
			/// Notes that the viking is training, so no other viking of the village starts to
			/// </summary>
			public override void Begin()
			{
				life.SetDoing(TrainingKey, true);
				nextRenew = Time.time + ClaimRenew;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				string left = ((until >= 0f) ? ", " + Mathf.Max(0f, until - Time.time).ToString("F0") + "s left" : "");
				return("Train on the dummy at " + ((dummy != null) ? dummy.transform.position.ToString("F0") : "nowhere") + left);
			}

			/// <summary>
			/// Walks to the dummy, then spars with it until the time's up
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's done, or it stops</returns>
			public override bool Tick(float dt)
			{
				if (dummy == null || dummy.IsDead() || IsNight() || IsDusk() || life.Wounded())
				{
					return(true);
				}
				if (Time.time >= nextRenew)
				{
					life.SetDoing(TrainingKey, true);
					nextRenew = Time.time + ClaimRenew;
				}
				// The dummy never turns, so the viking spars from in front of it, where its blows land
				Vector3 at = dummy.transform.position;
				Vector3 front = at + dummy.transform.forward * TrainStand;
				bool away = ((until < 0f) ? Utils.DistanceXZ(front, life.transform.position) > TrainFront : Utils.DistanceXZ(at, life.transform.position) > TrainReach);
				if (away)
				{
					life.mover = "walking to the training dummy";
					life.Go(dt, front, TrainFront / 2f, false);
					return(life.moveFailed);
				}
				if (until < 0f)
				{
					until = Time.time + TrainSeconds;
					nextSwing = Time.time + SwingGapMax;
					life.sparring = dummy;
					if (life.viking != null)
					{
						life.viking.EquipWeapon();
					}
				}
				if (Time.time >= until)
				{
					TestLog.Count("Work done", "training sessions");
					return(true);
				}
				life.mover = "sparring with the training dummy";
				life.ai.StopMoving();
				life.Face(at);
				life.ai.LookAt(dummy.GetCenterPoint());
				if (Time.time >= nextSwing && !life.humanoid.InAttack() && life.humanoid.StartAttack(dummy, false))
				{
					nextSwing = Time.time + Random.Range(SwingGapMin, SwingGapMax);
				}
				return(false);
			}

			/// <summary>
			/// Stops sparring, so the viking sheathes its weapon again, lets go of its mark as the one training and waits
			/// TrainRest before it trains again
			/// </summary>
			public override void End()
			{
				life.sparring = null;
				life.SetDoing(TrainingKey, false);
				life.trainAgainAt = Time.time + TrainRest;
			}
		}
	}
}
