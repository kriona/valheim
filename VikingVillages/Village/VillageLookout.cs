using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The lookout towers of a village's farm - the game's tower room, a 2 by 2 meter wooden floor up on poles, reached
	/// by two stepladders - where its vikings stand a while to look out over the land (see VillageLife.LookoutJob).
	/// The towers are found from the rooms the game saves on the farm's generator, so a village a player started has none
	/// </summary>
	internal static class VillageLookout
	{
		/// <summary>
		/// The farm's tower room, the floor its vikings stand on and the stepladders up to it
		/// </summary>
		internal const string TowerRoom = "woodfarm_tower";
		private static readonly int floorPrefab = "wood_floor".GetStableHashCode();
		private static readonly int ladderPrefab = "wood_stepladder".GetStableHashCode();

		/// <summary>
		/// How far from the tower room's spot its floor can stand, how high above the ground under it the floor has to be,
		/// and how near it a stepladder up to it has to stand, in meters
		/// </summary>
		private const float FloorReach = 8f;
		private const float FloorHeightMin = 2.5f;
		private const float LadderReach = 4f;

		/// <summary>
		/// How long the towers' floors found are kept before they're looked for again, in seconds
		/// </summary>
		private const float LookAgain = 30f;

		/// <summary>
		/// Where each farm's tower rooms stand, by its generator, read once from the rooms the game saves on it
		/// </summary>
		private static readonly Dictionary<ZDOID, List<Vector3>> towers = new Dictionary<ZDOID, List<Vector3>>();

		/// <summary>
		/// Where each village's lookout floors stand, by its generator, and when they were found, in Time.time
		/// </summary>
		private static readonly Dictionary<ZDOID, List<Vector3>> floors = new Dictionary<ZDOID, List<Vector3>>();
		private static readonly Dictionary<ZDOID, float> foundAt = new Dictionary<ZDOID, float>();

		/// <summary>
		/// The objects in the zones around a tower, and where the wooden floors and stepladders near it stand, kept to fill
		/// again each time
		/// </summary>
		private static readonly List<ZDO> nearZdos = new List<ZDO>();
		private static readonly List<Vector3> nearFloors = new List<Vector3>();
		private static readonly List<Vector3> nearLadders = new List<Vector3>();

		/// <summary>
		/// Picks one of a village's lookout floors still standing, with a stepladder up to it, at random
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="spot">Where a viking stands on it, the middle of the floor</param>
		/// <returns>True when the village has one</returns>
		public static bool Pick(Village village, out Vector3 spot)
		{
			spot = Vector3.zero;
			List<Vector3> found = Floors(village);
			if (found.Count == 0)
			{
				return(false);
			}
			spot = found[Random.Range(0, found.Count)];
			return(true);
		}

		/// <summary>
		/// Finds a village's lookout floors still standing, again every LookAgain seconds
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The middle of each floor</returns>
		private static List<Vector3> Floors(Village village)
		{
			if (village == null || village.Zdo == null)
			{
				return(new List<Vector3>());
			}
			ZDOID id = village.Zdo.m_uid;
			if (floors.TryGetValue(id, out List<Vector3> found) && Time.time < foundAt[id] + LookAgain)
			{
				return(found);
			}
			found = new List<Vector3>();
			foreach (Vector3 tower in Towers(village.Zdo))
			{
				if (FindFloor(tower, out Vector3 floor))
				{
					found.Add(floor);
				}
			}
			floors[id] = found;
			foundAt[id] = Time.time;
			return(found);
		}

		/// <summary>
		/// Finds where a farm's tower rooms stand, from the rooms the game saves on its generator (see
		/// DungeonGenerator.Save), remembering them
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <returns>Where each tower room stands</returns>
		private static List<Vector3> Towers(ZDO generator)
		{
			if (towers.TryGetValue(generator.m_uid, out List<Vector3> found))
			{
				return(found);
			}
			found = new List<Vector3>();
			if (generator.GetByteArray(ZDOVars.s_roomData, out byte[] data))
			{
				found = RoomsOf(data, TowerRoom.GetStableHashCode());
			}
			towers[generator.m_uid] = found;
			return(found);
		}

		/// <summary>
		/// Reads where the rooms of one kind stand from the rooms a dungeon generator saves - how many there are, then for
		/// each its room's hash, position and rotation, the rotation as its three angles (see DungeonGenerator.Save and
		/// Utils.Write)
		/// </summary>
		/// <param name="data">The saved rooms</param>
		/// <param name="hash">The hash of the kind of room's name</param>
		/// <returns>Where each room of that kind stands</returns>
		internal static List<Vector3> RoomsOf(byte[] data, int hash)
		{
			List<Vector3> rooms = new List<Vector3>();
			using (BinaryReader reader = new BinaryReader(new MemoryStream(data)))
			{
				int count = reader.ReadInt32();
				for (int i = 0; i < count; i++)
				{
					int room = reader.ReadInt32();
					Vector3 position = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
					for (int angle = 0; angle < 3; angle++)
					{
						reader.ReadSingle();
					}
					if (room == hash)
					{
						rooms.Add(position);
					}
				}
			}
			return(rooms);
		}

		/// <summary>
		/// Finds the floor of a tower among the loaded wooden floors and stepladders within FloorReach of its room's spot
		/// (see HighestFloor). They're found from the ZDOs in the zones around it, by prefab first, since only a few of the
		/// thousands of pieces loaded are near a tower
		/// </summary>
		/// <param name="tower">Where the tower room stands</param>
		/// <param name="floor">The floor's middle</param>
		/// <returns>True when it's standing</returns>
		private static bool FindFloor(Vector3 tower, out Vector3 floor)
		{
			nearZdos.Clear();
			nearFloors.Clear();
			nearLadders.Clear();
			VillageRespawn.ZdosNear(tower, FloorReach, nearZdos);
			foreach (ZDO zdo in nearZdos)
			{
				int prefab = zdo.GetPrefab();
				if (prefab != floorPrefab && prefab != ladderPrefab)
				{
					continue;
				}
				Vector3 at = zdo.GetPosition();
				if (Vector3.Distance(tower, at) < FloorReach && ZNetScene.instance.HaveInstance(zdo))
				{
					((prefab == floorPrefab) ? nearFloors : nearLadders).Add(at);
				}
			}
			nearZdos.Clear();
			return(HighestFloor(nearFloors, nearLadders, ZoneSystem.instance.GetGroundHeight, out floor));
		}

		/// <summary>
		/// Picks the floor a tower's vikings stand on - the highest at least FloorHeightMin above the ground under it, with
		/// a stepladder within LadderReach of it
		/// </summary>
		/// <param name="standing">The middle of each wooden floor near the tower</param>
		/// <param name="ladders">Where each stepladder near the tower stands</param>
		/// <param name="groundHeight">Gives the height of the ground under a point, asked only for a floor that passes the
		/// other checks, since the game casts a ray for it</param>
		/// <param name="floor">The floor's middle</param>
		/// <returns>True when there is one</returns>
		internal static bool HighestFloor(List<Vector3> standing, List<Vector3> ladders, System.Func<Vector3, float> groundHeight, out Vector3 floor)
		{
			floor = Vector3.zero;
			bool found = false;
			foreach (Vector3 at in standing)
			{
				if (found && at.y <= floor.y)
				{
					continue;
				}
				if (!ladders.Exists((Vector3 ladder) => Vector3.Distance(ladder, at) <= LadderReach))
				{
					continue;
				}
				if (at.y - groundHeight(at) < FloorHeightMin)
				{
					continue;
				}
				floor = at;
				found = true;
			}
			return(found);
		}

		/// <summary>
		/// Forgets the towers and floors of the world being left, which are by its generators' ZDOIDs - another world
		/// numbers its ZDOs afresh, so the same ZDOID can be another farm's there
		/// </summary>
		public static void Forget()
		{
			towers.Clear();
			floors.Clear();
			foundAt.Clear();
		}
	}
}
