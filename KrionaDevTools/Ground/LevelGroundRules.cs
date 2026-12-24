using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace KrionaDevTools
{
	/// <summary>
	/// The rules behind the zz_levelground console command (see LevelGroundCommand) - reading its words, the square
	/// it levels and where the stone floors covering it go. How far the ground at a spot can be moved is in GroundRules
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
		/// How far past the square's edge a spot can lie from float rounding and still be in it, in meters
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
	}
}
