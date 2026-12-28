using System;
using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The last thing each viking said, so one with more than one line to pick from doesn't say the same again - kept by
	/// the lines as they're written, before they're filled in, that were picked here for it (see Choose), which can be
	/// more than one for something said in parts, like a greeting with an introduction after it, and by what it said
	/// otherwise. Lines count once the viking says them (see VikingSpeech.Say and Chatter), so lines picked and not said
	/// aren't left out
	/// </summary>
	/// <remarks>
	/// Lines are picked for the viking noted as VikingSpeech.Speaker. Each client keeps its own memory, for the vikings
	/// it runs
	/// </remarks>
	internal static class LineMemory
	{
		/// <summary>
		/// The most vikings remembered before the memory starts over, which only happens past any village's worth
		/// </summary>
		private const int Most = 512;

		/// <summary>
		/// The lines each viking last said, and those picked for each since that it hasn't said yet
		/// </summary>
		private static readonly Dictionary<Character, HashSet<string>> said = new Dictionary<Character, HashSet<string>>();
		private static readonly Dictionary<Character, HashSet<string>> picked = new Dictionary<Character, HashSet<string>>();

		/// <summary>
		/// Nothing said yet
		/// </summary>
		private static readonly HashSet<string> None = new HashSet<string>();

		/// <summary>
		/// Picks a line at random for the viking lines are picked for (see VikingSpeech.Speaker), leaving out what it said
		/// last when there are others
		/// </summary>
		/// <param name="lines">The lines</param>
		/// <returns>One of them, or null when there's none</returns>
		public static string Choose(IList<string> lines)
		{
			return(Choose(lines, (string line) => line));
		}

		/// <summary>
		/// Picks one of several things a viking could say at random for the viking lines are picked for (see
		/// VikingSpeech.Speaker), leaving out what it said last when there are others - a talk going by its first line
		/// </summary>
		/// <typeparam name="T">What's picked from, like a line or a talk</typeparam>
		/// <param name="options">What it could say</param>
		/// <param name="key">The line each starts with</param>
		/// <returns>One of them, or the default when there's none</returns>
		public static T Choose<T>(IList<T> options, Func<T, string> key)
		{
			return(ChooseFor(VikingSpeech.Speaker, options, key));
		}

		/// <summary>
		/// Picks a line at random for a viking, leaving out what it said last when there are others
		/// </summary>
		/// <param name="speaker">The viking, or null for a pick no viking remembers</param>
		/// <param name="lines">The lines</param>
		/// <returns>One of them, or null when there's none</returns>
		public static string ChooseFor(Character speaker, IList<string> lines)
		{
			return(ChooseFor(speaker, lines, (string line) => line));
		}

		/// <summary>
		/// Picks one of several things a viking could say at random, leaving out what it said last when there are others
		/// - in a city, out of those said there and as said there (see CityLines), remembered as written. What other mods
		/// and content packs take out (see RemovedLines) is never picked
		/// </summary>
		/// <typeparam name="T">What's picked from, like a line or a talk</typeparam>
		/// <param name="speaker">The viking, or null for a pick no viking remembers</param>
		/// <param name="options">What it could say</param>
		/// <param name="key">The line each starts with</param>
		/// <returns>One of them, or with none left, "" for a line and the default for anything else, so nothing is said</returns>
		public static T ChooseFor<T>(Character speaker, IList<T> options, Func<T, string> key)
		{
			if (options == null)
			{
				return(default(T));
			}
			IList<T> kept = RemovedLines.All.Kept(options, key);
			if (kept.Count == 0)
			{
				return(Silence<T>());
			}
			CityLines.Place place = CityLines.Of(speaker, VikingSpeech.Listener);
			// A line's city version can be taken out without the one said in a village
			kept = RemovedLines.All.Kept(CityLines.Fitting(kept, key, place), (T option) => key(CityLines.Placed(option, key, place)));
			if (kept.Count == 0)
			{
				return(Silence<T>());
			}
			List<T> fresh = Unrepeated(kept, key, Last(speaker));
			T choice = fresh[UnityEngine.Random.Range(0, fresh.Count)];
			Picked(speaker, key(choice));
			return(CityLines.Placed(choice, key, place));
		}

		/// <summary>
		/// Gets what's picked when every option is taken out
		/// </summary>
		/// <typeparam name="T">What's picked from, like a line or a talk</typeparam>
		/// <returns>"" for a line, which can be filled in and isn't said, and the default for anything else</returns>
		internal static T Silence<T>()
		{
			return((typeof(T) == typeof(string)) ? (T)(object)"" : default(T));
		}

		/// <summary>
		/// Picks one of some lines by a roll, leaving out those other mods and content packs take out (see RemovedLines)
		/// </summary>
		/// <param name="lines">The lines</param>
		/// <param name="pick">Picks an index below the count it's given</param>
		/// <returns>One of them, or "" when every one is taken out</returns>
		public static string PickBy(IList<string> lines, Func<int, int> pick)
		{
			IList<string> kept = RemovedLines.All.Kept(lines);
			return((kept.Count > 0) ? kept[pick(kept.Count)] : "");
		}

		/// <summary>
		/// Picks one of some lines by a roll from 0 to 1 for the viking lines are picked for (see VikingSpeech.Speaker),
		/// leaving out what it said last when there are others, and what other mods and content packs take out
		/// </summary>
		/// <param name="lines">The lines</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>One of them, or "" when every one is taken out</returns>
		public static string PickRolled(IList<string> lines, float roll)
		{
			IList<string> kept = RemovedLines.All.Kept(lines);
			if (kept.Count == 0)
			{
				return("");
			}
			List<string> fresh = Unrepeated(kept, (string line) => line, Last(VikingSpeech.Speaker));
			string choice = fresh[UnityEngine.Mathf.Clamp(UnityEngine.Mathf.FloorToInt(roll * fresh.Count), 0, fresh.Count - 1)];
			Picked(VikingSpeech.Speaker, choice);
			return(choice);
		}

		/// <summary>
		/// Gets the first of some lines, in order, that there's something to say for
		/// </summary>
		/// <param name="lines">Work out each line, null or "" for none, only until one is found</param>
		/// <returns>The line, or "" when there's none</returns>
		public static string FirstSaid(params Func<string>[] lines)
		{
			foreach (Func<string> line in lines)
			{
				string said = line();
				if (!string.IsNullOrEmpty(said))
				{
					return(said);
				}
			}
			return("");
		}

		/// <summary>
		/// Notes a line picked for a viking some other way, as it's written, so it's what the viking remembers saying
		/// once it says it
		/// </summary>
		/// <param name="speaker">The viking, or null</param>
		/// <param name="line">The line</param>
		public static void Picked(Character speaker, string line)
		{
			if (speaker == null || line == null)
			{
				return;
			}
			Forget();
			if (!picked.TryGetValue(speaker, out HashSet<string> lines))
			{
				lines = new HashSet<string>();
				picked[speaker] = lines;
			}
			lines.Add(line);
		}

		/// <summary>
		/// Gets the lines a viking said last, as they're written when they were picked here
		/// </summary>
		/// <param name="viking">The viking, or null</param>
		/// <returns>The lines, empty when it has said nothing</returns>
		public static ICollection<string> Last(Character viking)
		{
			return(((viking != null && said.TryGetValue(viking, out HashSet<string> lines)) ? lines : None));
		}

		/// <summary>
		/// Notes what a viking just said - the lines picked for it since it last said something, when there are any, or
		/// what it said otherwise
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="text">What it said</param>
		public static void Said(Character viking, string text)
		{
			if (viking == null)
			{
				return;
			}
			Forget();
			if (picked.TryGetValue(viking, out HashSet<string> lines))
			{
				picked.Remove(viking);
				said[viking] = lines;
				return;
			}
			said[viking] = new HashSet<string> { text ?? "" };
		}

		/// <summary>
		/// Lists what's left to pick from once the lines said last are left out - all of it, when that would leave nothing
		/// </summary>
		/// <typeparam name="T">What's picked from</typeparam>
		/// <param name="options">What could be said</param>
		/// <param name="key">The line each starts with</param>
		/// <param name="last">The lines said last</param>
		/// <returns>What's left</returns>
		internal static List<T> Unrepeated<T>(IList<T> options, Func<T, string> key, ICollection<string> last)
		{
			List<T> all = new List<T>(options);
			if (last == null || last.Count == 0 || all.Count < 2)
			{
				return(all);
			}
			List<T> fresh = all.FindAll((T option) => !last.Contains(key(option)));
			return(((fresh.Count > 0) ? fresh : all));
		}

		/// <summary>
		/// Starts the memory over once it holds Most vikings, dropping those that are gone with the rest
		/// </summary>
		private static void Forget()
		{
			if (said.Count > Most)
			{
				said.Clear();
			}
			if (picked.Count > Most)
			{
				picked.Clear();
			}
		}
	}
}
