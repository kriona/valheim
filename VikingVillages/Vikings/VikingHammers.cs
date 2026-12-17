using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// The hammer a PC or NPC viking builds, repairs and takes down with - which it starts with by its biome, a level
	/// better from the Black Forest and another from the Swamp on - and which a viking without one gets for itself (see
	/// VillageLife.FindHammerWork)
	/// </summary>
	internal static class VikingHammers
	{
		/// <summary>
		/// The hammer's prefab name
		/// </summary>
		public const string Prefab = "Hammer";

		/// <summary>
		/// The chance a Meadows viking starts with a hammer, when it isn't the one its village has to have (see NeedsKey)
		/// </summary>
		internal const float MeadowsChance = 0.5f;

		/// <summary>
		/// On a PC or NPC viking whose gear isn't rolled yet, that it's to start with a hammer, since no viking of its
		/// village has one - like the first viking of a village - taken off once its gear is rolled (see Give)
		/// </summary>
		public static readonly int NeedsKey = "kriona.VikingVillages.vikingNeedsHammer".GetStableHashCode();

		/// <summary>
		/// Works out the level of the hammer a viking starts with - a Meadows viking's 1 when its village needs one or
		/// half the time otherwise, a Black Forest viking's always 2, and from the Swamp on always 3
		/// </summary>
		/// <param name="biome">The index of its biome (see VikingGear.Biomes)</param>
		/// <param name="needs">Whether its village has no viking with a hammer (see NeedsKey)</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The level, or 0 when it starts with none</returns>
		internal static int StartQuality(int biome, bool needs, float roll)
		{
			if (biome >= ResourceBook.Swamp)
			{
				return(3);
			}
			if (biome >= ResourceBook.BlackForest)
			{
				return(2);
			}
			return((needs || roll < MeadowsChance) ? 1 : 0);
		}

		/// <summary>
		/// Gives a viking being rolled up the hammer it starts with, by its biome (see StartQuality) - at the most level
		/// the game's hammer can be - and takes off the mark that its village needed one
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="gear">Its inventory, not saved yet</param>
		/// <param name="biome">The index of its biome</param>
		/// <param name="roll">A random number from 0 to 1</param>
		public static void Give(ZDO zdo, Inventory gear, int biome, float roll)
		{
			bool needs = zdo.GetBool(NeedsKey);
			int quality = StartQuality(biome, needs, roll);
			ItemDrop.ItemData hammer = ((quality > 0) ? VikingGear.MakeItem(Prefab, quality, 1) : null);
			if (hammer != null)
			{
				gear.AddItem(hammer);
			}
			// Set to false rather than removed, since a removal isn't sent to the other clients
			if (needs)
			{
				zdo.Set(NeedsKey, false);
			}
		}

		/// <summary>
		/// Checks whether a PC or NPC viking has a hammer of its own, from its ZDO - one whose gear holds one, or one
		/// marked to start with one
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>True when it has</returns>
		public static bool Has(ZDO zdo)
		{
			if (zdo.GetBool(NeedsKey))
			{
				return(true);
			}
			VikingData saved = VikingData.FromBytes(zdo.GetByteArray(VikingCore.DataKey));
			byte[] bytes = zdo.GetByteArray(VikingCore.InventoryKey);
			if (saved == null || bytes == null)
			{
				return(false);
			}
			Inventory inventory = new Inventory(VikingCore.ZombiePrefabName, null, saved.Width, saved.Height);
			inventory.Load(new ZPackage(bytes));
			return(inventory.GetAllItems().Exists((ItemDrop.ItemData item) => IsHammer(item) && !VikingItems.IsCarried(item) && !VikingItems.IsProp(item)));
		}

		/// <summary>
		/// Checks whether an item is a hammer
		/// </summary>
		/// <param name="item">The item, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsHammer(ItemDrop.ItemData item)
		{
			return(item != null && item.m_dropPrefab != null && PrefabNames.Of(item.m_dropPrefab) == Prefab);
		}
	}
}
