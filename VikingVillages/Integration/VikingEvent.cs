using System;

namespace VikingVillages
{
	/// <summary>
	/// An event villages can have on a day, for another mod to describe and add (see VikingApi.AddEvent). Set what's
	/// different from the usual before adding it, since it's read once
	/// </summary>
	/// <remarks>
	/// Mods are built against these members, so they're kept the way VikingApi's are
	/// </remarks>
	public sealed class VikingEvent
	{
		/// <summary>
		/// Describes an event
		/// </summary>
		/// <param name="id">An ID that never changes, starting with your mod's name and a dot, like "mymod.feast" - only
		/// letters, digits, dots, dashes and underscores. The vv_event command takes it, and the event's cooldown is
		/// saved by it</param>
		/// <param name="name">Its name, for the log and debug text, like "Feast"</param>
		/// <param name="start">Starts it at a village, returning false when it can't start yet, to be asked again every 2
		/// seconds until the window closes. It's called only in the game that runs the village</param>
		public VikingEvent(string id, string name, Func<VikingVillage, bool> start)
		{
			Id = id;
			Name = name;
			Start = start;
		}

		/// <summary>
		/// The event's ID
		/// </summary>
		public string Id { get; }

		/// <summary>
		/// The event's name
		/// </summary>
		public string Name { get; }

		/// <summary>
		/// Starts it at a village, returning false when it can't start yet
		/// </summary>
		public Func<VikingVillage, bool> Start { get; }

		/// <summary>
		/// The chance a village has it on a day, above 0 and up to 1
		/// </summary>
		public float Chance { get; set; } = 0.1f;

		/// <summary>
		/// How many days after it starts a village can have it again, from 1 for the next day
		/// </summary>
		public int CooldownDays { get; set; } = 6;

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
		/// The time of day it can start from, from 0 at midnight to 1. Dawn is 0.25 and noon 0.5
		/// </summary>
		public float WindowStart { get; set; } = 0.25f;

		/// <summary>
		/// The time of day it's missed at when it couldn't start before. Nightfall is 0.75
		/// </summary>
		public float WindowEnd { get; set; } = 0.75f;
	}
}
