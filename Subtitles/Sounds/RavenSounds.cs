using System.Collections.Generic;
using UnityEngine;

namespace Subtitles
{
	/// <summary>
	/// Tells Hugin's sounds from Munin's and arriving from leaving, since both ravens share one sound for all of it
	/// </summary>
	internal static class RavenSounds
	{
		/// <summary>
		/// The name the ravens' sounds have in the game and in Sounds.txt, whichever of them it is
		/// </summary>
		public const string SharedName = "npc_hugin";

		/// <summary>
		/// The phrase of the ravens' puff of smoke in Sounds.txt, whether they come or go
		/// </summary>
		public const string SharedPhrase = "caption_spawning";

		/// <summary>
		/// The ravens on their way out, until they next arrive
		/// </summary>
		private static readonly HashSet<Raven> leaving = new HashSet<Raven>();

		/// <summary>
		/// Notes that a raven arrives or leaves
		/// </summary>
		/// <param name="raven">The raven</param>
		/// <param name="leaves">Whether it leaves</param>
		public static void Note(Raven raven, bool leaves)
		{
			leaving.RemoveWhere((Raven other) => other == null);
			if (leaves)
			{
				leaving.Add(raven);
			}
			else
			{
				leaving.Remove(raven);
			}
		}

		/// <summary>
		/// Puts the right raven and the right way in a sound's subtitle
		/// </summary>
		/// <param name="position">Where the sound is</param>
		/// <param name="name">The token of the raven, changed to Munin's when it's Munin</param>
		/// <param name="phrase">The token of what it does, changed when it's leaving rather than arriving</param>
		public static void Correct(Vector3 position, ref string name, ref string phrase)
		{
			Raven raven = Nearest(position);
			if (raven == null)
			{
				return;
			}
			name = (raven.m_isMunin ? "npc_munin" : SharedName);
			if (phrase == SharedPhrase && leaving.Contains(raven))
			{
				phrase = "caption_vanishing";
			}
		}

		/// <summary>
		/// Finds the raven nearest to a point
		/// </summary>
		/// <param name="position">The point</param>
		/// <returns>The raven, or null when there's none</returns>
		private static Raven Nearest(Vector3 position)
		{
			Raven nearest = null;
			float best = float.MaxValue;
			foreach (Raven raven in Object.FindObjectsByType<Raven>(FindObjectsSortMode.None))
			{
				float distance = Vector3.Distance(raven.transform.position, position);
				if (distance < best)
				{
					best = distance;
					nearest = raven;
				}
			}
			return(nearest);
		}
	}
}
