using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Shutting the gate of a city's refinery when it's left open (see RefineryGateJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Finds a refinery's gate in the viking's city that's been left open with nobody inside (see
		/// RefineryRoom.LeftOpen)
		/// </summary>
		/// <returns>The job, or null when there's none to shut</returns>
		private Job FindRefineryGateWork()
		{
			if (village == null || !village.IsCity())
			{
				return(null);
			}
			foreach (RefineryRooms.Room room in RefineryRooms.All())
			{
				if (room.Refinery == null || room.Gate == null || room.Gate.m_nview == null || !room.Gate.m_nview.IsValid() || !RefineryRoom.LeftOpen(room.OpenSince, Time.time))
				{
					continue;
				}
				ZDOID id = room.Gate.m_nview.GetZDO().m_uid;
				if (village.OwnsPiece(room.Gate.transform.position) && !Avoided(id) && ClaimWork(id))
				{
					return(new RefineryGateJob(this, room.Gate, room.GateStand()));
				}
			}
			return(null);
		}

		/// <summary>
		/// Shutting a refinery's gate - walking to it and shutting it from outside
		/// </summary>
		private class RefineryGateJob : Job
		{
			private readonly Door gate;
			private readonly Vector3 stand;

			/// <summary>
			/// When the viking gives up on a gate held open by someone in its doorway, in Time.time seconds, or -1 before it
			/// has got there, and how long it waits
			/// </summary>
			private float giveUpAt = -1f;
			private const float HeldOpenTime = 10f;

			/// <summary>
			/// Makes the job, with the gate already claimed
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="target">The gate</param>
			/// <param name="outside">Where it stands to shut it</param>
			public RefineryGateJob(VillageLife owner, Door target, Vector3 outside) : base(owner)
			{
				gate = target;
				stand = outside;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>The description</returns>
			public override string Describe()
			{
				return("Shut the refinery's gate");
			}

			/// <summary>
			/// Walks to the gate and shuts it, unless someone has shut it or gone in since
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's shut, someone is inside, or the viking gave up on it</returns>
			public override bool Tick(float dt)
			{
				if (gate == null || !RefineryRooms.All().Exists((RefineryRooms.Room room) => room.Gate == gate && RefineryRoom.LeftOpen(room.OpenSince, Time.time)))
				{
					return(true);
				}
				if (!life.Go(dt, stand, ArriveReach, false))
				{
					return(false);
				}
				life.ai.StopMoving();
				if (life.moveFailed)
				{
					life.moveFailed = false;
					life.Avoid(gate.m_nview);
					return(true);
				}
				life.Face(gate.transform.position);
				if (giveUpAt < 0f)
				{
					giveUpAt = Time.time + HeldOpenTime;
				}
				if (!VikingDoors.ShutWhenClear(gate))
				{
					return(Time.time >= giveUpAt);
				}
				VikingPoses.Interact(life.humanoid);
				return(true);
			}
		}
	}
}
