using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;

namespace VikingVillages
{
	/// <summary>
	/// Times the steps of something done once, like a stage of a city's build, for one line in the log naming how long
	/// each step took and the whole
	/// </summary>
	internal class StepTimer
	{
		private readonly Stopwatch watch = Stopwatch.StartNew();
		private readonly List<string> laps = new List<string>();
		private double last;

		/// <summary>
		/// How long it's been since the timer started, in milliseconds
		/// </summary>
		internal double Milliseconds
		{
			get
			{
				return(watch.Elapsed.TotalMilliseconds);
			}
		}

		/// <summary>
		/// Ends a step, noting how long it took since the last step ended or the timer started
		/// </summary>
		/// <param name="step">What the step did, like "clearing"</param>
		public void Lap(string step)
		{
			double now = watch.Elapsed.TotalMilliseconds;
			Add(step, now - last);
			last = now;
		}

		/// <summary>
		/// Notes a step and how long it took
		/// </summary>
		/// <param name="step">What the step did</param>
		/// <param name="milliseconds">How long it took, in milliseconds</param>
		internal void Add(string step, double milliseconds)
		{
			laps.Add(step + " " + Format(milliseconds));
		}

		/// <summary>
		/// Describes the steps, with how long they took in all since the timer started
		/// </summary>
		/// <returns>The words, like "clearing 12ms, leveling 340ms - 352ms in all"</returns>
		public string Describe()
		{
			return(Describe(watch.Elapsed.TotalMilliseconds));
		}

		/// <summary>
		/// Describes the steps, with how long they took in all
		/// </summary>
		/// <param name="total">How long they took in all, in milliseconds</param>
		/// <returns>The words</returns>
		internal string Describe(double total)
		{
			return(((laps.Count > 0) ? string.Join(", ", laps) + " - " : "") + Format(total) + " in all");
		}

		/// <summary>
		/// Writes a time in milliseconds, to the whole millisecond
		/// </summary>
		/// <param name="milliseconds">The time, in milliseconds</param>
		/// <returns>The words, like "12ms"</returns>
		internal static string Format(double milliseconds)
		{
			return(milliseconds.ToString("F0", CultureInfo.InvariantCulture) + "ms");
		}
	}
}
