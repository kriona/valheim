using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rooms around the eitr refineries loaded, whose sparks hurt whoever is in there while one runs. The space
	/// around any refinery counts as a room, walled in or not, and has a gate to shut only when an iron gate stands where
	/// the harbor's Refinery has its own (see RefineryRoom)
	/// </summary>
	internal static class RefineryRooms
	{
		/// <summary>
		/// A refinery's room
		/// </summary>
		internal sealed class Room
		{
			/// <summary>
			/// The refinery, and the room's gate, or null when it has none
			/// </summary>
			public Smelter Refinery;
			public Door Gate;

			/// <summary>
			/// Since when the gate has stood open with nobody inside, in Time.time seconds, or -1 (see
			/// RefineryRoom.OpenSince)
			/// </summary>
			public float OpenSince = -1f;

			/// <summary>
			/// Checks whether a point is inside the room
			/// </summary>
			/// <param name="point">The point</param>
			/// <returns>True when it is</returns>
			public bool Contains(Vector3 point)
			{
				return(Refinery != null && RefineryRoom.Contains(Refinery.transform.InverseTransformPoint(point)));
			}

			/// <summary>
			/// Gets where a viking stands outside the gate to shut it
			/// </summary>
			/// <returns>The spot</returns>
			public Vector3 GateStand()
			{
				return(Refinery.transform.TransformPoint(RefineryRoom.GateStand));
			}
		}

		/// <summary>
		/// The gate's prefab name
		/// </summary>
		private const string GatePrefab = "iron_grate";

		/// <summary>
		/// Seconds between looks for the refineries and at their gates
		/// </summary>
		private const float LookInterval = 1f;

		/// <summary>
		/// The rooms found at the last look, and when the next is, in Time.time seconds
		/// </summary>
		private static List<Room> rooms = new List<Room>();
		private static float nextLook;

		/// <summary>
		/// Lists the rooms loaded, looking again every LookInterval seconds
		/// </summary>
		/// <returns>The rooms, whose refineries can be gone since the last look</returns>
		internal static List<Room> All()
		{
			if (Time.time < nextLook)
			{
				return(rooms);
			}
			nextLook = Time.time + LookInterval;
			int refinery = ResourceBook.EitrRefinery.GetStableHashCode();
			List<Room> found = new List<Room>();
			foreach (Smelter smelter in LoadedObjects.Smelters.Loaded())
			{
				if (smelter.m_nview == null || !smelter.m_nview.IsValid() || smelter.m_nview.GetZDO().GetPrefab() != refinery)
				{
					continue;
				}
				Room before = rooms.Find((Room known) => known.Refinery == smelter);
				Room room = new Room { Refinery = smelter, Gate = GateOf(smelter) };
				if (room.Gate != null)
				{
					bool open = (room.Gate.m_nview.GetZDO().GetInt(ZDOVars.s_state) != 0);
					float since = ((before != null && before.Gate == room.Gate) ? before.OpenSince : -1f);
					room.OpenSince = RefineryRoom.OpenSince(open, open && Occupied(room), since, Time.time);
				}
				found.Add(room);
			}
			rooms = found;
			return(rooms);
		}

		/// <summary>
		/// Finds the gate of a refinery's room
		/// </summary>
		/// <param name="refinery">The refinery</param>
		/// <returns>The gate, or null when it has none</returns>
		private static Door GateOf(Smelter refinery)
		{
			int gate = GatePrefab.GetStableHashCode();
			foreach (Door door in VikingDoors.Loaded())
			{
				if (door != null && door.m_nview != null && door.m_nview.IsValid() && door.m_nview.GetZDO().GetPrefab() == gate && RefineryRoom.IsGate(refinery.transform.InverseTransformPoint(door.transform.position)))
				{
					return(door);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether a player, viking or Dvergr is inside a room
		/// </summary>
		/// <param name="room">The room</param>
		/// <returns>True when one is</returns>
		private static bool Occupied(Room room)
		{
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character != null && !character.IsDead() && (character.IsPlayer() || VikingCore.IsLivingViking(character)) && room.Contains(character.transform.position))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a point is inside a refinery's room
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		internal static bool Inside(Vector3 point)
		{
			foreach (Room room in All())
			{
				if (room.Contains(point))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a point is inside the room of a refinery that's running
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		internal static bool Running(Vector3 point)
		{
			foreach (Room room in All())
			{
				if (room.Contains(point) && room.Refinery.m_nview != null && room.Refinery.m_nview.IsValid() && room.Refinery.IsActive())
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether the vikings leave a fire for now, as it stands in the room of a refinery that's running (see
		/// RefineryRoom.LeavesFire)
		/// </summary>
		/// <param name="fire">The fire</param>
		/// <returns>True when they do</returns>
		internal static bool LeavesFire(Fireplace fire)
		{
			if (fire == null || fire.m_nview == null || !fire.m_nview.IsValid())
			{
				return(false);
			}
			return(RefineryRoom.LeavesFire(Running(fire.transform.position), fire.m_nview.GetZDO().GetFloat(ZDOVars.s_fuel)));
		}
	}
}
