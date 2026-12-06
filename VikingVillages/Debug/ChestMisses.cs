using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The chests a viking on this client couldn't get to lately, each with why, for the chest's hover in debug mode and
	/// for Chest Peek to color it (see Link.ChestMissedLately) - noted only while debug mode or a test run is on, when
	/// the viking works out why (see VillageLife.LogChestMiss), and forgotten once a viking opens the chest or
	/// VillageLife.ChestMissMemory has passed
	/// </summary>
	internal static class ChestMisses
	{
		/// <summary>
		/// How many characters a line of the hover's reason runs to before it wraps
		/// </summary>
		internal const int HoverWidth = 90;

		/// <summary>
		/// When a chest was last missed and why
		/// </summary>
		private struct Miss
		{
			public float At;
			public string Why;
		}

		/// <summary>
		/// The last miss of each chest, by its ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, Miss> misses = new Dictionary<ZDOID, Miss>();

		/// <summary>
		/// Notes that a viking couldn't get to a chest, and why
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="why">Who missed it and why, as clauses split by "; "</param>
		internal static void Note(Container chest, string why)
		{
			if (chest != null && chest.m_nview != null && chest.m_nview.IsValid())
			{
				misses[chest.m_nview.GetZDO().m_uid] = new Miss { At = Time.time, Why = why };
			}
		}

		/// <summary>
		/// Forgets a chest's miss once a viking has opened it
		/// </summary>
		/// <param name="chest">The chest</param>
		internal static void Reached(Container chest)
		{
			if (misses.Count > 0 && chest != null && chest.m_nview != null && chest.m_nview.IsValid())
			{
				misses.Remove(chest.m_nview.GetZDO().m_uid);
			}
		}

		/// <summary>
		/// Finds why a viking couldn't get to a chest lately, forgetting a miss that's too old
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="why">Who missed it and why</param>
		/// <param name="ago">How long ago, in seconds</param>
		/// <returns>True when a viking missed it lately</returns>
		internal static bool Missed(Container chest, out string why, out float ago)
		{
			why = null;
			ago = 0f;
			if (misses.Count == 0 || chest == null || chest.m_nview == null || !chest.m_nview.IsValid())
			{
				return(false);
			}
			ZDOID id = chest.m_nview.GetZDO().m_uid;
			if (!misses.TryGetValue(id, out Miss miss))
			{
				return(false);
			}
			if (!VillageLife.OutOfReach(miss.At, Time.time))
			{
				misses.Remove(id);
				return(false);
			}
			why = miss.Why;
			ago = Time.time - miss.At;
			return(true);
		}

		/// <summary>
		/// Describes a chest's last miss for its hover in debug mode, in red, a clause a line, wrapped
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="width">How many characters a line runs to before it wraps (see Wrap)</param>
		/// <returns>The lines, or null when no viking missed it lately</returns>
		internal static string HoverLines(Container chest, int width)
		{
			if (!Missed(chest, out string why, out float ago))
			{
				return(null);
			}
			return("<color=#FF6060>Out of reach, " + ago.ToString("F0") + "s ago:\n" + Wrap(why, width) + "</color>");
		}

		/// <summary>
		/// Puts each "; " clause of a text on a line of its own, wrapping a clause longer than a width at its spaces, with
		/// the wrapped lines indented
		/// </summary>
		/// <param name="text">The text</param>
		/// <param name="width">How many characters a line runs to, unless a single word is longer</param>
		/// <returns>The lines</returns>
		internal static string Wrap(string text, int width)
		{
			StringBuilder lines = new StringBuilder();
			foreach (string clause in text.Split(new[] { "; " }, System.StringSplitOptions.RemoveEmptyEntries))
			{
				int lineStart = lines.Length;
				foreach (string word in clause.Split(' '))
				{
					if (lines.Length > lineStart && lines.Length - lineStart + 1 + word.Length > width)
					{
						lines.Append("\n  ");
						lineStart = lines.Length - 2;
					}
					else if (lines.Length > lineStart)
					{
						lines.Append(' ');
					}
					lines.Append(word);
				}
				lines.Append('\n');
			}
			return(lines.ToString().TrimEnd('\n'));
		}
	}
}
