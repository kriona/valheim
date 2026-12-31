using System;
using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How a boat sails between its berth in a harbor and open water - every place its hull lies on the way, a step apart,
	/// each checked to have room (see HarborLanes.Sail). It goes out sideways from the deck, turns, and follows its lane
	/// with both its bow and its stern on it, which takes corners as tightly as the lane is wide. Coming in, it sails bow
	/// first to the nearest place it has room to turn around, and backs in from there
	/// </summary>
	internal class HarborSail
	{
		/// <summary>
		/// Where a boat lies - its middle, x east and y north, and which way it faces, in degrees clockwise from north
		/// </summary>
		internal struct Pose
		{
			public Vector2 At;
			public float Yaw;
		}

		/// <summary>
		/// On a ship, how it sails out of its berth in a harbor
		/// </summary>
		private static readonly int SailKey = "kriona.VikingVillages.harborSail".GetStableHashCode();

		/// <summary>
		/// How far apart the places on the way are, in meters and in degrees
		/// </summary>
		internal const float Step = 1f;
		internal const float TurnStep = 5f;

		/// <summary>
		/// How far out from the deck a boat goes before it makes for its lane at most, in meters, and how many places of
		/// the lane it's tried to turn onto it at
		/// </summary>
		private const float MostAway = 20f;
		private const int MostJoins = 30;

		/// <summary>
		/// How near a place the boat has to come to make for the next, in meters and in degrees, and how near its last
		/// </summary>
		private const float NextReach = 0.7f;
		private const float NextAngle = 12f;
		private const float LastReach = 0.6f;
		private const float LastAngle = 8f;

		/// <summary>
		/// How many places before the last the boat slows, how fast it goes backward at most, in meters a second, how
		/// much faster it may go for each meter it still has to a place, how fast it turns for each degree it's off, and
		/// how much a degree off counts next to a meter as the nearest place is looked for
		/// </summary>
		private const int SlowPlaces = 5;
		private const float BackSpeed = 2f;
		private const float SpeedGain = 3f;
		private const float TurnGain = 1.5f;
		private const float DegreeMeters = 0.05f;

		/// <summary>
		/// The places from the berth to open water, facing the way the boat sails out, and which of them it turns around
		/// at coming in
		/// </summary>
		internal readonly List<Pose> Poses;
		internal readonly int TurnAt;

		/// <summary>
		/// Makes a way between a berth and open water
		/// </summary>
		/// <param name="poses">The places, from the berth out</param>
		/// <param name="turnAt">Which of them the boat turns around at coming in</param>
		internal HarborSail(List<Pose> poses, int turnAt)
		{
			Poses = poses;
			TurnAt = Mathf.Clamp(turnAt, 0, poses.Count - 1);
		}

		/// <summary>
		/// Plans how a boat sails out along its lane - leaving the deck sideways for the nearest spot of the lane it can
		/// turn onto it at
		/// </summary>
		/// <param name="lane">The points the lane turns at, from the berth out (see HarborLanes)</param>
		/// <param name="berth">Where the boat lies</param>
		/// <param name="outward">The way out from the deck there, 1 long</param>
		/// <param name="halfLength">How far it reaches from its middle to its bow, in meters</param>
		/// <param name="clear">Whether its hull has room at a place</param>
		/// <returns>The way, or null when it has no room to sail the lane</returns>
		internal static HarborSail Plan(List<Vector2> lane, Pose berth, Vector2 outward, float halfLength, Func<Pose, bool> clear)
		{
			List<float> marks = new List<float> { 0f };
			for (int i = 1; i < lane.Count; i++)
			{
				marks.Add(marks[i - 1] + Vector2.Distance(lane[i - 1], lane[i]));
			}
			int last = Mathf.CeilToInt(marks[marks.Count - 1] / Step);
			List<Pose> along = new List<Pose>();
			int from = 0;
			for (int i = 0; i <= last; i++)
			{
				along.Add(OnLane(lane, marks, Mathf.Min(i * Step, marks[marks.Count - 1]), halfLength));
				if (!clear(along[i]))
				{
					from = i + 1;
				}
			}
			for (int i = from; i <= Mathf.Min(last, from + MostJoins); i++)
			{
				List<Pose> poses = Leave(berth, outward, along[i], clear);
				if (poses == null)
				{
					continue;
				}
				int joined = poses.Count - 1;
				poses.AddRange(along.GetRange(i + 1, last - i));
				for (int j = joined; j < poses.Count; j++)
				{
					if (Turn(poses[j], 180f).TrueForAll((Pose pose) => clear(pose)))
					{
						return(new HarborSail(poses, j));
					}
				}
			}
			return(null);
		}

		/// <summary>
		/// Plans how a boat gets from its berth onto its lane - out from the deck without turning, as little as it can,
		/// then over to the lane, where it turns the shorter way around, or the longer where that has no room
		/// </summary>
		/// <param name="berth">Where the boat lies</param>
		/// <param name="outward">The way out from the deck, 1 long</param>
		/// <param name="to">Where it lies on the lane</param>
		/// <param name="clear">Whether its hull has room at a place</param>
		/// <returns>The places, or null when it can't get there</returns>
		private static List<Pose> Leave(Pose berth, Vector2 outward, Pose to, Func<Pose, bool> clear)
		{
			float turn = Mathf.DeltaAngle(berth.Yaw, to.Yaw);
			Pose there = new Pose { At = to.At, Yaw = berth.Yaw };
			List<Pose> turning = Turn(there, turn);
			if (!turning.TrueForAll((Pose pose) => clear(pose)))
			{
				turning = Turn(there, turn - Mathf.Sign(turn) * 360f);
				if (!turning.TrueForAll((Pose pose) => clear(pose)))
				{
					return(null);
				}
			}
			List<Pose> poses = new List<Pose>();
			for (float away = 0f; away <= MostAway; away += Step)
			{
				Pose off = new Pose { At = berth.At + outward * away, Yaw = berth.Yaw };
				if (!clear(off))
				{
					return(null);
				}
				List<Pose> over = Slide(off, to.At);
				if (over.TrueForAll((Pose pose) => clear(pose)))
				{
					poses.AddRange(over);
					poses.AddRange(turning);
					return(poses);
				}
				poses.Add(off);
			}
			return(null);
		}

		/// <summary>
		/// Lists the places on the way out
		/// </summary>
		/// <returns>The places, from the berth to open water</returns>
		internal List<Pose> Out()
		{
			return(Poses);
		}

		/// <summary>
		/// Lists the places on the way in - bow first to where the boat turns around, and backward from there
		/// </summary>
		/// <returns>The places, from open water to the berth</returns>
		internal List<Pose> In()
		{
			List<Pose> way = new List<Pose>();
			for (int i = Poses.Count - 1; i >= TurnAt; i--)
			{
				way.Add(new Pose { At = Poses[i].At, Yaw = Poses[i].Yaw + 180f });
			}
			way.AddRange(Turn(way[way.Count - 1], -180f));
			for (int i = TurnAt - 1; i >= 0; i--)
			{
				way.Add(Poses[i]);
			}
			return(way);
		}

		/// <summary>
		/// Moves the way to where a harbor stands
		/// </summary>
		/// <param name="origin">Where it stands</param>
		/// <param name="turn">How it's turned</param>
		/// <returns>The way in the world</returns>
		internal HarborSail Placed(Vector3 origin, Quaternion turn)
		{
			Vector3 north = turn * Vector3.forward;
			float yaw = YawOf(new Vector2(north.x, north.z));
			return(new HarborSail(Poses.ConvertAll((Pose pose) =>
			{
				Vector3 at = origin + turn * new Vector3(pose.At.x, 0f, pose.At.y);
				return(new Pose { At = new Vector2(at.x, at.z), Yaw = pose.Yaw + yaw });
			}), TurnAt));
		}

		/// <summary>
		/// Finds the place on a way nearest to where a boat lies
		/// </summary>
		/// <param name="way">The way</param>
		/// <param name="boat">Where it lies</param>
		/// <returns>The place's number</returns>
		internal static int Nearest(List<Pose> way, Pose boat)
		{
			int nearest = 0;
			float best = float.MaxValue;
			for (int i = 0; i < way.Count; i++)
			{
				float off = Vector2.Distance(way[i].At, boat.At) + Mathf.Abs(Mathf.DeltaAngle(way[i].Yaw, boat.Yaw)) * DegreeMeters;
				if (off < best)
				{
					best = off;
					nearest = i;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Works out how a boat moves along a way from where it lies
		/// </summary>
		/// <param name="way">The way</param>
		/// <param name="boat">Where the boat lies</param>
		/// <param name="next">The number of the place it makes for, moved on as it gets there</param>
		/// <param name="velocity">Set to how fast it moves and which way, in meters a second</param>
		/// <param name="turn">Set to how fast it turns, in degrees a second, to the right above 0</param>
		/// <returns>True once it's at the last place</returns>
		internal static bool Follow(List<Pose> way, Pose boat, ref int next, out Vector2 velocity, out float turn)
		{
			while (next < way.Count - 1 && IsAt(way[next], boat, NextReach, NextAngle))
			{
				next++;
			}
			velocity = Vector2.zero;
			turn = 0f;
			if (next >= way.Count - 1 && IsAt(way[next], boat, LastReach, LastAngle))
			{
				return(true);
			}
			Vector2 toward = way[next].At - boat.At;
			float distance = toward.magnitude;
			float off = Mathf.DeltaAngle(boat.Yaw, way[next].Yaw);
			turn = Mathf.Clamp(off * TurnGain, -BoatRules.HarborTurnMost, BoatRules.HarborTurnMost);
			if (distance < 0.01f)
			{
				return(false);
			}
			float ahead = Vector2.Dot(toward / distance, Forward(boat.Yaw));
			float most = ((ahead > 0.7f) ? BoatRules.HarborSpeed : ((ahead < -0.7f) ? BackSpeed : BoatRules.DockBackSpeed));
			if (next >= way.Count - SlowPlaces)
			{
				most = Mathf.Min(most, BoatRules.DockBackSpeed);
			}
			// No faster than it turns to face the way it lies there, so it never swings its ends out of its lane
			float turning = Mathf.Abs(off) / BoatRules.HarborTurnMost;
			velocity = toward / distance * Mathf.Min(most, distance * SpeedGain, distance / Mathf.Max(turning, 0.01f));
			return(false);
		}

		/// <summary>
		/// Checks whether a boat sailing this way could bump into one sailing another
		/// </summary>
		/// <param name="other">The other way</param>
		/// <param name="gap">How far apart their middles have to stay, in meters</param>
		/// <returns>True when the ways come nearer than that</returns>
		internal bool Meets(HarborSail other, float gap)
		{
			return(Poses.Exists((Pose pose) => other.Near(pose.At, gap)));
		}

		/// <summary>
		/// Checks whether the way passes near a point
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="reach">How near, in meters</param>
		/// <returns>True when it does</returns>
		internal bool Near(Vector2 point, float reach)
		{
			return(Poses.Exists((Pose pose) => (pose.At - point).sqrMagnitude <= reach * reach));
		}

		/// <summary>
		/// Notes the way on a ship
		/// </summary>
		/// <param name="ship">The ship's ZDO, owned by this client</param>
		internal void Note(ZDO ship)
		{
			ship.Set(SailKey, Encode());
		}

		/// <summary>
		/// Reads the way noted on a ship
		/// </summary>
		/// <param name="ship">The ship's ZDO, or null</param>
		/// <returns>The way, or null when the ship has no berth in a harbor</returns>
		internal static HarborSail Of(ZDO ship)
		{
			return((ship != null) ? Decode(ship.GetByteArray(SailKey)) : null);
		}

		/// <summary>
		/// Writes the way as bytes
		/// </summary>
		/// <returns>The bytes</returns>
		internal byte[] Encode()
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(TurnAt);
			pkg.Write(Poses.Count);
			foreach (Pose pose in Poses)
			{
				pkg.Write(pose.At.x);
				pkg.Write(pose.At.y);
				pkg.Write(pose.Yaw);
			}
			return(pkg.GetArray());
		}

		/// <summary>
		/// Reads a way from the bytes it's written as
		/// </summary>
		/// <param name="bytes">The bytes, or null</param>
		/// <returns>The way, or null when there's none</returns>
		internal static HarborSail Decode(byte[] bytes)
		{
			if (bytes == null || bytes.Length == 0)
			{
				return(null);
			}
			ZPackage pkg = new ZPackage(bytes);
			int turnAt = pkg.ReadInt();
			int count = pkg.ReadInt();
			List<Pose> poses = new List<Pose>();
			for (int i = 0; i < count; i++)
			{
				poses.Add(new Pose { At = new Vector2(pkg.ReadSingle(), pkg.ReadSingle()), Yaw = pkg.ReadSingle() });
			}
			return((count > 0) ? new HarborSail(poses, turnAt) : null);
		}

		/// <summary>
		/// Gets the way a boat faces
		/// </summary>
		/// <param name="yaw">Its yaw, in degrees</param>
		/// <returns>The way, 1 long</returns>
		internal static Vector2 Forward(float yaw)
		{
			return(new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad)));
		}

		/// <summary>
		/// Gets the yaw of a boat facing a way
		/// </summary>
		/// <param name="way">The way</param>
		/// <returns>The yaw, in degrees</returns>
		internal static float YawOf(Vector2 way)
		{
			return(Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg);
		}

		/// <summary>
		/// Lists the places as a boat moves to a point without turning
		/// </summary>
		/// <param name="from">Where it lies</param>
		/// <param name="to">The point</param>
		/// <returns>The places, from where it lies to the point</returns>
		private static List<Pose> Slide(Pose from, Vector2 to)
		{
			List<Pose> way = new List<Pose>();
			int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from.At, to) / Step));
			for (int i = 0; i <= steps; i++)
			{
				way.Add(new Pose { At = Vector2.Lerp(from.At, to, (float)i / steps), Yaw = from.Yaw });
			}
			return(way);
		}

		/// <summary>
		/// Lists the places as a boat turns on the spot
		/// </summary>
		/// <param name="from">Where it lies</param>
		/// <param name="turn">How far it turns, in degrees, to the right above 0</param>
		/// <returns>The places after it</returns>
		private static List<Pose> Turn(Pose from, float turn)
		{
			List<Pose> way = new List<Pose>();
			int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(turn) / TurnStep));
			for (int i = 1; i <= steps; i++)
			{
				way.Add(new Pose { At = from.At, Yaw = from.Yaw + turn * i / steps });
			}
			return(way);
		}

		/// <summary>
		/// Finds where a boat lies with both its bow and its stern on a lane
		/// </summary>
		/// <param name="lane">The points the lane turns at</param>
		/// <param name="marks">How far along the lane each is, in meters</param>
		/// <param name="along">How far along it the boat is, in meters</param>
		/// <param name="halfLength">How far it reaches from its middle to its bow, in meters</param>
		/// <returns>The place</returns>
		private static Pose OnLane(List<Vector2> lane, List<float> marks, float along, float halfLength)
		{
			Vector2 stern = PointAt(lane, marks, along - halfLength);
			Vector2 bow = PointAt(lane, marks, along + halfLength);
			return(new Pose { At = (stern + bow) / 2f, Yaw = YawOf(bow - stern) });
		}

		/// <summary>
		/// Finds a point along a lane, which runs on in a line past both its ends
		/// </summary>
		/// <param name="lane">The points the lane turns at</param>
		/// <param name="marks">How far along the lane each is, in meters</param>
		/// <param name="along">How far along it the point is, in meters</param>
		/// <returns>The point</returns>
		private static Vector2 PointAt(List<Vector2> lane, List<float> marks, float along)
		{
			int leg = 1;
			while (leg < lane.Count - 1 && along > marks[leg])
			{
				leg++;
			}
			return(lane[leg - 1] + (lane[leg] - lane[leg - 1]).normalized * (along - marks[leg - 1]));
		}

		/// <summary>
		/// Checks whether a boat is at a place
		/// </summary>
		/// <param name="place">The place</param>
		/// <param name="boat">Where the boat lies</param>
		/// <param name="reach">How near it has to be, in meters</param>
		/// <param name="angle">How near facing the way it lies there, in degrees</param>
		/// <returns>True when it is</returns>
		private static bool IsAt(Pose place, Pose boat, float reach, float angle)
		{
			return(Vector2.Distance(place.At, boat.At) <= reach && Mathf.Abs(Mathf.DeltaAngle(place.Yaw, boat.Yaw)) <= angle);
		}
	}
}
