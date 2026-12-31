using System.Collections.Generic;
using UnityEngine;

namespace Subtitles
{
	/// <summary>
	/// The subtitles on screen, oldest first - a sound heard again from the same direction keeps its line, and the least
	/// important lines make way when there are too many
	/// </summary>
	internal class SubtitleList
	{
		/// <summary>
		/// How far apart two of the same sound are to get a line each, in degrees around the player
		/// </summary>
		private const float SameDirection = 45f;

		/// <summary>
		/// The most lines of the same sound to show, the closest ones
		/// </summary>
		private const int MaxSame = 2;

		/// <summary>
		/// How long a line takes to fade out at the end, in seconds
		/// </summary>
		private const float FadeSeconds = 0.5f;

		/// <summary>
		/// The opacity of a line for a sound that can barely be heard
		/// </summary>
		private const float QuietAlpha = 0.5f;

		private readonly List<Subtitle> lines = new List<Subtitle>();

		/// <summary>
		/// The lines, oldest first
		/// </summary>
		public IReadOnlyList<Subtitle> Lines => lines;

		/// <summary>
		/// Adds a sound's line, or renews the one it already has
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="listener">Where the player hears it from</param>
		/// <param name="now">The time, as a Time.unscaledTime value, which goes on while the game is paused</param>
		/// <param name="maxLines">The most lines to keep</param>
		public void Add(Subtitle line, Vector3 listener, float now, int maxLines)
		{
			line.HeardAt = now;
			foreach (Subtitle other in lines)
			{
				if (other.Text == line.Text && FromSameDirection(other, line, listener))
				{
					other.Repeat(line);
					return;
				}
			}
			lines.Add(line);
			if (lines.FindAll((Subtitle other) => other.Text == line.Text).Count > MaxSame)
			{
				lines.RemoveAt(Farthest(line.Text, listener));
			}
			while (lines.Count > Mathf.Max(1, maxLines))
			{
				lines.RemoveAt(LeastImportant());
			}
		}

		/// <summary>
		/// Removes the lines that have been up long enough
		/// </summary>
		/// <param name="now">The time, as a Time.unscaledTime value, which goes on while the game is paused</param>
		/// <param name="duration">How long a line stays after its sound was last heard, in seconds</param>
		public void RemoveOld(float now, float duration)
		{
			lines.RemoveAll((Subtitle line) => now - line.HeardAt >= duration);
		}

		/// <summary>
		/// Removes every line
		/// </summary>
		public void Clear()
		{
			lines.Clear();
		}

		/// <summary>
		/// Works out a line's opacity - fainter the quieter its sound was, fading out at the end
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="now">The time, as a Time.unscaledTime value, which goes on while the game is paused</param>
		/// <param name="duration">How long a line stays, in seconds</param>
		/// <returns>The opacity, from 0 to 1</returns>
		public static float Alpha(Subtitle line, float now, float duration)
		{
			float left = Mathf.Clamp01((line.HeardAt + duration - now) / FadeSeconds);
			// Volume drops off fast with distance, so its square root spreads the fading out over that distance
			return(left * Mathf.Lerp(QuietAlpha, 1f, Mathf.Sqrt(line.Volume)));
		}

		/// <summary>
		/// Checks whether two sounds come from about the same direction, as do two with no direction
		/// </summary>
		/// <param name="a">One sound's line</param>
		/// <param name="b">The other's</param>
		/// <param name="listener">Where the player hears them from</param>
		/// <returns>True when they do</returns>
		private static bool FromSameDirection(Subtitle a, Subtitle b, Vector3 listener)
		{
			if (!a.HasDirection || !b.HasDirection)
			{
				return(a.HasDirection == b.HasDirection);
			}
			Vector2 toA = new Vector2(a.Position.x - listener.x, a.Position.z - listener.z);
			Vector2 toB = new Vector2(b.Position.x - listener.x, b.Position.z - listener.z);
			return(Vector2.Angle(toA, toB) <= SameDirection);
		}

		/// <summary>
		/// Finds the farthest line of a sound, the oldest of those as far away
		/// </summary>
		/// <param name="text">What the sound's lines say</param>
		/// <param name="listener">Where the player hears them from</param>
		/// <returns>The line's place in the list, or -1 when the sound has none</returns>
		private int Farthest(string text, Vector3 listener)
		{
			int farthest = -1;
			float most = -1f;
			for (int i = 0; i < lines.Count; i++)
			{
				if (lines[i].Text != text)
				{
					continue;
				}
				// A sound with no direction comes from the player, wherever its object is
				float distance = (lines[i].HasDirection ? Vector3.Distance(listener, lines[i].Position) : 0f);
				if (distance > most)
				{
					most = distance;
					farthest = i;
				}
			}
			return(farthest);
		}

		/// <summary>
		/// Finds the line to make way - wildlife first, then enemies' steps, general sounds, enemies and bosses, and
		/// the one heard longest ago among those that matter as much
		/// </summary>
		/// <returns>The line's place in the list</returns>
		private int LeastImportant()
		{
			int least = 0;
			for (int i = 1; i < lines.Count; i++)
			{
				int difference = Importance(lines[i]) - Importance(lines[least]);
				if (difference < 0 || (difference == 0 && lines[i].HeardAt < lines[least].HeardAt))
				{
					least = i;
				}
			}
			return(least);
		}

		/// <summary>
		/// How important a line is
		/// </summary>
		/// <param name="line">The line</param>
		/// <returns>A higher number for a more important line</returns>
		private static int Importance(Subtitle line)
		{
			switch (line.Kind)
			{
				case SubtitleKind.Wildlife:
				{
					return(line.IsStep ? 0 : 1);
				}
				case SubtitleKind.General:
				{
					return(3);
				}
				default:
				{
					return(line.IsStep ? 2 : ((line.Kind == SubtitleKind.Boss) ? 5 : 4));
				}
			}
		}
	}
}
