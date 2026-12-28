using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The food a city's Jarl is bringing to its buildings (see VillageLife.FindJarlDelivery), noted on the Jarl's ZDO so
	/// every game plans its deliveries around it. The game running the Jarl writes the note as a trip starts and as each
	/// chest gets its delivery, and clears it as the trip ends. Otherwise a note runs out after Seconds, like a claim on
	/// one of the city's orders (see CityOrderClaims), so a Jarl who unloads partway leaves no building looking stocked
	/// </summary>
	internal static class CityJarlTrip
	{
		/// <summary>
		/// On a city's Jarl, the trip they're on or go on with later
		/// </summary>
		internal static readonly int TripKey = "kriona.VikingVillages.cityJarlTrip".GetStableHashCode();

		/// <summary>
		/// How long a note lasts unless it's written again, in seconds
		/// </summary>
		internal const float Seconds = CityOrderClaims.ClaimSeconds;

		/// <summary>
		/// How near a noted chest's place a chest is to be the same one, in meters
		/// </summary>
		private const float SameChest = 0.1f;

		/// <summary>
		/// One delivery the trip has left - where its chest stands, the item's prefab and how many. A chest goes by its
		/// place, since it never moves and a city's two taverns have chests of the same role
		/// </summary>
		internal struct Stop
		{
			public Vector3 At;
			public string Item;
			public int Count;
		}

		/// <summary>
		/// A noted trip - the deliveries it has left and when the note runs out, in world ticks
		/// </summary>
		internal class Trip
		{
			public long Until;
			public List<Stop> Stops = new List<Stop>();
		}

		/// <summary>
		/// The trip of a viking who has none noted, only read
		/// </summary>
		private static readonly Trip None = new Trip();

		/// <summary>
		/// The trips noted when they were last read, by the viking's ZDO, with the ZDO's revision then
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<uint, Trip>> read = new Dictionary<ZDOID, KeyValuePair<uint, Trip>>();

		/// <summary>
		/// Writes a trip for the Jarl's ZDO
		/// </summary>
		/// <param name="trip">The trip</param>
		/// <returns>The bytes, none for a trip with no deliveries left</returns>
		internal static byte[] Write(Trip trip)
		{
			if (trip.Stops.Count == 0)
			{
				return(new byte[0]);
			}
			ZPackage pkg = new ZPackage();
			pkg.Write(trip.Until);
			pkg.Write(trip.Stops.Count);
			foreach (Stop stop in trip.Stops)
			{
				pkg.Write(stop.At);
				pkg.Write(stop.Item);
				pkg.Write(stop.Count);
			}
			return(pkg.GetArray());
		}

		/// <summary>
		/// Reads a trip written by Write
		/// </summary>
		/// <param name="bytes">The bytes, or null</param>
		/// <returns>The trip, with no deliveries when there's none or it can't be read</returns>
		internal static Trip Read(byte[] bytes)
		{
			if (bytes == null || bytes.Length == 0)
			{
				return(new Trip());
			}
			try
			{
				ZPackage pkg = new ZPackage(bytes);
				Trip trip = new Trip { Until = pkg.ReadLong() };
				int count = pkg.ReadInt();
				for (int i = 0; i < count; i++)
				{
					trip.Stops.Add(new Stop { At = pkg.ReadVector3(), Item = pkg.ReadString(), Count = pkg.ReadInt() });
				}
				return(trip);
			}
			catch (System.Exception)
			{
				return(new Trip());
			}
		}

		/// <summary>
		/// Lists the deliveries a noted trip still has to make
		/// </summary>
		/// <param name="trip">The trip</param>
		/// <param name="now">The world time, in ticks</param>
		/// <returns>The deliveries, only read, none once the note has run out</returns>
		internal static List<Stop> Bringing(Trip trip, long now)
		{
			return((trip.Until > now) ? trip.Stops : None.Stops);
		}

		/// <summary>
		/// Checks whether a trip is written to the ZDO anew - when its deliveries differ from those noted, or the note is
		/// past half its time (see CityOrderClaims.Renews) - so noting it every second doesn't send the ZDO each time
		/// </summary>
		/// <param name="noted">The trip noted</param>
		/// <param name="stops">The deliveries the trip has left now</param>
		/// <param name="now">The world time, in ticks</param>
		/// <param name="noteTicks">How long a note lasts, in ticks</param>
		/// <returns>True when it is, never for a trip with none left while none are noted</returns>
		internal static bool Rewrites(Trip noted, List<Stop> stops, long now, long noteTicks)
		{
			if (stops.Count != noted.Stops.Count)
			{
				return(true);
			}
			for (int i = 0; i < stops.Count; i++)
			{
				if (!Same(stops[i], noted.Stops[i]))
				{
					return(true);
				}
			}
			return(stops.Count > 0 && CityOrderClaims.Renews(noted.Until, now, noteTicks));
		}

		/// <summary>
		/// Checks whether two deliveries are the same - as many of the same item to the same chest
		/// </summary>
		/// <param name="a">The first delivery</param>
		/// <param name="b">The second delivery</param>
		/// <returns>True when they are</returns>
		private static bool Same(Stop a, Stop b)
		{
			return(GoesTo(a, b.At) && a.Item == b.Item && a.Count == b.Count);
		}

		/// <summary>
		/// Checks whether a trip this game remembers is over, since another game ran the Jarl meanwhile and noted none, or
		/// a trip with none of its deliveries
		/// </summary>
		/// <param name="noted">The trip noted</param>
		/// <param name="stops">The deliveries this game remembers</param>
		/// <returns>True when it is</returns>
		internal static bool TakenOver(Trip noted, List<Stop> stops)
		{
			return(stops.Count > 0 && !stops.Exists((Stop stop) => noted.Stops.Exists((Stop other) => Same(stop, other))));
		}

		/// <summary>
		/// Checks whether a noted delivery goes to the chest standing at a place
		/// </summary>
		/// <param name="stop">The delivery</param>
		/// <param name="chest">Where the chest stands</param>
		/// <returns>True when it does</returns>
		internal static bool GoesTo(Stop stop, Vector3 chest)
		{
			return(Vector3.Distance(stop.At, chest) < SameChest);
		}

		/// <summary>
		/// Notes a trip on the Jarl's ZDO when it's due (see Rewrites), or clears the note, on the game running the Jarl
		/// </summary>
		/// <param name="jarl">The Jarl's ZDO</param>
		/// <param name="stops">The deliveries the trip has left, empty to clear the note</param>
		internal static void Note(ZDO jarl, List<Stop> stops)
		{
			long now = NetTime.Now();
			long ticks = NetTime.Ticks(Seconds);
			if (jarl.IsOwner() && Rewrites(Of(jarl), stops, now, ticks))
			{
				jarl.Set(TripKey, Write(new Trip { Until = now + ticks, Stops = stops }));
			}
		}

		/// <summary>
		/// Clears the note on a viking's ZDO, if it has one, as they die on the game running them
		/// </summary>
		/// <param name="viking">The viking's ZDO</param>
		internal static void Clear(ZDO viking)
		{
			Note(viking, None.Stops);
		}

		/// <summary>
		/// Gets the trip noted on a viking's ZDO, run out or not, read again only once the ZDO has changed
		/// </summary>
		/// <param name="viking">The viking's ZDO</param>
		/// <returns>The trip, only read, with no deliveries when none is noted</returns>
		internal static Trip Of(ZDO viking)
		{
			byte[] bytes = viking.GetByteArray(TripKey);
			if (bytes == null || bytes.Length == 0)
			{
				return(None);
			}
			if (read.TryGetValue(viking.m_uid, out KeyValuePair<uint, Trip> known) && known.Key == viking.DataRevision)
			{
				return(known.Value);
			}
			Trip trip = Read(bytes);
			read[viking.m_uid] = new KeyValuePair<uint, Trip>(viking.DataRevision, trip);
			return(trip);
		}

		/// <summary>
		/// Forgets the trips read as the world is left
		/// </summary>
		internal static void Forget()
		{
			read.Clear();
		}
	}
}
