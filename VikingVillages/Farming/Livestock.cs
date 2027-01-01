using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The animals villages keep in their pens - each from the biome it comes from on - and which a village keeps:
	/// every one of its own biome's, and an easier biome's only when what it drops goes into food that does its vikings
	/// good, the way its crops are picked (see CropUse)
	/// </summary>
	/// <remarks>
	/// Lox are penned in with stone walls two meters high and Asksvin with stone fences, and bigger pens hold them and
	/// moose. Deer, hares and seals can't be tamed the way the rest can, so they're kept calm instead (see Settle and
	/// VikingCalmLivestockPatch), and only while the UntameableLivestock setting is on, and seals are only kept by the
	/// water
	/// </remarks>
	internal static class Livestock
	{
		/// <summary>
		/// The setting for whether villages keep the animals the game can't tame
		/// </summary>
		public static ConfigEntry<bool> Untameable;

		/// <summary>
		/// The farthest a calm animal wanders from the point it keeps to, its pen's middle (see VillageLivestock.KeepIn),
		/// and how often it moves, in meters and seconds
		/// </summary>
		private const float CalmRange = 3f;
		private const float CalmInterval = 10f;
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
		/// big pen, whether it's penned in with a stone fence, or with a stone wall two meters high it can't step over,
		/// how many a pen keeps, whether it's kept calm since the game can't tame it, whether it's only kept by the water,
		/// and for a calm animal, the sound it makes as it's petted with the boar's hearts (see LivestockPetting.ShowCalmPet)
		/// </summary>
		internal sealed class Animal
		{
			public string Prefab;
			public int Biome;
			public bool Big;
			public bool Stone;
			public bool Walled;
			public int Count = 2;
			public bool Calm;
			public bool ByWater;
			public string PetSound;
		}

		/// <summary>
		/// Every animal, by the biome it comes from
		/// </summary>
		internal static readonly Animal[] All =
		{
			new Animal { Prefab = "Boar", Biome = ResourceBook.Meadows },
			new Animal { Prefab = "Deer", Biome = ResourceBook.Meadows, Calm = true, PetSound = DeerSnort.PrefabName },
			new Animal { Prefab = "Wolf", Biome = ResourceBook.Mountain },
			new Animal { Prefab = "Lox", Biome = ResourceBook.Plains, Big = true, Stone = true, Walled = true },
			new Animal { Prefab = "Hen", Biome = ResourceBook.Plains, Count = 4 },
			new Animal { Prefab = "Hare", Biome = ResourceBook.Mistlands, Calm = true, PetSound = "sfx_hare_idle" },
			new Animal { Prefab = "Asksvin", Biome = ResourceBook.AshLands, Big = true, Stone = true },
			new Animal { Prefab = "Moose", Biome = ResourceBook.DeepNorth, Big = true },
			new Animal { Prefab = "Seal", Biome = ResourceBook.DeepNorth, Calm = true, ByWater = true, PetSound = "sfx_seal_idle" }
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
		/// good, hardest first - leaving out the calm ones while the UntameableLivestock setting is off
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>The animals</returns>
		public static List<Animal> Wanted(int biome)
		{
			bool calm = (Untameable == null || Untameable.Value);
			return(Wanted(biome, All.Where((Animal animal) => calm || !animal.Calm), (Animal animal) => Drops(animal.Prefab).Any((string drop) => CropUse.Useful(drop, biome))));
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
		/// Checks whether a spawner fills one of a village's pens, so what it spawns is the village's livestock - a pen's
		/// spawner the mod built, which names its animal (see FarmPens.Build), a city's included, or any spawner inside an
		/// abandoned farm
		/// </summary>
		/// <param name="spawner">The spawner</param>
		/// <returns>True when it does</returns>
		public static bool KeepsLivestock(CreatureSpawner spawner)
		{
			ZNetView view = spawner.GetComponent<ZNetView>();
			if (view != null && view.GetZDO() != null && !string.IsNullOrEmpty(view.GetZDO().GetString(KindKey)))
			{
				return(true);
			}
			return(FarmSpawns.InFarm(spawner.transform.position));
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

		/// <summary>
		/// Checks whether an animal a farm's pen spawned can be its village's livestock - one the game tames, or one the
		/// village keeps calm instead
		/// </summary>
		/// <param name="animal">The animal</param>
		/// <returns>True when it can</returns>
		public static bool Keepable(Character animal)
		{
			return(animal != null && (animal.GetComponent<Tameable>() != null || IsCalm(Utils.GetPrefabName(animal.gameObject))));
		}

		/// <summary>
		/// Checks whether a spawner's animal can be a village's livestock (see Keepable), by its prefab
		/// </summary>
		/// <param name="prefab">The animal's prefab, or null</param>
		/// <returns>True when it can</returns>
		public static bool Keepable(GameObject prefab)
		{
			return(prefab != null && (prefab.GetComponent<Tameable>() != null || IsCalm(prefab.name)));
		}

		/// <summary>
		/// Checks whether the game tames an animal as it spawns, the way it does hens
		/// </summary>
		/// <param name="animal">The animal</param>
		/// <returns>True when it does</returns>
		public static bool StartsTamed(Character animal)
		{
			Tameable tameable = animal.GetComponent<Tameable>();
			return(tameable != null && tameable.m_startsTamed);
		}

		/// <summary>
		/// Checks whether an animal is one the village keeps calm, since the game can't tame it
		/// </summary>
		/// <param name="prefab">The animal's prefab name</param>
		/// <returns>True when it is</returns>
		private static bool IsCalm(string prefab)
		{
			Animal kind = Find(prefab);
			return(kind != null && kind.Calm);
		}

		/// <summary>
		/// Has a calm animal of a village's - a deer, hare or seal - wander only a few meters now and then rather than its
		/// own way, and gives a deer its snort (see DeerSnort)
		/// </summary>
		/// <param name="animal">The livestock</param>
		public static void Settle(Character animal)
		{
			if (DeerSnort.IsDeer(animal.gameObject))
			{
				DeerSnort.Use(animal);
			}
			AnimalAI ai = animal.GetBaseAI() as AnimalAI;
			if (ai == null)
			{
				return;
			}
			ai.m_randomMoveRange = Mathf.Min(ai.m_randomMoveRange, CalmRange);
			ai.m_randomMoveInterval = Mathf.Max(ai.m_randomMoveInterval, CalmInterval);
		}
	}
}
