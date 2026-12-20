using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Keeps build pieces that overlap from flickering where their surfaces lie in the same plane. Each piece's visible
	/// meshes are pushed out a few millimeters on every side, by an amount that comes from its rank (see DepthRanks) and
	/// differs a little from piece to piece, so where two surfaces overlap, one lies in front of the other. Only the
	/// meshes move - a piece's position, colliders and snap points stay where they are (see DepthShift)
	/// </summary>
	internal static class PieceDepth
	{
		/// <summary>
		/// The share of a rank's step every piece of that rank is pushed out at the least, so pieces of one rank never
		/// reach those of the next
		/// </summary>
		internal const float TieFloor = 0.25f;

		/// <summary>
		/// How wide a mesh has to be along an axis, in meters, to be pushed out along it - a flat mesh can't be widened
		/// </summary>
		internal const float LeastWidth = 0.001f;

		/// <summary>
		/// The ranks read from the Ranks setting
		/// </summary>
		private static DepthRanks ranks = new DepthRanks();

		/// <summary>
		/// Reads the Ranks setting again, warning in the log about each entry that couldn't be read
		/// </summary>
		public static void ReadRanks()
		{
			List<string> problems = new List<string>();
			ranks = DepthRanks.Parse(Plugin.Ranks.Value, problems);
			foreach (string problem in problems)
			{
				Plugin.Log.LogWarning("Ranks: " + problem);
			}
		}

		/// <summary>
		/// Pushes out the meshes of every loaded piece by its rank and the Spacing setting as they are now, or puts them
		/// back while StopFlicker is off
		/// </summary>
		public static void ShiftAll()
		{
			foreach (Piece piece in Piece.s_allPieces)
			{
				Shift(piece);
			}
		}

		/// <summary>
		/// Puts every loaded piece's meshes back as the game has them
		/// </summary>
		public static void RestoreAll()
		{
			foreach (Piece piece in Piece.s_allPieces)
			{
				if (piece != null && piece.TryGetComponent(out DepthShift shift))
				{
					shift.Restore();
				}
			}
		}

		/// <summary>
		/// Puts a piece's meshes back as the game has them before something changes them, like dressing it as Dvergr wood
		/// (see Reshaped)
		/// </summary>
		/// <param name="gameObject">The piece</param>
		public static void Reshaping(GameObject gameObject)
		{
			if (gameObject.TryGetComponent(out DepthShift shift))
			{
				shift.Restore();
			}
		}

		/// <summary>
		/// Finds a piece's meshes again once something changed them, and pushes them out again while the mod is on
		/// </summary>
		/// <param name="gameObject">The piece</param>
		public static void Reshaped(GameObject gameObject)
		{
			if (!gameObject.TryGetComponent(out DepthShift shift))
			{
				return;
			}
			shift.Collect();
			if (ModSwitch.IsOn)
			{
				Shift(gameObject.GetComponent<Piece>());
			}
		}

		/// <summary>
		/// Pushes out a piece's meshes by its rank and the Spacing setting, finding its meshes the first time, or puts
		/// them back as the game has them while StopFlicker is off
		/// </summary>
		/// <param name="piece">The piece</param>
		public static void Shift(Piece piece)
		{
			if (piece == null)
			{
				return;
			}
			if (!Plugin.StopFlicker.Value)
			{
				Reshaping(piece.gameObject);
				return;
			}
			if (!piece.TryGetComponent(out DepthShift shift))
			{
				shift = piece.gameObject.AddComponent<DepthShift>();
				shift.Collect();
			}
			string prefab = Utils.GetPrefabName(piece.gameObject);
			float spacing = Plugin.Spacing.Value / 1000f;
			shift.Shift(Lift(ranks.RankOf(prefab), shift.Tie, spacing));
		}

		/// <summary>
		/// Works out how far a piece's surfaces are pushed out - a step of spacing for each rank, then between TieFloor
		/// of a step and a whole one by the piece's tie, so two overlapping pieces of one rank still differ
		/// </summary>
		/// <param name="rank">The piece's rank</param>
		/// <param name="tie">The piece's tie, from 0 up to 1 (see Tie)</param>
		/// <param name="spacing">The size of a rank's step, in meters</param>
		/// <returns>How far it's pushed out, in meters</returns>
		internal static float Lift(int rank, float tie, float spacing)
		{
			return(spacing * (rank + TieFloor + (1f - TieFloor) * tie));
		}

		/// <summary>
		/// Works out a piece's tie, which spreads pieces of one rank apart - from its prefab name and where it stands to the
		/// centimeter, so a piece gets the same tie every time it loads, for every player
		/// </summary>
		/// <param name="prefab">The piece's prefab name</param>
		/// <param name="position">Where it stands</param>
		/// <returns>The tie, from 0 up to 1</returns>
		internal static float Tie(string prefab, Vector3 position)
		{
			// FNV-1a, since string.GetHashCode can differ between runs
			uint hash = 2166136261;
			foreach (char letter in prefab.ToLowerInvariant())
			{
				hash = Mix(hash, letter);
			}
			hash = Mix(hash, Mathf.RoundToInt(position.x * 100f));
			hash = Mix(hash, Mathf.RoundToInt(position.y * 100f));
			hash = Mix(hash, Mathf.RoundToInt(position.z * 100f));
			return((hash & 0xFFFFFF) / 16777216f);
		}

		/// <summary>
		/// Mixes a number into an FNV-1a hash, a byte at a time
		/// </summary>
		/// <param name="hash">The hash so far</param>
		/// <param name="value">The number</param>
		/// <returns>The hash with the number mixed in</returns>
		private static uint Mix(uint hash, int value)
		{
			for (int shift = 0; shift < 32; shift += 8)
			{
				hash ^= (uint)((value >> shift) & 0xFF);
				hash *= 16777619;
			}
			return(hash);
		}

		/// <summary>
		/// Works out how much to widen a mesh along each of its own axes so each of its sides moves out by the same
		/// distance - exactly so for a side at the edge of its bounds, as a beam's, wall's or floor's outer faces are
		/// </summary>
		/// <param name="extents">Half the mesh's size along each axis, in the mesh's own units</param>
		/// <param name="lossyScale">How much its transform scales it in the world along each axis</param>
		/// <param name="lift">How far each side moves out, in meters</param>
		/// <returns>The factor for each axis, 1 along an axis where the mesh is flat (see LeastWidth)</returns>
		internal static Vector3 Growth(Vector3 extents, Vector3 lossyScale, float lift)
		{
			return(new Vector3(AxisGrowth(extents.x, lossyScale.x, lift), AxisGrowth(extents.y, lossyScale.y, lift), AxisGrowth(extents.z, lossyScale.z, lift)));
		}

		/// <summary>
		/// Works out how much to widen a mesh along one axis so each of its two sides along it moves out by a distance
		/// </summary>
		/// <param name="extent">Half the mesh's size along the axis, in its own units</param>
		/// <param name="scale">How much its transform scales it in the world along the axis</param>
		/// <param name="lift">How far each side moves out, in meters</param>
		/// <returns>The factor, or 1 when the mesh is flat along the axis</returns>
		private static float AxisGrowth(float extent, float scale, float lift)
		{
			float half = Mathf.Abs(extent * scale);
			if (half < LeastWidth)
			{
				return(1f);
			}
			return(1f + lift / half);
		}

		/// <summary>
		/// Works out where a mesh's transform goes once it's widened, so the middle of the mesh stays where it was rather
		/// than the widening pushing it all out from the transform's own point, which may lie at one end of it
		/// </summary>
		/// <param name="position">The transform's position, in its parent's space</param>
		/// <param name="rotation">Its rotation, in its parent's space</param>
		/// <param name="scale">Its scale before widening</param>
		/// <param name="grown">Its scale once widened</param>
		/// <param name="center">The middle of the mesh's bounds, in the mesh's own units</param>
		/// <returns>The transform's position once widened, in its parent's space</returns>
		internal static Vector3 Recentered(Vector3 position, Quaternion rotation, Vector3 scale, Vector3 grown, Vector3 center)
		{
			return(position + rotation * (Vector3.Scale(scale, center) - Vector3.Scale(grown, center)));
		}
	}
}
