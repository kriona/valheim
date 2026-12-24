using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Strolling about the village (see StrollJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Strolling to a random spot in the village
		/// </summary>
		private class StrollJob : Job
		{
			private Vector3 target;
			private bool hasTarget;

			/// <summary>
			/// How many spots it picks at most to find one that isn't past a city's gates at night (see PastGatesTonight)
			/// </summary>
			private const int StrollTries = 6;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			public StrollJob(VillageLife owner) : base(owner)
			{
			}

			/// <summary>
			/// Picks where it strolls to - not past a city's gates at night (see PastGatesTonight)
			/// </summary>
			public override void Begin()
			{
				long start = PerfLog.Start();
				hasTarget = false;
				for (int i = 0; i < StrollTries && !hasTarget; i++)
				{
					if (!life.village.RandomOpenSpot(out target))
					{
						break;
					}
					hasTarget = !life.PastGatesTonight(target);
				}
				PerfLog.End(PerfLog.FindGroup, "stroll: an open spot", start);
			}

			/// <summary>
			/// Walks there
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's there, or when it can't get there</returns>
			public override bool Tick(float dt)
			{
				return(!hasTarget || life.Go(dt, target, 1f, false));
			}
		}
	}
}
