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
		/// it can be and still swing at it, in meters, how long it steps toward the spot once walking has got it near
		/// before it starts from where it is, and the least and most it waits between one swing ending and the next, in
		/// seconds
		/// </summary>
		private const float TrainStand = 1.5f;
		private const float TrainFront = 0.6f;
		private const float TrainReach = 2.5f;
		private const float TrainCloseIn = 3f;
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
		/// NPC viking or a visitor, isn't wounded, has a melee weapon to train with (see VikingCore.HasSparringWeapon),
		/// hasn't trained in the last TrainRest seconds and no other viking of the village is training
		/// </summary>
		/// <returns>The dummy, or null when it doesn't train now</returns>
		private Character FindTrainingDummy()
		{
			if (Peaceful() || IsTraveler() || Wounded() || Time.time < trainAgainAt || OtherDoing(TrainingKey) || viking == null || !viking.HasSparringWeapon())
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
			private float closingSince = -1f;
			private float nextSwing;
			private float nextRenew;

			/// <summary>
			/// How many swings it tried and how many started, and why it stopped, for the log
			/// </summary>
			private int tried;
			private int swung;
			private string stopped = "it was interrupted";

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
				if (dummy == null || dummy.IsDead())
				{
					return(Stop("the dummy is gone"));
				}
				if (IsNight() || IsDusk())
				{
					return(Stop("it's dusk"));
				}
				if (life.Wounded())
				{
					return(Stop("it's wounded"));
				}
				if (Time.time >= nextRenew)
				{
					life.SetDoing(TrainingKey, true);
					nextRenew = Time.time + ClaimRenew;
				}
				// The dummy never turns, so the viking spars from in front of it, where its blows land
				Vector3 at = dummy.transform.position;
				Vector3 front = at + dummy.transform.forward * TrainStand;
				bool away = ((until < 0f) || Utils.DistanceXZ(at, life.transform.position) > TrainReach);
				if (away && !Approach(dt, front))
				{
					return(life.moveFailed && Stop("it couldn't get in front of the dummy"));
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
					Plugin.Log.LogInfo("Training: " + life.LogName() + " starts sparring with the dummy at " + at.ToString("F1") + ", " + Utils.DistanceXZ(at, life.transform.position).ToString("F1") + "m from it, wielding " + Wielding());
				}
				if (Time.time >= until)
				{
					TestLog.Count("Work done", "training sessions");
					return(Stop("its time was up"));
				}
				life.mover = "sparring with the training dummy";
				life.ai.StopMoving();
				life.Face(at);
				life.ai.LookAt(dummy.GetCenterPoint());
				if (Time.time >= nextSwing && !life.humanoid.InAttack())
				{
					tried++;
					if (life.humanoid.StartAttack(dummy, false))
					{
						swung++;
						nextSwing = Time.time + Random.Range(SwingGapMin, SwingGapMax);
					}
				}
				return(false);
			}

			/// <summary>
			/// Notes why the viking stops training, for the log
			/// </summary>
			/// <param name="why">Why</param>
			/// <returns>True, ending the job</returns>
			private bool Stop(string why)
			{
				stopped = why;
				return(true);
			}

			/// <summary>
			/// Names what the viking holds in its right hand, for the log
			/// </summary>
			/// <returns>The item's prefab name, or "nothing"</returns>
			private string Wielding()
			{
				ItemDrop.ItemData right = life.humanoid.m_rightItem;
				return((right != null && right.m_dropPrefab != null) ? right.m_dropPrefab.name : "nothing");
			}

			/// <summary>
			/// Walks the viking to its spot in front of the dummy - along its path until it's as near as walking gets it,
			/// then stepping straight onto the spot, within TrainFront, for up to TrainCloseIn seconds, and starting from
			/// wherever it got to then
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="front">The spot</param>
			/// <returns>True once it's there</returns>
			private bool Approach(float dt, Vector3 front)
			{
				float off = Utils.DistanceXZ(front, life.transform.position);
				if (off <= TrainFront)
				{
					closingSince = -1f;
					return(true);
				}
				// Walking counts as there within ArriveReach of the spot, farther than it stands to spar
				if (off > ArriveReach)
				{
					closingSince = -1f;
					life.mover = "walking to the training dummy";
					life.Go(dt, front, TrainFront, false);
					return(false);
				}
				if (closingSince < 0f)
				{
					closingSince = Time.time;
				}
				if (Time.time - closingSince >= TrainCloseIn)
				{
					closingSince = -1f;
					return(true);
				}
				life.mover = "stepping in front of the training dummy";
				life.walkedThisUpdate = true;
				life.ai.MoveTowards(front - life.transform.position, false);
				return(false);
			}

			/// <summary>
			/// Stops sparring, so the viking sheathes its weapon again, lets go of its mark as the one training and waits
			/// TrainRest before it trains again
			/// </summary>
			public override void End()
			{
				if (until >= 0f)
				{
					Plugin.Log.LogInfo("Training: " + life.LogName() + " stops sparring because " + stopped + ", after " + swung + " swings of " + tried + " tried, wielding " + Wielding());
				}
				else
				{
					Plugin.Log.LogInfo("Training: " + life.LogName() + " stops training before it got to the dummy, because " + stopped + ", at " + life.transform.position.ToString("F1") + ((dummy != null) ? ", " + Utils.DistanceXZ(dummy.transform.position, life.transform.position).ToString("F1") + "m from the dummy" : ""));
				}
				life.sparring = null;
				life.SetDoing(TrainingKey, false);
				life.trainAgainAt = Time.time + TrainRest;
			}
		}
	}
}
