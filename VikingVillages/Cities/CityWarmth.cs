using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Whether a city can keep its vikings warm in freezing weather (see CITIES.md's Keeping Warm) - it can while its
	/// chests hold a cape or mead that protects from freezing, like a wolf cape or frost resistance mead. Until it can,
	/// the Brewer brews frost resistance mead in a tavern's fermenter, so the Brewery's rotation goes on. Inside a
	/// city's walls, weather that's only cold or freezing at night doesn't get to anyone, player or viking (see
	/// KeepsOutFreezing and KeepsOutCold)
	/// </summary>
	internal static class CityWarmth
	{
		/// <summary>
		/// Checks whether the weather freezes at a spot - freezing weather (see EnvMan.IsFreezing), unless the walls keep
		/// it out there (see KeepsOutFreezing)
		/// </summary>
		/// <param name="point">The spot</param>
		/// <returns>True when it does</returns>
		internal static bool FreezingAt(Vector3 point)
		{
			return(EnvMan.IsFreezing() && !KeepsOutFreezing(point));
		}

		/// <summary>
		/// Checks whether the weather is cold at a spot - cold weather (see EnvMan.IsCold), unless the walls keep it out
		/// there (see KeepsOutCold)
		/// </summary>
		/// <param name="point">The spot</param>
		/// <returns>True when it is</returns>
		internal static bool ColdAt(Vector3 point)
		{
			return(EnvMan.IsCold() && !KeepsOutCold(point));
		}

		/// <summary>
		/// Checks whether a spot is kept from freezing - inside a loaded city's walls, while the weather isn't the kind
		/// that's freezing all day, like the Mountains' and the Deep North's
		/// </summary>
		/// <param name="point">The spot</param>
		/// <returns>True when it is</returns>
		internal static bool KeepsOutFreezing(Vector3 point)
		{
			EnvSetup weather = Weather();
			return(weather != null && !weather.m_isFreezing && CityBounds.CityAround(point) != null);
		}

		/// <summary>
		/// Checks whether a spot is kept from the cold - inside a loaded city's walls, while the weather isn't the kind
		/// that's cold all day
		/// </summary>
		/// <param name="point">The spot</param>
		/// <returns>True when it is</returns>
		internal static bool KeepsOutCold(Vector3 point)
		{
			EnvSetup weather = Weather();
			return(weather != null && !weather.m_isCold && CityBounds.CityAround(point) != null);
		}

		/// <summary>
		/// Gets the weather where the local player is, the only weather the game works out
		/// </summary>
		/// <returns>The weather, or null without one</returns>
		private static EnvSetup Weather()
		{
			return((EnvMan.instance != null) ? EnvMan.instance.GetCurrentEnvironment() : null);
		}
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
