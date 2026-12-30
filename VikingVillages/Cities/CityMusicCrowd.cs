using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// When a city's music plays, by how many Vikings are in its building - a tavern's Tavernkeeper goes to play once at
	/// least TavernCrowd Vikings are on its first floor and stops once fewer have been for StopDelay seconds, so one
	/// walking out the door and back doesn't cut it off (see VillageLife.PlayMusicJob). Other kinds of music need no one
	/// to play them, and play whenever a player is near
	/// </summary>
	internal static class CityMusicCrowd
	{
		/// <summary>
		/// The kind of music the taverns play, and how many Vikings on a tavern's first floor start it
		/// </summary>
		internal const string TavernKind = "Tavern";
		internal const int TavernCrowd = 4;

		/// <summary>
		/// How long the crowd has to stay too small before the music stops, in seconds
		/// </summary>
		internal const float StopDelay = 5f;

		/// <summary>
		/// How far below a building's ground its first floor reaches, for a Viking on a step down, in meters
		/// </summary>
		private const float BelowGround = 1f;

		/// <summary>
		/// Gets how many Vikings in its building a kind of music needs to play
		/// </summary>
		/// <param name="kind">The kind, as a sign names it</param>
		/// <returns>How many, or 0 for music that plays without a crowd</returns>
		internal static int Needed(string kind)
		{
			return(string.Equals(kind, TavernKind, System.StringComparison.OrdinalIgnoreCase) ? TavernCrowd : 0);
		}

		/// <summary>
		/// Checks whether a spot is on a building's first floor - inside its walls, and below where its upstairs starts
		/// (see VillageLife.UpstairsRise)
		/// </summary>
		/// <param name="house">The building</param>
		/// <param name="feet">Where someone's feet are</param>
		/// <returns>True when it is</returns>
		internal static bool OnFirstFloor(VillagePaths.House house, Vector3 feet)
		{
			return(Village.InHouse(house, feet, 0f) && feet.y < house.Center.y + VillageLife.UpstairsRise && feet.y > house.Center.y - BelowGround);
		}

		/// <summary>
		/// Counts the living Vikings on a building's first floor
		/// </summary>
		/// <param name="house">The building</param>
		/// <returns>How many</returns>
		internal static int Count(VillagePaths.House house)
		{
			int crowd = 0;
			foreach (Character character in Character.GetAllCharacters())
			{
				if (!character.IsDead() && VikingCore.IsLivingViking(character) && OnFirstFloor(house, character.transform.position))
				{
					crowd++;
				}
			}
			return(crowd);
		}

		/// <summary>
		/// Decides whether music should be playing
		/// </summary>
		/// <param name="playing">Whether it's playing now</param>
		/// <param name="crowd">How many Vikings are in its building</param>
		/// <param name="needed">How many it needs (see Needed)</param>
		/// <param name="shortFor">How long the crowd has been smaller than it needs, in seconds</param>
		/// <returns>True when it should be playing</returns>
		internal static bool ShouldPlay(bool playing, int crowd, int needed, float shortFor)
		{
			if (crowd >= needed)
			{
				return(true);
			}
			return(playing && shortFor < StopDelay);
		}
	}
}
