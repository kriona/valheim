using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's day of the Harvest Festival (see CITIES.md's Harvest Festival) - a day off from chores, the tavern's
	/// evening as on any day, and everyone in the plaza from 21:00 for the Jarl's speech and the fireworks until bed,
	/// with the patrols and one of each gate's two leaving their posts from 20:00 to join in
	/// </summary>
	internal static class CityFestival
	{
		/// <summary>
		/// The hours the watch leaving their posts join the tavern's evening, everyone goes to the plaza, the fireworks
		/// go up, and it's over
		/// </summary>
		internal const float TavernHour = 20f;
		internal const float PlazaHour = 21f;
		internal const float FireworksHour = 21.5f;
		internal const float EndHour = 22f;

		/// <summary>
		/// The hour the Jarl's speech starts, how many lines it has, and how long each takes, in hours - by the game's
		/// clock, so every client agrees on where it's got to
		/// </summary>
		internal const float SpeechHour = PlazaHour + 5f / 60f;
		internal const int SpeechLines = 4;
		internal const float SpeechLineHours = 5f / 60f;
		internal const float SpeechEndHour = SpeechHour + SpeechLines * SpeechLineHours;

		/// <summary>
		/// Works out which line of the Jarl's speech is due at an hour - the last of them the toast
		/// </summary>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <returns>The line's index, or -1 outside the speech</returns>
		internal static int SpeechLineAt(float hour)
		{
			hour = Mathf.Repeat(hour, 24f);
			if (hour < SpeechHour)
			{
				return(-1);
			}
			int line = Mathf.FloorToInt((hour - SpeechHour) / SpeechLineHours);
			return((line < SpeechLines) ? line : -1);
		}

		/// <summary>
		/// Checks whether the Jarl's speech has reached its toast, its last line
		/// </summary>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <returns>True while it has</returns>
		internal static bool Toasting(float hour)
		{
			return(SpeechLineAt(hour) == SpeechLines - 1);
		}

		/// <summary>
		/// Checks whether the fireworks are due - from FireworksHour until EndHour
		/// </summary>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <returns>True when they are</returns>
		internal static bool FireworksDue(float hour)
		{
			hour = Mathf.Repeat(hour, 24f);
			return(hour >= FireworksHour && hour < EndHour);
		}

		/// <summary>
		/// Checks whether a Watch viking's role leaves its post to celebrate - both patrols, and the first of each gate's
		/// two places, while the towers' lookouts and the gates' others keep watch
		/// </summary>
		/// <param name="role">Its role</param>
		/// <returns>True when it does</returns>
		internal static bool LeavesPost(CityWatch.Role role)
		{
			return(role.Kind == CityWatch.Kind.Walls || role.Kind == CityWatch.Kind.Streets || (role.Kind == CityWatch.Kind.Gate && role.Index % 2 == 0));
		}

		/// <summary>
		/// Checks whether an hour is in the evening the watch leaving their posts celebrate, from TavernHour to EndHour
		/// </summary>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <returns>True when it is</returns>
		internal static bool OffPost(float hour)
		{
			hour = Mathf.Repeat(hour, 24f);
			return(hour >= TavernHour && hour < EndHour);
		}

		/// <summary>
		/// Works out what a city viking does at an hour on the festival's day, from what its schedule says - in the plaza
		/// from PlazaHour to EndHour when it's up at PlazaHour, unless it's of the Watch on a post kept through the
		/// evening; at the tavern from TavernHour for one of the Watch leaving its post; and free in its work time, as
		/// nobody does their chores that day but the Watch and the Tavernkeepers
		/// </summary>
		/// <param name="profession">Its profession, None for a guest</param>
		/// <param name="scheduled">What its schedule has it doing</param>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <param name="leavesPost">Whether it's of the Watch, on a post it leaves to celebrate (see LeavesPost)</param>
		/// <param name="upAtPlaza">Whether its schedule has it up at PlazaHour, so it stays up until EndHour</param>
		/// <returns>What it does</returns>
		internal static CitySchedule.Activity ActivityAt(CityProfessions.Profession profession, CitySchedule.Activity scheduled, float hour, bool leavesPost, bool upAtPlaza)
		{
			hour = Mathf.Repeat(hour, 24f);
			bool watch = (profession == CityProfessions.Profession.Watch);
			bool keepsPost = (watch && scheduled == CitySchedule.Activity.Work && !leavesPost);
			if (hour >= PlazaHour && hour < EndHour && upAtPlaza && !keepsPost)
			{
				return(CitySchedule.Activity.Celebrate);
			}
			if (scheduled != CitySchedule.Activity.Work)
			{
				return(scheduled);
			}
			if (watch)
			{
				return((leavesPost && OffPost(hour)) ? CitySchedule.Activity.Tavern : scheduled);
			}
			return((profession == CityProfessions.Profession.Tavernkeeper) ? scheduled : CitySchedule.Activity.Free);
		}
	}
}
