using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// The Tall Ladder, like a ship's, for climbing out of the water onto a dock - using it puts a player on the deck at
	/// its top at once, as the game's ship ladders do (see Ladder), or at the top of the highest of the ladders that carry
	/// it on
	/// </summary>
	/// <remarks>
	/// Without the mod it's the game's 2 meter wood pole. A ship's ladder leads to one spot on its ship, but this one can
	/// hang on either side of a post or a deck's edge, so the spot is looked for as it's used
	/// </remarks>
	internal class ShipLadder : Ladder, Interactable
	{
		/// <summary>
		/// The names of the parts added, with the ladder's collider and the spot it leads to
		/// </summary>
		private const string ColliderName = "ship ladder";
		private const string SpotName = "ship ladder spot";

		/// <summary>
		/// The tag Piece.GetSnapPoints looks for on a piece's direct children, and the names of the snap points at the
		/// ladder's top and bottom
		/// </summary>
		private const string SnapPointTag = "snappoint";
		private const string TopName = "$hud_snappoint_top";
		private const string BottomName = "$hud_snappoint_bottom";

		/// <summary>
		/// How far from the ladder's middle it can be used, in meters - far enough for a swimmer, whose feet are 1.5 meters
		/// under the water, to use one that ends at the surface
		/// </summary>
		private const float UseReach = 4.5f;

		/// <summary>
		/// How far around a ladder's top another that carries it on is looked for, in meters, how much the two have to face
		/// the same way or opposite ways, as the share of one's facing along the other's, and how many ladders are followed
		/// at most
		/// </summary>
		private const float ChainReach = 0.5f;
		private const float ChainFacing = 0.95f;
		private const int ChainMost = 50;

		/// <summary>
		/// How far under the ladder's top the deck can be, and how far over it, in meters, and how flat it has to be, as
		/// its normal's height
		/// </summary>
		private const float DeckBelow = 0.6f;
		private const float DeckAbove = 1f;
		private const float FlatEnough = 0.7f;

		/// <summary>
		/// The size of a player, in meters, and how far over the deck they're looked for room from
		/// </summary>
		private const float BodyRadius = 0.35f;
		private const float BodyHeight = 1.8f;
		private const float OffDeck = 0.1f;

		/// <summary>
		/// The ladder's meshes, by where the part that shows each sits in the piece, shared by every ladder
		/// </summary>
		private static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

		/// <summary>
		/// The layers of what can be stood on or be in the way, looked up on first use
		/// </summary>
		private static int solidMask;

		/// <summary>
		/// Shapes the game's wood pole as a ship ladder - its looks showing the ladder, its collider and snap points swapped
		/// for the ladder's, and its snow left out - and has it never wear in the rain or water
		/// </summary>
		/// <param name="gameObject">The pole, already in the Dvergr's planks</param>
		/// <param name="name">The name its hover text shows</param>
		/// <param name="changes">Gets what was changed, or null to keep none</param>
		public static void Shape(GameObject gameObject, string name, CurvedWall.Changes changes)
		{
			Transform root = gameObject.transform;
			WearNTear wear = gameObject.GetComponent<WearNTear>();
			foreach (MeshRenderer renderer in gameObject.GetComponentsInChildren<MeshRenderer>(true))
			{
				MeshFilter filter = renderer.GetComponent<MeshFilter>();
				if (filter == null || filter.sharedMesh == null || !DvergrSkin.IsWood(renderer.sharedMaterials))
				{
					continue;
				}
				changes?.Swapped.Add(new DvergrSkin.Swapped { Filter = filter, Mesh = filter.sharedMesh });
				filter.sharedMesh = MeshFor(root, renderer.transform);
			}
			if (wear != null && wear.m_snow != null)
			{
				Transform snow = wear.m_snow.transform;
				changes?.Scaled.Add(new KeyValuePair<Transform, Vector3>(snow, snow.localScale));
				snow.localScale = Vector3.zero;
			}
			int layer = gameObject.layer;
			foreach (Collider collider in gameObject.GetComponentsInChildren<Collider>(true))
			{
				if (collider.isTrigger || !collider.enabled)
				{
					continue;
				}
				layer = collider.gameObject.layer;
				collider.enabled = false;
				changes?.Disabled.Add(collider);
			}
			foreach (Transform child in root)
			{
				if (child.CompareTag(SnapPointTag))
				{
					child.tag = "Untagged";
					changes?.Untagged.Add(child);
				}
			}
			AddLadder(root, layer, name, changes);
			for (int face = -1; face <= 1; face += 2)
			{
				AddSnapPoint(root, TopName, new Vector3(0f, ShipLadderLayout.HalfHeight, face * ShipLadderLayout.HalfDepth), changes);
				AddSnapPoint(root, BottomName, new Vector3(0f, -ShipLadderLayout.HalfHeight, face * ShipLadderLayout.HalfDepth), changes);
			}
			if (wear != null)
			{
				wear.m_colliders = null;
				if (wear.m_noRoofWear)
				{
					wear.m_noRoofWear = false;
					if (changes != null)
					{
						changes.Weatherproofed = true;
					}
				}
			}
			CurvedWall.RefreshRenderers(gameObject);
		}

		/// <summary>
		/// Adds the ladder's collider, which is what's looked at to use it, and the spot it leads to
		/// </summary>
		/// <param name="root">The piece</param>
		/// <param name="layer">The layer of the piece's own collider</param>
		/// <param name="name">The name its hover text shows</param>
		/// <param name="changes">Gets the part added, or null to keep none</param>
		private static void AddLadder(Transform root, int layer, string name, CurvedWall.Changes changes)
		{
			GameObject holder = new GameObject(ColliderName);
			holder.layer = layer;
			holder.transform.SetParent(root, false);
			holder.AddComponent<BoxCollider>().size = new Vector3(ShipLadderLayout.HalfWidth, ShipLadderLayout.HalfHeight, ShipLadderLayout.HalfDepth) * 2f;
			Transform spot = new GameObject(SpotName).transform;
			spot.SetParent(holder.transform, false);
			ShipLadder ladder = holder.AddComponent<ShipLadder>();
			ladder.m_name = name;
			ladder.m_useDistance = UseReach;
			ladder.m_targetPos = spot;
			changes?.Added.Add(holder);
		}

		/// <summary>
		/// Adds a snap point
		/// </summary>
		/// <param name="root">The piece</param>
		/// <param name="name">The name it shows</param>
		/// <param name="at">Where it is in the piece</param>
		/// <param name="changes">Gets the part added, or null to keep none</param>
		private static void AddSnapPoint(Transform root, string name, Vector3 at, CurvedWall.Changes changes)
		{
			GameObject point = new GameObject(name);
			point.tag = SnapPointTag;
			point.transform.SetParent(root, false);
			point.transform.localPosition = at;
			point.SetActive(false);
			changes?.Added.Add(point);
		}

		/// <summary>
		/// Gets the ladder's mesh for a part of the piece, in the part's own space, making it the first time
		/// </summary>
		/// <param name="root">The piece</param>
		/// <param name="part">The part</param>
		/// <returns>The mesh</returns>
		private static Mesh MeshFor(Transform root, Transform part)
		{
			Matrix4x4 toRoot = root.worldToLocalMatrix * part.localToWorldMatrix;
			string key = CurvedFloor.MatrixKey(toRoot);
			if (meshes.TryGetValue(key, out Mesh mesh) && mesh != null)
			{
				return(mesh);
			}
			List<MeshSlice.Vertex> vertices = new List<MeshSlice.Vertex>();
			foreach (ShipLadderLayout.Board board in ShipLadderLayout.Boards())
			{
				List<Vector3> positions = new List<Vector3>();
				List<Vector3> normals = new List<Vector3>();
				ShipLadderLayout.Triangles(board, positions, normals);
				Vector2[] uvs = PlankMapping.Map(positions.ToArray(), normals.ToArray(), Vector3.one, DvergrSkin.Plank);
				for (int i = 0; i < positions.Count; i++)
				{
					vertices.Add(new MeshSlice.Vertex { Position = positions[i], Normal = normals[i], Uv = uvs[i] });
				}
			}
			mesh = TownWood.MakeMesh("dvergr_ship_ladder", vertices, new List<MeshSlice.Vertex>(), toRoot, false);
			meshes[key] = mesh;
			return(mesh);
		}

		/// <summary>
		/// Puts whoever uses the ladder on the deck at its top, the way the game's ladder does
		/// </summary>
		/// <param name="character">Who uses it</param>
		/// <param name="hold">Whether the key is held down</param>
		/// <param name="alt">Whether the alternate key is held too</param>
		/// <returns>False, as the game's ladder has it</returns>
		public new bool Interact(Humanoid character, bool hold, bool alt)
		{
			if (!hold && InUseDistance(character))
			{
				FindSpot();
			}
			return(base.Interact(character, hold, alt));
		}

		/// <summary>
		/// Moves the spot the ladder leads to onto the deck at the top of the highest ladder carrying it on that has one, or
		/// onto the highest ladder's top when none has
		/// </summary>
		private void FindSpot()
		{
			if (solidMask == 0)
			{
				solidMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
			}
			List<ShipLadder> chain = Chain();
			for (int i = chain.Count - 1; i >= 0; i--)
			{
				if (chain[i].FindDeck(out Vector3 feet, out Quaternion facing))
				{
					m_targetPos.SetPositionAndRotation(feet, facing);
					return;
				}
			}
			Transform highest = chain[chain.Count - 1].transform;
			m_targetPos.SetPositionAndRotation(highest.position + Vector3.up * (ShipLadderLayout.HalfHeight + OffDeck), highest.rotation);
		}

		/// <summary>
		/// Lists the ladders from this one up, each carrying on the one before (see ShipLadderLayout.CarriesOn)
		/// </summary>
		/// <returns>The ladders, this one first and the highest last</returns>
		private List<ShipLadder> Chain()
		{
			List<ShipLadder> chain = new List<ShipLadder> { this };
			while (chain.Count < ChainMost)
			{
				Transform last = chain[chain.Count - 1].transform;
				ShipLadder next = null;
				foreach (Collider collider in Physics.OverlapSphere(last.position + Vector3.up * ShipLadderLayout.HalfHeight, ChainReach, 1 << gameObject.layer, QueryTriggerInteraction.Ignore))
				{
					ShipLadder other = collider.GetComponent<ShipLadder>();
					if (other == null || Mathf.Abs(Vector3.Dot(other.transform.forward, last.forward)) < ChainFacing || !ShipLadderLayout.CarriesOn(last.InverseTransformPoint(other.transform.position)))
					{
						continue;
					}
					if (next == null || other.transform.position.y > next.transform.position.y)
					{
						next = other;
					}
				}
				if (next == null)
				{
					break;
				}
				chain.Add(next);
			}
			return(chain);
		}

		/// <summary>
		/// Finds the nearest part of the deck at the ladder's top with room to stand and nothing solid on the way there
		/// </summary>
		/// <param name="spot">Set to where the feet go</param>
		/// <param name="facing">Set to the way to face, away from the ladder</param>
		/// <returns>False when there's none</returns>
		private bool FindDeck(out Vector3 spot, out Quaternion facing)
		{
			Vector3 top = transform.position + Vector3.up * ShipLadderLayout.HalfHeight;
			Vector3 across = transform.right;
			Vector3 through = transform.forward;
			foreach (Vector2 at in ShipLadderLayout.StandSpots())
			{
				Vector3 beside = top + across * at.x + Vector3.up * DeckAbove;
				Vector3 over = beside + through * at.y;
				if (!Physics.Raycast(over, Vector3.down, out RaycastHit hit, DeckAbove + DeckBelow, solidMask, QueryTriggerInteraction.Ignore) || hit.normal.y < FlatEnough)
				{
					continue;
				}
				Vector3 feet = hit.point + Vector3.up * OffDeck;
				if (Physics.CheckCapsule(feet + Vector3.up * BodyRadius, feet + Vector3.up * (BodyHeight - BodyRadius), BodyRadius, solidMask, QueryTriggerInteraction.Ignore))
				{
					continue;
				}
				if (Physics.Linecast(top + Vector3.up * DeckAbove, beside, solidMask, QueryTriggerInteraction.Ignore) || Physics.Linecast(beside, over, solidMask, QueryTriggerInteraction.Ignore))
				{
					continue;
				}
				spot = feet;
				facing = Quaternion.LookRotation(through * Mathf.Sign(at.y));
				return(true);
			}
			spot = top;
			facing = transform.rotation;
			return(false);
		}
	}
}
