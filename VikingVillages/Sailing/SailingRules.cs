using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules the Sailing event goes by, worked out apart from the game so they can be tested - its daily chance and
	/// cooldown, where in the world a ship comes, how many Vikings sail on one and from which biome, and when an event
	/// put off tries again (see SailingEvent)
	/// </summary>
	internal static class SailingRules
	{
		/// <summary>
		/// The chance the event happens on a day, and how many days after the day a ship comes another can - two, so a day
		/// always passes between ships
		/// </summary>
		internal const float Chance = 0.15f;
		internal const int CooldownDays = 2;

		/// <summary>
		/// How far from the middle of the world the water ends, in meters (see WorldGenerator.waterEdge), and how far in
		/// from there no ship comes to a player
		/// </summary>
		internal const float WaterEdge = 10500f;
		internal const float EdgeBand = 2000f;

		/// <summary>
		/// How far from the middle of the world a player can be for a ship to come to them, in meters
		/// </summary>
		internal const float FarthestOut = WaterEdge - EdgeBand;

		/// <summary>
		/// How far from the middle of the world the game takes a player in the water, or a ship, over the edge, in meters
		/// (see Player.EdgeOfWorldKill and Ship.UpdateUpsideDmg)
		/// </summary>
		internal const float EdgeKill = 10420f;

		/// <summary>
		/// The fewest and most Vikings who sail on a ship, the one at the helm among them
		/// </summary>
		internal const int CrewMin = 5;
		internal const int CrewMax = 10;

		/// <summary>
		/// The biomes a ship's Vikings come from, by VikingGear's order - the Mountains through the Deep North
		/// </summary>
		internal const int FirstBiome = 3;
		internal const int LastBiome = 7;

		/// <summary>
		/// The biomes of the Ashlands and the Deep North, by VikingGear's order, where no ship comes but to a rescue
		/// </summary>
		internal const int AshlandsBiome = 6;
		internal const int DeepNorthBiome = 7;

		/// <summary>
		/// How soon after an unseen ship another tries again at the earliest, in game hours
		/// </summary>
		internal const float RetrySoonestHours = 1f;

		/// <summary>
		/// Checks whether the event's roll for a day has it happen
		/// </summary>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>True when it happens</returns>
		internal static bool Happens(float roll)
		{
			return(EventRules.Happens(Chance, roll));
		}

		/// <summary>
		/// Checks whether the world rolls for the event on a day - it hasn't yet that day, no ship is waiting to come, and
		/// the event is off its cooldown
		/// </summary>
		/// <param name="rolledDay">The day it last rolled, or -1</param>
		/// <param name="lastDay">The day a ship last came, or -1</param>
		/// <param name="pending">Whether a ship is waiting to come</param>
		/// <param name="today">The day</param>
		/// <returns>True when it rolls</returns>
		internal static bool Rolls(long rolledDay, long lastDay, bool pending, long today)
		{
			return(!pending && rolledDay != today && EventRules.OffCooldown(lastDay, CooldownDays, today));
		}

		/// <summary>
		/// Checks whether a ship may come to a player at a spot - within FarthestOut of the middle of the world, and out
		/// of the Ashlands and the Deep North
		/// </summary>
		/// <param name="x">The spot's x</param>
		/// <param name="z">The spot's z</param>
		/// <param name="ashlands">Whether the spot is in the Ashlands' part of the world</param>
		/// <param name="deepNorth">Whether it's in the Deep North's</param>
		/// <returns>True when one may</returns>
		internal static bool AllowedAt(float x, float z, bool ashlands, bool deepNorth)
		{
			return(!ashlands && !deepNorth && x * x + z * z <= FarthestOut * FarthestOut);
		}

		/// <summary>
		/// Picks how many Vikings sail on a ship - CrewMin to CrewMax, each as likely
		/// </summary>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>How many</returns>
		internal static int CrewSize(float roll)
		{
			return(PickBetween(CrewMin, CrewMax, roll));
		}

		/// <summary>
		/// Picks the biome a ship's Vikings come from - FirstBiome to LastBiome, each as likely
		/// </summary>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The biome, by VikingGear's order</returns>
		internal static int PickBiome(float roll)
		{
			return(PickBetween(FirstBiome, LastBiome, roll));
		}

		/// <summary>
		/// Picks a whole number from one to another, both included, each as likely
		/// </summary>
		/// <param name="first">The lowest</param>
		/// <param name="last">The highest</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The number</returns>
		private static int PickBetween(int first, int last, float roll)
		{
			int picked = first + Mathf.FloorToInt(Mathf.Clamp01(roll) * (last - first + 1));
			return(Mathf.Min(picked, last));
		}

		/// <summary>
		/// Works out when the event tries again after a ship sailed by unseen - at a time picked at random from
		/// RetrySoonestHours from now to the end of the next day
		/// </summary>
		/// <param name="now">The world's time, in seconds</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>When it tries again, in world seconds</returns>
		internal static double RetryAt(double now, long dayLength, float roll)
		{
			double soonest = now + RetrySoonestHours / 24.0 * dayLength;
			double latest = (System.Math.Floor(now / dayLength) + 2.0) * dayLength;
			if (latest <= soonest)
			{
				return(soonest);
			}
			return(soonest + (latest - soonest) * Mathf.Clamp01(roll));
		}

		/// <summary>
		/// Works out when the next day starts, for an event that found no way for a ship to sail and tries again tomorrow
		/// </summary>
		/// <param name="now">The world's time, in seconds</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <returns>The start of the next day, in world seconds</returns>
		internal static double Tomorrow(double now, long dayLength)
		{
			return((System.Math.Floor(now / dayLength) + 1.0) * dayLength);
		}
	}
}
