using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The objects of one kind that have woken in the world, noted as each wakes (see LoadedRegistryPatches), so the
	/// vikings look through these rather than through everything loaded. Only those with their ZNetView on the same game
	/// object are noted, and those whose ZNetView is gone or no longer valid - destroyed, or the ghost of a piece being
	/// placed - are dropped as the list is read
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
		/// How many objects are noted before those gone are dropped as the next wakes, on top of twice what's left after
		/// the last time - so the list doesn't grow while nothing reads it, as while the mod is off
		/// </summary>
		private const int PruneMin = 256;
		private int nextPrune = PruneMin;

		/// <summary>
		/// Notes an object that woke, when its game object has a ZNetView, dropping those gone once there are nextPrune
		/// </summary>
		/// <param name="item">The object</param>
		public void Add(T item)
		{
			ZNetView view = ((item != null) ? item.GetComponent<ZNetView>() : null);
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
			HashSet<T> known = new HashSet<T>(items);
			foreach (T item in Object.FindObjectsByType<T>(FindObjectsSortMode.None))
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
				items[kept] = item;
				views[kept] = view;
				kept++;
			}
			if (kept < items.Count)
			{
				items.RemoveRange(kept, items.Count - kept);
				views.RemoveRange(kept, views.Count - kept);
			}
			return(items);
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
		}
	}
}
