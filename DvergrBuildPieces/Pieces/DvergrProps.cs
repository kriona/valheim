using System.Collections.Generic;
using Kriona.Icons;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// The game's Dvergr props made buildable as they are - furniture, chests, demisters, banners, the Dvergr towns'
	/// beams, poles, walls and stairs and the tall black marble column - each with a copy on the hammer that's swapped
	/// for the game's prop as it's placed, like the Dvergr wood pieces (see DvergrPieces)
	/// </summary>
	/// <remarks>
	/// What's placed is the game's prop, given a piece and the prop's cost as it loads (see PropSkin), so without the mod
	/// it's the game's prop again and nothing in the world needs the mod to load. A prop built by any mod - one with a
	/// creator, as only a player's placing gives it - is taken as one of these, so props built with More Vanilla Build
	/// Prefabs become this mod's. Most props have no piece of their own, so one is added to the prop for as long as
	/// it's being placed (see Placing)
	/// </remarks>
	internal static class DvergrProps
	{
		/// <summary>
		/// What makes a game prop buildable - what it costs, the station it's built at, the build menu's category, the
		/// size of its chest's inventory when it's given one or its own is resized, the game chest it takes that size
		/// from (see Build), the piece whose snap points it takes (see BorrowedSnapPoints), the wood piece whose icon
		/// it shows painted in the Dvergr's planks, like the Dvergr wood pieces beside it (see DvergrPieces.ReskinIcon),
		/// whether its icon is drawn from its model though the game has one for it, the game piece whose description it
		/// shows, the game piece whose place effect it plays, for a prop whose own makes no sound, whether it shows as
		/// far off as it keeps its full detail, where the game hides it sooner, like the walls and poles a building is
		/// made of (see FarDetail), whether it's painted to match the Dvergr wood pieces and its copy the Dvergr Town
		/// pieces (see PropWoods), listed after each on the hammer, whether the game's own look is closer to the
		/// Dvergr Town one, which one built with another mod is taken as (see Built), where on it someone sits, for one
		/// that's a seat (see PropSeat), the radius of a demister's glowing ball (see PropBall), or 0 without one, and the
		/// game prop whose sound it makes in place of its own, with how loud it is from 0 to 1 (see PropSound)
		/// </summary>
		internal class Prop
		{
			public Price[] Cost;
			public string Station = BlackForge;
			public Piece.PieceCategory Category = Piece.PieceCategory.Furniture;
			public int ChestWidth;
			public int ChestHeight;
			public string ChestSizeFrom;
			public string SnapsFrom;
			public string PlankIconFrom;
			public bool DrawnIcon;
			public string DescriptionFrom;
			public string PlaceEffectFrom;
			public bool ShownFar;
			public bool BothWoods;
			public bool LooksTown;
			public Vector3? Seat;
			public float BallRadius;
			public string SoundFrom;
			public float SoundVolume;
		}

		/// <summary>
		/// An item and how many a prop costs
		/// </summary>
		internal class Price
		{
			public string Item;
			public int Amount;

			/// <summary>
			/// Makes a price
			/// </summary>
			/// <param name="item">The item's prefab name</param>
			/// <param name="amount">How many</param>
			public Price(string item, int amount)
			{
				Item = item;
				Amount = amount;
			}
		}

		/// <summary>
		/// The stations props are built at
		/// </summary>
		internal const string BlackForge = "blackforge";
		internal const string Workbench = "piece_workbench";
		internal const string Stonecutter = "piece_stonecutter";

		/// <summary>
		/// The piece whose icon size and place effect a prop with neither takes, and the chest whose inventory's
		/// background a prop given a chest takes
		/// </summary>
		private const string LikePiece = "wood_floor";
		private const string LikeChest = "piece_chest_wood";

		/// <summary>
		/// How far a drawn icon's piece is tipped toward the camera and turned about its height, in degrees
		/// </summary>
		private const float IconTilt = 20f;
		private const float IconTurn = 30f;

		/// <summary>
		/// The game piece the icon of a prop without one is sized like, and the chest background
		/// </summary>
		private static Sprite likeIcon;
		private static EffectList likePlaceEffect;
		internal static Sprite ChestBackground;

		/// <summary>
		/// The piece added to the prop being placed and the prop, so it's taken off again, the prop's own piece given
		/// the copy's place effect with the effect it had, and the default items of a chest being placed, emptied so it
		/// starts without loot, with the chest they're put back in
		/// </summary>
		private static Piece placingPiece;
		private static Piece placingEffectPiece;
		private static EffectList placingEffect;
		private static Container placingChest;
		private static DropTable placingLoot;

		/// <summary>
		/// The hammer's entries for the game's props that another mod put there, taken off while the props are on the
		/// hammer, to put back as they leave it
		/// </summary>
		private static readonly List<GameObject> hiddenOthers = new List<GameObject>();

		/// <summary>
		/// Whether the piece placed was added to its prop for the placing, so the prop's skin takes it off again (see
		/// PropSkin)
		/// </summary>
		internal static bool PlacedWithAddedPiece => (placingPiece != null);

		/// <summary>
		/// Builds a prop's copy for the hammer - the game's prop with a piece of its own, its cost, station, category and
		/// name, an icon drawn of it when the game has none, it's painted (see PropWoods) or it's set to be drawn - or the
		/// icon it's sized like when there's none and it can't be drawn - the snap points the prop is given (see
		/// BorrowedSnapPoints), and a collider on a demister's ball (see PropBall)
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="kind">The prop</param>
		/// <param name="source">The game's prop</param>
		/// <param name="holder">The inactive object the copies sit under</param>
		/// <returns>The copy</returns>
		public static GameObject Build(ZNetScene scene, DvergrPieces.Kind kind, GameObject source, Transform holder)
		{
			FindLikes(scene);
			GameObject built = Object.Instantiate(source, holder, false);
			built.name = kind.PrefabName;
			if (kind.Prop.BothWoods)
			{
				PropWoods.Dress(built, kind.Town, null);
			}
			SpiralMetal.FillProp(built, kind.Source, null);
			Container loot = built.GetComponent<Container>();
			if (loot != null)
			{
				// PlanBuild places the copy itself (see BlueprintPlacing), and a chest fills with its default items as it wakes
				loot.m_defaultItems = new DropTable();
			}
			Piece piece = built.GetComponent<Piece>();
			if (piece == null)
			{
				piece = built.AddComponent<Piece>();
				piece.m_placeEffect = likePlaceEffect ?? new EffectList();
			}
			if (kind.DisplayName != null)
			{
				piece.m_name = kind.DisplayName;
			}
			piece.m_category = kind.Prop.Category;
			piece.m_canBeRemoved = true;
			piece.m_resources = Cost(scene, kind.PrefabName, kind.Prop.Cost);
			GameObject station = scene.GetPrefab(kind.Prop.Station);
			piece.m_craftingStation = ((station != null) ? station.GetComponent<CraftingStation>() : null);
			if (piece.m_craftingStation == null)
			{
				Plugin.Log.LogWarning(kind.PrefabName + " needs the " + kind.Prop.Station + " station, which is missing - it's built without one");
			}
			if (kind.Prop.SnapsFrom != null)
			{
				BorrowedSnapPoints.CopyTo(scene, built, kind.Prop.SnapsFrom);
			}
			BorrowedSnapPoints.AddPlacesTo(built, kind.Source);
			if (kind.Prop.BallRadius > 0f)
			{
				PropBall.AddTo(built, kind.Prop.BallRadius);
			}
			if (kind.Prop.ChestSizeFrom != null)
			{
				GameObject sizedBy = scene.GetPrefab(kind.Prop.ChestSizeFrom);
				Container sizedChest = ((sizedBy != null) ? sizedBy.GetComponent<Container>() : null);
				if (sizedChest != null)
				{
					kind.Prop.ChestWidth = sizedChest.m_width;
					kind.Prop.ChestHeight = sizedChest.m_height;
				}
				else
				{
					Plugin.Log.LogWarning(kind.PrefabName + " takes the size of " + kind.Prop.ChestSizeFrom + ", which is missing - it keeps its own");
				}
			}
			if (kind.Prop.DescriptionFrom != null)
			{
				GameObject describedBy = scene.GetPrefab(kind.Prop.DescriptionFrom);
				Piece describedPiece = ((describedBy != null) ? describedBy.GetComponent<Piece>() : null);
				if (describedPiece != null)
				{
					piece.m_description = describedPiece.m_description;
				}
				else
				{
					Plugin.Log.LogWarning(kind.PrefabName + " shows the description of " + kind.Prop.DescriptionFrom + ", which is missing - it keeps its own");
				}
			}
			if (kind.Prop.PlaceEffectFrom != null)
			{
				GameObject soundedBy = scene.GetPrefab(kind.Prop.PlaceEffectFrom);
				Piece soundedPiece = ((soundedBy != null) ? soundedBy.GetComponent<Piece>() : null);
				if (soundedPiece != null)
				{
					piece.m_placeEffect = soundedPiece.m_placeEffect;
				}
				else
				{
					Plugin.Log.LogWarning(kind.PrefabName + " plays the place effect of " + kind.Prop.PlaceEffectFrom + ", which is missing - it keeps its own");
				}
			}
			if (piece.m_icon == null || kind.Prop.BothWoods || kind.Prop.DrawnIcon)
			{
				Sprite drawn = SpiralMetal.DrawIcon(scene, built, false);
				if (drawn != null)
				{
					piece.m_icon = drawn;
				}
				else if (piece.m_icon == null)
				{
					// A dedicated server has no graphics to draw with, and PlanBuild registers a planned copy only of a
					// piece with an icon, so without one the server would destroy every planned copy placed
					piece.m_icon = likeIcon;
				}
			}
			return(built);
		}

		/// <summary>
		/// Draws an icon of a piece the way a prop without one gets its icon, sized like the game piece props' icons are
		/// sized like - or turned the other way, for a piece that's a prop's mirror image, so the two icons mirror
		/// each other
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="piece">The piece's copy</param>
		/// <param name="mirrored">Whether it's turned the other way</param>
		/// <returns>The icon, or null when it couldn't be drawn</returns>
		public static Sprite DrawIcon(ZNetScene scene, GameObject piece, bool mirrored)
		{
			FindLikes(scene);
			float turn = (mirrored ? -IconTurn : IconTurn);
			return(IconRender.Make(piece, likeIcon, Quaternion.Euler(IconTilt, 0f, 0f) * Quaternion.Euler(0f, turn, 0f)));
		}

		/// <summary>
		/// Finds the game piece a prop's icon is sized like and its place effect, and the chest background, the first
		/// time
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		private static void FindLikes(ZNetScene scene)
		{
			if (likeIcon == null)
			{
				GameObject like = scene.GetPrefab(LikePiece);
				Piece likePiece = ((like != null) ? like.GetComponent<Piece>() : null);
				if (likePiece != null)
				{
					likeIcon = likePiece.m_icon;
					likePlaceEffect = likePiece.m_placeEffect;
				}
			}
			if (ChestBackground == null)
			{
				GameObject chest = scene.GetPrefab(LikeChest);
				Container container = ((chest != null) ? chest.GetComponent<Container>() : null);
				if (container != null)
				{
					ChestBackground = container.m_bkg;
				}
			}
		}

		/// <summary>
		/// Works out what a piece costs, leaving out any item the game doesn't have
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="prefabName">The piece's prefab name, for the log</param>
		/// <param name="cost">The items it costs</param>
		/// <returns>The requirements</returns>
		internal static Piece.Requirement[] Cost(ZNetScene scene, string prefabName, Price[] cost)
		{
			List<Piece.Requirement> requirements = new List<Piece.Requirement>();
			foreach (Price price in cost)
			{
				GameObject item = scene.GetPrefab(price.Item);
				ItemDrop drop = ((item != null) ? item.GetComponent<ItemDrop>() : null);
				if (drop == null)
				{
					Plugin.Log.LogWarning(prefabName + " costs " + price.Item + ", which is missing - it's left out of the cost");
					continue;
				}
				requirements.Add(new Piece.Requirement { m_resItem = drop, m_amount = price.Amount, m_recover = true });
			}
			return(requirements.ToArray());
		}

		/// <summary>
		/// Readies the game's prop to be placed for a prop's copy - giving it a piece like the copy's when it has none, or
		/// the copy's place effect when it has one, which the game plays as it places it, and emptying a chest's default
		/// items so it starts without loot - for DonePlacing to undo
		/// </summary>
		/// <param name="kind">The prop</param>
		/// <param name="source">The game's prop</param>
		/// <returns>The game prop's piece to place</returns>
		public static Piece Placing(DvergrPieces.Kind kind, GameObject source)
		{
			DonePlacing();
			Piece piece = source.GetComponent<Piece>();
			Piece like = kind.Prefab.GetComponent<Piece>();
			if (piece == null)
			{
				piece = source.AddComponent<Piece>();
				Dress(piece, like);
				placingPiece = piece;
			}
			else
			{
				placingEffectPiece = piece;
				placingEffect = piece.m_placeEffect;
				piece.m_placeEffect = like.m_placeEffect;
			}
			Container chest = source.GetComponent<Container>();
			if (chest != null)
			{
				placingChest = chest;
				placingLoot = chest.m_defaultItems;
				chest.m_defaultItems = new DropTable();
			}
			return(piece);
		}

		/// <summary>
		/// Puts the game's prop back as it was once the placing is done - taking off the piece added to it, putting back
		/// its own piece's place effect and putting back a chest's default items
		/// </summary>
		public static void DonePlacing()
		{
			if (placingPiece != null)
			{
				// The prop is the game's prefab, which only DestroyImmediate can change
				Object.DestroyImmediate(placingPiece, true);
				placingPiece = null;
			}
			if (placingEffectPiece != null)
			{
				placingEffectPiece.m_placeEffect = placingEffect;
				placingEffectPiece = null;
				placingEffect = null;
			}
			if (placingChest != null)
			{
				placingChest.m_defaultItems = placingLoot;
				placingChest = null;
				placingLoot = null;
			}
		}

		/// <summary>
		/// Gives a prop's piece the name, cost, station, category, icon and place effect of its copy on the hammer, and
		/// lets the hammer remove it
		/// </summary>
		/// <param name="piece">The prop's piece</param>
		/// <param name="like">The copy's piece</param>
		internal static void Dress(Piece piece, Piece like)
		{
			piece.m_name = like.m_name;
			piece.m_description = like.m_description;
			piece.m_resources = like.m_resources;
			piece.m_craftingStation = like.m_craftingStation;
			piece.m_category = like.m_category;
			piece.m_icon = like.m_icon;
			piece.m_placeEffect = like.m_placeEffect;
			piece.m_canBeRemoved = true;
		}

		/// <summary>
		/// Checks whether a loaded object is a prop built by a player, with any mod - the game's prop with a creator
		/// </summary>
		/// <param name="zdo">The object's ZDO</param>
		/// <param name="kinds">The pieces</param>
		/// <returns>The prop, or null when it's not one built by a player</returns>
		public static DvergrPieces.Kind Built(ZDO zdo, IEnumerable<DvergrPieces.Kind> kinds)
		{
			DvergrPieces.Kind kind = Of(zdo.GetPrefab(), kinds);
			return((kind != null && zdo.GetLong(ZDOVars.s_creator) != 0L) ? kind : null);
		}

		/// <summary>
		/// Finds the piece the game's prop is built as when nothing marks which. One that comes in both woods is taken as
		/// the one its own look is closer to
		/// </summary>
		/// <param name="prefab">The prop's prefab hash</param>
		/// <param name="kinds">The pieces</param>
		/// <returns>The prop's piece, or null when it has none</returns>
		internal static DvergrPieces.Kind Of(int prefab, IEnumerable<DvergrPieces.Kind> kinds)
		{
			foreach (DvergrPieces.Kind kind in kinds)
			{
				if (kind.Prop != null && kind.SourceHash == prefab && kind.Prefab != null && (!kind.Prop.BothWoods || kind.Town == kind.Prop.LooksTown))
				{
					return(kind);
				}
			}
			return(null);
		}

		/// <summary>
		/// Takes off the hammer the entries another mod put there for the game's props while the props' copies are on it,
		/// as More Vanilla Build Prefabs does, so each prop is listed once
		/// </summary>
		/// <param name="hammer">The hammer's list of pieces</param>
		/// <param name="kinds">The pieces</param>
		public static void HideOthers(PieceTable hammer, IEnumerable<DvergrPieces.Kind> kinds)
		{
			if (hammer == null)
			{
				return;
			}
			bool hid = false;
			foreach (DvergrPieces.Kind kind in kinds)
			{
				if (kind.Prop == null || kind.Prefab == null || !hammer.m_pieces.Contains(kind.Prefab))
				{
					continue;
				}
				for (int i = hammer.m_pieces.Count - 1; i >= 0; i--)
				{
					GameObject other = hammer.m_pieces[i];
					if (other != null && other != kind.Prefab && other.name == kind.Source)
					{
						hammer.m_pieces.RemoveAt(i);
						if (!hiddenOthers.Contains(other))
						{
							hiddenOthers.Add(other);
						}
						hid = true;
					}
				}
			}
			if (hid)
			{
				Plugin.Log.LogInfo("Took another mod's copies of the Dvergr props off the hammer");
			}
		}

		/// <summary>
		/// Puts back on the hammer the other mods' entries taken off it whose props' copies have left it
		/// </summary>
		/// <param name="hammer">The hammer's list of pieces</param>
		/// <param name="kinds">The pieces</param>
		public static void ShowOthers(PieceTable hammer, IEnumerable<DvergrPieces.Kind> kinds)
		{
			if (hammer == null)
			{
				return;
			}
			for (int i = hiddenOthers.Count - 1; i >= 0; i--)
			{
				GameObject other = hiddenOthers[i];
				if (other == null)
				{
					hiddenOthers.RemoveAt(i);
					continue;
				}
				if (OnHammer(hammer, kinds, other.name))
				{
					continue;
				}
				if (!hammer.m_pieces.Contains(other))
				{
					hammer.m_pieces.Add(other);
				}
				hiddenOthers.RemoveAt(i);
			}
		}

		/// <summary>
		/// Checks whether the copy of a game prop is on the hammer
		/// </summary>
		/// <param name="hammer">The hammer's list of pieces</param>
		/// <param name="kinds">The pieces</param>
		/// <param name="source">The game prop's prefab name</param>
		/// <returns>True when it is</returns>
		private static bool OnHammer(PieceTable hammer, IEnumerable<DvergrPieces.Kind> kinds, string source)
		{
			foreach (DvergrPieces.Kind kind in kinds)
			{
				if (kind.Prop != null && kind.Source == source && kind.Prefab != null && hammer.m_pieces.Contains(kind.Prefab))
				{
					return(true);
				}
			}
			return(false);
		}
	}
}
