using System.Collections.Generic;
using Kriona.Areas;
using UnityEngine;

namespace Loadstone.Wards
{
	/// <summary>
	/// Works out which wards a game runs the areas around - apart from the game, so it can be tested
	/// </summary>
	internal static class LoadReach
	{
		/// <summary>
		/// A ward that keeps something loaded - where it stands, what it keeps and how far its circle reaches, in meters
		/// </summary>
		internal struct Ward
		{
			public Vector3 Position;
			public LoadMode Mode;
			public float Radius;
		}

		/// <summary>
		/// Finds the wards a game runs the areas around - for the server's own game every ward kept always loaded, and
		/// for a player's game the wards kept loaded when a player is near that they reach (see AreaChain.Reached), and
		/// those kept loaded through a portal joined to one in the areas that runs (see AreaChain.Through) - each once,
		/// the always loaded first
		/// </summary>
		/// <param name="reference">Where the player is</param>
		/// <param name="player">Whether the game is a player's, so it reaches the wards near them</param>
		/// <param name="server">Whether the game is the server's own, so it runs the wards kept always loaded</param>
		/// <param name="wards">Every ward that keeps something loaded</param>
		/// <param name="links">Each portal in the circle of a ward kept loaded through one - where the portal it's joined
		/// to stands, and where the ward does (see PortalLinks)</param>
		/// <param name="mostReach">The farthest a ward can be from the player for them to reach it from near, in
		/// meters</param>
		/// <param name="inArea">Checks whether a point is in the area around another - the player's or a ward's</param>
		/// <returns>Where the wards are</returns>
		internal static List<Vector3> Centers(Vector3 reference, bool player, bool server, List<Ward> wards, List<KeyValuePair<Vector3, Vector3>> links, float mostReach, System.Func<Vector3, Vector3, bool> inArea)
		{
			List<Vector3> centers = new List<Vector3>();
			List<Vector3> near = new List<Vector3>();
			foreach (Ward ward in wards)
			{
				if (ward.Mode == LoadMode.Always && server)
				{
					centers.Add(ward.Position);
				}
				else if (ward.Mode == LoadMode.Near && player)
				{
					near.Add(ward.Position);
				}
			}
			if (!player)
			{
				return(centers);
			}
			List<Vector3> reached = AreaChain.Reached(reference, near, mostReach, inArea);
			reached.AddRange(AreaChain.Through(reference, reached, links, inArea));
			foreach (Vector3 center in reached)
			{
				if (!centers.Contains(center))
				{
					centers.Add(center);
				}
			}
			return(centers);
		}

		/// <summary>
		/// Lists the links that load the wards kept loaded through a portal - one for each joined portal in such a ward's
		/// circle, seen from above
		/// </summary>
		/// <param name="wards">Every ward that keeps something loaded</param>
		/// <param name="portals">Every joined portal - where it stands, and where the one it's joined to does</param>
		/// <returns>Each link - where the portal at the other end stands, and where the ward does</returns>
		internal static List<KeyValuePair<Vector3, Vector3>> PortalLinks(List<Ward> wards, List<KeyValuePair<Vector3, Vector3>> portals)
		{
			List<KeyValuePair<Vector3, Vector3>> links = new List<KeyValuePair<Vector3, Vector3>>();
			foreach (Ward ward in wards)
			{
				if (ward.Mode != LoadMode.Portal)
				{
					continue;
				}
				foreach (KeyValuePair<Vector3, Vector3> portal in portals)
				{
					if (AreaCircles.DistanceXZ(ward.Position, portal.Key) < ward.Radius)
					{
						links.Add(new KeyValuePair<Vector3, Vector3>(portal.Value, ward.Position));
					}
				}
			}
			return(links);
		}

		/// <summary>
		/// Notes a ward's mode as it's changed - taking out any ward noted where it stands, and putting it back with its
		/// mode unless it keeps nothing loaded
		/// </summary>
		/// <param name="wards">Every ward that keeps something loaded, changed</param>
		/// <param name="position">Where the ward stands</param>
		/// <param name="mode">Its mode</param>
		/// <param name="radius">How far its circle reaches, in meters</param>
		internal static void Note(List<Ward> wards, Vector3 position, LoadMode mode, float radius)
		{
			wards.RemoveAll((Ward ward) => ward.Position == position);
			if (mode != LoadMode.Off)
			{
				wards.Add(new Ward { Position = position, Mode = mode, Radius = radius });
			}
		}
	}
}
