using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// The game's hexagonal gate, named as a Dvergr Town piece while the mod is on, and the material of its Dvergr wood
	/// copy - the gate's own with its planks as dark as the Dvergr wood pieces' and its metal frame left as it is
	/// </summary>
	internal static class HexagonalGate
	{
		/// <summary>
		/// The gate's prefab, the material it's drawn in until it breaks, and the name it's given
		/// </summary>
		internal const string PrefabName = "piece_hexagonal_door";
		private const string MaterialName = "Hexagonal_mat";
		internal const string TownName = "Dvergr Town Hexagonal Gate";

		/// <summary>
		/// Where the planks lie in the gate's texture, as texture coordinates - the rest is its metal
		/// </summary>
		private static readonly Rect Planks = Rect.MinMaxRect(0f, 0.7f, 0.883f, 1f);

		/// <summary>
		/// The gate's prefab, and the names its piece and door have in the game
		/// </summary>
		private static Piece prefab;
		private static string gameName;
		private static string gameDoorName;

		/// <summary>
		/// The gate's material, and the one with dark planks, or null when the gate or its material is missing
		/// </summary>
		public static Material Game { get; private set; }
		public static Material Dark { get; private set; }

		/// <summary>
		/// What each channel of the planks' color was multiplied by to darken them, for the icon
		/// </summary>
		public static Color DarkScale => darkScale;
		private static Color darkScale = Color.white;

		/// <summary>
		/// Finds the gate and makes its dark material the first time
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="plank">The pixels of the Dvergr wood pieces' plank, whose color the dark planks take</param>
		public static void Find(ZNetScene scene, Color32[] plank)
		{
			GameObject found = scene.GetPrefab(PrefabName);
			Piece piece = ((found != null) ? found.GetComponent<Piece>() : null);
			if (piece != null && piece != prefab)
			{
				Door door = found.GetComponent<Door>();
				prefab = piece;
				gameName = piece.m_name;
				gameDoorName = ((door != null) ? door.m_name : null);
			}
			Game = DvergrPieces.FindMaterial(scene, PrefabName, MaterialName);
			if (Dark == null)
			{
				Dark = ((Game != null) ? PlankMaterial.Tinted(Game, Planks, plank, out darkScale) : null);
			}
		}

		/// <summary>
		/// Gives the gate and those loaded their Dvergr Town name, or the game's name back. A loaded gate dressed as the
		/// Dvergr wood copy has to be dressed after this and undressed before it, since it shows the copy's name
		/// </summary>
		/// <param name="on">Whether it's given the Dvergr Town name</param>
		public static void Apply(bool on)
		{
			if (prefab == null)
			{
				return;
			}
			Rename(prefab.gameObject, on);
			if (ZNetScene.instance == null)
			{
				return;
			}
			int hash = PrefabName.GetStableHashCode();
			foreach (ZNetView view in ZNetScene.instance.m_instances.Values)
			{
				if (view != null && view.IsValid() && view.GetZDO().GetPrefab() == hash)
				{
					Rename(view.gameObject, on);
				}
			}
		}

		/// <summary>
		/// Gives a gate its Dvergr Town name, or the game's
		/// </summary>
		/// <param name="gate">The gate</param>
		/// <param name="on">Whether it's given the Dvergr Town name</param>
		private static void Rename(GameObject gate, bool on)
		{
			Piece piece = gate.GetComponent<Piece>();
			if (piece != null)
			{
				piece.m_name = (on ? TownName : gameName);
			}
			DvergrSkin.Rename(gate, (on ? TownName : gameDoorName));
		}
	}
}
