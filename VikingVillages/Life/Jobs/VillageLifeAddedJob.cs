using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Working at a job another mod added (see AddedJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Working at a job another mod added (see VikingJob), whose code says what the viking does each step (see
		/// VikingWorker)
		/// </summary>
		private class AddedJob : Job
		{
			private readonly AddedJobs.Entry entry;
			private readonly VikingWorker worker;

			/// <summary>
			/// Makes the job, taking on what its mod claimed as it found the work
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="added">The job as its mod described it</param>
			/// <param name="found">The viking as its mod found work for it</param>
			public AddedJob(VillageLife owner, AddedJobs.Entry added, VikingWorker found) : base(owner)
			{
				entry = added;
				worker = found;
			}

			/// <summary>
			/// The job's name, as its mod gives it
			/// </summary>
			public string Name => entry.Name;

			/// <summary>
			/// Whether it's done when idle, so any work that comes up takes its place
			/// </summary>
			public bool Idles => (entry.When == VikingJobTime.WhenIdle);

			/// <summary>
			/// Starts the work
			/// </summary>
			public override void Begin()
			{
				worker.Start(Time.time);
			}

			/// <summary>
			/// Has the mod carry the work on, standing still unless it walks the viking - until it's done, its time runs out
			/// or the viking's day moves on
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's over</returns>
			public override bool Tick(float dt)
			{
				if (worker.WorkedFor >= entry.Longest || !life.AddedWorkTime(entry.When))
				{
					return(true);
				}
				worker.Step(dt);
				bool done = AddedJobs.All.Work(entry, worker);
				if (!worker.Walked)
				{
					life.ai.StopMoving();
					Worked();
				}
				return(done);
			}

			/// <summary>
			/// Tells the mod the work is over, and gets the viking up
			/// </summary>
			public override void End()
			{
				worker.End(false);
				AddedJobs.All.End(entry, worker);
				worker.End(true);
				life.AddedStandUp();
				life.addedChest = null;
				life.PauseAdded(entry);
			}

			/// <summary>
			/// Checks whether the viking sits at the work
			/// </summary>
			/// <returns>True while it does</returns>
			public override bool Sitting()
			{
				return(life.AddedSitting());
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name</returns>
			public override string Describe()
			{
				return(entry.Name);
			}
		}
	}
}
