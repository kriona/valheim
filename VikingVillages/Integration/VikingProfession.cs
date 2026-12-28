using System;

namespace VikingVillages
{
	/// <summary>
	/// A profession for a city's Vikings, for another mod to describe and add (see VikingApi.AddProfession). Set what's
	/// different from the usual before adding it, since it's read once
	/// </summary>
	/// <remarks>
	/// Mods are built against these members, so they're kept the way VikingApi's are
	/// </remarks>
	public sealed class VikingProfession
	{
		/// <summary>
		/// Describes a profession
		/// </summary>
		/// <param name="id">An ID that never changes, starting with your mod's name and a dot, like "mymod.potter" - only
		/// letters, digits, dots, dashes and underscores</param>
		/// <param name="name">What's shown after the name of a Viking of it, like "Potter"</param>
		public VikingProfession(string id, string name)
		{
			Id = id;
			Name = name;
		}

		/// <summary>
		/// The profession's ID
		/// </summary>
		public string Id { get; }

		/// <summary>
		/// The profession's name
		/// </summary>
		public string Name { get; }

		/// <summary>
		/// How many of it each new city has, from 1 to 4
		/// </summary>
		public int Count { get; set; } = 1;

		/// <summary>
		/// Whether they're PC Vikings, who fight, or NPC Vikings, who stay home and run from danger
		/// </summary>
		public VikingKinds Who { get; set; } = VikingKinds.NPC;

		/// <summary>
		/// The name of the city building they work in, like "Chapel", or null for none. They mind it when they have no work
		/// </summary>
		public string Building { get; set; }

		/// <summary>
		/// Whether they're up at 5:00 and at work from 6:00, rather than an hour later
		/// </summary>
		public bool RisesEarly { get; set; }

		/// <summary>
		/// How far their work takes them
		/// </summary>
		public VikingRange Range { get; set; } = VikingRange.City;

		/// <summary>
		/// The city's own chores they help with, with | between them
		/// </summary>
		public VikingChores Chores { get; set; } = VikingChores.None;
	}

	/// <summary>
	/// How far a city Viking's work takes them (see VikingProfession)
	/// </summary>
	/// <remarks>
	/// Other mods are built against the numbers, so a new one goes at the end with the next one
	/// </remarks>
	public enum VikingRange
	{
		/// <summary>
		/// Inside the walls
		/// </summary>
		City = 0,

		/// <summary>
		/// Inside the walls and out to the city's farms
		/// </summary>
		CityAndFarms = 1,

		/// <summary>
		/// Anywhere, out in the wilds too
		/// </summary>
		Anywhere = 2
	}

	/// <summary>
	/// A city's own chores that Vikings of an added profession can help with (see VikingProfession)
	/// </summary>
	/// <remarks>
	/// Other mods are built against the numbers, so a new one takes the next bit
	/// </remarks>
	[Flags]
	public enum VikingChores
	{
		/// <summary>
		/// None of them
		/// </summary>
		None = 0,

		/// <summary>
		/// Repairing the city's pieces, building back its fire and clearing snow
		/// </summary>
		Repairs = 1,

		/// <summary>
		/// Keeping the fires in wood, and building back broken pieces
		/// </summary>
		Fires = 2,

		/// <summary>
		/// Fueling the lights
		/// </summary>
		Lights = 4,

		/// <summary>
		/// Sorting the chests
		/// </summary>
		Chests = 8
	}
}
