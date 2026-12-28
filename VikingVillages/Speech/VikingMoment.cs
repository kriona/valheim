using System;

namespace VikingVillages
{
	/// <summary>
	/// The moments a line can be added for (see VikingApi.AddLine). The placeholders a line can use are listed for each
	/// </summary>
	/// <remarks>
	/// Other mods are built against the numbers, so a new moment goes at the end with the next one
	/// </remarks>
	public enum VikingMoment
	{
		/// <summary>
		/// They greet a player they've never met, and add their own name after the line - {village}
		/// </summary>
		FirstMeeting = 0,

		/// <summary>
		/// They greet a player they know by day - {player}, {village}
		/// </summary>
		GreetDay = 1,

		/// <summary>
		/// They greet a player they know at night - {player}, {village}
		/// </summary>
		GreetNight = 2,

		/// <summary>
		/// A player they know talks to them by day - {player}, {village}
		/// </summary>
		ChatDay = 3,

		/// <summary>
		/// A player they know talks to them at night - {player}, {village}
		/// </summary>
		ChatNight = 4,

		/// <summary>
		/// A player talks to them in a fight
		/// </summary>
		Busy = 5,

		/// <summary>
		/// A player talks to them while they swim
		/// </summary>
		Swimming = 6,

		/// <summary>
		/// A player talks to them while they're in bed
		/// </summary>
		Sleepy = 7,

		/// <summary>
		/// A player names them - {name}
		/// </summary>
		Named = 8,

		/// <summary>
		/// They leave the fire for bed - {village}
		/// </summary>
		Goodnight = 9,

		/// <summary>
		/// They mourn one of their village by the body - {fallen}. Dvergr don't
		/// </summary>
		Mourn = 10,

		/// <summary>
		/// They spot an enemy - {enemy}
		/// </summary>
		Spotted = 11,

		/// <summary>
		/// They're badly hurt and shout for help
		/// </summary>
		Help = 12,

		/// <summary>
		/// They wake the village to an enemy at night - {enemy}, {village}. Only PC Vikings and PC Dvergr do
		/// </summary>
		Alarm = 13,

		/// <summary>
		/// They call the village to arms against a raid - {village}. Only PC Vikings and PC Dvergr do
		/// </summary>
		Raid = 14,

		/// <summary>
		/// They run from danger, or indoors from a raid. Only NPC Vikings and NPC Dvergr do
		/// </summary>
		Flee = 15,

		/// <summary>
		/// They're caught as they run, and fight back. Only NPC Vikings and NPC Dvergr do
		/// </summary>
		Cornered = 16
	}

	/// <summary>
	/// The kinds of Vikings something added is for, like who says a line or does a job (see VikingApi). Put them together
	/// with | for more than one
	/// </summary>
	[Flags]
	public enum VikingKinds
	{
		/// <summary>
		/// The Vikings who fight and go on quests
		/// </summary>
		PC = 1,

		/// <summary>
		/// The Vikings who stay home and run from danger
		/// </summary>
		NPC = 2,

		/// <summary>
		/// Every Viking who isn't a Dvergr
		/// </summary>
		Vikings = 3,

		/// <summary>
		/// The Dvergr who live in the villages and cities
		/// </summary>
		Dvergr = 4,

		/// <summary>
		/// All of them
		/// </summary>
		Everyone = 7
	}
}
