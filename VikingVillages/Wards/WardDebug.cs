using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Describes what a Viking ward runs, for the vv_wards command (see WardListCommand) and its hover text in debug
	/// mode, which DebugCopy copies - whether this game runs its area, how much of the area is loaded, run and made here,
	/// the Vikings in it, and the villages the wards leave out
	/// </summary>
	internal static class WardDebug
	{
		/// <summary>
		/// How close a loaded ward is to a ward's position for it to be that ward, in meters
		/// </summary>
		private const float SameWard = 1f;

		/// <summary>
		/// How long a ward's description is kept while it's looked at, so it isn't worked out every frame, in seconds
		/// </summary>
		private const float KeepFor = 0.5f;

		/// <summary>
		/// The ward last described for its hover text, when, and what it said
		/// </summary>
		private static Vector3 lastCenter;
		private static float lastAt = -1f;
		private static string lastText = "";

		/// <summary>
		/// Describes a ward for its hover text, kept for KeepFor seconds while the same ward is looked at - whether this
		/// game runs its area and which ward of those it reaches it is, how much of the area is loaded, and its Vikings
		/// </summary>
		/// <param name="center">Where the ward is</param>
		/// <returns>The lines, each with its header, like "Run:"</returns>
		public static string Describe(Vector3 center)
		{
			if (center == lastCenter && lastAt >= 0f && Time.time < lastAt + KeepFor)
			{
				return(lastText);
			}
			lastCenter = center;
			lastAt = Time.time;
			lastText = Work(center);
			return(lastText);
		}

		/// <summary>
		/// Works out a ward's description (see Describe)
		/// </summary>
		/// <param name="center">Where the ward is</param>
		/// <returns>The lines</returns>
		private static string Work(Vector3 center)
		{
			if (ZNet.instance == null || ZDOMan.instance == null || ZoneSystem.instance == null || ZNetScene.instance == null)
			{
				return("");
			}
			List<Vector3> centers = WardSimulation.LocalCenters();
			int index = FindNear(centers, center);
			string run = ((index >= 0) ? "by your game - ward " + (index + 1) + " of the " + centers.Count + " it reaches" : "not by your game - no ward in reach links to it, or the server hasn't found it yet");
			return("Run: " + run + "\nArea: " + AreaLine(center) + "\nVikings: " + VikingsLine(center) + "\nLeft out: " + LeftOutLine());
		}

		/// <summary>
		/// Names the villages left out of the areas of the wards this game's player reaches, since the wards would run
		/// only part of each (see WardSimulation)
		/// </summary>
		/// <returns>Each one's middle and radius, separated by commas, or "no villages" when there are none</returns>
		public static string LeftOutLine()
		{
			List<string> villages = new List<string>();
			foreach (KeyValuePair<Vector3, float> circle in WardSimulation.LocalExcluded())
			{
				villages.Add("the village around " + Coords.Of(circle.Key) + ", " + circle.Value.ToString("F0") + "m out");
			}
			return((villages.Count > 0) ? string.Join(", ", villages) : "no villages");
		}

		/// <summary>
		/// Says how much of the area around a ward is loaded here - how many of its zones are, and how many of the objects
		/// in them this game knows of, runs and has made
		/// </summary>
		/// <param name="center">Where the ward is</param>
		/// <returns>The line</returns>
		public static string AreaLine(Vector3 center)
		{
			List<Vector2s> zones = WardSimulation.ZonesAround(center);
			int zonesLoaded = 0;
			int objects = 0;
			int owned = 0;
			int made = 0;
			foreach (Vector2s zone in zones)
			{
				if (ZoneSystem.instance.IsZoneLoaded(zone))
				{
					zonesLoaded++;
				}
				List<ZDO> inZone = ZDOMan.instance.m_objectsBySector[ZoneSystem.SectorToIndex(zone).Sector];
				if (inZone == null)
				{
					continue;
				}
				foreach (ZDO zdo in inZone)
				{
					objects++;
					if (zdo.IsOwner())
					{
						owned++;
					}
					if (ZNetScene.instance.FindInstance(zdo) != null)
					{
						made++;
					}
				}
			}
			return(zonesLoaded + " of " + zones.Count + " zones loaded, " + objects + " objects known here, " + owned + " run by your game, " + made + " made");
		}

		/// <summary>
		/// Names the Vikings in the area around a ward - PC, NPC and Dvergr Vikings, alive - nearest the ward first
		/// </summary>
		/// <param name="center">Where the ward is</param>
		/// <returns>Their names, separated by commas, or "none" when there are none</returns>
		public static string VikingsLine(Vector3 center)
		{
			List<KeyValuePair<float, string>> found = new List<KeyValuePair<float, string>>();
			foreach (Vector2s zone in WardSimulation.ZonesAround(center))
			{
				List<ZDO> inZone = ZDOMan.instance.m_objectsBySector[ZoneSystem.SectorToIndex(zone).Sector];
				if (inZone == null)
				{
					continue;
				}
				foreach (ZDO zdo in inZone)
				{
					Vector3 position = zdo.GetPosition();
					if (!IsLivingViking(zdo.GetPrefab()) || !WardSimulation.InAreaOf(center, position))
					{
						continue;
					}
					string name = VikingNames.Get(zdo);
					found.Add(new KeyValuePair<float, string>(Utils.DistanceXZ(center, position), ((name.Length > 0) ? name : "Unnamed")));
				}
			}
			if (found.Count == 0)
			{
				return("none");
			}
			found.Sort((KeyValuePair<float, string> a, KeyValuePair<float, string> b) => a.Key.CompareTo(b.Key));
			List<string> names = new List<string>();
			foreach (KeyValuePair<float, string> viking in found)
			{
				names.Add(viking.Value);
			}
			return(string.Join(", ", names));
		}

		/// <summary>
		/// Checks whether a prefab is a living Viking - a PC, NPC or Dvergr Viking
		/// </summary>
		/// <param name="hash">The prefab's hash</param>
		/// <returns>True when it is</returns>
		private static bool IsLivingViking(int hash)
		{
			return(hash == VikingCore.PCPrefabHash || hash == VikingCore.NPCPrefabHash || hash == VikingCore.DvergrPrefabHash);
		}

		/// <summary>
		/// Finds the position in a list within SameWard of a point, seen from above
		/// </summary>
		/// <param name="positions">The positions</param>
		/// <param name="point">The point</param>
		/// <returns>Its index, or -1 when none is</returns>
		public static int FindNear(List<Vector3> positions, Vector3 point)
		{
			for (int i = 0; i < positions.Count; i++)
			{
				if (Utils.DistanceXZ(positions[i], point) < SameWard)
				{
					return(i);
				}
			}
			return(-1);
		}
	}
}
