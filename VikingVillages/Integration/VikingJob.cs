using System;

namespace VikingVillages
{
	/// <summary>
	/// A job Vikings can do, for another mod to describe and add (see VikingApi.AddJob). Set what's different from the
	/// usual before adding it, since it's read once
	/// </summary>
	/// <remarks>
	/// Mods are built against these members, so they're kept the way VikingApi's are
	/// </remarks>
	public sealed class VikingJob
	{
		/// <summary>
		/// Describes a job
		/// </summary>
		/// <param name="id">An ID that never changes, starting with your mod's name and a dot, like "mymod.sweep" - only
		/// letters, digits, dots, dashes and underscores</param>
		/// <param name="name">What a Viking at it is shown to be doing, under their name, like "sweep"</param>
		/// <param name="find">Looks for work for a Viking, returning true when there's some for them to start on. Note what
		/// it is in the worker's Data, and claim it so no other Viking takes it. It's called often, so keep it quick</param>
		/// <param name="work">Carries the work on a step at a time, called many times a second until it returns true, for
		/// done</param>
		public VikingJob(string id, string name, Func<VikingWorker, bool> find, Func<VikingWorker, bool> work)
		{
			Id = id;
			Name = name;
			Find = find;
			Work = work;
		}

		/// <summary>
		/// The job's ID
		/// </summary>
		public string Id { get; }

		/// <summary>
		/// The job's name
		/// </summary>
		public string Name { get; }

		/// <summary>
		/// Looks for work for a Viking, returning true when there's some
		/// </summary>
		public Func<VikingWorker, bool> Find { get; }

		/// <summary>
		/// Carries the work on a step at a time, returning true once it's done
		/// </summary>
		public Func<VikingWorker, bool> Work { get; }

		/// <summary>
		/// Called as the work ends, whether it's done or something else came first, like a fight. The Viking gets up, puts
		/// away what they hold and lets go of what they claimed by themselves
		/// </summary>
		public Action<VikingWorker> Ended { get; set; }

		/// <summary>
		/// Who does it
		/// </summary>
		public VikingKinds Who { get; set; } = VikingKinds.Everyone;

		/// <summary>
		/// When they do it
		/// </summary>
		public VikingJobTime When { get; set; } = VikingJobTime.AfterChores;

		/// <summary>
		/// The biomes of the villages that have it, with | between them
		/// </summary>
		public Heightmap.Biome Biomes { get; set; } = Heightmap.Biome.All;

		/// <summary>
		/// Whether villages have it
		/// </summary>
		public bool InVillages { get; set; } = true;

		/// <summary>
		/// Whether cities have it
		/// </summary>
		public bool InCities { get; set; } = true;

		/// <summary>
		/// The ID of the profession whose Vikings do it, one you've already added (see VikingApi.AddProfession), or null for
		/// anyone's
		/// </summary>
		public string Profession { get; set; }

		/// <summary>
		/// For a job done when idle, the chance a Viking with nothing to do looks for it, above 0 and up to 1
		/// </summary>
		public float Chance { get; set; } = 0.25f;

		/// <summary>
		/// How many seconds pass before the same Viking looks for it again, after finding none or ending it
		/// </summary>
		public float Pause { get; set; } = 30f;

		/// <summary>
		/// The most seconds a Viking spends on it at a time, so they still eat and see to the rest
		/// </summary>
		public float Longest { get; set; } = 300f;
	}

	/// <summary>
	/// When Vikings do an added job (see VikingJob). Fighting, eating, resting, quests and sleep always come first
	/// </summary>
	/// <remarks>
	/// Other mods are built against the numbers, so a new one goes at the end with the next one
	/// </remarks>
	public enum VikingJobTime
	{
		/// <summary>
		/// Ahead of the village's chores, in their work time
		/// </summary>
		BeforeChores = 0,

		/// <summary>
		/// Once there are no chores left for them, in their work time
		/// </summary>
		AfterChores = 1,

		/// <summary>
		/// Now and then when they have nothing to do, like strolling. Any work that comes up ends it
		/// </summary>
		WhenIdle = 2
	}
}
