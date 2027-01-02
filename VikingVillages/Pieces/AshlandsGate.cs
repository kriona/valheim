using System.Collections.Generic;
using Kriona.Icons;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The Ashlands Gate - one leaf of the charred fortresses' gate, without its spikes, that opens. Two of them, one
	/// turned half round, fill a 4 meter gateway as the fortresses' gate does, and the vikings use them as a double door.
	/// It's on the hammer only for a player with build costs turned off, as an admin can with nocost (see
	/// HideWithoutNoCost), since it's there for building the Ashlands cities' blueprints
	/// </summary>
	/// <remarks>
	/// Its prefab is the game's Flametal Gate, whose door, swing, sounds, health and price it keeps, drawn with the
	/// fortress gate's model. Its hinge is on its +x side, as the Flametal Gate's is
	/// </remarks>
	internal static class AshlandsGate
	{
		/// <summary>
		/// The prefab, which the world's ZDOs and blueprints hold, so its name never changes, and its display name
		/// </summary>
		public const string PrefabName = "VikingAshlandsGate";
		private const string DisplayName = "Ashlands Gate";
		private const string Description = "Half of a charred fortress's gate, without its spikes. Two fill a 4 meter gateway";

		/// <summary>
		/// The game's gate it's built from, the fortress gate it looks like, and the tool that builds it
		/// </summary>
		private const string SourcePrefab = "flametal_gate";
		private const string LookPrefab = "Ashlands_Fortress_Gate_Door";
		private const string HammerPrefab = "Hammer";

		/// <summary>
		/// The parts of the Flametal Gate - what its animation turns, and that part's two levels of detail and collider
		/// </summary>
		private const string DoorPart = "door";
		private const string HighPart = "door/high";
		private const string LowPart = "door/low";
		private const string ColliderPart = "door/door_collider";

		/// <summary>
		/// The parts of the fortress gate - its left leaf's two levels of detail, and the pieces both leaves break into
		/// </summary>
		private const string LookHighPart = "new/high";
		private const string LookLowPart = "new/low";
		private const string LookBrokenPart = "destruction";

		/// <summary>
		/// How far the leaf reaches to either side of the piece's middle, in meters
		/// </summary>
		private const float HalfWidth = 1f;

		/// <summary>
		/// How far in from its edge the leaf's hinge is, in meters, so an open leaf, 0.7 meters thick, stands mostly in the
		/// gateway rather than in the wall beside it. It leaves a pair's gateway 2.8 meters wide
		/// </summary>
		private const float HingeInset = 0.2f;

		/// <summary>
		/// How far forward the fortress gate's parts reach at most without being a spike, in meters - its iron reaches
		/// 0.38, and its spikes 1.29
		/// </summary>
		private const float SpikeReach = 0.5f;

		/// <summary>
		/// How the leaf's simple shape is stretched to its collider, from the 1.5 meters it's wide and 0.5 it's thick
		/// </summary>
		private static readonly Vector3 ColliderScale = new Vector3(1.35f, 1.02f, 1f);

		/// <summary>
		/// A half turn about the vertical, which puts the fortress gate's left leaf on the Flametal Gate's hinge
		/// </summary>
		private static readonly Quaternion HalfTurn = new Quaternion(0f, 1f, 0f, 0f);

		/// <summary>
		/// How far the gate is turned about its height for its icon, in degrees
		/// </summary>
		private const float IconTurn = 15f;

		/// <summary>
		/// The prefab once built, the inactive object it's kept under, and the hammer's list of pieces
		/// </summary>
		private static GameObject prefab;
		private static GameObject prefabHolder;
		private static PieceTable hammer;

		/// <summary>
		/// Adds the gate's prefab to a world's prefabs, building it the first time, with its gates kept out of the world
		/// while the mod is turned off (see HiddenPrefabs), and puts it on the hammer while the mod is on
		/// </summary>
		/// <param name="scene">The world's ZNetScene, as it wakes</param>
		public static void Register(ZNetScene scene)
		{
			if (prefab == null)
			{
				prefab = Build(scene);
			}
			if (prefab == null)
			{
				Plugin.Log.LogWarning("Couldn't build " + PrefabName + " - the " + SourcePrefab + " or " + LookPrefab + " prefab, or a part of it, is missing");
				return;
			}
			int hash = PrefabName.GetStableHashCode();
			if (!scene.m_namedPrefabs.ContainsKey(hash))
			{
				scene.m_prefabs.Add(prefab);
				scene.m_namedPrefabs.Add(hash, prefab);
			}
			HiddenPrefabs.Hide(Plugin.PluginGuid, PrefabName);
			GameObject tool = scene.GetPrefab(HammerPrefab);
			ItemDrop item = ((tool != null) ? tool.GetComponent<ItemDrop>() : null);
			hammer = ((item != null) ? item.m_itemData.m_shared.m_buildPieces : null);
			if (ModSwitch.IsOn)
			{
				AddToHammer();
			}
		}

		/// <summary>
		/// Builds the gate from the game's Flametal Gate, drawn with the left leaf of the fortress gate
		/// </summary>
		/// <remarks>
		/// The copy sits under an inactive object, so none of its parts wake while it's changed, and it's kept across
		/// worlds
		/// </remarks>
		/// <param name="scene">The world's ZNetScene</param>
		/// <returns>The prefab, or null when either of the game's gates, or a part of one, is missing</returns>
		private static GameObject Build(ZNetScene scene)
		{
			GameObject source = scene.GetPrefab(SourcePrefab);
			GameObject look = scene.GetPrefab(LookPrefab);
			if (source == null || look == null || source.GetComponent<Piece>() == null || source.GetComponent<Door>() == null || source.GetComponent<WearNTear>() == null)
			{
				return(null);
			}
			Transform high = look.transform.Find(LookHighPart);
			Transform low = look.transform.Find(LookLowPart);
			Transform broken = look.transform.Find(LookBrokenPart);
			if (high == null || low == null || broken == null || source.transform.Find(HighPart) == null || source.transform.Find(LowPart) == null || source.transform.Find(ColliderPart) == null)
			{
				return(null);
			}
			if (prefabHolder == null)
			{
				prefabHolder = new GameObject("VikingVillages Ashlands gate");
				prefabHolder.SetActive(false);
				Object.DontDestroyOnLoad(prefabHolder);
			}
			GameObject built = Object.Instantiate(source, prefabHolder.transform, false);
			built.name = PrefabName;
			built.transform.localPosition = Vector3.zero;

			Transform door = built.transform.Find(DoorPart);
			door.localPosition = new Vector3(HalfWidth - HingeInset, 0f, 0f);
			Transform leaf = built.transform.Find(HighPart);
			Draw(leaf, high, WithoutSpikes(high.GetComponent<MeshFilter>().sharedMesh));
			Place(leaf, HalfTurn, high.localScale);
			Transform distant = built.transform.Find(LowPart);
			Draw(distant, low, low.GetComponent<MeshFilter>().sharedMesh);
			Place(distant, Quaternion.identity, low.localScale);
			Place(built.transform.Find(ColliderPart), Quaternion.identity, ColliderScale);

			SpreadSnapPoints(built);
			Break(built.GetComponent<WearNTear>(), broken);
			Describe(built);
			return(built);
		}

		/// <summary>
		/// Has one of the gate's parts draw a mesh in the material of the fortress gate's part it stands for
		/// </summary>
		/// <param name="part">The gate's part</param>
		/// <param name="look">The fortress gate's part</param>
		/// <param name="mesh">The mesh</param>
		private static void Draw(Transform part, Transform look, Mesh mesh)
		{
			part.GetComponent<MeshFilter>().sharedMesh = mesh;
			part.GetComponent<MeshRenderer>().sharedMaterials = look.GetComponent<MeshRenderer>().sharedMaterials;
		}

		/// <summary>
		/// Places one of the door's parts so the leaf's edge is HingeInset out past the hinge
		/// </summary>
		/// <param name="part">The part</param>
		/// <param name="turn">How it's turned</param>
		/// <param name="scale">Its scale</param>
		private static void Place(Transform part, Quaternion turn, Vector3 scale)
		{
			part.localPosition = new Vector3(HingeInset, 0f, 0f);
			part.localRotation = turn;
			part.localScale = scale;
		}

		/// <summary>
		/// Makes a copy of the fortress gate's mesh without its spikes
		/// </summary>
		/// <param name="mesh">The mesh</param>
		/// <returns>The copy</returns>
		private static Mesh WithoutSpikes(Mesh mesh)
		{
			Vector3[] vertices = mesh.vertices;
			int[] triangles = SpikeCut.Cut(vertices, mesh.triangles, SpikeReach);
			Mesh cut = Object.Instantiate(mesh);
			cut.name = PrefabName;
			cut.triangles = triangles;
			cut.bounds = SpikeCut.BoundsOf(vertices, triangles);
			return(cut);
		}

		/// <summary>
		/// Moves the Flametal Gate's snap points out to the edges of the wider leaf
		/// </summary>
		/// <param name="built">The gate</param>
		private static void SpreadSnapPoints(GameObject built)
		{
			List<Transform> points = new List<Transform>();
			built.GetComponent<Piece>().GetSnapPoints(points);
			foreach (Transform point in points)
			{
				Vector3 at = point.localPosition;
				point.localPosition = new Vector3(((at.x > 0f) ? HalfWidth : -HalfWidth), at.y, at.z);
			}
		}

		/// <summary>
		/// Has the gate break into the pieces of the fortress gate's left leaf, without the spikes, in place of the
		/// Flametal Gate's
		/// </summary>
		/// <param name="wear">The gate</param>
		/// <param name="broken">The fortress gate's pieces, of both leaves</param>
		private static void Break(WearNTear wear, Transform broken)
		{
			if (wear.m_fragmentRoots != null)
			{
				foreach (GameObject root in wear.m_fragmentRoots)
				{
					// A root that's the gate itself or a part it draws stays
					if (root != null && root.transform.parent == wear.transform && root.name != DoorPart)
					{
						Object.DestroyImmediate(root);
					}
				}
			}
			GameObject pieces = Object.Instantiate(broken.gameObject, wear.transform, false);
			pieces.name = broken.name;
			pieces.SetActive(false);
			pieces.transform.localPosition = new Vector3(-HalfWidth, 0f, 0f);
			pieces.transform.localRotation = HalfTurn;
			for (int i = pieces.transform.childCount - 1; i >= 0; i--)
			{
				Transform piece = pieces.transform.GetChild(i);
				MeshFilter filter = piece.GetComponent<MeshFilter>();
				// The left leaf's pieces are all placed from its outer edge, and the right leaf's further right
				bool left = (piece.localPosition.x < -HalfWidth);
				if (!left || filter == null || filter.sharedMesh == null || filter.sharedMesh.bounds.min.z < -SpikeReach)
				{
					Object.DestroyImmediate(piece.gameObject);
				}
			}
			wear.m_fragmentRoots = new GameObject[] { pieces };
		}

		/// <summary>
		/// Gives the gate its name, description and icon, and disables it, so the game offers it to no player who has to
		/// pay for it
		/// </summary>
		/// <param name="built">The gate</param>
		private static void Describe(GameObject built)
		{
			built.GetComponent<Door>().m_name = DisplayName;
			Piece piece = built.GetComponent<Piece>();
			piece.m_name = DisplayName;
			piece.m_description = Description;
			piece.m_enabled = false;
			Sprite icon = IconRender.Make(built, piece.m_icon, Quaternion.Euler(0f, IconTurn, 0f));
			if (icon != null)
			{
				piece.m_icon = icon;
			}
		}

		/// <summary>
		/// Puts the gate on the hammer, after the Flametal Gate, or at the end when it's missing
		/// </summary>
		public static void AddToHammer()
		{
			if (hammer == null || prefab == null || hammer.m_pieces.Contains(prefab))
			{
				return;
			}
			int after = hammer.m_pieces.FindIndex((GameObject piece) => piece != null && piece.name == SourcePrefab);
			hammer.m_pieces.Insert(((after >= 0) ? after + 1 : hammer.m_pieces.Count), prefab);
			Refresh();
		}

		/// <summary>
		/// Takes the gate off the hammer
		/// </summary>
		public static void RemoveFromHammer()
		{
			if (hammer != null && prefab != null && hammer.m_pieces.Remove(prefab))
			{
				Refresh();
			}
		}

		/// <summary>
		/// Updates the local player's build menu when they hold the hammer
		/// </summary>
		private static void Refresh()
		{
			Player player = Player.m_localPlayer;
			if (player != null && player.m_buildPieces == hammer)
			{
				player.UpdateAvailablePiecesList();
			}
		}

		/// <summary>
		/// Takes the gate out of a build menu's lists unless the player has build costs turned off - the game lists a
		/// disabled piece for every player while the world has all pieces unlocked, too - or when the server doesn't run
		/// the mod, since it would delete the gate (see ServerCheck)
		/// </summary>
		/// <param name="table">The tool's list of pieces, just updated</param>
		/// <param name="player">The player holding the tool</param>
		public static void HideWithoutNoCost(PieceTable table, Player player)
		{
			if (player != null && player.NoCostCheat() && ServerCheck.Active)
			{
				return;
			}
			table.m_enabledPieces.RemoveWhere(IsGate);
			table.m_availablePieces.RemoveWhere(IsGate);
			foreach (List<Piece> category in table.m_availablePiecesByCategory)
			{
				category.RemoveAll(IsGate);
			}
		}

		/// <summary>
		/// Checks whether a piece is the gate, or a copy another mod makes of it, like a blueprint mod's plan
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <returns>True when it is</returns>
		private static bool IsGate(Piece piece)
		{
			return(piece != null && piece.name.StartsWith(PrefabName, System.StringComparison.Ordinal));
		}
	}
}
