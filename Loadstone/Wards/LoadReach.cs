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
		/// A ward that keeps something loaded - where it stands and what it keeps
		/// </summary>
		internal struct Ward
		{
			public Vector3 Position;
			public LoadMode Mode;
		}

		/// <summary>
		/// Finds the wards a game runs the areas around - for the server's own game every ward kept always loaded, and
		/// for a player's game the wards kept loaded when a player is near that they reach (see AreaChain.Reached) - each
		/// once, the always loaded first
		/// </summary>
		/// <param name="reference">Where the player is</param>
		/// <param name="player">Whether the game is a player's, so it reaches the wards near them</param>
		/// <param name="server">Whether the game is the server's own, so it runs the wards kept always loaded</param>
		/// <param name="wards">Every ward that keeps something loaded</param>
		/// <param name="mostReach">The farthest a ward can be from the player for them to reach it, in meters</param>
		/// <param name="inArea">Checks whether a point is in the area around another - the player's or a ward's</param>
		/// <returns>Where the wards are</returns>
		internal static List<Vector3> Centers(Vector3 reference, bool player, bool server, List<Ward> wards, float mostReach, System.Func<Vector3, Vector3, bool> inArea)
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
			foreach (Vector3 center in AreaChain.Reached(reference, near, mostReach, inArea))
			{
				if (!centers.Contains(center))
				{
					centers.Add(center);
				}
			}
			return(centers);
		}

		/// <summary>
		/// Notes a ward's mode as it's changed - taking out any ward noted where it stands, and putting it back with its
		/// mode unless it keeps nothing loaded
		/// </summary>
		/// <param name="wards">Every ward that keeps something loaded, changed</param>
		/// <param name="position">Where the ward stands</param>
		/// <param name="mode">Its mode</param>
		internal static void Note(List<Ward> wards, Vector3 position, LoadMode mode)
		{
			wards.RemoveAll((Ward ward) => ward.Position == position);
			if (mode != LoadMode.Off)
			{
				wards.Add(new Ward { Position = position, Mode = mode });
			}
		}
	}
}
