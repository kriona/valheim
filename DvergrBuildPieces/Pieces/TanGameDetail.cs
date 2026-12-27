using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// One of the game's own pieces in the Dvergr towns' tan wood, kept in full detail far off like the Dvergr Town
	/// pieces listed with it on the hammer (see FarDetail) - and how it was before, to put back as the mod is turned off
	/// </summary>
	internal class TanGameDetail : MonoBehaviour
	{
		/// <summary>
		/// Every one of them loaded here
		/// </summary>
		public static readonly HashSet<TanGameDetail> All = new HashSet<TanGameDetail>();

		/// <summary>
		/// The hashes of the pieces' prefab names, or null until first asked for
		/// </summary>
		private static HashSet<int> prefabs;

		/// <summary>
		/// The piece's LOD groups with their levels before, and the renderers hidden
		/// </summary>
		private readonly List<DvergrSkin.Swapped> before = new List<DvergrSkin.Swapped>();

		/// <summary>
		/// Lists the pieces - those that stand in for a Dvergr Town copy (see DvergrPieces.Kind.TownPiece) and those no
		/// Dvergr wood piece matches (see DvergrPieces.TanGamePieces)
		/// </summary>
		/// <returns>Their prefab names</returns>
		internal static HashSet<string> Names()
		{
			HashSet<string> names = new HashSet<string>(DvergrPieces.TanGamePieces);
			HashSet<string> own = new HashSet<string>();
			foreach (DvergrPieces.Kind kind in DvergrPieces.Kinds)
			{
				own.Add(kind.PrefabName);
				if (kind.TownPiece != null)
				{
					names.Add(kind.TownPiece);
				}
			}
			names.ExceptWith(own);
			return(names);
		}

		/// <summary>
		/// Keeps a piece's full detail far off as it loads, when it's one of them and isn't yet
		/// </summary>
		/// <param name="gameObject">The piece</param>
		/// <param name="prefab">Its prefab name's hash</param>
		public static void Loaded(GameObject gameObject, int prefab)
		{
			if (prefabs == null)
			{
				prefabs = new HashSet<int>();
				foreach (string name in Names())
				{
					prefabs.Add(name.GetStableHashCode());
				}
			}
			if (!prefabs.Contains(prefab) || (gameObject.TryGetComponent(out TanGameDetail kept) && All.Contains(kept)))
			{
				return;
			}
			TanGameDetail detail = gameObject.AddComponent<TanGameDetail>();
			FarDetail.Keep(gameObject, detail.before);
			All.Add(detail);
		}

		/// <summary>
		/// Puts the piece back as the game made it and takes this off it
		/// </summary>
		public void PutBack()
		{
			DvergrSkin.Restore(before);
			All.Remove(this);
			Destroy(this);
		}

		/// <summary>
		/// Forgets the piece as it's unloaded
		/// </summary>
		private void OnDestroy()
		{
			All.Remove(this);
		}
	}
}
