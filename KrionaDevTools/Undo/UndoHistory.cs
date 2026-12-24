using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace KrionaDevTools
{
	/// <summary>
	/// The local player's last placements, hammer removals, zz_levelground runs and PlanBuild blueprint rune actions
	/// (see PlanBuildUndo), up to UndoRules.MostSteps, and
	/// undoing and redoing them for the zz_undo and zz_redo console commands (see UndoCommand and RedoCommand) -
	/// a placement taken down the way the hammer does it, a removal built back as it was, chest contents and all, taking
	/// back what taking it down dropped, and a leveling put back as it was (see GroundUndo)
	/// </summary>
	/// <remarks>
	/// A removal is noted from the piece's network data just before it goes, and the items it drops as it goes. The
	/// player's game takes the piece over first, so the game removes it on this client at once rather than on whichever
	/// game had it, which is how the drops can be seen being made. Building one back makes a new network object from that
	/// data, the way the game makes an object for one it's sent, so it works on a dedicated server like any piece placed.
	/// A step undone moves to the redo list, and one redone back to the history, each noting the piece again as it's
	/// taken down or built back, so either can go back and forth any number of times. A new placement, removal or
	/// leveling lets go of the redo list. Both lists are kept for the world being played, and let go of on joining
	/// another
	/// </remarks>
	internal static class UndoHistory
	{
		/// <summary>
		/// What came of undoing or redoing a step
		/// </summary>
		private enum Result
		{
			/// <summary>
			/// It couldn't be done yet, so the step stays where it is
			/// </summary>
			Kept,

			/// <summary>
			/// There's nothing left to do, so the step is let go of
			/// </summary>
			LetGo,

			/// <summary>
			/// It was done, so the step moves to the other list
			/// </summary>
			Done
		}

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
			/// The piece's network object - the one standing, or the last one taken down
			/// </summary>
			public ZDOID Piece;

			/// <summary>
			/// The piece's name, as the player sees it, and where it stood
			/// </summary>
			public string Name;
			public Vector3 Position;

			/// <summary>
			/// Once the piece is taken down, its prefab and its network data as it was just before it went
			/// </summary>
			public int Prefab;
			public byte[] Data;

			/// <summary>
			/// Once the piece is taken down, the network objects of the items and loot sacks it dropped, and how many of
			/// each item it dropped, by prefab
			/// </summary>
			public List<ZDOID> Drops = new List<ZDOID>();
			public Dictionary<string, int> Dropped = new Dictionary<string, int>();

			/// <summary>
			/// Once the piece is taken down, the other pieces taken down with it, each noted the way it is, like the other
			/// half of a Dvergr Build Pieces curved wall
			/// </summary>
			public List<Step> Along = new List<Step>();

			/// <summary>
			/// For a zz_levelground run rather than a piece, what it changed, or null
			/// </summary>
			public GroundUndo Ground;

			/// <summary>
			/// Whether it's an action of PlanBuild's blueprint rune, undone and redone by PlanBuild's own undo queue (see
			/// PlanBuildUndo), with Name describing it
			/// </summary>
			public bool PlanBuild;
		}

		/// <summary>
		/// The steps to undo and those undone that can be redone, each oldest first, and the game session they were
		/// noted in
		/// </summary>
		private static readonly List<Step> history = new List<Step>();
		private static readonly List<Step> undone = new List<Step>();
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
		/// The step whose piece is being taken down right now, by the hammer or by undoing or redoing, which notes the
		/// other pieces taken down with it, or null
		/// </summary>
		private static Step goingStep;

		/// <summary>
		/// Gets the history of the world being played, letting go of one from another, along with what can be redone
		/// </summary>
		/// <returns>The history, oldest first</returns>
		private static List<Step> History()
		{
			if (historyNet != ZNet.instance)
			{
				history.Clear();
				undone.Clear();
				historyNet = ZNet.instance;
			}
			return(history);
		}

		/// <summary>
		/// Gets what can be redone in the world being played, letting go of what was undone in another
		/// </summary>
		/// <returns>The steps undone, oldest first, so the last undone is the last</returns>
		private static List<Step> Undone()
		{
			History();
			return(undone);
		}

		/// <summary>
		/// Adds a step the local player has just taken to the history, letting go of what can be redone
		/// </summary>
		/// <param name="step">The step</param>
		private static void Note(Step step)
		{
			UndoRules.Push(History(), step);
			undone.Clear();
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
			Note(new Step { Placed = true, Piece = view.GetZDO().m_uid, Name = PieceName(piece), Position = piece.transform.position });
		}

		/// <summary>
		/// Notes ground the local player has just leveled with zz_levelground
		/// </summary>
		/// <param name="ground">What the leveling changed</param>
		internal static void NoteGround(GroundUndo ground)
		{
			Note(new Step { Ground = ground, Name = "ground leveled", Position = ground.Center });
		}

		/// <summary>
		/// Notes an action the local player has just taken with PlanBuild's blueprint rune
		/// </summary>
		/// <param name="description">What it did, the way PlanBuild describes it</param>
		internal static void NotePlanBuild(string description)
		{
			Note(new Step { PlanBuild = true, Name = description });
		}

		/// <summary>
		/// Moves the last PlanBuild step of the history to what can be redone, once PlanBuild's bp.undo has undone it
		/// </summary>
		internal static void PlanBuildUndone()
		{
			List<Step> steps = History();
			int last = steps.FindLastIndex((Step step) => step.PlanBuild);
			if (last >= 0)
			{
				Step step = steps[last];
				steps.RemoveAt(last);
				UndoRules.Push(undone, step);
			}
		}

		/// <summary>
		/// Moves the last PlanBuild step undone back to the history, once PlanBuild's bp.redo has redone it, or notes it
		/// as a new step when it was let go of
		/// </summary>
		/// <param name="description">What it did, the way PlanBuild describes it</param>
		internal static void PlanBuildRedone(string description)
		{
			List<Step> steps = Undone();
			int last = steps.FindLastIndex((Step step) => step.PlanBuild);
			if (last < 0)
			{
				NotePlanBuild(description);
				return;
			}
			Step redone = steps[last];
			steps.RemoveAt(last);
			UndoRules.Push(history, redone);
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
			removing = new Step { Placed = false, Piece = zdo.m_uid, Name = PieceName(wear.GetComponent<Piece>()) };
			NoteData(removing, zdo);
			made = new List<ZNetView>();
			goingStep = removing;
		}

		/// <summary>
		/// Notes a piece taken down while another is being taken down - by another mod that takes pieces down together,
		/// like Dvergr Build Pieces' curved wall halves - taking it over first, so it goes on this client at once
		/// </summary>
		/// <param name="wear">The piece's wear</param>
		internal static void NoteAlong(WearNTear wear)
		{
			Step step = goingStep;
			ZNetView view = ((wear != null) ? wear.m_nview : null);
			if (step == null || view == null || !view.IsValid())
			{
				return;
			}
			ZDOID id = view.GetZDO().m_uid;
			if (id == step.Piece || step.Along.Exists((Step along) => along.Piece == id))
			{
				return;
			}
			view.ClaimOwnership();
			Step noted = new Step { Placed = false, Piece = id, Name = PieceName(wear.GetComponent<Piece>()) };
			NoteData(noted, view.GetZDO());
			step.Along.Add(noted);
		}

		/// <summary>
		/// Lets go of the pieces noted as taken down with a step's piece that are still standing
		/// </summary>
		/// <param name="step">The step</param>
		private static void KeepGoneAlong(Step step)
		{
			step.Along.RemoveAll((Step along) => ZNetScene.instance.FindInstance(along.Piece) != null);
		}

		/// <summary>
		/// Notes a piece's prefab, where it stands and its network data as it is now, just before it's taken down
		/// </summary>
		/// <param name="step">The step to note it in</param>
		/// <param name="zdo">The piece's network data</param>
		private static void NoteData(Step step, ZDO zdo)
		{
			ZPackage data = new ZPackage();
			zdo.Serialize(data);
			step.Position = zdo.GetPosition();
			step.Prefab = zdo.GetPrefab();
			step.Data = data.GetArray();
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
			goingStep = null;
			if (step == null || ZNetScene.instance == null || ZNetScene.instance.FindInstance(step.Piece) != null)
			{
				return;
			}
			KeepGoneAlong(step);
			NoteDrops(step, views);
			Note(step);
		}

		/// <summary>
		/// Notes the items and loot sacks a piece dropped as it went, from the network objects made while it went
		/// </summary>
		/// <param name="step">The step to note them in, letting go of what it noted before</param>
		/// <param name="views">The network objects made while the piece went</param>
		private static void NoteDrops(Step step, List<ZNetView> views)
		{
			step.Drops.Clear();
			step.Dropped.Clear();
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
		}

		/// <summary>
		/// Undoes the local player's last placement or removal, so it can be redone - for free, neither taking back nor
		/// dropping anything, in debug mode with no build cost, as building is free then
		/// </summary>
		/// <param name="player">The local player</param>
		/// <returns>What it did, or why it couldn't</returns>
		internal static string Undo(Player player)
		{
			List<Step> steps = History();
			if (steps.Count == 0)
			{
				return("Nothing to undo - place a piece, take one down with the hammer, level ground with zz_levelground or use PlanBuild's blueprint rune first");
			}
			string message = Move(player, steps, Undone(), true);
			return(message + " - " + steps.Count + " more to undo");
		}

		/// <summary>
		/// Redoes the placement or removal the local player last undid, so it can be undone again - for free, as Undo is
		/// </summary>
		/// <param name="player">The local player</param>
		/// <returns>What it did, or why it couldn't</returns>
		internal static string Redo(Player player)
		{
			List<Step> steps = Undone();
			if (steps.Count == 0)
			{
				return("Nothing to redo - undo a piece you placed or took down, ground you leveled or a PlanBuild blueprint rune action with zz_undo first");
			}
			string message = Move(player, steps, History(), false);
			return(message + " - " + steps.Count + " more to redo");
		}

		/// <summary>
		/// Undoes or redoes the last step of a list, moving it to the end of the other list once it's done, and letting
		/// go of it when there's nothing left to do
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="from">The list to take the step from, oldest first</param>
		/// <param name="to">The list to move it to once it's done, oldest first</param>
		/// <param name="undo">Whether it's being undone, rather than redone</param>
		/// <returns>What it did, or why it couldn't</returns>
		private static string Move(Player player, List<Step> from, List<Step> to, bool undo)
		{
			Step step = from[from.Count - 1];
			bool free = (Player.m_debugMode && player.NoCostCheat());
			Result result;
			string message;
			if (step.PlanBuild)
			{
				message = RunPlanBuild(step, undo, out result);
			}
			else if (step.Ground != null)
			{
				message = (undo ? UnlevelGround(step, out result) : LevelGroundAgain(player, step, out result));
			}
			else if (step.Placed == undo)
			{
				message = TakeDown(player, step, free, (undo ? "you placed" : "you built back"), out result);
			}
			else
			{
				message = BuildBack(player, step, free, (undo ? "you took down" : "you placed"), out result);
			}
			if (result != Result.Kept)
			{
				from.RemoveAt(from.Count - 1);
			}
			if (result == Result.Done)
			{
				UndoRules.Push(to, step);
			}
			return(message);
		}

		/// <summary>
		/// Has PlanBuild undo or redo a step of its blueprint rune, through its own undo queue, letting go of the step
		/// when the queue has nothing left to undo or redo
		/// </summary>
		/// <param name="step">The step</param>
		/// <param name="undo">Whether it's being undone, rather than redone</param>
		/// <param name="result">Set to what came of it</param>
		/// <returns>What it did, or why it couldn't</returns>
		private static string RunPlanBuild(Step step, bool undo, out Result result)
		{
			if (!PlanBuildUndo.Run(undo))
			{
				result = Result.LetGo;
				return("PlanBuild has nothing left to " + (undo ? "undo" : "redo") + " for the " + step.Name);
			}
			result = Result.Done;
			return((undo ? "Undid the " : "Redid the ") + step.Name);
		}

		/// <summary>
		/// Puts back the ground a zz_levelground step leveled, and what it took away, taking up its floors - once the
		/// ground is near enough to be loaded
		/// </summary>
		/// <param name="step">The step</param>
		/// <param name="result">Set to what came of it</param>
		/// <returns>What it did, or why it couldn't</returns>
		private static string UnlevelGround(Step step, out Result result)
		{
			string message = step.Ground.Restore(out bool tooFar);
			result = (tooFar ? Result.Kept : Result.Done);
			return(message);
		}

		/// <summary>
		/// Levels a zz_levelground step's area again, as it was first leveled, noting what it changes this time in
		/// the step so it can be undone again - once the ground there is near enough to be loaded
		/// </summary>
		/// <param name="player">The local player, who builds the floors</param>
		/// <param name="step">The step</param>
		/// <param name="result">Set to what came of it</param>
		/// <returns>What it did, or why it couldn't</returns>
		private static string LevelGroundAgain(Player player, Step step, out Result result)
		{
			GroundUndo ground = step.Ground;
			if (Heightmap.FindHeightmap(ground.Center) == null)
			{
				result = Result.Kept;
				return("The ground leveled at " + Coords.Of(ground.Center) + " is too far away to level again - come nearer");
			}
			result = Result.Done;
			string message = LevelGroundCommand.Level(player, ground.Center, ground.Reach, ground.Circle, ground.Floor, out GroundUndo again);
			step.Ground = again;
			return(message);
		}

		/// <summary>
		/// Takes a step's piece down the way the hammer does - dropping what it's built of, unless building is free -
		/// noting it and what it dropped in the step so it can be built back, or lets go of the step when the piece is
		/// already gone
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="step">The step, a placement being undone or a removal being redone</param>
		/// <param name="free">Whether building is free</param>
		/// <param name="what">What the player did with the piece, like "you placed"</param>
		/// <param name="result">Set to what came of it</param>
		/// <returns>What it did, or why it couldn't</returns>
		private static string TakeDown(Player player, Step step, bool free, string what, out Result result)
		{
			GameObject standing = ZNetScene.instance.FindInstance(step.Piece);
			if (standing == null)
			{
				if (ZDOMan.instance.GetZDO(step.Piece) != null)
				{
					result = Result.Kept;
					return("The " + step.Name + " " + what + " at " + Coords.Of(step.Position) + " is too far away to take down - come nearer");
				}
				result = Result.LetGo;
				return("The " + step.Name + " " + what + " at " + Coords.Of(step.Position) + " is already gone");
			}
			result = Result.Done;
			ZNetView view = standing.GetComponent<ZNetView>();
			view.ClaimOwnership();
			NoteData(step, view.GetZDO());
			Piece piece = standing.GetComponent<Piece>();
			WearNTear wear = standing.GetComponent<WearNTear>();
			List<Step> wentBefore = step.Along;
			step.Along = new List<Step>();
			List<ZNetView> views = new List<ZNetView>();
			made = views;
			goingStep = step;
			try
			{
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
					ZNetScene.instance.Destroy(standing);
				}
				// What went with the piece before goes with it again, even when the mod that took it down is gone
				foreach (Step along in wentBefore)
				{
					GameObject still = ZNetScene.instance.FindInstance(along.Piece);
					WearNTear alongWear = ((still != null) ? still.GetComponent<WearNTear>() : null);
					if (alongWear != null)
					{
						alongWear.Remove(free);
					}
				}
			}
			finally
			{
				made = null;
				goingStep = null;
			}
			KeepGoneAlong(step);
			NoteDrops(step, views);
			player.m_removeEffects.Create(step.Position, Quaternion.identity);
			return("Took down the " + step.Name + " " + what + (free ? "" : ", dropping what it's built of"));
		}

		/// <summary>
		/// Builds a step's piece back as it was before it was taken down, noting the new piece in the step so it can be
		/// taken down again - first taking back what taking it down dropped, from what it dropped still lying there,
		/// other stacks of the same items lying near it and the player's inventory, or, when building is free, only
		/// taking away what it dropped still lying there
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="step">The step, a removal being undone or a placement being redone</param>
		/// <param name="free">Whether building is free</param>
		/// <param name="what">What the player did with the piece, like "you took down"</param>
		/// <param name="result">Set to what came of it</param>
		/// <returns>What it did, or why it couldn't</returns>
		private static string BuildBack(Player player, Step step, bool free, string what, out Result result)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(step.Prefab);
			if (prefab == null)
			{
				result = Result.LetGo;
				return("The " + step.Name + " " + what + " can't be built back - the game no longer has it");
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
					result = Result.Kept;
					return("Can't build back the " + step.Name + " " + what + " without what taking it down dropped - missing " + Describe(missing));
				}
			}
			result = Result.Done;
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
			Rebuild(step);
			foreach (Step along in step.Along)
			{
				if (ZNetScene.instance.GetPrefab(along.Prefab) != null)
				{
					Rebuild(along);
				}
			}
			return("Built back the " + step.Name + " " + what + ((free || step.Dropped.Count == 0) ? "" : ", taking back " + Describe(step.Dropped)));
		}

		/// <summary>
		/// Makes a piece taken down again from its network data as it was just before it went, noting the new piece in its
		/// step
		/// </summary>
		/// <param name="step">The piece's step, or one of the pieces taken down with a step's piece</param>
		private static void Rebuild(Step step)
		{
			ZDO zdo = ZDOMan.instance.CreateNewZDO(step.Position, step.Prefab);
			zdo.Deserialize(new ZPackage(step.Data));
			// A client sends the server only the objects whose data has changed since it last did
			zdo.IncreaseDataRevision();
			step.Piece = zdo.m_uid;
			GameObject built = ZNetScene.instance.CreateObject(zdo);
			Piece piece = ((built != null) ? built.GetComponent<Piece>() : null);
			if (piece != null)
			{
				piece.m_placeEffect.Create(built.transform.position, built.transform.rotation, built.transform);
			}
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
