using System;
using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// The jobs other mods add (see VikingApi.AddJob), which Vikings do along with the mod's own (see
	/// VillageLife.FindAddedWork). Each is run so an exception in its mod's code reaches no other job
	/// </summary>
	internal class AddedJobs
	{
		/// <summary>
		/// Every job added
		/// </summary>
		public static readonly AddedJobs All = new AddedJobs();

		/// <summary>
		/// A job as its mod described it when it was added
		/// </summary>
		internal sealed class Entry
		{
			public string Id;
			public string Name;
			public Func<VikingWorker, bool> Find;
			public Func<VikingWorker, bool> Work;
			public Action<VikingWorker> Ended;
			public VikingKinds Who;
			public VikingJobTime When;
			public Heightmap.Biome Biomes;
			public bool InVillages;
			public bool InCities;

			/// <summary>
			/// The profession whose vikings do it (see AddedProfessions), or None for anyone's
			/// </summary>
			public CityProfessions.Profession Profession;
			public float Chance;
			public float Pause;
			public float Longest;

			/// <summary>
			/// Whether its mod's code failed, so no viking does it until the game restarts
			/// </summary>
			public bool Broken;
		}

		/// <summary>
		/// The jobs, in the order they were added
		/// </summary>
		public readonly List<Entry> Jobs = new List<Entry>();

		/// <summary>
		/// Told of an exception a job's mod throws
		/// </summary>
		private readonly Action<Exception> failed;

		/// <summary>
		/// The professions a job can be for
		/// </summary>
		private readonly AddedProfessions professions;

		/// <summary>
		/// Makes a list of jobs
		/// </summary>
		/// <param name="failed">Told of an exception a job's mod throws, or null to write it to the log</param>
		/// <param name="professions">The professions a job can be for, or null for every one added</param>
		public AddedJobs(Action<Exception> failed = null, AddedProfessions professions = null)
		{
			this.failed = failed ?? VikingApi.Failed;
			this.professions = professions ?? AddedProfessions.All;
		}

		/// <summary>
		/// Adds a job
		/// </summary>
		/// <param name="added">The job as its mod describes it</param>
		/// <returns>Why it can't be added, or null once it's added</returns>
		public string Add(VikingJob added)
		{
			string problem = Problem(added);
			if (problem != null)
			{
				return(problem);
			}
			Jobs.Add(new Entry
			{
				Id = added.Id,
				Name = added.Name.Trim(),
				Find = added.Find,
				Work = added.Work,
				Ended = added.Ended,
				Who = added.Who,
				When = added.When,
				Biomes = added.Biomes,
				InVillages = added.InVillages,
				InCities = added.InCities,
				Profession = ((added.Profession != null) ? AddedProfessions.NumberOf(added.Profession) : CityProfessions.Profession.None),
				Chance = added.Chance,
				Pause = added.Pause,
				Longest = added.Longest
			});
			return(null);
		}

		/// <summary>
		/// Lists the jobs' IDs, for the server to compare with a joining player's (see AddedCheck)
		/// </summary>
		/// <returns>The IDs</returns>
		public List<string> Ids()
		{
			return(Jobs.ConvertAll((Entry job) => job.Id));
		}

		/// <summary>
		/// Lists the jobs a viking could do now, in the order they were added
		/// </summary>
		/// <param name="when">When it's looking for one</param>
		/// <param name="kind">What the viking is (see AddedLines.KindOf)</param>
		/// <param name="city">Whether it lives in a city</param>
		/// <param name="biome">Its village's biome</param>
		/// <param name="profession">Its profession in a city, or None</param>
		/// <returns>The jobs</returns>
		public List<Entry> For(VikingJobTime when, VikingKinds kind, bool city, Heightmap.Biome biome, CityProfessions.Profession profession = CityProfessions.Profession.None)
		{
			return(Jobs.FindAll((Entry job) => !job.Broken && job.When == when && (job.Profession == CityProfessions.Profession.None || job.Profession == profession) && AddedLines.Suits(job.Who, kind) && AddedEvents.Fits(job.Biomes, job.InVillages, job.InCities, city, biome)));
		}

		/// <summary>
		/// Has a job's mod look for work for a viking
		/// </summary>
		/// <param name="job">The job</param>
		/// <param name="worker">The viking</param>
		/// <returns>True when there's some</returns>
		public bool Find(Entry job, VikingWorker worker)
		{
			return(Run(job, job.Find, worker, false));
		}

		/// <summary>
		/// Has a job's mod carry a viking's work on
		/// </summary>
		/// <param name="job">The job</param>
		/// <param name="worker">The viking</param>
		/// <returns>True once it's done, or its mod's code failed</returns>
		public bool Work(Entry job, VikingWorker worker)
		{
			return(Run(job, job.Work, worker, true));
		}

		/// <summary>
		/// Tells a job's mod that a viking's work ended
		/// </summary>
		/// <param name="job">The job</param>
		/// <param name="worker">The viking</param>
		public void End(Entry job, VikingWorker worker)
		{
			if (job.Ended != null)
			{
				Run(job, (VikingWorker ended) =>
				{
					job.Ended(ended);
					return(true);
				}, worker, true);
			}
		}

		/// <summary>
		/// Runs a job's mod's code, leaving the job out from then on when it fails
		/// </summary>
		/// <param name="job">The job</param>
		/// <param name="code">The code</param>
		/// <param name="worker">The viking</param>
		/// <param name="otherwise">What's returned when it fails</param>
		/// <returns>What the code returned</returns>
		private bool Run(Entry job, Func<VikingWorker, bool> code, VikingWorker worker, bool otherwise)
		{
			try
			{
				return(code(worker));
			}
			catch (Exception e)
			{
				job.Broken = true;
				failed(e);
				return(otherwise);
			}
		}

		/// <summary>
		/// Finds what's wrong with a job
		/// </summary>
		/// <param name="added">The job</param>
		/// <returns>What's wrong, or null when it can be added</returns>
		private string Problem(VikingJob added)
		{
			if (added == null)
			{
				return("there's no job");
			}
			string idProblem = AddedIds.Problem(added.Id, Ids(), "a job", "mymod.sweep");
			if (idProblem != null)
			{
				return(idProblem);
			}
			if (string.IsNullOrWhiteSpace(added.Name))
			{
				return("it has no name");
			}
			if (added.Find == null || added.Work == null)
			{
				return("it needs both a way to find work and a way to do it");
			}
			if ((added.Who & VikingKinds.Everyone) == 0 || (added.Who & ~VikingKinds.Everyone) != 0)
			{
				return("it's for nobody who can do it");
			}
			if (!Enum.IsDefined(typeof(VikingJobTime), added.When))
			{
				return("it's never done");
			}
			if (!(added.Chance > 0f && added.Chance <= 1f))
			{
				return("its chance has to be above 0 and up to 1");
			}
			if (!(added.Pause >= 1f && added.Longest >= 1f))
			{
				return("its pause and its longest time have to be at least 1 second");
			}
			if ((!added.InVillages && !added.InCities) || !Array.Exists(VikingGear.Biomes, (BiomeGear gear) => (gear.Biome & added.Biomes) != 0))
			{
				return("no village could have it");
			}
			return((added.Profession != null) ? ProfessionProblem(added) : null);
		}

		/// <summary>
		/// Finds what's wrong with the profession a job is for
		/// </summary>
		/// <param name="added">The job, with a profession</param>
		/// <returns>What's wrong, or null when its vikings can do it</returns>
		private string ProfessionProblem(VikingJob added)
		{
			AddedProfessions.Entry profession = professions.WithId(added.Profession);
			if (profession == null)
			{
				return("there's no profession \"" + added.Profession + "\" - add it before its jobs");
			}
			if (!added.InCities)
			{
				return("it's for a profession, which only cities have, but cities don't have it");
			}
			if ((added.Who & (profession.NPC ? VikingKinds.NPC : VikingKinds.PC)) == 0)
			{
				return("the Vikings it's for never have the profession " + profession.Name);
			}
			return(null);
		}
	}
}
