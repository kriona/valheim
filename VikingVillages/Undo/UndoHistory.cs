using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The local player's last placements and hammer removals, up to UndoRules.MostSteps, and undoing them for the
	/// kri_vv_undo console command (see UndoCommand) - a placement taken down the way the hammer does it, and a removal
	/// built back as it was, chest contents and all, taking back what taking it down dropped
	/// </summary>
	/// <remarks>
	/// A removal is noted from the piece's network data just before it goes, and the items it drops as it goes. The
	/// player's game takes the piece over first, so the game removes it on this client at once rather than on whichever
	/// game had it, which is how the drops can be seen being made. Building one back makes a new network object from that
	/// data, the way the game makes an object for one it's sent, so it works on a dedicated server like any piece placed.
	/// The history is kept for the world being played, and let go of on joining another
	/// </remarks>
	internal static class UndoHistory
	{
		/// <summary>
		/// How far from where a piece stood items lying on the ground are taken back when undoing its removal - those
		/// it dropped, which the game piles onto other stacks of the same item nearby, in meters
		/// </summary>
		private const float DropReach = 4f;

		/// <summary>
		/// One placement or removal
		/// </summary>
		internal class Step
		{
			/// <summary>
			/// Whether the player placed the piece, rather than took it down
			/// </summary>
			public bool Placed;

			/// <summary>
			/// The piece's network object - the one placed, or the one taken down
			/// </summary>
			public ZDOID Piece;

			/// <summary>
			/// The piece's name, as the player sees it, and where it stood
			/// </summary>
			public string Name;
			public Vector3 Position;

			/// <summary>
			/// For a removal, the piece's prefab and its network data as it was just before it went
			/// </summary>
			public int Prefab;
			public byte[] Data;

			/// <summary>
			/// For a removal, the network objects of the items and loot sacks it dropped, and how many of each item it
			/// dropped, by prefab
			/// </summary>
			public List<ZDOID> Drops = new List<ZDOID>();
			public Dictionary<string, int> Dropped = new Dictionary<string, int>();
		}

		/// <summary>
		/// The steps, oldest first, and the game session they were noted in
		/// </summary>
		private static readonly List<Step> history = new List<Step>();
		private static ZNet historyNet;

		/// <summary>
		/// Whether the local player is placing a piece, or taking one down with the hammer, right now
		/// </summary>
		internal static bool Placing;
		internal static bool Removing;

		/// <summary>
		/// The removal being noted, and the network objects made while the piece goes, or null between removals
		/// </summary>
		private static Step removing;
		private static List<ZNetView> made;

		/// <summary>
		/// Gets the history of the world being played, letting go of one from another
		/// </summary>
		/// <returns>The history, oldest first</returns>
		private static List<Step> History()
		{
			if (historyNet != ZNet.instance)
			{
				history.Clear();
				historyNet = ZNet.instance;
			}
			return(history);
		}

		/// <summary>
		/// Notes a piece the local player has just placed
		/// </summary>
		/// <param name="piece">The piece</param>
		internal static void NotePlaced(Piece piece)
		{
			ZNetView view = ((piece != null) ? piece.m_nview : null);
			if (view == null || !view.IsValid())
			{
				return;
			}
			UndoRules.Push(History(), new Step { Placed = true, Piece = view.GetZDO().m_uid, Name = PieceName(piece), Position = piece.transform.position });
		}

		/// <summary>
		/// Starts noting a piece the local player is taking down with the hammer - its network data as it is now, then
		/// what's made as it goes - taking it over first, so it goes on this client at once
		/// </summary>
		/// <param name="wear">The piece's wear</param>
		internal static void BeginRemove(WearNTear wear)
		{
			ZNetView view = ((wear != null) ? wear.m_nview : null);
			if (view == null || !view.IsValid())
			{
				return;
			}
			view.ClaimOwnership();
			ZDO zdo = view.GetZDO();
			ZPackage data = new ZPackage();
			zdo.Serialize(data);
			removing = new Step { Placed = false, Piece = zdo.m_uid, Name = PieceName(wear.GetComponent<Piece>()), Position = zdo.GetPosition(), Prefab = zdo.GetPrefab(), Data = data.GetArray() };
			made = new List<ZNetView>();
		}

		/// <summary>
		/// Notes a network object made while a piece being taken down goes - an item or loot sack it drops
		/// </summary>
		/// <param name="view">The object's network view</param>
		internal static void NoteMade(ZNetView view)
		{
			if (made != null && view != null)
			{
				made.Add(view);
			}
		}

		/// <summary>
		/// Finishes noting a piece taken down - the items and loot sacks it dropped - adding it to the history once it's
		/// gone
		/// </summary>
		internal static void EndRemove()
		{
			Step step = removing;
			List<ZNetView> views = made;
			removing = null;
			made = null;
			if (step == null || ZNetScene.instance == null || ZNetScene.instance.FindInstance(step.Piece) != null)
			{
				return;
			}
			foreach (ZNetView view in views)
			{
				if (view == null || !view.IsValid())
				{
					continue;
				}
				ItemDrop drop = view.GetComponent<ItemDrop>();
				Container sack = view.GetComponent<Container>();
				if (drop != null)
				{
					UndoRules.Add(step.Dropped, Utils.GetPrefabName(drop.gameObject), drop.m_itemData.m_stack);
				}
				else if (sack != null)
				{
					foreach (ItemDrop.ItemData item in sack.GetInventory().GetAllItems())
					{
						UndoRules.Add(step.Dropped, ItemPrefab(item), item.m_stack);
					}
				}
				else
				{
					continue;
				}
				step.Drops.Add(view.GetZDO().m_uid);
			}
			UndoRules.Push(History(), step);
		}

		/// <summary>
		/// Undoes the local player's last placement or removal - for free, neither taking back nor dropping anything,
		/// in debug mode with no build cost, as building is free then
		/// </summary>
		/// <param name="player">The local player</param>
		/// <returns>What it did, or why it couldn't</returns>
		internal static string Undo(Player player)
		{
			List<Step> steps = History();
			if (steps.Count == 0)
			{
				return("Nothing to undo - place a piece or take one down with the hammer first");
			}
			Step step = steps[steps.Count - 1];
			bool free = (Player.m_debugMode && player.NoCostCheat());
			bool done;
			string message = (step.Placed ? UndoPlace(player, step, free, out done) : UndoRemove(player, step, free, out done));
			if (done)
			{
				steps.RemoveAt(steps.Count - 1);
			}
			return(message + " - " + steps.Count + " more to undo");
		}

		/// <summary>
		/// Undoes placing a piece, taking it down the way the hammer does - dropping what it's built of, unless it was
		/// free - or lets go of the step when the piece is already gone
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="step">The placement</param>
		/// <param name="free">Whether building is free</param>
		/// <param name="done">Set to whether the step is done with</param>
		/// <returns>What it did, or why it couldn't</returns>
		private static string UndoPlace(Player player, Step step, bool free, out bool done)
		{
			GameObject placed = ZNetScene.instance.FindInstance(step.Piece);
			if (placed == null)
			{
				if (ZDOMan.instance.GetZDO(step.Piece) != null)
				{
					done = false;
					return("The " + step.Name + " you placed at " + step.Position.ToString("F0") + " is too far away to take down - come nearer");
				}
				done = true;
				return("The " + step.Name + " you placed at " + step.Position.ToString("F0") + " is already gone");
			}
			done = true;
			ZNetView view = placed.GetComponent<ZNetView>();
			view.ClaimOwnership();
			Piece piece = placed.GetComponent<Piece>();
			WearNTear wear = placed.GetComponent<WearNTear>();
			if (wear != null)
			{
				wear.Remove(free);
			}
			else
			{
				if (!free && piece != null)
				{
					piece.DropResources();
				}
				ZNetScene.instance.Destroy(placed);
			}
			player.m_removeEffects.Create(step.Position, Quaternion.identity);
			return("Took down the " + step.Name + " you placed" + (free ? "" : ", dropping what it's built of"));
		}

		/// <summary>
		/// Undoes taking a piece down, building it back as it was - first taking back what taking it down dropped, from
		/// what it dropped still lying there, other stacks of the same items lying near it and the player's inventory,
		/// or, when building is free, only taking away what it dropped still lying there
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="step">The removal</param>
		/// <param name="free">Whether building is free</param>
		/// <param name="done">Set to whether the step is done with</param>
		/// <returns>What it did, or why it couldn't</returns>
		private static string UndoRemove(Player player, Step step, bool free, out bool done)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(step.Prefab);
			if (prefab == null)
			{
				done = true;
				return("The " + step.Name + " you took down can't be built back - the game no longer has it");
			}
			List<ZNetView> drops = new List<ZNetView>();
			foreach (ZDOID id in step.Drops)
			{
				GameObject drop = ZNetScene.instance.FindInstance(id);
				if (drop != null)
				{
					drops.Add(drop.GetComponent<ZNetView>());
				}
			}
			Inventory inventory = player.GetInventory();
			List<ItemDrop> ground = new List<ItemDrop>();
			if (!free)
			{
				Dictionary<string, int> available = new Dictionary<string, int>();
				foreach (ZNetView view in drops)
				{
					Container sack = view.GetComponent<Container>();
					ItemDrop drop = view.GetComponent<ItemDrop>();
					if (sack != null)
					{
						foreach (ItemDrop.ItemData item in sack.GetInventory().GetAllItems())
						{
							UndoRules.Add(available, ItemPrefab(item), item.m_stack);
						}
					}
					else if (drop != null)
					{
						ground.Add(drop);
					}
				}
				foreach (ItemDrop lying in ItemDrop.s_instances)
				{
					if (lying != null && !ground.Contains(lying) && lying.m_nview != null && lying.m_nview.IsValid() && lying.GetComponent<Piece>() == null && Utils.DistanceXZ(lying.transform.position, step.Position) <= DropReach)
					{
						ground.Add(lying);
					}
				}
				foreach (ItemDrop lying in ground)
				{
					UndoRules.Add(available, Utils.GetPrefabName(lying.gameObject), lying.m_itemData.m_stack);
				}
				foreach (string item in step.Dropped.Keys)
				{
					string shared = SharedName(item);
					if (shared != null)
					{
						UndoRules.Add(available, item, inventory.CountItems(shared, -1, false));
					}
				}
				Dictionary<string, int> missing = UndoRules.Shortfall(step.Dropped, available);
				if (missing.Count > 0)
				{
					done = false;
					return("Can't build back the " + step.Name + " you took down without what taking it down dropped - missing " + Describe(missing));
				}
			}
			done = true;
			Dictionary<string, int> needed = new Dictionary<string, int>(step.Dropped);
			foreach (ZNetView view in drops)
			{
				if (view == null || !view.IsValid())
				{
					continue;
				}
				Container sack = view.GetComponent<Container>();
				if (sack != null)
				{
					foreach (ItemDrop.ItemData item in sack.GetInventory().GetAllItems())
					{
						UndoRules.Take(needed, ItemPrefab(item), item.m_stack);
					}
					view.ClaimOwnership();
					ZNetScene.instance.Destroy(view.gameObject);
				}
				else if (free)
				{
					view.ClaimOwnership();
					ZNetScene.instance.Destroy(view.gameObject);
				}
			}
			if (!free)
			{
				foreach (ItemDrop lying in ground)
				{
					TakeFromGround(lying, needed);
				}
				foreach (KeyValuePair<string, int> left in needed)
				{
					string shared = SharedName(left.Key);
					if (left.Value > 0 && shared != null)
					{
						inventory.RemoveItem(shared, left.Value, -1, false);
					}
				}
			}
			ZDO zdo = ZDOMan.instance.CreateNewZDO(step.Position, step.Prefab);
			zdo.Deserialize(new ZPackage(step.Data));
			// A client sends the server only the objects whose data has changed since it last did
			zdo.IncreaseDataRevision();
			GameObject built = ZNetScene.instance.CreateObject(zdo);
			Piece piece = ((built != null) ? built.GetComponent<Piece>() : null);
			if (piece != null)
			{
				piece.m_placeEffect.Create(built.transform.position, built.transform.rotation, built.transform);
			}
			return("Built back the " + step.Name + " you took down" + ((free || step.Dropped.Count == 0) ? "" : ", taking back " + Describe(step.Dropped)));
		}

		/// <summary>
		/// Takes what's still needed of an item lying on the ground from its stack, taking it away when that's all of it
		/// </summary>
		/// <param name="lying">The item lying there</param>
		/// <param name="needed">How many of each item are still needed, by prefab, counted down</param>
		private static void TakeFromGround(ItemDrop lying, Dictionary<string, int> needed)
		{
			if (lying == null || lying.m_nview == null || !lying.m_nview.IsValid())
			{
				return;
			}
			int stack = lying.m_itemData.m_stack;
			int taken = UndoRules.Take(needed, Utils.GetPrefabName(lying.gameObject), stack);
			if (taken <= 0)
			{
				return;
			}
			lying.m_nview.ClaimOwnership();
			if (taken >= stack)
			{
				ZNetScene.instance.Destroy(lying.gameObject);
			}
			else
			{
				lying.SetStack(stack - taken);
			}
		}

		/// <summary>
		/// Gets the prefab of an item in an inventory
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>Its prefab's name, or null</returns>
		private static string ItemPrefab(ItemDrop.ItemData item)
		{
			return((item != null && item.m_dropPrefab != null) ? item.m_dropPrefab.name : null);
		}

		/// <summary>
		/// Gets the name the game counts an item by in an inventory, from its prefab
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <returns>The name, or null when the game has no such item</returns>
		private static string SharedName(string prefab)
		{
			GameObject item = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(prefab) : null);
			ItemDrop drop = ((item != null) ? item.GetComponent<ItemDrop>() : null);
			return((drop != null) ? drop.m_itemData.m_shared.m_name : null);
		}

		/// <summary>
		/// Names items and how many of each, the way the player sees them
		/// </summary>
		/// <param name="counts">How many of each, by prefab</param>
		/// <returns>The names, like "4 Wood, 1 Bronze nails"</returns>
		private static string Describe(Dictionary<string, int> counts)
		{
			List<string> names = new List<string>();
			foreach (KeyValuePair<string, int> count in counts)
			{
				string shared = SharedName(count.Key);
				string name = ((shared != null && Localization.instance != null) ? Localization.instance.Localize(shared) : count.Key);
				names.Add(count.Value + " " + name);
			}
			return(string.Join(", ", names));
		}

		/// <summary>
		/// Gets a piece's name the way the player sees it
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <returns>The name</returns>
		private static string PieceName(Piece piece)
		{
			if (piece == null)
			{
				return("piece");
			}
			return((Localization.instance != null) ? Localization.instance.Localize(piece.m_name) : piece.m_name);
		}
	}
}
