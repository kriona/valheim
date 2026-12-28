using UnityEngine;
using VikingVillages;

namespace Kriona.Vikings
{
	/// <summary>
	/// The biome a viking's gear is good enough for as it is now, which its quests go by (see GearBiomes)
	/// </summary>
	internal partial class VikingCore
	{
		/// <summary>
		/// Finds the biome the viking is geared for, by the chest and leg armor it wears and the best weapon it carries
		/// and can fight with - BiomeIndex at the least, the biome it came with gear of
		/// </summary>
		/// <returns>The index into VikingGear's tables</returns>
		public int GearBiome()
		{
			int weapon = 0;
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (item.m_dropPrefab != null && CanUse(item, false))
				{
					weapon = Mathf.Max(weapon, PieceBiome(item, GearPart.Weapon));
				}
			}
			return(GearBiomes.Of(BiomeIndex(), PieceBiome(humanoid.m_chestItem, GearPart.Chest), PieceBiome(humanoid.m_legItem, GearPart.Legs), weapon));
		}

		/// <summary>
		/// Gets the biome a piece of gear is from (see GearBiomes.PieceBiome)
		/// </summary>
		/// <param name="item">The piece, or null</param>
		/// <param name="part">Which part of the gear it is</param>
		/// <returns>The biome, by VikingGear's order, 0 with no piece</returns>
		private static int PieceBiome(ItemDrop.ItemData item, GearPart part)
		{
			if (item == null || item.m_dropPrefab == null)
			{
				return(0);
			}
			float value = ((part == GearPart.Weapon) ? item.GetDamage().GetTotalBlockableDamage() : item.GetArmor());
			return(GearBiomes.PieceBiome(item.m_dropPrefab.name, part, value, (string name) => NewValue(name, part)));
		}

		/// <summary>
		/// Gets the armor or damage a new piece of gear has
		/// </summary>
		/// <param name="name">The piece's prefab name</param>
		/// <param name="part">Which part of the gear it is</param>
		/// <returns>Its armor or damage, leaving out chopping and mining, or null when the game has no such item</returns>
		private static float? NewValue(string name, GearPart part)
		{
			GameObject prefab = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(name) : null);
			ItemDrop drop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
			if (drop == null)
			{
				return(null);
			}
			ItemDrop.ItemData.SharedData shared = drop.m_itemData.m_shared;
			return((part == GearPart.Weapon) ? shared.m_damages.GetTotalBlockableDamage() : shared.m_armor);
		}
	}
}
