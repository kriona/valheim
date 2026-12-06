using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// The butcher knife a village from the Mountains on keeps in its chests for its vikings to slaughter its
	/// livestock with - taken out for each slaughter and put back after, repaired at the forge first when it's worn,
	/// and crafted again as the village's goal when it's lost (see LookAtGoal) - and the critical hit a viking's blow
	/// on its own village's livestock always lands as
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The game's butcher knife, which only hurts tamed creatures
		/// </summary>
		internal const string ButcherKnifePrefab = "KnifeButcher";

		/// <summary>
		/// Checks whether a village of a biome keeps a butcher knife - from the Mountains on
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>True when it does</returns>
		internal static bool KeepsButcherKnife(int biome)
		{
			return(biome >= ResourceBook.Mountain);
		}

		/// <summary>
		/// Checks whether a village is short of the butcher knife it keeps
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <param name="held">How many butcher knives it has, in its chests, on its vikings and lying in the village</param>
		/// <returns>True when it keeps one and has none</returns>
		internal static bool WantsButcherKnife(int biome, int held)
		{
			return(KeepsButcherKnife(biome) && held <= 0);
		}

		/// <summary>
		/// Checks whether an item is a butcher knife
		/// </summary>
		/// <param name="item">The item, or null</param>
		/// <returns>True when it is</returns>
		private static bool IsButcherKnife(ItemDrop.ItemData item)
		{
			return(item != null && item.m_dropPrefab != null && item.m_dropPrefab.name == ButcherKnifePrefab);
		}

		/// <summary>
		/// Checks whether the viking is slaughtering a creature - one of the village's livestock it's after
		/// </summary>
		/// <param name="creature">The creature, or null</param>
		/// <returns>True when it is</returns>
		public bool Slaughtering(Character creature)
		{
			return(creature != null && job is HuntJob hunt && hunt.Slaughters() && hunt.IsPreyOf(creature));
		}

		/// <summary>
		/// Checks whether the viking is after a creature it fights - any it targets but the livestock it's slaughtering
		/// </summary>
		/// <returns>True when it is</returns>
		private bool AfterFoe()
		{
			return(ai.m_targetCreature != null && !Slaughtering(ai.m_targetCreature));
		}

		/// <summary>
		/// Finds the butcher knife the viking holds as its own - not carried for a chest or held for show
		/// </summary>
		/// <param name="working">True to leave out one with no durability left</param>
		/// <returns>The knife, or null when it has none</returns>
		public ItemDrop.ItemData OwnButcherKnife(bool working)
		{
			return(humanoid.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => IsButcherKnife(item) && !VikingItems.IsCarried(item) && !VikingItems.IsProp(item) && (!working || !item.m_shared.m_useDurability || item.m_durability > 0f)));
		}

		/// <summary>
		/// Finds the butcher knife the viking is carrying back to a chest (see PutButcherKnifeAway)
		/// </summary>
		/// <returns>The knife, or null when it carries none</returns>
		private ItemDrop.ItemData CarriedButcherKnife()
		{
			return(humanoid.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => IsButcherKnife(item) && IsCarriedFor(item, CarryLoot)));
		}

		/// <summary>
		/// Gets the village's butcher knife for the viking to slaughter with - one it carries for a chest becomes its
		/// own again, and otherwise it takes one from the nearest chest holding one
		/// </summary>
		/// <returns>Its run to the chest, or null when it has one already or no chest holds one</returns>
		private ItemRun ButcherKnifeRun()
		{
			if (OwnButcherKnife(false) != null)
			{
				return(null);
			}
			ItemDrop.ItemData carried = CarriedButcherKnife();
			if (carried != null)
			{
				carried.m_customData.Remove(VikingItems.CarryKey);
				humanoid.GetInventory().Changed();
				return(null);
			}
			Container chest = ChestWithCraft(ButcherKnifePrefab);
			// The chest's knife is all it's after, so with none left there it slaughters with its own knife rather than
			// crafting one
			return((chest != null) ? new ItemRun(this, chest, IsButcherKnife, null, null) : null);
		}

		/// <summary>
		/// Puts the butcher knife the viking holds back in a chest - unless it has worn down to GearWornShare and the
		/// village's forge can repair it, when the viking keeps it for its next repair at the forge (see FindGearWork),
		/// which puts it away after
		/// </summary>
		private void PutButcherKnifeAway()
		{
			ItemDrop.ItemData knife = OwnButcherKnife(false);
			if (knife == null)
			{
				return;
			}
			float max = knife.GetMaxDurability();
			bool worn = (knife.m_shared.m_useDurability && max > 0f && knife.m_durability < max * GearWornShare);
			CraftingStation forge = (worn ? FindStation(ForgeHash) : null);
			if (forge != null && CanRepairAt(knife, forge))
			{
				return;
			}
			PutToolAway(ButcherKnifePrefab);
		}

		/// <summary>
		/// Checks whether a hit on a creature is a PC or NPC viking's blow on its own village's livestock - one of the
		/// livestock in or near the village the viking belongs to - which always lands as a critical hit (see
		/// CriticalHitPatch)
		/// </summary>
		/// <param name="animal">The creature hit</param>
		/// <param name="hit">The hit, or null</param>
		/// <returns>True when it is</returns>
		internal static bool IsOwnLivestockHit(Character animal, HitData hit)
		{
			if (animal == null || hit == null || !FarmSpawns.IsLivestock(animal))
			{
				return(false);
			}
			Character attacker = hit.GetAttacker();
			if (attacker == null || !VikingCore.IsPlayerLikeViking(attacker) || attacker.m_nview == null || !attacker.m_nview.IsValid())
			{
				return(false);
			}
			Village home = Village.Of(attacker.m_nview.GetZDO());
			return(home != null && Village.Find(animal.transform.position) == home);
		}
	}
}
