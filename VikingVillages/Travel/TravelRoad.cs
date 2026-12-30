using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How a viking gets to a waypoint of its road from the one before - on foot, by boat across the sea, through a
	/// portal from the one before, which stands at the portal it steps into, or flying on a valkyrie
	/// </summary>
	internal enum TravelLeg
	{
		Foot,
		Sea,
		Portal,
		Flight
	}

	/// <summary>
	/// A viking's road to a village - its waypoints, from where it set out to the village, and how each leg between them
	/// is crossed, on foot, by boat, through a portal or on a valkyrie
	/// </summary>
	internal class TravelRoad
	{
		/// <summary>
		/// The waypoints, and for each, how the leg to it is crossed - always on foot for the first, which is where the
		/// road starts
		/// </summary>
		public List<Vector3> Points = new List<Vector3>();
		public List<TravelLeg> Legs = new List<TravelLeg>();

		/// <summary>
		/// For each waypoint, how much of the leg to it is on foot in the Mistlands, from 0 to 1, which takes longer (see
		/// TravelTime.FootPace)
		/// </summary>
		public List<float> Mist = new List<float>();

		/// <summary>
		/// Whether every viking on the road has a grappling hook, so the Mistlands slow them less
		/// </summary>
		public bool Hooks;

		/// <summary>
		/// The version of how a road is written, which a reader turns down a road written another way by
		/// </summary>
		private const int FormatVersion = 3;

		/// <summary>
		/// How many waypoints the road has
		/// </summary>
		public int Count
		{
			get
			{
				return(Points.Count);
			}
		}

		/// <summary>
		/// Adds a waypoint
		/// </summary>
		/// <param name="point">The waypoint</param>
		/// <param name="sea">Whether the leg to it is by sea</param>
		public void Add(Vector3 point, bool sea)
		{
			Add(point, (sea ? TravelLeg.Sea : TravelLeg.Foot));
		}

		/// <summary>
		/// Adds a waypoint
		/// </summary>
		/// <param name="point">The waypoint</param>
		/// <param name="leg">How the leg to it is crossed</param>
		/// <param name="mist">How much of the leg is on foot in the Mistlands, from 0 to 1</param>
		public void Add(Vector3 point, TravelLeg leg, float mist = 0f)
		{
			Points.Add(point);
			Legs.Add((Points.Count > 1) ? leg : TravelLeg.Foot);
			Mist.Add((Points.Count > 1 && leg == TravelLeg.Foot) ? Mathf.Clamp01(mist) : 0f);
		}

		/// <summary>
		/// Adds a waypoint of another road, with the leg to it as it is there
		/// </summary>
		/// <param name="other">The other road</param>
		/// <param name="index">The waypoint's index on it</param>
		public void AddFrom(TravelRoad other, int index)
		{
			Add(other.Points[index], other.LegTo(index), other.MistOf(index));
		}

		/// <summary>
		/// Gets how much of the leg to a waypoint is on foot in the Mistlands
		/// </summary>
		/// <param name="index">The waypoint's index</param>
		/// <returns>The share, from 0 to 1, or 0 for the first waypoint or one past the end</returns>
		public float MistOf(int index)
		{
			return((index > 0 && index < Mist.Count) ? Mist[index] : 0f);
		}

		/// <summary>
		/// Gets how the leg to a waypoint is crossed
		/// </summary>
		/// <param name="index">The waypoint's index</param>
		/// <returns>The leg, on foot for the first waypoint or one past the end</returns>
		public TravelLeg LegTo(int index)
		{
			return((index > 0 && index < Legs.Count) ? Legs[index] : TravelLeg.Foot);
		}

		/// <summary>
		/// Checks whether the leg to a waypoint is by sea
		/// </summary>
		/// <param name="index">The waypoint's index</param>
		/// <returns>True when it is</returns>
		public bool SeaLeg(int index)
		{
			return(LegTo(index) == TravelLeg.Sea);
		}

		/// <summary>
		/// Checks whether the leg to a waypoint is through a portal
		/// </summary>
		/// <param name="index">The waypoint's index</param>
		/// <returns>True when it is</returns>
		public bool PortalLeg(int index)
		{
			return(LegTo(index) == TravelLeg.Portal);
		}

		/// <summary>
		/// Counts the portals the road goes through
		/// </summary>
		/// <returns>How many</returns>
		public int PortalCount()
		{
			return(Legs.FindAll((TravelLeg leg) => leg == TravelLeg.Portal).Count);
		}

		/// <summary>
		/// Finds the portal the road starts through - its first leg through a portal, when every leg before it is on foot
		/// </summary>
		/// <returns>The index of the waypoint the portal leads to, the one before it standing in front of the portal, or
		/// -1 when the road takes to the sea first or goes through no portal</returns>
		public int StartPortal()
		{
			for (int i = 1; i < Points.Count; i++)
			{
				if (LegTo(i) == TravelLeg.Portal)
				{
					return(i);
				}
				if (LegTo(i) != TravelLeg.Foot)
				{
					return(-1);
				}
			}
			return(-1);
		}

		/// <summary>
		/// Works out how long the road takes from its start up to a waypoint
		/// </summary>
		/// <param name="index">The waypoint's index</param>
		/// <param name="boatSpeed">How fast the boat goes, in meters a second</param>
		/// <returns>How long it takes, in seconds</returns>
		public float SecondsTo(int index, float boatSpeed)
		{
			float seconds = 0f;
			for (int i = 1; i <= index && i < Points.Count; i++)
			{
				seconds += LegSeconds(i, boatSpeed);
			}
			return(seconds);
		}

		/// <summary>
		/// Gets the waypoint a viking arriving at the end of the road comes from - the one before the last
		/// </summary>
		/// <returns>The waypoint, or the start when there's only the one</returns>
		public Vector3 Approach()
		{
			return((Points.Count >= 2) ? Points[Points.Count - 2] : ((Points.Count > 0) ? Points[0] : Vector3.zero));
		}

		/// <summary>
		/// Works out how long the rest of the road takes from a point on it - from the point to the next waypoint, then on
		/// along the rest, on foot at TravelTime.Speed, slower in the Mistlands (see TravelTime.FootPace), by sea at a
		/// boat's speed, through a portal in TravelTime.PortalSeconds and flying at TravelTime.FlySpeed
		/// </summary>
		/// <param name="next">The index of the waypoint the viking is heading for</param>
		/// <param name="position">Where the viking is</param>
		/// <param name="boatSpeed">How fast its boat goes, in meters a second</param>
		/// <returns>How long it has left, in seconds</returns>
		public float Seconds(int next, Vector3 position, float boatSpeed)
		{
			if (Points.Count == 0 || next >= Points.Count)
			{
				return(0f);
			}
			next = Mathf.Max(0, next);
			float seconds = LegSeconds(next, Flat(position, Points[next]), boatSpeed);
			for (int i = next + 1; i < Points.Count; i++)
			{
				seconds += LegSeconds(i, boatSpeed);
			}
			return(seconds);
		}

		/// <summary>
		/// Works out how long the whole road takes
		/// </summary>
		/// <param name="boatSpeed">How fast the boat goes, in meters a second</param>
		/// <returns>How long it takes, in seconds</returns>
		public float TotalSeconds(float boatSpeed)
		{
			return((Points.Count > 0) ? Seconds(0, Points[0], boatSpeed) : 0f);
		}

		/// <summary>
		/// Works out how long the road is from a point on it, on foot, by sea and flying alike - a portal covering no ground
		/// </summary>
		/// <param name="next">The index of the waypoint the viking is heading for</param>
		/// <param name="position">Where the viking is</param>
		/// <returns>How far it has left to go, in meters</returns>
		public float Meters(int next, Vector3 position)
		{
			if (Points.Count == 0 || next >= Points.Count)
			{
				return(0f);
			}
			next = Mathf.Max(0, next);
			float meters = (PortalLeg(next) ? 0f : Flat(position, Points[next]));
			for (int i = next + 1; i < Points.Count; i++)
			{
				if (!PortalLeg(i))
				{
					meters += Flat(Points[i - 1], Points[i]);
				}
			}
			return(meters);
		}

		/// <summary>
		/// Works out how much of the road is by sea
		/// </summary>
		/// <returns>How far it goes by sea, in meters</returns>
		public float SeaMeters()
		{
			float meters = 0f;
			for (int i = 1; i < Points.Count; i++)
			{
				if (LegTo(i) == TravelLeg.Sea)
				{
					meters += Flat(Points[i - 1], Points[i]);
				}
			}
			return(meters);
		}

		/// <summary>
		/// Works out how much of the road is on foot in the Mistlands
		/// </summary>
		/// <param name="first">The index of the first waypoint whose leg to it is counted</param>
		/// <returns>How far it goes there, in meters</returns>
		public float MistMeters(int first = 1)
		{
			float meters = 0f;
			for (int i = Mathf.Max(1, first); i < Points.Count; i++)
			{
				meters += Flat(Points[i - 1], Points[i]) * MistOf(i);
			}
			return(meters);
		}

		/// <summary>
		/// Works out how long the leg to a waypoint takes, from the waypoint before
		/// </summary>
		/// <param name="index">The waypoint's index</param>
		/// <param name="boatSpeed">How fast the boat goes, in meters a second</param>
		/// <returns>How long it takes, in seconds, or 0 for the first waypoint or one past the end</returns>
		public float LegSeconds(int index, float boatSpeed)
		{
			if (index <= 0 || index >= Points.Count)
			{
				return(0f);
			}
			return(LegSeconds(index, Flat(Points[index - 1], Points[index]), boatSpeed));
		}

		/// <summary>
		/// Works out how long a stretch of the leg to a waypoint takes
		/// </summary>
		/// <param name="index">The waypoint's index</param>
		/// <param name="meters">How long the stretch is, in meters</param>
		/// <param name="boatSpeed">How fast the boat goes, in meters a second</param>
		/// <returns>How long it takes, in seconds</returns>
		private float LegSeconds(int index, float meters, float boatSpeed)
		{
			switch (LegTo(index))
			{
				case TravelLeg.Sea:
					return(meters / Mathf.Max(0.1f, boatSpeed));
				case TravelLeg.Portal:
					return(TravelTime.PortalSeconds);
				case TravelLeg.Flight:
					return(meters / TravelTime.FlySpeed);
				default:
					return(TravelTime.Seconds(meters) * TravelTime.FootPace(MistOf(index), Hooks));
			}
		}

		/// <summary>
		/// Measures the distance between two points across the ground, leaving out height
		/// </summary>
		/// <param name="a">One point</param>
		/// <param name="b">The other</param>
		/// <returns>The distance, in meters</returns>
		internal static float Flat(Vector3 a, Vector3 b)
		{
			float dx = a.x - b.x;
			float dz = a.z - b.z;
			return(Mathf.Sqrt(dx * dx + dz * dz));
		}

		/// <summary>
		/// Writes the road as bytes
		/// </summary>
		/// <returns>The bytes</returns>
		public byte[] Encode()
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(FormatVersion);
			pkg.Write(Hooks);
			pkg.Write(Points.Count);
			for (int i = 0; i < Points.Count; i++)
			{
				pkg.Write(Points[i]);
				pkg.Write((int)Legs[i]);
				pkg.Write(Mist[i]);
			}
			return(pkg.GetArray());
		}

		/// <summary>
		/// Reads a road from the bytes it's written as
		/// </summary>
		/// <param name="bytes">The bytes, or null</param>
		/// <returns>The road, with no waypoints when it can't be read</returns>
		public static TravelRoad Decode(byte[] bytes)
		{
			TravelRoad road = new TravelRoad();
			if (bytes == null || bytes.Length == 0)
			{
				return(road);
			}
			try
			{
				ZPackage pkg = new ZPackage(bytes);
				if (pkg.ReadInt() != FormatVersion)
				{
					return(road);
				}
				road.Hooks = pkg.ReadBool();
				int count = pkg.ReadInt();
				for (int i = 0; i < count; i++)
				{
					Vector3 point = pkg.ReadVector3();
					int leg = pkg.ReadInt();
					float mist = pkg.ReadSingle();
					road.Add(point, ((leg >= (int)TravelLeg.Foot && leg <= (int)TravelLeg.Flight) ? (TravelLeg)leg : TravelLeg.Foot), mist);
				}
			}
			catch (System.Exception)
			{
				return(new TravelRoad());
			}
			return(road);
		}
	}
}
