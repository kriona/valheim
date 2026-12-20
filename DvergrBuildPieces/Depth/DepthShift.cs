using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// The visible meshes of one build piece that are pushed out (see PieceDepth), with how the game had each, so they
	/// can be pushed out again or put back. A mesh is only taken when moving it moves nothing else - none with a
	/// collider or snap point on it or under it, and none an animation moves, like a door's or a gate's
	/// </summary>
	internal class DepthShift : MonoBehaviour
	{
		/// <summary>
		/// A mesh's transform, as the game had it, and the bounds of its mesh in its own units
		/// </summary>
		private struct Part
		{
			public Transform Transform;
			public Vector3 Position;
			public Vector3 Scale;
			public Vector3 Center;
			public Vector3 Extents;
		}

		/// <summary>
		/// The piece's meshes that are pushed out
		/// </summary>
		private readonly List<Part> parts = new List<Part>();

		/// <summary>
		/// Whether the meshes are pushed out now
		/// </summary>
		private bool shifted;

		/// <summary>
		/// The piece's tie, from where it stood as it loaded (see PieceDepth.Tie)
		/// </summary>
		public float Tie { get; private set; }

		/// <summary>
		/// The piece's meshes, found while collecting, and the colliders under one of them
		/// </summary>
		private static readonly List<MeshFilter> filters = new List<MeshFilter>();
		private static readonly List<Collider> colliders = new List<Collider>();
		private static readonly HashSet<Transform> taken = new HashSet<Transform>();

		/// <summary>
		/// Finds the piece's meshes that can be pushed out, noting how the game has each, and its tie
		/// </summary>
		public void Collect()
		{
			Tie = PieceDepth.Tie(Utils.GetPrefabName(gameObject), transform.position);
			parts.Clear();
			taken.Clear();
			GetComponentsInChildren(true, filters);
			foreach (MeshFilter filter in filters)
			{
				Transform part = filter.transform;
				if (!CanShift(filter) || UnderTaken(part))
				{
					continue;
				}
				taken.Add(part);
				Bounds bounds = filter.sharedMesh.bounds;
				parts.Add(new Part { Transform = part, Position = part.localPosition, Scale = part.localScale, Center = bounds.center, Extents = bounds.extents });
			}
			filters.Clear();
			taken.Clear();
		}

		/// <summary>
		/// Checks whether a mesh can be pushed out without moving anything else - one drawn by a mesh renderer, below
		/// the piece's own transform, with no collider or snap point on it or under it and no animator on it or above it
		/// </summary>
		/// <param name="filter">The mesh</param>
		/// <returns>True when it can</returns>
		private bool CanShift(MeshFilter filter)
		{
			Transform part = filter.transform;
			if (part == transform || filter.sharedMesh == null || !filter.TryGetComponent(out MeshRenderer _))
			{
				return(false);
			}
			part.GetComponentsInChildren(true, colliders);
			bool anyCollider = (colliders.Count > 0);
			colliders.Clear();
			if (anyCollider || HasSnapPoint(part))
			{
				return(false);
			}
			for (Transform above = part; above != null; above = above.parent)
			{
				if (above.TryGetComponent(out Animator _))
				{
					return(false);
				}
				if (above == transform)
				{
					break;
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a transform or anything under it is a snap point
		/// </summary>
		/// <param name="part">The transform</param>
		/// <returns>True when one is</returns>
		private static bool HasSnapPoint(Transform part)
		{
			if (part.CompareTag("snappoint"))
			{
				return(true);
			}
			foreach (Transform child in part)
			{
				if (HasSnapPoint(child))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a mesh lies under one already taken, which widening that one already pushes out
		/// </summary>
		/// <param name="part">The mesh's transform</param>
		/// <returns>True when it does</returns>
		private bool UnderTaken(Transform part)
		{
			for (Transform above = part.parent; above != null && above != transform; above = above.parent)
			{
				if (taken.Contains(above))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Pushes each of the piece's meshes out by a distance on every side, from how the game has it, keeping its
		/// middle where it was
		/// </summary>
		/// <param name="lift">How far each side moves out, in meters</param>
		public void Shift(float lift)
		{
			Restore();
			foreach (Part part in parts)
			{
				Transform moved = part.Transform;
				if (moved == null)
				{
					continue;
				}
				Vector3 grown = Vector3.Scale(part.Scale, PieceDepth.Growth(part.Extents, moved.lossyScale, lift));
				moved.localScale = grown;
				moved.localPosition = PieceDepth.Recentered(part.Position, moved.localRotation, part.Scale, grown, part.Center);
			}
			shifted = true;
		}

		/// <summary>
		/// Puts each of the piece's meshes back as the game has it
		/// </summary>
		public void Restore()
		{
			if (!shifted)
			{
				return;
			}
			foreach (Part part in parts)
			{
				if (part.Transform != null)
				{
					part.Transform.localScale = part.Scale;
					part.Transform.localPosition = part.Position;
				}
			}
			shifted = false;
		}

		/// <summary>
		/// Places a pushed out mesh again after the game turned it, so its middle stays where it was - the game turns
		/// some meshes a random way as they first become active, like a Dvergr pole's wood, which may be after the piece
		/// was pushed out
		/// </summary>
		/// <param name="turned">The mesh's transform</param>
		public void Turned(Transform turned)
		{
			if (!shifted)
			{
				return;
			}
			foreach (Part part in parts)
			{
				if (part.Transform == turned)
				{
					turned.localPosition = PieceDepth.Recentered(part.Position, turned.localRotation, part.Scale, turned.localScale, part.Center);
					return;
				}
			}
		}
	}
}
