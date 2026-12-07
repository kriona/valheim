using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules behind the kri_vv_levelground console command (see LevelGroundCommand) - reading its words, the square
	/// it levels, where the stone floors covering it go and how far the ground at a spot can be moved
	/// </summary>
	internal static class LevelGroundRules
	{
		/// <summary>
		/// The word that levels ground with building pieces in it, and the word that covers it with stone floors
		/// </summary>
		internal const string ConfirmWord = "confirm";
		internal const string FloorWord = "floor";

		/// <summary>
		/// The farthest out from the player the square can reach, in meters - well within the ground the game keeps
		/// loaded around a player wherever they stand in their zone
		/// </summary>
		internal const int MostReach = 64;

		/// <summary>
		/// How far a stone floor reaches out from its middle, in meters, half its 2 meter width
		/// </summary>
		internal const int FloorHalf = 1;

		/// <summary>
		/// How thick a stone floor is, in meters, and how far above its bottom its middle is - so its bottom rests on the
		/// leveled ground
		/// </summary>
		internal const float FloorHeight = 1f;
		internal const float FloorLift = FloorHeight / 2f;

		/// <summary>
		/// How far a player's body reaches out from where they stand, and how tall they are, in meters - for whether
		/// they'd be caught inside the floors
		/// </summary>
		internal const float PlayerRadius = 0.5f;
		internal const float PlayerHeight = 1.8f;

		/// <summary>
		/// The farthest the game lets the ground at a spot be raised or dug from where the world made it, in meters (see
		/// TerrainComp.LevelTerrain)
		/// </summary>
		internal const float MostDelta = 8f;

		/// <summary>
		/// How near a spot has to come to the height asked for to count as reaching it, and how far past the square's edge
		/// a spot can lie from float rounding and still be in it, in meters
		/// </summary>
		internal const float Tolerance = 0.01f;

		/// <summary>
		/// What the command was asked to do
		/// </summary>
		internal struct Request
		{
			/// <summary>
			/// How many meters out from the player in each direction the square reaches, and whether one was given
			/// </summary>
			public int Reach;
			public bool HasReach;

			/// <summary>
			/// Whether to cover the square with stone floors
			/// </summary>
			public bool Floor;

			/// <summary>
			/// Whether to level it even with building pieces in it
			/// </summary>
			public bool Confirm;
		}

		/// <summary>
		/// Reads the words given after the command - a whole number of meters from 1 to MostReach, FloorWord and
		/// ConfirmWord, in any order and any case
		/// </summary>
		/// <param name="words">The words after the command's name</param>
		/// <param name="request">Set to what was asked</param>
		/// <param name="error">Set to what's wrong with the words, or empty</param>
		/// <returns>False when a word isn't one of them, or the meters are out of range</returns>
		internal static bool TryParse(IList<string> words, out Request request, out string error)
		{
			request = new Request();
			error = "";
			foreach (string word in words)
			{
				if (string.IsNullOrEmpty(word))
				{
					continue;
				}
				if (string.Equals(word, ConfirmWord, System.StringComparison.OrdinalIgnoreCase))
				{
					request.Confirm = true;
				}
				else if (string.Equals(word, FloorWord, System.StringComparison.OrdinalIgnoreCase))
				{
					request.Floor = true;
				}
				else if (int.TryParse(word, NumberStyles.Integer, CultureInfo.InvariantCulture, out int meters))
				{
					if (meters < 1 || meters > MostReach)
					{
						error = "Give a whole number of meters from 1 to " + MostReach;
						return(false);
					}
					request.Reach = meters;
					request.HasReach = true;
				}
				else
				{
					error = "Give a whole number of meters out from you, " + FloorWord + " or " + ConfirmWord + " - not " + word;
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Gets the middle of the square around a player, on the nearest whole meter, where the ground's corners and
		/// the stone floors' edges lie
		/// </summary>
		/// <param name="position">Where the player stands</param>
		/// <returns>The middle, at the player's height</returns>
		internal static Vector3 SnapCenter(Vector3 position)
		{
			return(new Vector3(Mathf.Round(position.x), position.y, Mathf.Round(position.z)));
		}

		/// <summary>
		/// Checks whether a spot lies in the square, seen from above
		/// </summary>
		/// <param name="center">The square's middle</param>
		/// <param name="reach">How far out it reaches in each direction, in meters</param>
		/// <param name="point">The spot</param>
		/// <returns>True when it does</returns>
		internal static bool InSquare(Vector3 center, int reach, Vector3 point)
		{
			return(Mathf.Abs(point.x - center.x) <= reach + Tolerance && Mathf.Abs(point.z - center.z) <= reach + Tolerance);
		}

		/// <summary>
		/// Checks whether a player would be caught inside the stone floors covering the square - their body over it, or
		/// over its edge, and somewhere between the floors' bottom and their top
		/// </summary>
		/// <param name="center">The square's middle, at the height it was leveled to</param>
		/// <param name="reach">How far out it reaches in each direction, in meters</param>
		/// <param name="feet">Where the player stands</param>
		/// <returns>True when they would be</returns>
		internal static bool InsideFloors(Vector3 center, int reach, Vector3 feet)
		{
			bool over = (Mathf.Abs(feet.x - center.x) < reach + PlayerRadius && Mathf.Abs(feet.z - center.z) < reach + PlayerRadius);
			return(over && feet.y < FloorTop(center) && feet.y + PlayerHeight > center.y);
		}

		/// <summary>
		/// Gets the height of the top of the stone floors covering the square
		/// </summary>
		/// <param name="center">The square's middle, at the height it was leveled to</param>
		/// <returns>The height</returns>
		internal static float FloorTop(Vector3 center)
		{
			return(center.y + FloorHeight);
		}

		/// <summary>
		/// Gets how far east or north of a zone's middle the square meter of its ground paint at a column or row has its
		/// middle - the meter that Heightmap.IsCleared reads that column or row for
		/// </summary>
		/// <param name="pixel">The paint's column or row</param>
		/// <param name="half">Half the paint's width, rounded down (see Heightmap.WorldToVertexMask)</param>
		/// <param name="scale">The zone's meters a column</param>
		/// <returns>The offset, in meters</returns>
		internal static float MaskCellOffset(int pixel, int half, float scale)
		{
			return((pixel - half + 0.5f) * scale);
		}

		/// <summary>
		/// Finds the columns or rows of a zone's ground paint whose meters have their middles (see MaskCellOffset) from
		/// one coordinate up to but not including another, the edges Rect.Contains goes by
		/// </summary>
		/// <param name="from">The lowest east or north coordinate taken in, in meters</param>
		/// <param name="to">The coordinate past the last one taken in, in meters</param>
		/// <param name="middle">The zone's middle along the same direction, in meters</param>
		/// <param name="half">Half the paint's width, rounded down (see Heightmap.WorldToVertexMask)</param>
		/// <param name="scale">The zone's meters a column</param>
		/// <param name="count">How many columns or rows the paint has</param>
		/// <param name="first">Set to the first column or row taken in</param>
		/// <param name="last">Set to the last column or row taken in, below first when there's none</param>
		/// <returns>True when any column or row is taken in</returns>
		internal static bool MaskCellSpan(float from, float to, float middle, int half, float scale, int count, out int first, out int last)
		{
			// The guess from dividing is nudged to the cells the same sums as MaskCellOffset put on either side of the
			// edges, so float rounding can't take in a different cell than checking each cell's middle would
			first = Mathf.Clamp(Mathf.CeilToInt((from - middle) / scale + half - 0.5f), 0, count);
			while (first > 0 && middle + MaskCellOffset(first - 1, half, scale) >= from)
			{
				first--;
			}
			while (first < count && middle + MaskCellOffset(first, half, scale) < from)
			{
				first++;
			}
			last = Mathf.Clamp(Mathf.CeilToInt((to - middle) / scale + half - 0.5f) - 1, -1, count - 1);
			while (last < count - 1 && middle + MaskCellOffset(last + 1, half, scale) < to)
			{
				last++;
			}
			while (last >= 0 && middle + MaskCellOffset(last, half, scale) >= to)
			{
				last--;
			}
			return(first <= last);
		}

		/// <summary>
		/// Gets the middles of the stone floors that cover the square edge to edge, a row at a time - reach of them along
		/// each side, since each is 2 meters across
		/// </summary>
		/// <param name="center">The square's middle, on a whole meter</param>
		/// <param name="reach">How far out it reaches in each direction, in meters</param>
		/// <returns>The floors' middles, at the square's height</returns>
		internal static List<Vector3> FloorSpots(Vector3 center, int reach)
		{
			List<Vector3> spots = new List<Vector3>();
			for (int row = 0; row < reach; row++)
			{
				for (int column = 0; column < reach; column++)
				{
					float x = center.x - reach + FloorHalf + column * FloorHalf * 2;
					float z = center.z - reach + FloorHalf + row * FloorHalf * 2;
					spots.Add(new Vector3(x, center.y, z));
				}
			}
			return(spots);
		}

		/// <summary>
		/// Works out a spot's new level change for it to stand at a height, the way the game's level operation does -
		/// folding its smoothing into the change and keeping it within MostDelta of the ground the world made (see
		/// TerrainComp.LevelTerrain)
		/// </summary>
		/// <param name="level">The spot's level change now</param>
		/// <param name="smooth">Its smoothing change now</param>
		/// <param name="height">Its height now, both changes included</param>
		/// <param name="target">The height it's to stand at</param>
		/// <param name="reached">Set to whether it gets all the way there</param>
		/// <returns>The new level change, its smoothing change being 0</returns>
		internal static float LevelDelta(float level, float smooth, float height, float target, out bool reached)
		{
			float wanted = level + smooth + target - height;
			float delta = Mathf.Clamp(wanted, -MostDelta, MostDelta);
			reached = (Mathf.Abs(delta - wanted) <= Tolerance);
			return(delta);
		}
	}
}
