using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The animals villages keep in their pens - each from the biome it comes from on - and which a village keeps:
	/// every one of its own biome's, and an easier biome's only when what it drops goes into food that does its vikings
	/// good, the way its crops are picked (see CropUse)
	/// </summary>
	/// <remarks>
	/// Only animals the game can tame are kept. Lox and Asksvin are penned in with stone, and bigger pens hold them and
	/// moose
	/// </remarks>
	internal static class Livestock
	{
		/// <summary>
		/// On a pen's spawner the mod built, the prefab name of the animal it spawns
		/// </summary>
		public static readonly int KindKey = "kriona.VikingVillages.livestockKind".GetStableHashCode();

		/// <summary>
		/// The spawner a pen is built with, which spawns whatever its KindKey names
		/// </summary>
		internal const string SpawnerPrefab = "Spawner_Boar";

		/// <summary>
		/// An animal a village can keep - its prefab, the biome it comes from by VikingGear's order, whether it takes a
		/// big pen, whether it's penned in with stone, and how many a pen keeps
		/// </summary>
		internal sealed class Animal
		{
			public string Prefab;
			public int Biome;
			public bool Big;
			public bool Stone;
			public int Count = 2;
		}

		/// <summary>
		/// Every animal, by the biome it comes from
		/// </summary>
		internal static readonly Animal[] All =
		{
			new Animal { Prefab = "Boar", Biome = ResourceBook.Meadows },
			new Animal { Prefab = "Wolf", Biome = ResourceBook.Mountain },
			new Animal { Prefab = "Lox", Biome = ResourceBook.Plains, Big = true, Stone = true },
			new Animal { Prefab = "Hen", Biome = ResourceBook.Plains, Count = 4 },
			new Animal { Prefab = "Asksvin", Biome = ResourceBook.AshLands, Big = true, Stone = true },
			new Animal { Prefab = "Moose", Biome = ResourceBook.DeepNorth, Big = true }
		};

		/// <summary>
		/// The hens, which a village from the Mistlands on always keeps for its eggs and chicken meat
		/// </summary>
		internal const string HenPrefab = "Hen";

		/// <summary>
		/// Finds an animal by its prefab name
		/// </summary>
		/// <param name="prefab">The prefab name</param>
		/// <returns>The animal, or null when it isn't one a village keeps</returns>
		public static Animal Find(string prefab)
		{
			return(All.FirstOrDefault((Animal animal) => animal.Prefab == prefab));
		}

		/// <summary>
		/// Lists the animals a village of a biome keeps, its own biome's first, then the easier biomes' whose drops do it
		/// good, hardest first
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>The animals</returns>
		public static List<Animal> Wanted(int biome)
		{
			return(Wanted(biome, All, (Animal animal) => Drops(animal.Prefab).Any((string drop) => CropUse.Useful(drop, biome))));
		}

		/// <summary>
		/// Lists the animals a village of a biome keeps, with whether an easier biome's animal does it good given - its
		/// own biome's, then the hens from the Mistlands on, then the easier biomes' that do it good, hardest first. A
		/// village that would keep none, with no animals of its own biome, keeps the hardest of the easier biomes'
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <param name="animals">Every animal</param>
		/// <param name="doesGood">Whether an animal does the village's vikings good</param>
		/// <returns>The animals</returns>
		internal static List<Animal> Wanted(int biome, IEnumerable<Animal> animals, System.Func<Animal, bool> doesGood)
		{
			List<Animal> own = animals.Where((Animal animal) => animal.Biome == biome).ToList();
			List<Animal> easier = animals.Where((Animal animal) => animal.Biome < biome).OrderByDescending((Animal animal) => animal.Biome).ToList();
			own.AddRange(easier.Where((Animal animal) => doesGood(animal) || (animal.Prefab == HenPrefab && biome >= ResourceBook.Mistlands)));
			if (own.Count == 0 && easier.Count > 0)
			{
				own.Add(easier[0]);
			}
			return(own);
		}

		/// <summary>
		/// Lists what an animal drops when it's killed, from the game's drop table
		/// </summary>
		/// <param name="prefab">The animal's prefab name</param>
		/// <returns>The prefab names of what it drops, none when it isn't known</returns>
		private static List<string> Drops(string prefab)
		{
			GameObject asset = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(prefab) : null);
			CharacterDrop drops = ((asset != null) ? asset.GetComponent<CharacterDrop>() : null);
			if (drops == null)
			{
				return(new List<string>());
			}
			List<string> names = drops.m_drops.Where((CharacterDrop.Drop drop) => drop != null && drop.m_prefab != null).Select((CharacterDrop.Drop drop) => drop.m_prefab.name).ToList();
			// Hens lay eggs too, which go into the Mistlands' meals
			if (prefab == HenPrefab)
			{
				Procreation laying = asset.GetComponent<Procreation>();
				if (laying != null && laying.m_offspring != null)
				{
					names.Add(laying.m_offspring.name);
				}
			}
			return(names);
		}

		/// <summary>
		/// Sets a spawner a pen was built with to spawn the animal its ZDO names, since every pen is built with the same
		/// spawner
		/// </summary>
		/// <param name="spawner">The spawner</param>
		public static void ApplyKind(CreatureSpawner spawner)
		{
			ZNetView view = spawner.GetComponent<ZNetView>();
			string kind = ((view != null && view.GetZDO() != null) ? view.GetZDO().GetString(KindKey) : "");
			if (string.IsNullOrEmpty(kind) || (spawner.m_creaturePrefab != null && spawner.m_creaturePrefab.name == kind) || ZNetScene.instance == null)
			{
				return;
			}
			GameObject prefab = ZNetScene.instance.GetPrefab(kind);
			if (prefab != null)
			{
				spawner.m_creaturePrefab = prefab;
			}
		}

		/// <summary>
		/// Checks whether livestock lays eggs rather than having young - the village's hens
		/// </summary>
		/// <param name="breeding">The animal's Procreation</param>
		/// <returns>True when it does</returns>
		public static bool LaysEggs(Procreation breeding)
		{
			return(Utils.GetPrefabName(breeding.gameObject) == HenPrefab);
		}
	}
}
