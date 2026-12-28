using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// The parts of a viking's gear that say which biome it's geared for
	/// </summary>
	internal enum GearPart
	{
		Weapon,
		Chest,
		Legs
	}

	/// <summary>
	/// Works out which biome a viking's gear is good enough for, by VikingGear's order - which sets how much harm a quest
	/// that kills nothing does it, and which quests harder than its village's biome it can go on
	/// </summary>
	internal static class GearBiomes
	{
		/// <summary>
		/// Gets the biome a viking is geared for - its weakest part's, but never easier than the one it came with gear of
		/// </summary>
		/// <param name="rolled">The biome it came with gear of</param>
		/// <param name="chest">Its chest armor's biome</param>
		/// <param name="legs">Its leg armor's biome</param>
		/// <param name="weapon">Its best weapon's biome</param>
		/// <returns>The biome, by VikingGear's order</returns>
		internal static int Of(int rolled, int chest, int legs, int weapon)
		{
			return(System.Math.Max(rolled, System.Math.Min(weapon, System.Math.Min(chest, legs))));
		}

		/// <summary>
		/// Gets the biome a piece of gear is from - the easiest whose vikings start with it, or for a piece none of them
		/// starts with, like another mod's, the hardest it's a match for: armor as good as the weakest worn there, or a
		/// weapon as good as those carried there are on average
		/// </summary>
		/// <param name="name">The piece's prefab name</param>
		/// <param name="part">Which part of the gear it is</param>
		/// <param name="value">Its armor or damage</param>
		/// <param name="valueOf">Gets the armor or damage of a piece by its prefab name, or null when the game has none</param>
		/// <returns>The biome, by VikingGear's order</returns>
		internal static int PieceBiome(string name, GearPart part, float value, System.Func<string, float?> valueOf)
		{
			for (int i = 0; i < VikingGear.Biomes.Length; i++)
			{
				if (Usual(VikingGear.Biomes[i], part).Contains(name) || Mages(VikingGear.Biomes[i], part).Contains(name))
				{
					return(i);
				}
			}
			for (int i = VikingGear.Biomes.Length - 1; i > 0; i--)
			{
				float? least = Least(VikingGear.Biomes[i], part, valueOf);
				if (least != null && value >= least.Value)
				{
					return(i);
				}
			}
			return(0);
		}

		/// <summary>
		/// Gets how good a piece no viking starts with has to be to be a match for a biome (see PieceBiome)
		/// </summary>
		/// <param name="gear">The biome's gear</param>
		/// <param name="part">Which part of the gear it is</param>
		/// <param name="valueOf">Gets the armor or damage of a piece by its prefab name, or null when the game has none</param>
		/// <returns>The least armor or damage, or null when none of the biome's pieces are known</returns>
		private static float? Least(BiomeGear gear, GearPart part, System.Func<string, float?> valueOf)
		{
			float sum = 0f;
			float weakest = float.MaxValue;
			int known = 0;
			foreach (string name in Usual(gear, part))
			{
				float? value = valueOf(name);
				if (value != null)
				{
					sum += value.Value;
					weakest = System.Math.Min(weakest, value.Value);
					known++;
				}
			}
			if (known == 0)
			{
				return(null);
			}
			return((part == GearPart.Weapon) ? sum / known : weakest);
		}

		/// <summary>
		/// Lists the pieces a biome's vikings start with, but for its mages'
		/// </summary>
		/// <param name="gear">The biome's gear</param>
		/// <param name="part">Which part of the gear to list</param>
		/// <returns>Their prefab names</returns>
		private static List<string> Usual(BiomeGear gear, GearPart part)
		{
			if (part == GearPart.Weapon)
			{
				return(new List<string>(gear.Weapons));
			}
			return(new List<ArmorSet>(gear.Armor).ConvertAll((ArmorSet set) => ((part == GearPart.Chest) ? set.Chest : set.Legs)));
		}

		/// <summary>
		/// Lists the pieces a biome's mages start with - left out of what other pieces are measured by, since eitr armor
		/// is weaker than the rest
		/// </summary>
		/// <param name="gear">The biome's gear</param>
		/// <param name="part">Which part of the gear to list</param>
		/// <returns>Their prefab names, none in a biome with no mages</returns>
		private static List<string> Mages(BiomeGear gear, GearPart part)
		{
			if (part == GearPart.Weapon)
			{
				return(new List<string>(gear.Staffs ?? new string[0]));
			}
			List<string> pieces = new List<string>();
			if (gear.MageArmor != null)
			{
				pieces.Add((part == GearPart.Chest) ? gear.MageArmor.Chest : gear.MageArmor.Legs);
			}
			return(pieces);
		}
	}
}
