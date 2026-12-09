using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's wedding day (see CITIES.md's Wedding) - a normal day's work, then everyone in the plaza from 17:00, the
	/// patrols and one of each gate's two leaving their posts to join in, for the ceremony at the maypole from 17:30 - the
	/// Jarl's speech, the couple's vows, the Jarl naming them wed and their kiss - and the fireworks at 18:00, then the
	/// Watch back to their posts, the couple straight to bed and everyone else to the taverns early
	/// </summary>
	internal static class CityWedding
	{
		/// <summary>
		/// The hours everyone gathers in the plaza, the ceremony starts, the fireworks go up and it's over
		/// </summary>
		internal const float GatherHour = CityCelebration.WeddingGathers;
		internal const float CeremonyHour = 17.5f;
		internal const float FireworksHour = 18f;
		internal const float EndHour = 18f + 20f / 60f;

		/// <summary>
		/// The ceremony's lines, one every LineHours from CeremonyHour by the game's clock, so every client agrees on
		/// where it's got to - the Jarl's speech first, then each of the couple's vows, then the Jarl naming them wed as
		/// they kiss
		/// </summary>
		internal const float LineHours = 5f / 60f;
		internal const int SpeechLines = 3;
		internal const int FirstVow = 3;
		internal const int SecondVow = 4;
		internal const int Pronounce = 5;
		internal const int Lines = 6;

		/// <summary>
		/// Works out which line of the ceremony is due at an hour
		/// </summary>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <returns>The line's index, or -1 outside the ceremony</returns>
		internal static int LineAt(float hour)
		{
			hour = Mathf.Repeat(hour, 24f);
			if (hour < CeremonyHour)
			{
				return(-1);
			}
			int line = Mathf.FloorToInt((hour - CeremonyHour) / LineHours);
			return((line < Lines) ? line : -1);
		}

		/// <summary>
		/// Checks whether everyone but the wedding party holds up their Tankard at a line of the ceremony - through the
		/// vows and the Jarl naming the couple wed
		/// </summary>
		/// <param name="line">The line's index (see LineAt)</param>
		/// <returns>True when they do</returns>
		internal static bool RaisesTankards(int line)
		{
			return(line >= FirstVow);
		}

		/// <summary>
		/// Checks whether an hour is in the time the watch leaving their posts celebrate, from GatherHour to EndHour
		/// </summary>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <returns>True when it is</returns>
		internal static bool OffPost(float hour)
		{
			hour = Mathf.Repeat(hour, 24f);
			return(hour >= GatherHour && hour < EndHour);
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
		/// How long before the first of the couple gets up the Jarl does on the wedding's day, in hours, so it's at their
		/// house with the crowns before they leave for work
		/// </summary>
		internal const float JarlAhead = 0.5f;

		/// <summary>
		/// Works out when the Jarl gets up on a wedding's day - JarlAhead before the first of the couple gets up, or at its
		/// own time when that's earlier
		/// </summary>
		/// <param name="own">When its schedule has it get up (see CitySchedule.WakeHour), or -1 for never</param>
		/// <param name="first">When one of the couple gets up, or -1 for one that doesn't get up that morning</param>
		/// <param name="second">When the other gets up, or -1 likewise</param>
		/// <returns>The hour, or -1 when neither the Jarl nor the couple get up that morning</returns>
		internal static float JarlWake(float own, float first, float second)
		{
			float wake = own;
			foreach (float couple in new[] { first, second })
			{
				if (couple >= 0f && (wake < 0f || couple - JarlAhead < wake))
				{
					wake = Mathf.Max(0f, couple - JarlAhead);
				}
			}
			return(wake);
		}

		/// <summary>
		/// Works out what the Jarl does at an hour on a wedding's morning - getting up from when it wakes for the couple
		/// (see JarlWake) through what's left of its sleep, and otherwise what its schedule says
		/// </summary>
		/// <param name="scheduled">What its schedule has it doing</param>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <param name="wake">When it gets up today, or -1 for its own time</param>
		/// <returns>What it does</returns>
		internal static CitySchedule.Activity JarlMorning(CitySchedule.Activity scheduled, float hour, float wake)
		{
			hour = Mathf.Repeat(hour, 24f);
			if (scheduled == CitySchedule.Activity.Sleep && wake >= 0f && hour >= wake && hour < GatherHour)
			{
				return(CitySchedule.Activity.WakeUp);
			}
			return(scheduled);
		}

		/// <summary>
		/// Works out what a city viking does at an hour on a wedding's day, from what its schedule says - in the plaza
		/// from GatherHour to EndHour when it's up at GatherHour, unless it's of the Watch on a post kept through it, and
		/// after that the couple to bed, and everyone else at the tavern for what's left of its free time and the
		/// tavern's evening
		/// </summary>
		/// <param name="profession">Its profession, None for a guest</param>
		/// <param name="scheduled">What its schedule has it doing</param>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <param name="leavesPost">Whether it's of the Watch, on a post it leaves to celebrate (see
		/// CityFestival.LeavesPost)</param>
		/// <param name="upAtGather">Whether its schedule has it up at GatherHour</param>
		/// <param name="couple">Whether it's one of the two marrying</param>
		/// <returns>What it does</returns>
		internal static CitySchedule.Activity ActivityAt(CityProfessions.Profession profession, CitySchedule.Activity scheduled, float hour, bool leavesPost, bool upAtGather, bool couple = false)
		{
			hour = Mathf.Repeat(hour, 24f);
			bool keepsPost = (profession == CityProfessions.Profession.Watch && scheduled == CitySchedule.Activity.Work && !leavesPost);
			if (OffPost(hour) && upAtGather && !keepsPost)
			{
				return(CitySchedule.Activity.Celebrate);
			}
			if (hour >= EndHour && couple)
			{
				return(CitySchedule.Activity.Sleep);
			}
			if (hour >= EndHour && (scheduled == CitySchedule.Activity.Free || scheduled == CitySchedule.Activity.Tavern))
			{
				return(CitySchedule.Activity.Tavern);
			}
			return(scheduled);
		}
	}
}
