using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Works out when a held-up viking is caught in a pocket between a room's furniture and its wall, too narrow for
	/// navmesh - the nearest navmesh, where the game starts its paths, lies past the wall, so every path leads it into
	/// the wall - and the spots around it to look for the room's own floor at
	/// </summary>
	internal static class Pockets
	{
		/// <summary>
		/// How far the navmesh can be from a viking standing at its edge, in meters - further than it keeps from what's
		/// built (0.4m)
		/// </summary>
		internal const float Edge = 0.5f;

		/// <summary>
		/// How far around the viking the navmesh is looked for, how far apart the rings of spots it looks at are, in
		/// meters, and how many spots there are in each ring
		/// </summary>
		internal const float Reach = 3f;
		internal const float Step = 0.5f;
		internal const int Sides = 16;

		/// <summary>
		/// Checks whether a viking is caught in a pocket - off the navmesh, with the nearest of it out of sight past a wall
		/// </summary>
		/// <param name="toNavmesh">How far the nearest navmesh is from it, in meters</param>
		/// <param name="inSight">Whether it's in sight of the viking, over anything low between</param>
		/// <returns>True when it is</returns>
		internal static bool Caught(float toNavmesh, bool inSight)
		{
			return(toNavmesh > Edge && !inSight);
		}

		/// <summary>
		/// Works out the spots around a viking to look for the room's floor at - Sides of them, evenly spaced, in rings
		/// Step apart out to Reach, the nearest ring first, all at the height it stands at
		/// </summary>
		/// <param name="feet">Where the viking stands</param>
		/// <returns>The spots</returns>
		internal static List<Vector3> Spots(Vector3 feet)
		{
			List<Vector3> spots = new List<Vector3>();
			int rings = Mathf.RoundToInt(Reach / Step);
			for (int ring = 1; ring <= rings; ring++)
			{
				for (int i = 0; i < Sides; i++)
				{
					float angle = i * Mathf.PI * 2f / Sides;
					spots.Add(new Vector3(feet.x + Mathf.Cos(angle) * ring * Step, feet.y, feet.z + Mathf.Sin(angle) * ring * Step));
				}
			}
			return(spots);
		}
	}
}
