using HarmonyLib;
using Kriona.Shared;

namespace VikingVillages
{
	/// <summary>
	/// Notes each cooking station as it wakes (see LoadedObjects) - also while the mod is turned off, since it only
	/// notes what loads
	/// </summary>
	[HarmonyPatch(typeof(CookingStation), nameof(CookingStation.Awake))]
	[KeepPatched]
	public static class CookingStationLoadPatch
	{
		/// <summary>
		/// Notes the cooking station that woke
		/// </summary>
		/// <param name="__instance">The cooking station</param>
		private static void Postfix(CookingStation __instance)
		{
			LoadedObjects.CookingStations.Add(__instance);
		}
	}

	/// <summary>
	/// Notes each chest as it wakes (see LoadedObjects) - also while the mod is turned off, since it only notes what
	/// loads
	/// </summary>
	[HarmonyPatch(typeof(Container), nameof(Container.Awake))]
	[KeepPatched]
	public static class ContainerLoadPatch
	{
		/// <summary>
		/// Notes the chest that woke
		/// </summary>
		/// <param name="__instance">The chest</param>
		private static void Postfix(Container __instance)
		{
			LoadedObjects.Chests.Add(__instance);
		}
	}

	/// <summary>
	/// Notes each beehive as it wakes (see LoadedObjects) - also while the mod is turned off, since it only notes what
	/// loads
	/// </summary>
	[HarmonyPatch(typeof(Beehive), nameof(Beehive.Awake))]
	[KeepPatched]
	public static class BeehiveLoadPatch
	{
		/// <summary>
		/// Notes the beehive that woke
		/// </summary>
		/// <param name="__instance">The beehive</param>
		private static void Postfix(Beehive __instance)
		{
			LoadedObjects.Hives.Add(__instance);
		}
	}

	/// <summary>
	/// Notes each fermenter as it wakes (see LoadedObjects) - also while the mod is turned off, since it only notes what
	/// loads
	/// </summary>
	[HarmonyPatch(typeof(Fermenter), nameof(Fermenter.Awake))]
	[KeepPatched]
	public static class FermenterLoadPatch
	{
		/// <summary>
		/// Notes the fermenter that woke
		/// </summary>
		/// <param name="__instance">The fermenter</param>
		private static void Postfix(Fermenter __instance)
		{
			LoadedObjects.Fermenters.Add(__instance);
		}
	}

	/// <summary>
	/// Notes each pickable as it wakes (see LoadedObjects) - also while the mod is turned off, since it only notes what
	/// loads
	/// </summary>
	[HarmonyPatch(typeof(Pickable), nameof(Pickable.Awake))]
	[KeepPatched]
	public static class PickableLoadPatch
	{
		/// <summary>
		/// Notes the pickable that woke
		/// </summary>
		/// <param name="__instance">The pickable</param>
		private static void Postfix(Pickable __instance)
		{
			LoadedObjects.Pickables.Add(__instance);
		}
	}

	/// <summary>
	/// Notes each fire and light as it wakes (see LoadedObjects) - also while the mod is turned off, since it only notes
	/// what loads
	/// </summary>
	[HarmonyPatch(typeof(Fireplace), nameof(Fireplace.Awake))]
	[KeepPatched]
	public static class FireplaceLoadPatch
	{
		/// <summary>
		/// Notes the fire that woke
		/// </summary>
		/// <param name="__instance">The fire</param>
		private static void Postfix(Fireplace __instance)
		{
			LoadedObjects.Fires.Add(__instance);
		}
	}

	/// <summary>
	/// Notes each smelter as it wakes (see LoadedObjects) - also while the mod is turned off, since it only notes what
	/// loads
	/// </summary>
	[HarmonyPatch(typeof(Smelter), nameof(Smelter.Awake))]
	[KeepPatched]
	public static class SmelterLoadPatch
	{
		/// <summary>
		/// Notes the smelter that woke
		/// </summary>
		/// <param name="__instance">The smelter</param>
		private static void Postfix(Smelter __instance)
		{
			LoadedObjects.Smelters.Add(__instance);
		}
	}

	/// <summary>
	/// Notes each item stand as it wakes (see LoadedObjects) - also while the mod is turned off, since it only notes
	/// what loads
	/// </summary>
	[HarmonyPatch(typeof(ItemStand), nameof(ItemStand.Awake))]
	[KeepPatched]
	public static class ItemStandLoadPatch
	{
		/// <summary>
		/// Notes the item stand that woke
		/// </summary>
		/// <param name="__instance">The item stand</param>
		private static void Postfix(ItemStand __instance)
		{
			LoadedObjects.ItemStands.Add(__instance);
		}
	}

	/// <summary>
	/// Notes each feast set out on a table as it starts, since it has no Awake (see LoadedObjects) - also while the mod
	/// is turned off, since it only notes what loads
	/// </summary>
	[HarmonyPatch(typeof(Feast), nameof(Feast.Start))]
	[KeepPatched]
	public static class FeastLoadPatch
	{
		/// <summary>
		/// Notes the feast that started
		/// </summary>
		/// <param name="__instance">The feast</param>
		private static void Postfix(Feast __instance)
		{
			LoadedObjects.Feasts.Add(__instance);
		}
	}

	/// <summary>
	/// Notes each spawner building as it wakes (see LoadedObjects) - also while the mod is turned off, since it only
	/// notes what loads
	/// </summary>
	[HarmonyPatch(typeof(SpawnArea), nameof(SpawnArea.Awake))]
	[KeepPatched]
	public static class SpawnAreaLoadPatch
	{
		/// <summary>
		/// Notes the spawner that woke
		/// </summary>
		/// <param name="__instance">The spawner</param>
		private static void Postfix(SpawnArea __instance)
		{
			LoadedObjects.Spawners.Add(__instance);
		}
	}

	/// <summary>
	/// Notes the seat of each piece to sit on as it wakes (see LoadedObjects.Chairs) - also while the mod is turned off,
	/// since it only notes what loads
	/// </summary>
	[HarmonyPatch(typeof(Piece), nameof(Piece.Awake))]
	[KeepPatched]
	public static class PieceChairLoadPatch
	{
		/// <summary>
		/// Notes the seat of the piece that woke, when it has one
		/// </summary>
		/// <param name="__instance">The piece</param>
		private static void Postfix(Piece __instance)
		{
			Chair seat = LoadedObjects.ChairOf(__instance);
			if (seat != null)
			{
				LoadedObjects.Chairs.Add(seat);
			}
		}
	}

	/// <summary>
	/// Notes the seat of a piece that's made one as it's placed, after it woke, as Dvergr Build Pieces makes its chairs
	/// and stools (see LoadedObjects.Chairs) - also while the mod is turned off, since it only notes what loads
	/// </summary>
	[HarmonyPatch(typeof(Piece), nameof(Piece.SetCreator))]
	[KeepPatched]
	public static class PieceChairPlacedPatch
	{
		/// <summary>
		/// Notes the seat of the piece just placed, when it has one that isn't noted yet, once other mods are done with
		/// the piece
		/// </summary>
		/// <param name="__instance">The piece</param>
		[HarmonyPriority(Priority.Last)]
		private static void Postfix(Piece __instance)
		{
			Chair seat = LoadedObjects.ChairOf(__instance);
			if (seat != null)
			{
				LoadedObjects.Chairs.AddLoaded(new[] { seat });
			}
		}
	}
}
