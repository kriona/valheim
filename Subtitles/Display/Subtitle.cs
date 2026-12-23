using UnityEngine;

namespace Subtitles
{
	/// <summary>
	/// A line in the list of subtitles
	/// </summary>
	internal class Subtitle
	{
		public string Text { get; }
		public SubtitleKind Kind { get; }

		/// <summary>
		/// Whether it's a creature's step, which gives way to other sounds
		/// </summary>
		public bool IsStep { get; }

		/// <summary>
		/// Where the sound came from the last time it was heard
		/// </summary>
		public Vector3 Position { get; private set; }

		/// <summary>
		/// Whether the sound came from somewhere other than the player
		/// </summary>
		public bool HasDirection { get; private set; }

		/// <summary>
		/// How loud the sound was, from 0 to 1
		/// </summary>
		public float Volume { get; private set; }

		/// <summary>
		/// When the sound was last heard, as a Time.unscaledTime value
		/// </summary>
		public float HeardAt { get; set; }

		/// <summary>
		/// Creates a line
		/// </summary>
		/// <param name="text">What it says</param>
		/// <param name="kind">What it's about</param>
		/// <param name="position">Where the sound came from</param>
		/// <param name="hasDirection">Whether that's somewhere other than the player</param>
		/// <param name="volume">How loud it was, from 0 to 1</param>
		/// <param name="isStep">Whether it's a creature's step</param>
		public Subtitle(string text, SubtitleKind kind, Vector3 position, bool hasDirection, float volume, bool isStep = false)
		{
			Text = text;
			Kind = kind;
			Position = position;
			HasDirection = hasDirection;
			Volume = volume;
			IsStep = isStep;
		}

		/// <summary>
		/// Takes the place and volume of the same sound heard again
		/// </summary>
		/// <param name="other">The sound's new line</param>
		public void Repeat(Subtitle other)
		{
			Position = other.Position;
			HasDirection = other.HasDirection;
			Volume = other.Volume;
			HeardAt = other.HeardAt;
		}
	}
}
