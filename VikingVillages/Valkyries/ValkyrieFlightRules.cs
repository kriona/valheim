using System;
using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules the Flight of the Valkyries event goes by, worked out apart from the game so they can be tested - its
	/// daily chance, cooldown and window, how many fly and how many of them are Dvergr, their places in the V, the height they fly at over the ground
	/// along their line, and where each is at a time (see ValkyrieFlightEvent and ValkyrieFlyover)
	/// </summary>
	internal static class ValkyrieFlightRules
	{
		/// <summary>
		/// The chance the event happens on a day, and how many days after the day it comes it can again
		/// </summary>
		internal const float Chance = 0.1f;
		internal const int CooldownDays = 5;

		/// <summary>
		/// The time of day the flight can come, from 0 at midnight to 1 - from a little after dawn (about 7:10 in the
		/// morning) to a little before dusk (about 4:50 in the afternoon)
		/// </summary>
		internal const float WindowStart = 0.3f;
		internal const float WindowEnd = 0.7f;

		/// <summary>
		/// The fewest and most Vikings who fly, each on a valkyrie of her own, the lead among them
		/// </summary>
		internal const int RidersMin = 3;
		internal const int RidersMax = 5;

		/// <summary>
		/// The most of the riders who are the game's Dvergr of the Mistlands rather than Vikings, as a share of them - one
		/// always is, however few fly
		/// </summary>
		internal const float DvergrShareMax = 0.25f;

		/// <summary>
		/// How far apart the valkyries fly in the V - out to the side and back from the one ahead of them on their side,
		/// in meters
		/// </summary>
		internal const float SlotSide = 7f;
		internal const float SlotBack = 6f;

		/// <summary>
		/// How high above the ground or the water the flight keeps, at least, in meters, how far apart along their line
		/// the ground is looked at, how far out to each side of it, and how steeply they climb or come down, in meters up
		/// a meter along
		/// </summary>
		internal const float Clearance = 25f;
		internal const float ProfileStep = 8f;
		internal const float ProfileHalfWidth = 20f;
		internal const float ClimbSlope = 0.35f;

		/// <summary>
		/// How high above the top of anything standing on the ground - a huge standing stone, a tree, a building - the
		/// flight keeps, at least, in meters
		/// </summary>
		internal const float TopClearance = 6f;

		/// <summary>
		/// How fast the flight flies, as a share of a valkyrie's fast flying speed - as fast as a player flies one holding
		/// run - how fast each of its valkyries can fly at most against it, so each has some left to catch up to her place,
		/// and how hard each is drawn back to her place, in meters a second for each meter off it
		/// </summary>
		internal const float SpeedShare = 1f;
		internal const float CatchUpShare = 1.25f;
		internal const float PlaceGain = 0.8f;

		/// <summary>
		/// How near and far to the side of the player the flight's line passes, in meters
		/// </summary>
		internal const float PassSideMin = 5f;
		internal const float PassSideMax = 30f;

		/// <summary>
		/// How long the lead valkyrie waits between her cries, at least and at most, in seconds
		/// </summary>
		internal const float CryGapMin = 6f;
		internal const float CryGapMax = 11f;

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
		/// Checks whether the world rolls for the event on a day - it hasn't yet that day, and the event is off its
		/// cooldown
		/// </summary>
		/// <param name="rolledDay">The day it last rolled, or -1</param>
		/// <param name="lastDay">The day a flight last came, or -1</param>
		/// <param name="today">The day</param>
		/// <returns>True when it rolls</returns>
		internal static bool Rolls(long rolledDay, long lastDay, long today)
		{
			return(rolledDay != today && EventRules.OffCooldown(lastDay, CooldownDays, today));
		}

		/// <summary>
		/// Checks whether a flight waiting for a time of day has missed its window - the day it was waiting for has gone,
		/// or the window has closed
		/// </summary>
		/// <param name="pendingDay">The day it waits on</param>
		/// <param name="today">The day</param>
		/// <param name="now">The time of day now, from 0 at midnight to 1</param>
		/// <returns>True when it's missed</returns>
		internal static bool Missed(long pendingDay, long today, float now)
		{
			return(pendingDay != today || now > WindowEnd);
		}

		/// <summary>
		/// Picks how many Vikings fly - RidersMin to RidersMax, each as likely
		/// </summary>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>How many</returns>
		internal static int RiderCount(float roll)
		{
			int picked = RidersMin + Mathf.FloorToInt(Mathf.Clamp01(roll) * (RidersMax - RidersMin + 1));
			return(Mathf.Min(picked, RidersMax));
		}

		/// <summary>
		/// Picks how many of the riders are the game's Dvergr - at least 1 and at most DvergrShareMax of them, each number
		/// between as likely, never the lead
		/// </summary>
		/// <param name="riders">How many fly</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>How many are Dvergr</returns>
		internal static int DvergrCount(int riders, float roll)
		{
			if (riders < 2)
			{
				return(0);
			}
			int most = Mathf.Clamp(Mathf.FloorToInt(riders * DvergrShareMax), 1, riders - 1);
			return(Mathf.Min(1 + Mathf.FloorToInt(Mathf.Clamp01(roll) * most), most));
		}

		/// <summary>
		/// Picks the places in the V the Dvergr ride in - any but the lead's, each as likely
		/// </summary>
		/// <param name="riders">How many fly</param>
		/// <param name="dvergr">How many are Dvergr (see DvergrCount)</param>
		/// <param name="rolls">A random number from 0 to 1 for each Dvergr</param>
		/// <returns>Whether each place, the lead's being 0, is a Dvergr's</returns>
		internal static bool[] DvergrPlaces(int riders, int dvergr, float[] rolls)
		{
			bool[] places = new bool[Mathf.Max(0, riders)];
			List<int> free = new List<int>();
			for (int index = 1; index < riders; index++)
			{
				free.Add(index);
			}
			for (int i = 0; i < dvergr && free.Count > 0; i++)
			{
				float roll = ((rolls != null && i < rolls.Length) ? Mathf.Clamp01(rolls[i]) : 0f);
				int pick = Mathf.Min(Mathf.FloorToInt(roll * free.Count), free.Count - 1);
				places[free[pick]] = true;
				free.RemoveAt(pick);
			}
			return(places);
		}

		/// <summary>
		/// Works out a valkyrie's place in the V - the lead at its point, and the rest taking turns left and right, each
		/// one place farther out and back than the last on her side
		/// </summary>
		/// <param name="index">Her place, the lead being 0</param>
		/// <param name="side">Set to how far to the right of the line she flies, in meters, below 0 to the left</param>
		/// <param name="back">Set to how far behind the lead she flies, in meters</param>
		internal static void Slot(int index, out float side, out float back)
		{
			if (index <= 0)
			{
				side = 0f;
				back = 0f;
				return;
			}
			int rank = (index + 1) / 2;
			side = (((index % 2) == 1) ? -1f : 1f) * rank * SlotSide;
			back = rank * SlotBack;
		}

		/// <summary>
		/// Works out how far behind the lead the last valkyrie flies, for a number of them
		/// </summary>
		/// <param name="count">How many fly</param>
		/// <returns>The distance, in meters</returns>
		internal static float Depth(int count)
		{
			Slot(count - 1, out float _, out float back);
			return(back);
		}

		/// <summary>
		/// Works out the height the flight keeps along its line - Clearance above the highest ground or water and
		/// TopClearance above the highest thing standing on the ground within ProfileHalfWidth to each side, at every
		/// ProfileStep along it, climbing ahead of anything high and coming down after it no more steeply than ClimbSlope,
		/// so they rise before a hill or a huge standing stone rather than into it
		/// </summary>
		/// <param name="start">Where the line starts</param>
		/// <param name="direction">Which way it goes, flat and of length 1</param>
		/// <param name="length">How long it is, in meters</param>
		/// <param name="ground">The ground's height at a point's x and z</param>
		/// <param name="top">The height of the top of the highest thing standing on the ground around a point's x and z,
		/// or float.MinValue when there's none</param>
		/// <param name="water">The sea's surface</param>
		/// <returns>The heights, one each ProfileStep from the start</returns>
		internal static float[] Profile(Vector3 start, Vector3 direction, float length, Func<float, float, float> ground, Func<float, float, float> top, float water)
		{
			int count = Mathf.Max(2, Mathf.CeilToInt(length / ProfileStep) + 1);
			Vector3 right = new Vector3(direction.z, 0f, -direction.x);
			float[] heights = new float[count];
			for (int i = 0; i < count; i++)
			{
				Vector3 at = start + direction * (i * ProfileStep);
				float highest = water;
				float tallest = float.MinValue;
				for (int across = -2; across <= 2; across++)
				{
					Vector3 point = at + right * (across * ProfileHalfWidth / 2f);
					highest = Mathf.Max(highest, ground(point.x, point.z));
					tallest = Mathf.Max(tallest, top(point.x, point.z));
				}
				heights[i] = ((tallest == float.MinValue) ? highest + Clearance : Mathf.Max(highest + Clearance, tallest + TopClearance));
			}
			float drop = ProfileStep * ClimbSlope;
			// Back from the end, so they climb ahead of high ground, then on from the start, so they come down after it
			for (int i = count - 2; i >= 0; i--)
			{
				heights[i] = Mathf.Max(heights[i], heights[i + 1] - drop);
			}
			for (int i = 1; i < count; i++)
			{
				heights[i] = Mathf.Max(heights[i], heights[i - 1] - drop);
			}
			return(heights);
		}

		/// <summary>
		/// Reads the height the flight keeps at a distance along its line, between the heights worked out for it - the
		/// first before its start, and the last past its end
		/// </summary>
		/// <param name="heights">The heights (see Profile)</param>
		/// <param name="along">How far along the line, in meters</param>
		/// <returns>The height</returns>
		internal static float HeightAt(float[] heights, float along)
		{
			if (heights == null || heights.Length == 0)
			{
				return(0f);
			}
			float place = Mathf.Clamp(along / ProfileStep, 0f, heights.Length - 1);
			int below = Mathf.Min(Mathf.FloorToInt(place), heights.Length - 2);
			if (below < 0)
			{
				return(heights[0]);
			}
			return(Mathf.Lerp(heights[below], heights[below + 1], place - below));
		}

		/// <summary>
		/// Works out how far along its line the lead is at a time - she starts the depth of the V along it, so the last
		/// of them starts at its start
		/// </summary>
		/// <param name="startAlong">How far along it the lead starts, in meters</param>
		/// <param name="speed">How fast they fly, in meters a second</param>
		/// <param name="seconds">How long since they set out, in seconds</param>
		/// <returns>The distance, in meters</returns>
		internal static float LeadAlong(float startAlong, float speed, float seconds)
		{
			return(startAlong + speed * Mathf.Max(0f, seconds));
		}

		/// <summary>
		/// Works out where a valkyrie's place in the V is, with the lead a distance along the line
		/// </summary>
		/// <param name="start">Where the line starts</param>
		/// <param name="direction">Which way it goes, flat and of length 1</param>
		/// <param name="heights">The heights the flight keeps along it (see Profile)</param>
		/// <param name="leadAlong">How far along it the lead is, in meters</param>
		/// <param name="index">Her place in the V, the lead being 0</param>
		/// <returns>The point</returns>
		internal static Vector3 Place(Vector3 start, Vector3 direction, float[] heights, float leadAlong, int index)
		{
			Slot(index, out float side, out float back);
			float along = leadAlong - back;
			Vector3 right = new Vector3(direction.z, 0f, -direction.x);
			Vector3 point = start + direction * along + right * side;
			point.y = HeightAt(heights, along);
			return(point);
		}

		/// <summary>
		/// Works out the velocity a valkyrie flies at to keep her place - the flight's own along its line, up or down as
		/// its height changes, and drawn back toward her place by PlaceGain, no faster than she can fly
		/// </summary>
		/// <param name="position">Where she is</param>
		/// <param name="place">Where her place is</param>
		/// <param name="ahead">Where her place is a second later</param>
		/// <param name="fastest">Her fast flying speed, in meters a second</param>
		/// <returns>The velocity, in meters a second</returns>
		internal static Vector3 Velocity(Vector3 position, Vector3 place, Vector3 ahead, float fastest)
		{
			Vector3 velocity = (ahead - place) + (place - position) * PlaceGain;
			return(Vector3.ClampMagnitude(velocity, fastest));
		}

		/// <summary>
		/// Checks whether a flight loaded again has had its time - long past when its line would have taken it out of
		/// reach, so it's taken away rather than flying on
		/// </summary>
		/// <param name="seconds">How long since it set out, in seconds</param>
		/// <param name="length">How long its line is, in meters</param>
		/// <param name="speed">How fast it flies, in meters a second</param>
		/// <returns>True when it has</returns>
		internal static bool Expired(float seconds, float length, float speed)
		{
			return(seconds > length / Mathf.Max(0.1f, speed) + 60f);
		}
	}
}
