using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Where the Jarl and their guests sit while a Dvergr envoy's mages keep with them in the Jarl's house (see CITIES.md's
	/// Dvergr Envoy) - the Jarl on the throne, the Ambassador in the chair across from it, the other mage in a chair
	/// beside the Ambassador's and the Jarl's spouse in the chair across from that mage's. Every client works the seats
	/// out the same way from where the house's chairs stand, so the mages and the Jarl needn't be run by the same one
	/// </summary>
	internal static class EnvoySeating
	{
		/// <summary>
		/// Who sits - the Jarl, the envoy's 2-star mage, its other mage keeping with the Jarl, and the Jarl's spouse
		/// </summary>
		internal enum Guest
		{
			Jarl,
			Ambassador,
			Second,
			Spouse
		}

		/// <summary>
		/// A chair as the plan sees it - where its sitter is held, level, which way they face, level, and whether it's a
		/// throne
		/// </summary>
		internal struct Seat
		{
			public Vector2 At;
			public Vector2 Facing;
			public bool Throne;
		}

		/// <summary>
		/// How far apart two seats' facings are to count as facing each other, and how near to count as facing the same
		/// way, as the dot product of their facings
		/// </summary>
		private const float Facing = -0.5f;
		private const float Alike = 0.5f;

		/// <summary>
		/// What a throne's prefab name has in it
		/// </summary>
		private const string ThroneName = "throne";

		/// <summary>
		/// How far past the Jarl's house's walls a chair still counts as in it, in meters
		/// </summary>
		private const float HousePadding = 0.5f;

		/// <summary>
		/// Works out who sits where - the Jarl on the first throne, or else the seat nearest the house's middle, the
		/// Ambassador in the seat most directly across from the Jarl's, the other mage in the seat nearest the
		/// Ambassador's that faces the same way, and the spouse in the seat most directly across from the other mage's.
		/// A guest with no seat facing the right way takes the free one nearest where they'd sit
		/// </summary>
		/// <param name="seats">The seats</param>
		/// <param name="middle">The house's middle, level</param>
		/// <returns>Each guest's seat, by Guest, or -1 for one without a seat</returns>
		internal static int[] Assign(IList<Seat> seats, Vector2 middle)
		{
			int[] taken = { -1, -1, -1, -1 };
			if (seats.Count == 0)
			{
				return(taken);
			}
			int jarl = seats.Count;
			for (int i = 0; i < seats.Count && jarl == seats.Count; i++)
			{
				if (seats[i].Throne)
				{
					jarl = i;
				}
			}
			if (jarl == seats.Count)
			{
				jarl = Nearest(seats, middle, taken, null);
			}
			taken[(int)Guest.Jarl] = jarl;
			int ambassador = Across(seats, jarl, taken);
			taken[(int)Guest.Ambassador] = ((ambassador >= 0) ? ambassador : Nearest(seats, seats[jarl].At, taken, null));
			if (taken[(int)Guest.Ambassador] < 0)
			{
				return(taken);
			}
			Seat first = seats[taken[(int)Guest.Ambassador]];
			int second = Nearest(seats, first.At, taken, first.Facing);
			taken[(int)Guest.Second] = ((second >= 0) ? second : Nearest(seats, first.At, taken, null));
			if (taken[(int)Guest.Second] < 0)
			{
				return(taken);
			}
			int spouse = Across(seats, taken[(int)Guest.Second], taken);
			if (spouse < 0)
			{
				spouse = Nearest(seats, seats[jarl].At, taken, seats[jarl].Facing);
			}
			taken[(int)Guest.Spouse] = ((spouse >= 0) ? spouse : Nearest(seats, seats[jarl].At, taken, null));
			return(taken);
		}

		/// <summary>
		/// Finds the free seat most directly across from one - facing it, in front of it, and least off to its side,
		/// the nearer of two as far off
		/// </summary>
		/// <param name="seats">The seats</param>
		/// <param name="from">The seat to look across from</param>
		/// <param name="taken">The seats already taken</param>
		/// <returns>The seat, or -1 when none is across from it</returns>
		private static int Across(IList<Seat> seats, int from, int[] taken)
		{
			Seat origin = seats[from];
			Vector2 side = new Vector2(origin.Facing.y, -origin.Facing.x);
			int best = -1;
			float bestOff = 0f;
			float bestAhead = 0f;
			for (int i = 0; i < seats.Count; i++)
			{
				Vector2 offset = seats[i].At - origin.At;
				float ahead = Vector2.Dot(offset, origin.Facing);
				if (System.Array.IndexOf(taken, i) >= 0 || Vector2.Dot(seats[i].Facing, origin.Facing) > Facing || ahead <= 0f)
				{
					continue;
				}
				float off = Mathf.Abs(Vector2.Dot(offset, side));
				if (best < 0 || off < bestOff - 0.01f || (Mathf.Abs(off - bestOff) <= 0.01f && ahead < bestAhead))
				{
					best = i;
					bestOff = off;
					bestAhead = ahead;
				}
			}
			return(best);
		}

		/// <summary>
		/// Finds the free seat nearest a point, of those facing a way when one is given
		/// </summary>
		/// <param name="seats">The seats</param>
		/// <param name="point">The point</param>
		/// <param name="taken">The seats already taken</param>
		/// <param name="facing">The way it faces, or null for any</param>
		/// <returns>The seat, or -1 when none is free</returns>
		private static int Nearest(IList<Seat> seats, Vector2 point, int[] taken, Vector2? facing)
		{
			int best = -1;
			float bestDistance = 0f;
			for (int i = 0; i < seats.Count; i++)
			{
				if (System.Array.IndexOf(taken, i) >= 0 || (facing.HasValue && Vector2.Dot(seats[i].Facing, facing.Value) < Alike))
				{
					continue;
				}
				float distance = Vector2.Distance(seats[i].At, point);
				if (best < 0 || distance < bestDistance)
				{
					best = i;
					bestDistance = distance;
				}
			}
			return(best);
		}

		/// <summary>
		/// Finds a guest's chair in a city's Jarl's house
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="guest">The guest</param>
		/// <returns>The chair, or null when the house isn't loaded or has none for them</returns>
		internal static Chair SeatOf(Village city, Guest guest)
		{
			if (city == null || ZNetScene.instance == null)
			{
				return(null);
			}
			string design = CityHomes.DesignFor(CityProfessions.Profession.Jarl, true);
			CityHomes.Place place = CityHomes.Places(city).Find((CityHomes.Place candidate) => CityDesigns.Is(candidate.Design, design));
			if (place.Design == null)
			{
				return(null);
			}
			List<Chair> chairs = new List<Chair>();
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				ZNetView view = instance.Value;
				if (view == null || !Village.InHouse(place.House, view.transform.position, HousePadding))
				{
					continue;
				}
				Chair chair = view.GetComponentInChildren<Chair>();
				if (chair != null && chair.m_attachPoint != null && !chair.m_inShip)
				{
					chairs.Add(chair);
				}
			}
			// Sorted by where they stand, so every client lists them in the same order
			chairs.Sort((Chair a, Chair b) =>
			{
				Vector3 pa = a.m_attachPoint.position;
				Vector3 pb = b.m_attachPoint.position;
				return((pa.x != pb.x) ? pa.x.CompareTo(pb.x) : pa.z.CompareTo(pb.z));
			});
			List<Seat> seats = new List<Seat>();
			foreach (Chair chair in chairs)
			{
				Vector3 at = chair.m_attachPoint.position;
				Vector3 facing = Vector3.ProjectOnPlane(chair.m_attachPoint.forward, Vector3.up).normalized;
				ZNetView view = chair.GetComponentInParent<ZNetView>();
				bool throne = (view != null && Utils.GetPrefabName(view.gameObject).ToLowerInvariant().Contains(ThroneName));
				seats.Add(new Seat { At = new Vector2(at.x, at.z), Facing = new Vector2(facing.x, facing.z), Throne = throne });
			}
			int[] plan = Assign(seats, new Vector2(place.House.Center.x, place.House.Center.z));
			int index = plan[(int)guest];
			return((index >= 0) ? chairs[index] : null);
		}
	}
}
