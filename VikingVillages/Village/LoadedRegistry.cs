using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The objects of one kind that have woken in the world, noted as each wakes (see LoadedRegistryPatches), so the
	/// vikings look through these rather than through everything loaded. Only those with their ZNetView on the same game
	/// object are noted - or on it or one it's part of, for a kind that sits on a part of its object, like a chair's
	/// seat - and those whose ZNetView is gone or no longer valid - destroyed, or the ghost of a piece being placed - are
	/// dropped as the list is read
	/// </summary>
	/// <typeparam name="T">The kind of object</typeparam>
	internal sealed class LoadedRegistry<T> where T : Component
	{
		/// <summary>
		/// The objects noted, and each one's ZNetView at the same index
		/// </summary>
		private readonly List<T> items = new List<T>();
		private readonly List<ZNetView> views = new List<ZNetView>();

		/// <summary>
		/// Whether an object's ZNetView is looked for on the game objects it's part of too, not only on its own
		/// </summary>
		private readonly bool viewAbove;

		/// <summary>
		/// Makes a registry of objects with their ZNetView on their own game object
		/// </summary>
		public LoadedRegistry() : this(false)
		{
		}

		/// <summary>
		/// Makes a registry of objects, saying where their ZNetView is looked for
		/// </summary>
		/// <param name="viewAbove">True to look for it on the game objects each is part of too, for a kind that sits on
		/// a part of its object</param>
		public LoadedRegistry(bool viewAbove)
		{
			this.viewAbove = viewAbove;
		}

		/// <summary>
		/// How many objects are noted before those gone are dropped as the next wakes, on top of twice what's left after
		/// the last time - so the list doesn't grow while nothing reads it, as while the mod is off
		/// </summary>
		private const int PruneMin = 256;
		private int nextPrune = PruneMin;

		/// <summary>
		/// Notes an object that woke, when it has a ZNetView where the registry looks for one, dropping those gone once
		/// there are nextPrune
		/// </summary>
		/// <param name="item">The object</param>
		public void Add(T item)
		{
			ZNetView view = ((item == null) ? null : (viewAbove ? item.GetComponentInParent<ZNetView>() : item.GetComponent<ZNetView>()));
			if (view == null)
			{
				return;
			}
			if (items.Count >= nextPrune)
			{
				Loaded();
				nextPrune = items.Count * 2 + PruneMin;
			}
			items.Add(item);
			views.Add(view);
		}

		/// <summary>
		/// Notes every object of the kind loaded that isn't noted yet, for when the mod is turned on, so none that woke
		/// before the objects were tracked is left out
		/// </summary>
		public void AddLoaded()
		{
			AddLoaded(Object.FindObjectsByType<T>(FindObjectsSortMode.None));
		}

		/// <summary>
		/// Notes each of some objects loaded that isn't noted yet, for a kind whose objects that load are found another
		/// way than looking for every one of the kind (see LoadedObjects.ChairOf)
		/// </summary>
		/// <param name="found">The objects loaded</param>
		public void AddLoaded(IEnumerable<T> found)
		{
			HashSet<T> known = new HashSet<T>(items);
			foreach (T item in found)
			{
				if (!known.Contains(item))
				{
					Add(item);
				}
			}
		}

		/// <summary>
		/// Gets the objects still loaded, dropping those whose ZNetView is gone or no longer valid. Nothing of the kind
		/// may be made while going through it, since that adds to it
		/// </summary>
		/// <returns>The objects, the registry's own list - not to be changed</returns>
		public List<T> Loaded()
		{
			int kept = 0;
			for (int i = 0; i < items.Count; i++)
			{
				T item = items[i];
				ZNetView view = views[i];
				if (item == null || view == null || !view.IsValid())
				{
					continue;
				}
				// Setting an entry, even to itself, ends any loop going through the list, so with none to drop it's left
				// alone - a loop over the objects can then call what lists them again
				if (kept != i)
				{
					items[kept] = item;
					views[kept] = view;
				}
				kept++;
			}
			if (kept < items.Count)
			{
				items.RemoveRange(kept, items.Count - kept);
				views.RemoveRange(kept, views.Count - kept);
			}
			return(items);
		}

		/// <summary>
		/// Gets the ZNetView of each object Loaded last gave, at the same index - read right after Loaded, before anything
		/// of the kind is made
		/// </summary>
		/// <returns>The ZNetViews, the registry's own list - not to be changed</returns>
		public List<ZNetView> Views()
		{
			return(views);
		}
	}

	/// <summary>
	/// The registries of the kinds of object the vikings look through often (see LoadedRegistry)
	/// </summary>
	internal static class LoadedObjects
	{
		/// <summary>
		/// The cooking stations, ovens among them
		/// </summary>
		public static readonly LoadedRegistry<CookingStation> CookingStations = new LoadedRegistry<CookingStation>();

		/// <summary>
		/// The chests
		/// </summary>
		public static readonly LoadedRegistry<Container> Chests = new LoadedRegistry<Container>();

		/// <summary>
		/// The beehives
		/// </summary>
		public static readonly LoadedRegistry<Beehive> Hives = new LoadedRegistry<Beehive>();

		/// <summary>
		/// The pickables - berry bushes, mushrooms, stones and the rest
		/// </summary>
		public static readonly LoadedRegistry<Pickable> Pickables = new LoadedRegistry<Pickable>();

		/// <summary>
		/// The fires and lights - hearths, bonfires, torches and the rest
		/// </summary>
		public static readonly LoadedRegistry<Fireplace> Fires = new LoadedRegistry<Fireplace>();

		/// <summary>
		/// The smelters, kilns and the rest that turn one item into another over time
		/// </summary>
		public static readonly LoadedRegistry<Smelter> Smelters = new LoadedRegistry<Smelter>();

		/// <summary>
		/// The fermenters
		/// </summary>
		public static readonly LoadedRegistry<Fermenter> Fermenters = new LoadedRegistry<Fermenter>();

		/// <summary>
		/// The seats of the pieces to sit on - sitting logs, benches, chairs and the rest - the first of each piece's, as
		/// the game finds a piece's seat, which can be on a part of it
		/// </summary>
		public static readonly LoadedRegistry<Chair> Chairs = new LoadedRegistry<Chair>(true);

		/// <summary>
		/// The item stands, which seated vikings look through for a tankard within reach (see TankardStands)
		/// </summary>
		public static readonly LoadedRegistry<ItemStand> ItemStands = new LoadedRegistry<ItemStand>();

		/// <summary>
		/// The feasts set out on tables, a city's and players' alike (see CityFeasts.SetOut)
		/// </summary>
		public static readonly LoadedRegistry<Feast> Feasts = new LoadedRegistry<Feast>();

		/// <summary>
		/// The spawner buildings, like greydwarf nests and body piles, whatever they spawn (see HostileSpawners)
		/// </summary>
		public static readonly LoadedRegistry<SpawnArea> Spawners = new LoadedRegistry<SpawnArea>();

		/// <summary>
		/// Notes every object of each kind loaded that isn't noted yet, for when the mod is turned on
		/// </summary>
		public static void AddLoaded()
		{
			CookingStations.AddLoaded();
			Chests.AddLoaded();
			Hives.AddLoaded();
			Pickables.AddLoaded();
			Fires.AddLoaded();
			Smelters.AddLoaded();
			Fermenters.AddLoaded();
			ItemStands.AddLoaded();
			Feasts.AddLoaded();
			Spawners.AddLoaded();
			List<Chair> seats = new List<Chair>();
			foreach (Piece piece in Object.FindObjectsByType<Piece>(FindObjectsSortMode.None))
			{
				Chair seat = ChairOf(piece);
				if (seat != null)
				{
					seats.Add(seat);
				}
			}
			Chairs.AddLoaded(seats);
		}

		/// <summary>
		/// Finds a piece's seat - the first on it or its parts
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <returns>The seat, or null when it has none</returns>
		public static Chair ChairOf(Piece piece)
		{
			return((piece != null) ? piece.GetComponentInChildren<Chair>() : null);
		}
	}
}
