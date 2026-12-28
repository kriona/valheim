using System;
using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// A game prop built as a piece (see DvergrProps) - given a piece when it has none, the prop's name and cost, which
	/// it drops when it's taken down in place of the prop's own loot, a chest's inventory when it's given one, a seat to
	/// sit on when it's a chair or stool, a collider on its ball when it's a demister, another prop's sound when it takes
	/// one, and its full detail far off when it keeps it - and what it was before, to put back as the mod is turned off
	/// </summary>
	internal class PropSkin : MonoBehaviour
	{
		/// <summary>
		/// Every dressed prop loaded here
		/// </summary>
		public static readonly HashSet<PropSkin> All = new HashSet<PropSkin>();

		/// <summary>
		/// The piece added to the prop, or the piece's name, description, cost, station, category, icon, place effect and
		/// whether it could be removed before when it had one
		/// </summary>
		private Piece addedPiece;
		private Piece ownPiece;
		private string oldName;
		private string oldDescription;
		private Piece.Requirement[] oldResources;
		private CraftingStation oldStation;
		private Piece.PieceCategory oldCategory;
		private Sprite oldIcon;
		private EffectList oldPlaceEffect;
		private bool oldCanBeRemoved;

		/// <summary>
		/// The prop's loot tables emptied, with what they held before
		/// </summary>
		private readonly List<KeyValuePair<DropOnDestroyed, DropTable>> emptied = new List<KeyValuePair<DropOnDestroyed, DropTable>>();

		/// <summary>
		/// The prop that breaks without wear, which drops its cost when it's broken, and what it calls to drop it
		/// </summary>
		private Destructible destructible;
		private Action refund;

		/// <summary>
		/// The chest added to the prop, and the hover text taken off it so the chest's shows
		/// </summary>
		private Container addedChest;
		private string oldHoverText;
		private float oldHoverOffset;
		private bool hadHoverText;

		/// <summary>
		/// The prop's own chest, renamed and resized for the piece it was built as, and the name and size the game gave it
		/// </summary>
		private Container renamedChest;
		private string oldChestName;
		private int oldChestWidth;
		private int oldChestHeight;

		/// <summary>
		/// The seat added to the prop
		/// </summary>
		private Chair addedSeat;

		/// <summary>
		/// The object holding the collider added to a demister's ball
		/// </summary>
		private GameObject addedBall;

		/// <summary>
		/// The prop's sound changed to another prop's, or null when it keeps its own
		/// </summary>
		private PropSound changedSound;

		/// <summary>
		/// The prop's LOD groups with their levels before, and the renderers hidden, as it keeps its full detail far off,
		/// and its renderers with their materials before when it's drawn in another wood or metal
		/// </summary>
		private readonly List<DvergrSkin.Swapped> detail = new List<DvergrSkin.Swapped>();

		/// <summary>
		/// Dresses the prop it's on as the piece it was built as
		/// </summary>
		/// <param name="kind">The prop</param>
		/// <param name="pieceAdded">Whether the prop's piece was added to it for its placing</param>
		/// <param name="wood">The material its wood takes (see DvergrSkin.Recolor), or null to keep its own</param>
		public void Dress(DvergrPieces.Kind kind, bool pieceAdded, Material wood)
		{
			Piece like = kind.Prefab.GetComponent<Piece>();
			if (kind.Prop.Seat.HasValue)
			{
				// Before the piece, since Viking Villages looks for a piece's seat as the piece wakes
				addedSeat = PropSeat.AddTo(gameObject, like.m_name, kind.Prop.Seat.Value);
			}
			if (kind.Prop.BallRadius > 0f)
			{
				addedBall = PropBall.AddTo(gameObject, kind.Prop.BallRadius);
			}
			if (kind.Prop.SoundFrom != null)
			{
				changedSound = PropSound.Change(gameObject, kind.Prop.SoundFrom, kind.Prop.SoundVolume);
			}
			Piece piece = GetComponent<Piece>();
			if (piece == null)
			{
				piece = gameObject.AddComponent<Piece>();
				addedPiece = piece;
			}
			else if (pieceAdded)
			{
				addedPiece = piece;
			}
			else
			{
				ownPiece = piece;
				oldName = piece.m_name;
				oldDescription = piece.m_description;
				oldResources = piece.m_resources;
				oldStation = piece.m_craftingStation;
				oldCategory = piece.m_category;
				oldIcon = piece.m_icon;
				oldPlaceEffect = piece.m_placeEffect;
				oldCanBeRemoved = piece.m_canBeRemoved;
			}
			DvergrProps.Dress(piece, like);
			WearNTear wear = GetComponent<WearNTear>();
			if (wear != null && wear.m_piece == null)
			{
				wear.m_piece = piece;
			}
			foreach (DropOnDestroyed drop in GetComponents<DropOnDestroyed>())
			{
				emptied.Add(new KeyValuePair<DropOnDestroyed, DropTable>(drop, drop.m_dropWhenDestroyed));
				drop.m_dropWhenDestroyed = new DropTable();
			}
			// Only a piece with wear drops its cost when it's broken, so a prop that breaks without wear drops it here
			destructible = GetComponent<Destructible>();
			if (destructible != null && wear == null)
			{
				refund = () => piece.DropResources();
				destructible.m_onDestroyed = (Action)Delegate.Combine(destructible.m_onDestroyed, refund);
			}
			Container chest = GetComponent<Container>();
			if (chest != null)
			{
				RenameChest(chest, like.m_name, kind.Prop.ChestWidth, kind.Prop.ChestHeight);
			}
			else if (kind.Prop.ChestWidth > 0)
			{
				MakeChest(like.m_name, kind.Prop.ChestWidth, kind.Prop.ChestHeight);
			}
			// The metal's meshes are split where the game has them, not where they're pushed out to
			PieceDepth.Reshaping(gameObject);
			if (kind.Prop.BothWoods)
			{
				PropWoods.Dress(gameObject, kind.Town, detail);
			}
			else if (wood != null)
			{
				DvergrSkin.Recolor(gameObject, wood, null, detail);
			}
			if (WornWood.IsShownOn(kind))
			{
				WornWood.Show(gameObject, detail);
			}
			SpiralMetal.FillProp(gameObject, kind.Source, detail);
			FarDetail.Keep(gameObject, detail, kind.Prop.ShownFar);
			PieceDepth.Reshaped(gameObject);
			All.Add(this);
		}

		/// <summary>
		/// Names the prop's own chest, and the inventory it shows when opened, for the piece it was built as, and gives it
		/// the piece's size when it has one
		/// </summary>
		/// <remarks>
		/// A chest keeps the items it loads outside its slots, so none are lost when it's made smaller again (see Undress)
		/// </remarks>
		/// <param name="chest">The prop's chest</param>
		/// <param name="name">The piece's name</param>
		/// <param name="width">How many slots wide it's made, or 0 to keep its size</param>
		/// <param name="height">How many slots high it's made</param>
		private void RenameChest(Container chest, string name, int width, int height)
		{
			renamedChest = chest;
			oldChestName = chest.m_name;
			oldChestWidth = chest.m_width;
			oldChestHeight = chest.m_height;
			if (width > 0 && height > 0)
			{
				SetChest(chest, name, width, height);
			}
			else
			{
				SetChest(chest, name, chest.m_width, chest.m_height);
			}
		}

		/// <summary>
		/// Sets a chest's name and size and its inventory's, when it has made its inventory
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="name">The name</param>
		/// <param name="width">How many slots wide it is</param>
		/// <param name="height">How many slots high it is</param>
		private static void SetChest(Container chest, string name, int width, int height)
		{
			chest.m_name = name;
			chest.m_width = width;
			chest.m_height = height;
			Inventory inventory = chest.m_inventory;
			if (inventory != null)
			{
				inventory.m_name = name;
				inventory.m_width = width;
				inventory.m_height = height;
			}
		}

		/// <summary>
		/// Gives the prop a chest's inventory, taking off its hover text so the chest's shows
		/// </summary>
		/// <remarks>
		/// The chest wakes as it's added, making its inventory at the chest's default size, so the inventory is resized
		/// before the chest first reads its items from the ZDO
		/// </remarks>
		/// <param name="name">The chest's name</param>
		/// <param name="width">How many slots wide its inventory is</param>
		/// <param name="height">How many slots high its inventory is</param>
		private void MakeChest(string name, int width, int height)
		{
			HoverText hover = GetComponent<HoverText>();
			if (hover != null)
			{
				hadHoverText = true;
				oldHoverText = hover.m_text;
				oldHoverOffset = hover.m_hoverOffset;
				// Taken off at once, since the player's hover finds the first hoverable on the prop
				DestroyImmediate(hover);
			}
			addedChest = gameObject.AddComponent<Container>();
			addedChest.m_name = name;
			addedChest.m_bkg = DvergrProps.ChestBackground;
			addedChest.m_width = width;
			addedChest.m_height = height;
			addedChest.m_checkGuardStone = true;
			Inventory inventory = addedChest.m_inventory;
			if (inventory != null)
			{
				inventory.m_name = name;
				inventory.m_bkg = DvergrProps.ChestBackground;
				inventory.m_width = width;
				inventory.m_height = height;
			}
		}

		/// <summary>
		/// Puts the prop back as the game made it and takes this off it - its chest's items stay in its ZDO for when the
		/// mod is turned on again
		/// </summary>
		public void Undress()
		{
			DvergrSkin.Restore(detail);
			if (addedSeat != null)
			{
				PropSeat.TakeOff(addedSeat);
				addedSeat = null;
			}
			if (addedBall != null)
			{
				PropBall.TakeOff(gameObject, addedBall);
				addedBall = null;
			}
			if (changedSound != null)
			{
				changedSound.PutBack();
				changedSound = null;
			}
			if (renamedChest != null)
			{
				SetChest(renamedChest, oldChestName, oldChestWidth, oldChestHeight);
				renamedChest = null;
			}
			if (addedChest != null)
			{
				DestroyImmediate(addedChest);
				addedChest = null;
				if (hadHoverText)
				{
					HoverText hover = gameObject.AddComponent<HoverText>();
					hover.m_text = oldHoverText;
					hover.m_hoverOffset = oldHoverOffset;
				}
			}
			foreach (KeyValuePair<DropOnDestroyed, DropTable> entry in emptied)
			{
				if (entry.Key != null)
				{
					entry.Key.m_dropWhenDestroyed = entry.Value;
				}
			}
			emptied.Clear();
			if (destructible != null && refund != null)
			{
				destructible.m_onDestroyed = (Action)Delegate.Remove(destructible.m_onDestroyed, refund);
			}
			if (addedPiece != null)
			{
				WearNTear wear = GetComponent<WearNTear>();
				if (wear != null && wear.m_piece == addedPiece)
				{
					wear.m_piece = null;
				}
				Destroy(addedPiece);
			}
			else if (ownPiece != null)
			{
				ownPiece.m_name = oldName;
				ownPiece.m_description = oldDescription;
				ownPiece.m_resources = oldResources;
				ownPiece.m_craftingStation = oldStation;
				ownPiece.m_category = oldCategory;
				ownPiece.m_icon = oldIcon;
				ownPiece.m_placeEffect = oldPlaceEffect;
				ownPiece.m_canBeRemoved = oldCanBeRemoved;
			}
			All.Remove(this);
			Destroy(this);
		}

		/// <summary>
		/// Forgets the prop as it's unloaded
		/// </summary>
		private void OnDestroy()
		{
			All.Remove(this);
		}
	}
}
