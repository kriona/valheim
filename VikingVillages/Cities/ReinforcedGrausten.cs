using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The reinforced grausten charred fortresses are built of, which an Ashlands city's walls are made of too (see
	/// ASHLANDS_CITIES.md's The Walls) - the game's 2 meter wall with its corners, edges and tops. None of them is a
	/// building piece to the game, so no player can build or repair one, but the vikings take them from blueprints, repair
	/// them and build them back. They leave alone those of the world's own fortresses
	/// </summary>
	internal static class ReinforcedGrausten
	{
		/// <summary>
		/// The plain wall's prefab name, which those of its corners, edges and tops start with
		/// </summary>
		internal const string Wall = "Ashlands_Wall_2x2";

		/// <summary>
		/// The endings of the corners' and edges' names, each of which has a top too
		/// </summary>
		private static readonly string[] Endings = { "", "_cornerL", "_cornerR", "_edge", "_edge2" };
		private const string TopEnding = "_top";

		/// <summary>
		/// What building one back takes, which the game gives no price for - as much as a grausten wall of the same size,
		/// whose sound and dust a repaired or rebuilt one makes too
		/// </summary>
		internal const string Material = "Grausten";
		internal const int Cost = 6;
		private const string PricedLike = "Piece_grausten_wall_2x2";

		/// <summary>
		/// How much grausten an Ashlands city keeps to build its walls back with, 4 stacks, enough for 33 walls
		/// </summary>
		internal const int MaterialKept = 200;

		/// <summary>
		/// The hashes of every one's prefab name
		/// </summary>
		private static readonly HashSet<int> hashes = Hashes();

		/// <summary>
		/// Lists the hashes of every one's prefab name
		/// </summary>
		/// <returns>The hashes</returns>
		private static HashSet<int> Hashes()
		{
			HashSet<int> found = new HashSet<int>();
			foreach (string ending in Endings)
			{
				found.Add((Wall + ending).GetStableHashCode());
				found.Add((Wall + ending + TopEnding).GetStableHashCode());
			}
			return(found);
		}

		/// <summary>
		/// Checks whether a prefab is reinforced grausten
		/// </summary>
		/// <param name="prefab">The prefab's name, or null</param>
		/// <returns>True for the wall, its corners, edges and tops</returns>
		internal static bool Is(string prefab)
		{
			return(prefab != null && Is(prefab.GetStableHashCode()));
		}

		/// <summary>
		/// Checks whether a prefab is reinforced grausten
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <returns>True for the wall, its corners, edges and tops</returns>
		internal static bool Is(int prefab)
		{
			return(hashes.Contains(prefab));
		}

		/// <summary>
		/// Checks whether an object is a wall someone built rather than the world's own - one of a city's, or one a player
		/// placed with a mod that lets them
		/// </summary>
		/// <param name="zdo">The object's ZDO</param>
		/// <returns>True when it's reinforced grausten and was built</returns>
		internal static bool IsBuilt(ZDO zdo)
		{
			return(Is(zdo.GetPrefab()) && (zdo.GetBool(VillageRecords.BuiltKey) || zdo.GetLong(ZDOVars.s_creator, 0L) != 0L));
		}

		/// <summary>
		/// Finds the sound and dust a piece makes as it's built or repaired - its own, or for reinforced grausten, which
		/// has none, those of the game's grausten wall
		/// </summary>
		/// <param name="instance">The piece</param>
		/// <returns>The effects, or null when it has none</returns>
		internal static EffectList PlaceEffect(GameObject instance)
		{
			Piece piece = instance.GetComponent<Piece>();
			if (piece == null && ZNetScene.instance != null && Is(PrefabNames.Of(instance)))
			{
				GameObject priced = ZNetScene.instance.GetPrefab(PricedLike);
				piece = ((priced != null) ? priced.GetComponent<Piece>() : null);
			}
			return((piece != null) ? piece.m_placeEffect : null);
		}
	}
}
