using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// Whether a city can keep its vikings warm in freezing weather (see CITIES.md's Keeping Warm) - it can while its
	/// chests hold a cape or mead that protects from freezing, like a wolf cape or frost resistance mead. Until it can,
	/// the Brewer brews frost resistance mead in a tavern's fermenter, so the Brewery's rotation goes on
	/// </summary>
	internal static class CityWarmth
	{
		/// <summary>
		/// The frost resistance mead base the Brewer makes, and the mead it ferments into
		/// </summary>
		internal const string FrostBase = "MeadBaseFrostResist";
		internal const string FrostMead = "MeadFrostResist";

		/// <summary>
		/// Checks whether a quest goes to a freezing biome - the Mountains or the Deep North - so a city's Vikings going
		/// on it swap their linen capes for wolf capes at the Weaver Shop
		/// </summary>
		/// <param name="questBiome">The quest's biome, by VikingGear's order</param>
		/// <returns>True when it does</returns>
		internal static bool FreezingQuest(int questBiome)
		{
			return(questBiome == ResourceBook.Mountain || questBiome == ResourceBook.DeepNorth);
		}

		/// <summary>
		/// Checks whether a frost damage modifier keeps the cold off, the way the game works it out for a player (see
		/// Player.UpdateEnvStatusEffects) - slightly resistant, resistant or very resistant
		/// </summary>
		/// <param name="modifier">The modifier</param>
		/// <returns>True when it does</returns>
		internal static bool Protects(HitData.DamageModifier modifier)
		{
			return(modifier == HitData.DamageModifier.SlightlyResistant || modifier == HitData.DamageModifier.Resistant || modifier == HitData.DamageModifier.VeryResistant);
		}

		/// <summary>
		/// Checks whether a list of damage modifiers - a piece of gear's, or a mead's effect's - keeps the cold off
		/// </summary>
		/// <param name="mods">The modifiers, or null</param>
		/// <returns>True when one for frost does</returns>
		internal static bool Protects(List<HitData.DamageModPair> mods)
		{
			return(mods != null && mods.Exists((HitData.DamageModPair pair) => pair.m_type == HitData.DamageType.Frost && Protects(pair.m_modifier)));
		}

		/// <summary>
		/// Checks whether an item protects from freezing - a cape or other gear by its own modifiers, a mead by those of
		/// the effect it gives
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it does</returns>
		internal static bool Protects(ItemDrop.ItemData item)
		{
			if (item == null || item.m_shared == null)
			{
				return(false);
			}
			SE_Stats effect = item.m_shared.m_consumeStatusEffect as SE_Stats;
			return(Protects(item.m_shared.m_damageModifiers) || (effect != null && Protects(effect.m_mods)));
		}
	}
}
