using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace KrionaDevTools
{
	/// <summary>
	/// The rules behind the zz_levelground console command (see LevelGroundCommand) - reading its words, the square
	/// or circle it levels and where the stone floors covering it go. How far the ground at a spot can be moved is in GroundRules
	/// </summary>
	internal static class LevelGroundRules
	{
		/// <summary>
		/// The word that levels ground with building pieces in it, the word that covers it with stone floors, and the word
		/// that levels a circle rather than a square
		/// </summary>
		internal const string ConfirmWord = "confirm";
		internal const string FloorWord = "floor";
		internal const string CircleWord = "circle";

		/// <summary>
		/// The farthest out from the player the area can reach, in meters - well within the ground the game keeps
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
		/// How far past the area's edge a spot can lie from float rounding and still be in it, in meters
		/// </summary>
		internal const float Tolerance = 0.01f;

		/// <summary>
		/// What the command was asked to do
		/// </summary>
		internal struct Request
		{
			/// <summary>
			/// How many meters out from the player the area reaches, and whether one was given
			/// </summary>
			public int Reach;
			public bool HasReach;

			/// <summary>
			/// Whether the area is a circle rather than a square
			/// </summary>
			public bool Circle;

			/// <summary>
			/// Whether to cover the area with stone floors
			/// </summary>
			public bool Floor;

			/// <summary>
			/// Whether to level it even with building pieces in it
			/// </summary>
			public bool Confirm;
		}

		/// <summary>
		/// Reads the words given after the command - a whole number of meters from 1 to MostReach, CircleWord,
		/// FloorWord and ConfirmWord, in any order and any case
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
				else if (string.Equals(word, CircleWord, System.StringComparison.OrdinalIgnoreCase))
				{
					request.Circle = true;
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
					error = "Give a whole number of meters out from you, " + CircleWord + ", " + FloorWord + " or " + ConfirmWord + " - not " + word;
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// What the prefabs the Ashlands' ruins and charred fortresses are built of start with, then their pots, braziers
		/// and asksvin carcasses, and what the rocks that share the name start with
		/// </summary>
		private static readonly string[] AshlandsPieces = { "Ashlands_", "Ashland_", "ashland_pot", "MountainKit_brazier_purple", "asksvin_carrion" };
		private const string AshlandsRock = "Ashlands_rock";

		/// <summary>
		/// Checks whether a prefab is one the Ashlands' ruins and charred fortresses are built of or hold, like their
		/// walls, floors, pillars, gates and pots. The game doesn't give these a Piece, so they can't be told by one
		/// </summary>
		/// <param name="prefab">The prefab's name</param>
		/// <returns>True when it is</returns>
		internal static bool IsAshlandsPiece(string prefab)
		{
			if (prefab.StartsWith(AshlandsRock, System.StringComparison.Ordinal))
			{
				return(false);
			}
			return(System.Array.Exists(AshlandsPieces, (string start) => prefab.StartsWith(start, System.StringComparison.Ordinal)));
		}

		/// <summary>
		/// Gets the middle of the area around a player, on the nearest whole meter, where the ground's corners and
		/// the stone floors' edges lie
		/// </summary>
		/// <param name="position">Where the player stands</param>
		/// <returns>The middle, at the player's height</returns>
		internal static Vector3 SnapCenter(Vector3 position)
		{
			return(new Vector3(Mathf.Round(position.x), position.y, Mathf.Round(position.z)));
		}

		/// <summary>
		/// Checks whether a spot lies in the area, seen from above
		/// </summary>
		/// <param name="center">The area's middle</param>
		/// <param name="reach">How far out it reaches, in meters</param>
		/// <param name="circle">Whether it's a circle rather than a square</param>
		/// <param name="point">The spot</param>
		/// <returns>True when it does</returns>
		internal static bool InArea(Vector3 center, int reach, bool circle, Vector3 point)
		{
			float x = point.x - center.x;
			float z = point.z - center.z;
			float edge = reach + Tolerance;
			if (circle)
			{
				return(x * x + z * z <= edge * edge);
			}
			return(Mathf.Abs(x) <= edge && Mathf.Abs(z) <= edge);
		}

		/// <summary>
		/// Checks whether a player would be caught inside the stone floors covering the area - their body over one of
		/// them, or over its edge, and somewhere between the floors' bottom and their top
		/// </summary>
		/// <param name="center">The area's middle, at the height it was leveled to</param>
		/// <param name="reach">How far out it reaches, in meters</param>
		/// <param name="circle">Whether it's a circle rather than a square</param>
		/// <param name="feet">Where the player stands</param>
		/// <returns>True when they would be</returns>
		internal static bool InsideFloors(Vector3 center, int reach, bool circle, Vector3 feet)
		{
			if (feet.y >= FloorTop(center) || feet.y + PlayerHeight <= center.y)
			{
				return(false);
			}
			foreach (Vector3 spot in FloorSpots(center, reach, circle))
			{
				if (Mathf.Abs(feet.x - spot.x) < FloorHalf + PlayerRadius && Mathf.Abs(feet.z - spot.z) < FloorHalf + PlayerRadius)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Gets the height of the top of the stone floors covering the area
		/// </summary>
		/// <param name="center">The area's middle, at the height it was leveled to</param>
		/// <returns>The height</returns>
		internal static float FloorTop(Vector3 center)
		{
			return(center.y + FloorHeight);
		}

		/// <summary>
		/// Gets the middles of the stone floors that cover the area, a row at a time. A square is covered edge to edge,
		/// reach of them along each side, since each is 2 meters across. A circle gets those of them whose middle lies in
		/// it, so its edge is stepped
		/// </summary>
		/// <param name="center">The area's middle, on a whole meter</param>
		/// <param name="reach">How far out it reaches, in meters</param>
		/// <param name="circle">Whether it's a circle rather than a square</param>
		/// <returns>The floors' middles, at the area's height</returns>
		internal static List<Vector3> FloorSpots(Vector3 center, int reach, bool circle)
		{
			List<Vector3> spots = new List<Vector3>();
			for (int row = 0; row < reach; row++)
			{
				for (int column = 0; column < reach; column++)
				{
					float x = center.x - reach + FloorHalf + column * FloorHalf * 2;
					float z = center.z - reach + FloorHalf + row * FloorHalf * 2;
					Vector3 spot = new Vector3(x, center.y, z);
					if (InArea(center, reach, circle, spot))
					{
						spots.Add(spot);
					}
				}
			}
			return(spots);
		}
	}
}
