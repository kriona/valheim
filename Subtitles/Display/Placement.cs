using UnityEngine;

namespace Subtitles
{
	/// <summary>
	/// Works out where on the screen the subtitles go
	/// </summary>
	/// <remarks>
	/// The distances come from the layout of the game's HUD prefabs, in its canvas's units
	/// </remarks>
	internal static class Placement
	{
		/// <summary>
		/// Above the key hints
		/// </summary>
		private static readonly Vector2 BottomRight = new Vector2(20f, 100f);

		/// <summary>
		/// Right of the food, the health bar and the Forsaken power, level with the bottom of the health bar
		/// </summary>
		private static readonly Vector2 BottomLeft = new Vector2(225f, 58f);

		/// <summary>
		/// Under the open inventory, which is also below the hotbar and the top left messages
		/// </summary>
		private static readonly Vector2 TopLeft = new Vector2(40f, 345f);

		/// <summary>
		/// Under the small map
		/// </summary>
		private static readonly Vector2 UnderMap = new Vector2(40f, 246f);

		/// <summary>
		/// How far down the subtitles under the map start while sailing, below the ship's wind and rudder
		/// </summary>
		private const float UnderShipControls = 530f;

		/// <summary>
		/// Where the status effects start, for when there are none
		/// </summary>
		private static readonly Vector2 Effects = new Vector2(271f, 45f);

		/// <summary>
		/// How far down the first row of status effects ends, with the time left under each icon
		/// </summary>
		private const float FirstEffectRowEnd = 150f;

		/// <summary>
		/// Finds the corner of the screen a location is measured from, which is also the corner the subtitles line up on
		/// </summary>
		/// <param name="location">The location</param>
		/// <returns>The corner as an anchor, from (0, 0) for bottom left to (1, 1) for top right</returns>
		public static Vector2 Corner(SubtitleLocation location)
		{
			switch (location)
			{
				case SubtitleLocation.BottomLeft:
				{
					return(new Vector2(0f, 0f));
				}
				case SubtitleLocation.TopLeft:
				{
					return(new Vector2(0f, 1f));
				}
				case SubtitleLocation.UnderMap:
				case SubtitleLocation.UnderEffects:
				{
					return(new Vector2(1f, 1f));
				}
				default:
				{
					return(new Vector2(1f, 0f));
				}
			}
		}

		/// <summary>
		/// Works out how far in from its corner a location is
		/// </summary>
		/// <param name="location">The location</param>
		/// <param name="sailing">Whether the ship's controls are shown under the map</param>
		/// <param name="effectRows">How many rows of status effects are shown</param>
		/// <param name="effectSpacing">How far apart those rows are</param>
		/// <returns>The distances from the side and from the top or bottom of the screen</returns>
		public static Vector2 Inset(SubtitleLocation location, bool sailing, int effectRows, float effectSpacing)
		{
			switch (location)
			{
				case SubtitleLocation.BottomLeft:
				{
					return(BottomLeft);
				}
				case SubtitleLocation.TopLeft:
				{
					return(TopLeft);
				}
				case SubtitleLocation.UnderMap:
				{
					return(new Vector2(UnderMap.x, (sailing ? UnderShipControls : UnderMap.y)));
				}
				case SubtitleLocation.UnderEffects:
				{
					return(new Vector2(Effects.x, ((effectRows > 0) ? FirstEffectRowEnd + (effectRows - 1) * effectSpacing : Effects.y)));
				}
				default:
				{
					return(BottomRight);
				}
			}
		}

		/// <summary>
		/// Turns distances in from a corner into a position relative to it
		/// </summary>
		/// <param name="corner">The corner, as an anchor</param>
		/// <param name="inset">The distances from the side and from the top or bottom of the screen</param>
		/// <returns>The position, where up and right are positive</returns>
		public static Vector2 FromCorner(Vector2 corner, Vector2 inset)
		{
			return(new Vector2(((corner.x > 0.5f) ? -inset.x : inset.x), ((corner.y > 0.5f) ? -inset.y : inset.y)));
		}

		/// <summary>
		/// Works out how far up or down a line is from the subtitles' corner, with the newest line at the bottom
		/// </summary>
		/// <param name="corner">The corner, as an anchor</param>
		/// <param name="index">The line's place in the list, oldest first</param>
		/// <param name="count">How many lines there are</param>
		/// <param name="spacing">How far apart the lines are</param>
		/// <returns>The distance, negative for down</returns>
		public static float LineOffset(Vector2 corner, int index, int count, float spacing)
		{
			return((corner.y > 0.5f) ? -index * spacing : (count - 1 - index) * spacing);
		}
	}
}
