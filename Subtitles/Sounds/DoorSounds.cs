using System.Collections.Generic;
using UnityEngine;

namespace Subtitles
{
	/// <summary>
	/// Tells doors, gates and drawbridges apart and opening from closing, since many of them share the same sounds
	/// </summary>
	internal static class DoorSounds
	{
		/// <summary>
		/// How close to a door its sound is, in meters - the game creates it right at the door
		/// </summary>
		private const float SamePlace = 0.1f;

		/// <summary>
		/// Whether each door that has moved last opened rather than closed
		/// </summary>
		private static readonly Dictionary<Door, bool> moved = new Dictionary<Door, bool>();

		/// <summary>
		/// Notes that a door opens or closes
		/// </summary>
		/// <param name="door">The door</param>
		/// <param name="opens">Whether it opens</param>
		public static void Note(Door door, bool opens)
		{
			List<Door> gone = new List<Door>();
			foreach (Door other in moved.Keys)
			{
				if (other == null)
				{
					gone.Add(other);
				}
			}
			foreach (Door other in gone)
			{
				moved.Remove(other);
			}
			moved[door] = opens;
		}

		/// <summary>
		/// Gets the phrase for a door's sound from the door that made it
		/// </summary>
		/// <param name="position">Where the sound is</param>
		/// <param name="phrase">The token of the sound's own phrase</param>
		/// <returns>The door's phrase, or the sound's own when it isn't a door's or gate's or no door there has
		/// moved</returns>
		public static string Correct(Vector3 position, string phrase)
		{
			if (!IsDoorPhrase(phrase))
			{
				return(phrase);
			}
			foreach (KeyValuePair<Door, bool> entry in moved)
			{
				if (entry.Key != null && Vector3.Distance(entry.Key.transform.position, position) < SamePlace)
				{
					return(PhraseOf(entry.Key.m_name, entry.Value));
				}
			}
			return(phrase);
		}

		/// <summary>
		/// Checks whether a phrase is one the sounds of doors and gates have
		/// </summary>
		/// <param name="phrase">The phrase's token, or null</param>
		/// <returns>True when it is</returns>
		internal static bool IsDoorPhrase(string phrase)
		{
			return(phrase == "caption_dooropen" || phrase == "caption_doorclose" || phrase == "caption_gateopen" || phrase == "caption_gateclose");
		}

		/// <summary>
		/// Gets the phrase for a door by its name
		/// </summary>
		/// <param name="name">The door's name, a token like $piece_woodgate</param>
		/// <param name="opens">Whether it opens rather than closes</param>
		/// <returns>The phrase's token</returns>
		internal static string PhraseOf(string name, bool opens)
		{
			string kind = "door";
			if (name.Contains("drawbridge"))
			{
				kind = "drawbridge";
			}
			else if (name.Contains("gate"))
			{
				kind = "gate";
			}
			return("caption_" + kind + (opens ? "open" : "close"));
		}
	}
}
