using System;
using System.Collections.Generic;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Makes the Dvergr Town pieces - a copy of each Dvergr wood piece in the Dvergr towns' tan wood, leaving out those
	/// that already come in it (see DvergrPieces.Kind.TownPiece). The towns' boards look the same from both faces, so a
	/// curved wall gets one copy for its two ways of facing, which is either of them depending on how it's turned
	/// </summary>
	internal static class TownCopies
	{
		/// <summary>
		/// How the Dvergr wood pieces' names start, and how their copies' do
		/// </summary>
		private const string WoodPrefab = "DvergrWood";
		private const string TownPrefab = "DvergrTown";
		private const string WoodName = "Dvergr Wood ";
		private const string TownName = "Dvergr Town ";

		/// <summary>
		/// How the prefab name and the name of a curved wall facing inside end, which its copy's leave out
		/// </summary>
		private const string InsidePrefab = "Inside";
		private const string InsideName = " (Smooth Inside)";

		/// <summary>
		/// What's added to a Dvergr wood piece's skin for its copy's, which never changes since the world's ZDOs hold the
		/// skins (see DvergrPieces.SkinKey) - every Dvergr wood piece's skin is below it
		/// </summary>
		internal const int SkinOffset = 100;

		/// <summary>
		/// Adds the copies to the pieces - after the other pieces, in the order of the pieces they copy, with a tan piece
		/// that stands in for a copy in that copy's place and the rest of the tan pieces last
		/// </summary>
		/// <param name="kinds">The pieces</param>
		/// <returns>The pieces with the copies</returns>
		public static DvergrPieces.Kind[] AddTo(DvergrPieces.Kind[] kinds)
		{
			List<DvergrPieces.Kind> all = new List<DvergrPieces.Kind>();
			List<DvergrPieces.Kind> tan = new List<DvergrPieces.Kind>();
			foreach (DvergrPieces.Kind kind in kinds)
			{
				if (kind.Group != DvergrPieces.TanGroup)
				{
					all.Add(kind);
				}
				if (kind.TownPiece != null)
				{
					DvergrPieces.Kind standIn = Array.Find(kinds, other => other.PrefabName == kind.TownPiece);
					if (standIn != null)
					{
						tan.Add(standIn);
					}
				}
				else if (IsCopied(kind))
				{
					tan.Add(Copy(kind));
				}
			}
			foreach (DvergrPieces.Kind kind in kinds)
			{
				if (kind.Group == DvergrPieces.TanGroup && !tan.Contains(kind))
				{
					tan.Add(kind);
				}
			}
			all.AddRange(tan);
			return(all.ToArray());
		}

		/// <summary>
		/// Lists the tan pieces in the order they go on the hammer - in the order of the Dvergr wood pieces, each as its
		/// copy or the tan piece that stands in for it, which may be one of the game's on the hammer, then the rest
		/// </summary>
		/// <param name="kinds">The pieces, with the copies</param>
		/// <param name="gamePieces">The game's other pieces in the tan wood, which go last</param>
		/// <returns>Their prefab names</returns>
		public static List<string> Order(IEnumerable<DvergrPieces.Kind> kinds, IEnumerable<string> gamePieces)
		{
			List<string> order = new List<string>();
			List<string> rest = new List<string>();
			foreach (DvergrPieces.Kind kind in kinds)
			{
				if (kind.Group == DvergrPieces.TanGroup)
				{
					rest.Add(kind.PrefabName);
				}
				else if (kind.TownPiece != null)
				{
					order.Add(kind.TownPiece);
				}
				else if (IsCopied(kind))
				{
					order.Add(CopyName(kind));
				}
			}
			rest.AddRange(gamePieces);
			foreach (string name in rest)
			{
				if (!order.Contains(name))
				{
					order.Add(name);
				}
			}
			return(order);
		}

		/// <summary>
		/// The prefab name of a piece's copy
		/// </summary>
		/// <param name="kind">The Dvergr wood piece</param>
		/// <returns>The name</returns>
		private static string CopyName(DvergrPieces.Kind kind)
		{
			return(TownPrefab + WithoutEnd(kind.PrefabName.Substring(WoodPrefab.Length), InsidePrefab));
		}

		/// <summary>
		/// Leaves an ending out of a name
		/// </summary>
		/// <param name="name">The name</param>
		/// <param name="end">The ending</param>
		/// <returns>The name up to the ending, or all of it when it ends another way</returns>
		private static string WithoutEnd(string name, string end)
		{
			return(name.EndsWith(end, StringComparison.Ordinal) ? name.Substring(0, name.Length - end.Length) : name);
		}

		/// <summary>
		/// Checks whether a piece gets a copy - a Dvergr wood piece on the hammer that isn't tan already, or a curved wall
		/// facing outside, whose copy would be the one facing inside turned around
		/// </summary>
		/// <param name="kind">The piece</param>
		/// <returns>True when it does</returns>
		private static bool IsCopied(DvergrPieces.Kind kind)
		{
			return(!kind.OffHammer && kind.CurveSide >= 0 && kind.Group != DvergrPieces.TanGroup && kind.DisplayName != null && kind.DisplayName.StartsWith(WoodName, StringComparison.Ordinal));
		}

		/// <summary>
		/// Makes a piece's copy
		/// </summary>
		/// <param name="kind">The Dvergr wood piece</param>
		/// <returns>The copy</returns>
		private static DvergrPieces.Kind Copy(DvergrPieces.Kind kind)
		{
			DvergrPieces.Kind copy = kind.Clone();
			copy.PrefabName = CopyName(kind);
			copy.DisplayName = TownName + WithoutEnd(kind.DisplayName.Substring(WoodName.Length), InsideName);
			copy.Group = DvergrPieces.TanGroup;
			copy.Skin = kind.Skin + SkinOffset;
			copy.Town = true;
			// The game's spiral staircase is tan until it's worn
			copy.Weathered = false;
			return(copy);
		}
	}
}
