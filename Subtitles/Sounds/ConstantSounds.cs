using System.Collections.Generic;

namespace Subtitles
{
	/// <summary>
	/// Decides when a sound that goes on and on, like bees buzzing, gets its subtitle - once it's heard, and then not
	/// again until it hasn't been for a while
	/// </summary>
	internal class ConstantSounds
	{
		/// <summary>
		/// How long a sound has to go unheard to get its subtitle again, in seconds
		/// </summary>
		public const float QuietSeconds = 15f;

		private readonly Dictionary<string, float> lastHeard = new Dictionary<string, float>();

		/// <summary>
		/// Notes that a sound can be heard - call it regularly for as long as it can
		/// </summary>
		/// <param name="text">The sound's subtitle, which every sound like it shares</param>
		/// <param name="now">The time, in seconds</param>
		/// <returns>True when it's time to show the subtitle</returns>
		public bool Note(string text, float now)
		{
			bool show = (!lastHeard.TryGetValue(text, out float last) || now - last >= QuietSeconds);
			lastHeard[text] = now;
			return(show);
		}

		/// <summary>
		/// Forgets every sound
		/// </summary>
		public void Clear()
		{
			lastHeard.Clear();
		}
	}
}
