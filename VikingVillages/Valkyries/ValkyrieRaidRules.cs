using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules of the Valkyries Drake Raid Assist event (see ValkyrieRaidEvent) - its odds, where its valkyries hover and
	/// how they fly there, and the lines their riders shout - kept apart from the game so they can be tested
	/// </summary>
	internal static class ValkyrieRaidRules
	{
		/// <summary>
		/// The chance a drake raid brings the valkyries, and how many come
		/// </summary>
		public const float Chance = 0.33f;
		public const int Riders = 2;

		/// <summary>
		/// How high over the ground, or anything built on it, the valkyries hover, how far to either side of the raid's
		/// middle each one hovers with nothing to shoot at, and how far each keeps to her side of the other near a target,
		/// in meters
		/// </summary>
		public const float HoverHeight = 18f;
		public const float SideGap = 8f;
		public const float TargetSideGap = 4f;

		/// <summary>
		/// How far across from a target a valkyrie hovers, and how high over it at least, in meters
		/// </summary>
		public const float StandOff = 16f;
		public const float OverTarget = 8f;

		/// <summary>
		/// How far past the raid's own reach a valkyrie goes after a target, and how near her hover spot she has to come to
		/// have arrived, in meters
		/// </summary>
		public const float ChaseBeyond = 10f;
		public const float ArriveReach = 25f;

		/// <summary>
		/// How far a rider shoots, in meters, and how long they stay standing with their bow drawn after the last target
		/// is gone before they sit back down, in seconds
		/// </summary>
		public const float ShootRange = 40f;
		public const float StandSettle = 3f;

		/// <summary>
		/// The share of her fastest speed a valkyrie flies at, how much faster she flies for each meter she's off where she
		/// should be, a second, and how far ahead of her she aims as she leaves, in meters, climbing as much as the share
		/// given for each meter ahead
		/// </summary>
		public const float SpeedShare = 0.8f;
		public const float Gain = 0.6f;
		public const float LeaveAhead = 30f;
		public const float LeaveClimb = 0.3f;

		/// <summary>
		/// How long a raid has to be gone before its valkyries leave - the server sends the raid to each game every 2
		/// seconds - and how long a leaving valkyrie flies before she's taken away with no player near, in seconds
		/// </summary>
		public const float RaidGoneWait = 6f;
		public const float LeaveLongest = 90f;

		/// <summary>
		/// How long after the first rider the second shouts, in seconds
		/// </summary>
		public const float LineGap = 1.5f;

		/// <summary>
		/// What a rider shouts as the valkyries reach the raid
		/// </summary>
		public static readonly string[] ArriveLines = new string[]
		{
			"We've come to join the battle!",
			"Drakes! Leave some for us - we're joining the fight!",
			"The valkyries heard the drakes. We fight beside you!",
			"Hold fast - we're here to join the battle!",
			"From the Mistlands to the battle! Bows ready!",
			"We're here to fight! Show us the drakes!"
		};

		/// <summary>
		/// What a rider shouts as the valkyries leave once the raid is over, wishing the player luck
		/// </summary>
		public static readonly string[] LeaveLines = new string[]
		{
			"That's the last of them. Good luck to you!",
			"Good luck, friend! May the winds be kind to you.",
			"Well fought! Good luck out there.",
			"We're off. Good luck, and keep your bow strung!",
			"Good hunting, and good luck!",
			"The skies are clear again. Good luck to you!"
		};

		/// <summary>
		/// Checks whether a drake raid brings the valkyries
		/// </summary>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>True when it does</returns>
		public static bool Happens(float roll)
		{
			return(roll < Chance);
		}

		/// <summary>
		/// Checks whether a raid's area reaches over a city's ground - the valkyries never come to a raid on a city, which
		/// its own Vikings defend
		/// </summary>
		/// <param name="site">The city's ground, in its own coordinates</param>
		/// <param name="origin">Where the city's coordinates start in the world</param>
		/// <param name="middle">The raid's middle</param>
		/// <param name="reach">How far the raid's area reaches from its middle, in meters</param>
		/// <returns>True when it does</returns>
		public static bool ReachesCity(CityLayout.Box site, Vector3 origin, Vector3 middle, float reach)
		{
			Vector2 point = new Vector2(middle.x - origin.x, middle.z - origin.z);
			Vector2 nearest = Vector2.Max(site.Min, Vector2.Min(site.Max, point));
			return((point - nearest).sqrMagnitude <= reach * reach);
		}

		/// <summary>
		/// Checks whether two raids are the same one, by their name and their middle - the server picks a raid's middle as
		/// it starts, and it stays put, saved with the world
		/// </summary>
		/// <param name="name">One raid's name</param>
		/// <param name="middle">Its middle</param>
		/// <param name="otherName">The other's name</param>
		/// <param name="otherMiddle">Its middle</param>
		/// <returns>True when they're the same</returns>
		public static bool SameRaid(string name, Vector3 middle, string otherName, Vector3 otherMiddle)
		{
			return(!string.IsNullOrEmpty(name) && name == otherName && Mathf.Abs(middle.x - otherMiddle.x) < 1f && Mathf.Abs(middle.z - otherMiddle.z) < 1f);
		}

		/// <summary>
		/// Works out which way is a valkyrie's side, from the way the valkyries came in - the first to the left of it and
		/// the second to the right
		/// </summary>
		/// <param name="way">The way they came in, flat</param>
		/// <param name="index">Her place, the first being 0</param>
		/// <returns>Her side, flat and of length 1</returns>
		public static Vector3 Side(Vector3 way, int index)
		{
			Vector3 right = new Vector3(way.z, 0f, -way.x);
			if (right.sqrMagnitude < 0.0001f)
			{
				right = Vector3.right;
			}
			return(right.normalized * ((index == 0) ? -1f : 1f));
		}

		/// <summary>
		/// Works out where a valkyrie hovers with nothing to shoot at - SideGap to her side of the raid's middle, HoverHeight
		/// over the ground there
		/// </summary>
		/// <param name="middle">The raid's middle</param>
		/// <param name="side">Her side (see Side)</param>
		/// <param name="ground">The height of the ground, or anything built on it, under the spot</param>
		/// <returns>The spot</returns>
		public static Vector3 HoverSpot(Vector3 middle, Vector3 side, float ground)
		{
			Vector3 spot = middle + side * SideGap;
			spot.y = ground + HoverHeight;
			return(spot);
		}

		/// <summary>
		/// Works out where a valkyrie hovers to let her rider shoot at a target - StandOff across from it on her side of
		/// it, TargetSideGap to her side, at least HoverHeight over the ground and OverTarget over the target, and no
		/// farther than ChaseBeyond past the raid's reach from its middle
		/// </summary>
		/// <param name="middle">The raid's middle</param>
		/// <param name="reach">How far the raid reaches from its middle, in meters</param>
		/// <param name="target">Where the target is</param>
		/// <param name="from">Where she is</param>
		/// <param name="side">Her side (see Side)</param>
		/// <param name="ground">The height of the ground, or anything built on it, under the spot</param>
		/// <returns>The spot</returns>
		public static Vector3 FightSpot(Vector3 middle, float reach, Vector3 target, Vector3 from, Vector3 side, float ground)
		{
			Vector3 away = new Vector3(from.x - target.x, 0f, from.z - target.z);
			away = ((away.sqrMagnitude > 0.01f) ? away.normalized : side);
			Vector3 spot = target + away * StandOff + side * TargetSideGap;
			Vector3 outward = new Vector3(spot.x - middle.x, 0f, spot.z - middle.z);
			float farthest = reach + ChaseBeyond;
			if (outward.magnitude > farthest)
			{
				spot = new Vector3(middle.x, spot.y, middle.z) + outward.normalized * farthest;
			}
			spot.y = Mathf.Max(ground + HoverHeight, target.y + OverTarget);
			return(spot);
		}

		/// <summary>
		/// Works out where a leaving valkyrie aims - LeaveAhead along her way out, climbing LeaveClimb for each meter until
		/// she's twice HoverHeight over the ground
		/// </summary>
		/// <param name="from">Where she is</param>
		/// <param name="way">Her way out, flat and of length 1</param>
		/// <param name="ground">The height of the ground, or anything built on it, under her</param>
		/// <returns>The point</returns>
		public static Vector3 LeaveSpot(Vector3 from, Vector3 way, float ground)
		{
			Vector3 spot = from + way * LeaveAhead;
			float climb = ((from.y < ground + HoverHeight * 2f) ? LeaveAhead * LeaveClimb : 0f);
			spot.y = Mathf.Max(from.y + climb, ground + HoverHeight);
			return(spot);
		}

		/// <summary>
		/// Works out the way a valkyrie leaves - out from the raid's middle through where she is, or the way she came in
		/// when she's right over it
		/// </summary>
		/// <param name="middle">The raid's middle</param>
		/// <param name="from">Where she is</param>
		/// <param name="cameIn">The way she came in, flat</param>
		/// <returns>The way, flat and of length 1</returns>
		public static Vector3 LeaveWay(Vector3 middle, Vector3 from, Vector3 cameIn)
		{
			Vector3 way = new Vector3(from.x - middle.x, 0f, from.z - middle.z);
			if (way.sqrMagnitude < 1f)
			{
				way = new Vector3(cameIn.x, 0f, cameIn.z);
			}
			return((way.sqrMagnitude > 0.0001f) ? way.normalized : Vector3.forward);
		}

		/// <summary>
		/// Works out how a valkyrie flies toward a spot - Gain faster for each meter off it, up to the speed given, so she
		/// slows as she comes to it and hovers there
		/// </summary>
		/// <param name="from">Where she is</param>
		/// <param name="spot">Where she should be</param>
		/// <param name="fastest">The fastest she flies, in meters a second</param>
		/// <returns>Her velocity</returns>
		public static Vector3 Steer(Vector3 from, Vector3 spot, float fastest)
		{
			return(Vector3.ClampMagnitude((spot - from) * Gain, fastest));
		}

		/// <summary>
		/// Picks the line a rider shouts, the riders of the same valkyries each a different one
		/// </summary>
		/// <param name="lines">The lines</param>
		/// <param name="seed">A number the valkyries share, picked as they set out</param>
		/// <param name="index">The rider's place, the first being 0</param>
		/// <returns>The line</returns>
		public static string PickLine(string[] lines, int seed, int index)
		{
			int count = lines.Length;
			int at = ((seed % count) + count + index) % count;
			return(lines[at]);
		}
	}
}
