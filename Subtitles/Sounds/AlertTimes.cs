using System;
using System.Collections.Generic;

namespace Subtitles
{
	/// <summary>
	/// Remembers when each creature became alert, to tell one that just did from one that has been for a while
	/// </summary>
	/// <typeparam name="T">What stands for a creature</typeparam>
	internal class AlertTimes<T>
	{
		/// <summary>
		/// How long after becoming alert a creature's sound still counts as its alert, in seconds
		/// </summary>
		public const float NewSeconds = 1f;

		private const float Calm = float.PositiveInfinity;
		private const float Before = float.NegativeInfinity;

		private readonly Dictionary<T, float> since = new Dictionary<T, float>();

		/// <summary>
		/// Notes whether a creature is alert - call it regularly for each one
		/// </summary>
		/// <param name="creature">The creature</param>
		/// <param name="alert">Whether it's alert</param>
		/// <param name="now">The time, in seconds</param>
		public void Note(T creature, bool alert, float now)
		{
			if (!alert)
			{
				since[creature] = Calm;
			}
			else if (!since.TryGetValue(creature, out float time))
			{
				since[creature] = Before;
			}
			else if (time == Calm)
			{
				since[creature] = now;
			}
		}

		/// <summary>
		/// Checks whether a creature has just become alert, which it may have done since it was last noted
		/// </summary>
		/// <param name="creature">The creature</param>
		/// <param name="alert">Whether it's alert</param>
		/// <param name="now">The time, in seconds</param>
		/// <returns>True when it has - false for one that was alert when it was first noted</returns>
		public bool IsNew(T creature, bool alert, float now)
		{
			return(alert && since.TryGetValue(creature, out float time) && (time == Calm || now - time < NewSeconds));
		}

		/// <summary>
		/// Forgets creatures
		/// </summary>
		/// <param name="gone">Tells which are gone</param>
		public void Forget(Predicate<T> gone)
		{
			List<T> old = new List<T>();
			foreach (T creature in since.Keys)
			{
				if (gone(creature))
				{
					old.Add(creature);
				}
			}
			foreach (T creature in old)
			{
				since.Remove(creature);
			}
		}
	}
}
