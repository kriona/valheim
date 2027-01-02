using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The crops villages grow in their fields - each from the biome it comes from on - and how each grows, read from
	/// the game's own saplings: what planting one takes, what it grows into, which ground it grows on and how far apart
	/// they have to stand
	/// </summary>
	/// <remarks>
	/// A crop like the carrot grows from seeds into a carrot, and from a carrot into a plant giving 3 seeds, so its
	/// beds keep a share of their spots for seed plants (see IsSeedSpot). Kale's seed plants grow from its seeds rather
	/// than from kale, so its beds keep a bigger share. Barley, flax, oats, poteitr, jotun puffs and magecap are planted
	/// from what they give. Vineberries grow on vines, which climb the field's fence (see VineSpots)
	/// </remarks>
	internal static class Crops
	{
		/// <summary>
		/// A crop a village can grow - its name, the biome it comes from by VikingGear's order, the sapling it's planted
		/// as, the sapling its seeds are planted as for a crop grown from seeds or null, whether that one is planted from
		/// the seeds too rather than from the crop, and for a vine what its berries are, since the vine isn't a pickable
		/// itself
		/// </summary>
		internal sealed class Crop
		{
			public string Key;
			public int Biome;
			public string Sapling;
			public string SeedSapling;
			public bool SeedsFromSeeds;
			public string VineYield;

			/// <summary>
			/// Whether it grows on vines rather than in rows
			/// </summary>
			public bool Vine
			{
				get
				{
					return(VineYield != null);
				}
			}
		}

		/// <summary>
		/// Every crop, by the biome it comes from
		/// </summary>
		internal static readonly Crop[] All =
		{
			new Crop { Key = "Carrot", Biome = ResourceBook.BlackForest, Sapling = "sapling_carrot", SeedSapling = "sapling_seedcarrot" },
			new Crop { Key = "Turnip", Biome = ResourceBook.Swamp, Sapling = "sapling_turnip", SeedSapling = "sapling_seedturnip" },
			new Crop { Key = "Onion", Biome = ResourceBook.Mountain, Sapling = "sapling_onion", SeedSapling = "sapling_seedonion" },
			new Crop { Key = "Barley", Biome = ResourceBook.Plains, Sapling = "sapling_barley" },
			new Crop { Key = "Flax", Biome = ResourceBook.Plains, Sapling = "sapling_flax" },
			new Crop { Key = "JotunPuffs", Biome = ResourceBook.Mistlands, Sapling = "sapling_jotunpuffs" },
			new Crop { Key = "Magecap", Biome = ResourceBook.Mistlands, Sapling = "sapling_magecap" },
			new Crop { Key = "Vineberry", Biome = ResourceBook.AshLands, Sapling = "VineAsh_sapling", VineYield = "Vineberry" },
			new Crop { Key = "Kale", Biome = ResourceBook.DeepNorth, Sapling = "sapling_Kale", SeedSapling = "sapling_seedkale", SeedsFromSeeds = true },
			new Crop { Key = "Oats", Biome = ResourceBook.DeepNorth, Sapling = "sapling_oat" },
			new Crop { Key = "Poteitr", Biome = ResourceBook.DeepNorth, Sapling = "sapling_poteitr" }
		};

		/// <summary>
		/// How a crop grows, read from the game's saplings - what planting it takes and how many, what it gives, the same
		/// for its seed plant, which ground it grows on, whether it stands the Ashlands' heat and the cold of the
		/// Mountains and the Deep North, and how far apart its plants stand
		/// </summary>
		internal sealed class Growth
		{
			public Crop Crop;
			public string Cost;
			public int CostAmount;
			public string Yield;
			public string SeedCost;
			public int SeedCostAmount;
			public string SeedYield;
			public Heightmap.Biome Grows;
			public bool Heat;
			public bool Cold;
			public float Spacing;
		}

		/// <summary>
		/// How far apart two plants have to stand past the room the game's plant needs to grow, in meters
		/// </summary>
		private const float SpacingMargin = 0.05f;

		/// <summary>
		/// How each crop grows, by its key, once read
		/// </summary>
		private static readonly Dictionary<string, Growth> growths = new Dictionary<string, Growth>();

		/// <summary>
		/// The crop of each name, by its key
		/// </summary>
		private static readonly Dictionary<string, Crop> byKey = BuildKeys();

		/// <summary>
		/// Lists the crops by their keys
		/// </summary>
		/// <returns>The crops by key</returns>
		private static Dictionary<string, Crop> BuildKeys()
		{
			Dictionary<string, Crop> keys = new Dictionary<string, Crop>();
			foreach (Crop crop in All)
			{
				keys[crop.Key] = crop;
			}
			return(keys);
		}

		/// <summary>
		/// Finds a crop by its key
		/// </summary>
		/// <param name="key">The crop's key</param>
		/// <returns>The crop, or null when there's none of that key</returns>
		public static Crop Find(string key)
		{
			return((key != null && byKey.TryGetValue(key, out Crop crop)) ? crop : null);
		}

		/// <summary>
		/// Forgets how the crops grow when leaving a world, since the prefabs they were read from go with it
		/// </summary>
		public static void Forget()
		{
			growths.Clear();
		}

		/// <summary>
		/// Gets how a crop grows, read from its saplings the first time
		/// </summary>
		/// <param name="crop">The crop</param>
		/// <returns>How it grows, or null when the game has no sapling for it</returns>
		public static Growth GrowthOf(Crop crop)
		{
			if (crop == null || ZNetScene.instance == null)
			{
				return(null);
			}
			if (growths.TryGetValue(crop.Key, out Growth known))
			{
				return(known);
			}
			Growth growth = new Growth { Crop = crop };
			Plant plant = ReadSapling(crop.Sapling, out growth.Cost, out growth.CostAmount, out growth.Yield);
			if (plant == null || growth.Cost == null)
			{
				Plugin.Log.LogWarning("Couldn't read how the " + crop.Key + " crop grows from " + crop.Sapling);
				return(null);
			}
			if (crop.Vine)
			{
				growth.Yield = crop.VineYield;
			}
			float growRadius = plant.m_growRadius;
			float widest = Widest(plant);
			if (crop.SeedSapling != null)
			{
				Plant seedPlant = ReadSapling(crop.SeedSapling, out growth.SeedCost, out growth.SeedCostAmount, out growth.SeedYield);
				if (seedPlant != null)
				{
					growRadius = Mathf.Max(growRadius, seedPlant.m_growRadius);
					widest = Mathf.Max(widest, Widest(seedPlant));
				}
			}
			growth.Grows = plant.m_biome;
			growth.Heat = plant.m_tolerateHeat;
			growth.Cold = plant.m_tolerateCold;
			growth.Spacing = SpacingFor(growRadius, widest);
			growths[crop.Key] = growth;
			return(growth);
		}

		/// <summary>
		/// Reads a sapling - what planting it takes, from its piece's first resource, and what the plant it grows into
		/// gives when picked
		/// </summary>
		/// <param name="sapling">The sapling's prefab name</param>
		/// <param name="cost">Set to the prefab name of what planting it takes, or null</param>
		/// <param name="costAmount">Set to how many</param>
		/// <param name="yield">Set to the prefab name of what its grown plant gives, or null</param>
		/// <returns>Its plant, or null when there's no such sapling</returns>
		internal static Plant ReadSapling(string sapling, out string cost, out int costAmount, out string yield)
		{
			cost = null;
			costAmount = 0;
			yield = null;
			GameObject prefab = ZNetScene.instance.GetPrefab(sapling);
			Plant plant = ((prefab != null) ? prefab.GetComponent<Plant>() : null);
			Piece piece = ((prefab != null) ? prefab.GetComponent<Piece>() : null);
			if (plant == null || piece == null)
			{
				return(null);
			}
			if (piece.m_resources != null && piece.m_resources.Length > 0 && piece.m_resources[0].m_resItem != null)
			{
				cost = piece.m_resources[0].m_resItem.gameObject.name;
				costAmount = Mathf.Max(1, piece.m_resources[0].m_amount);
			}
			Pickable pickable = ((plant.m_grownPrefabs != null && plant.m_grownPrefabs.Length > 0 && plant.m_grownPrefabs[0] != null) ? plant.m_grownPrefabs[0].GetComponent<Pickable>() : null);
			if (pickable != null && pickable.m_itemPrefab != null)
			{
				yield = pickable.m_itemPrefab.name;
			}
			return(plant);
		}

		/// <summary>
		/// Works out how far apart a crop's plants stand - far enough that each sapling's room to grow stays clear of its
		/// neighbors at their widest, since a grown crop or seed plant isn't a plant and crowds a sapling whatever its
		/// health (see Plant.HaveGrowSpace)
		/// </summary>
		/// <param name="growRadius">The most room any of its saplings needs to grow, in meters</param>
		/// <param name="widest">How far the widest of its saplings and what they grow into reaches out from its middle, at
		/// its largest (see Widest), in meters</param>
		/// <returns>The spacing, in meters</returns>
		internal static float SpacingFor(float growRadius, float widest)
		{
			return(growRadius + widest + SpacingMargin);
		}

		/// <summary>
		/// Works out how far a sapling, or what it grows into, reaches out from its middle at its largest - what it grows
		/// into scaled up as far as the game grows it (see Plant.Grow)
		/// </summary>
		/// <param name="saplingRadius">How far the sapling reaches, in meters</param>
		/// <param name="grownRadii">How far each thing it grows into reaches at its own size, in meters</param>
		/// <param name="maxScale">The most the game scales what it grows into by</param>
		/// <returns>The farthest, in meters</returns>
		internal static float Widest(float saplingRadius, IEnumerable<float> grownRadii, float maxScale)
		{
			float widest = saplingRadius;
			foreach (float grown in grownRadii)
			{
				widest = Mathf.Max(widest, grown * maxScale);
			}
			return(widest);
		}

		/// <summary>
		/// Works out how far a sapling, or what it grows into, reaches out from its middle at its largest (see the other
		/// Widest), from its prefab
		/// </summary>
		/// <param name="plant">The sapling's plant</param>
		/// <returns>The farthest, in meters</returns>
		private static float Widest(Plant plant)
		{
			List<float> grown = new List<float>();
			if (plant.m_grownPrefabs != null)
			{
				foreach (GameObject prefab in plant.m_grownPrefabs)
				{
					grown.Add(ColliderRadius(prefab));
				}
			}
			return(Widest(ColliderRadius(plant.gameObject), grown, plant.m_maxScale));
		}

		/// <summary>
		/// Works out how far a prefab's collider reaches out from its middle across the ground - its capsule's or sphere's
		/// radius, scaled
		/// </summary>
		/// <param name="prefab">The prefab</param>
		/// <returns>The radius, in meters, or 0 when it has neither</returns>
		private static float ColliderRadius(GameObject prefab)
		{
			if (prefab == null)
			{
				return(0f);
			}
			float scale = Mathf.Max(prefab.transform.localScale.x, prefab.transform.localScale.z);
			CapsuleCollider capsule = prefab.GetComponentInChildren<CapsuleCollider>(true);
			if (capsule != null)
			{
				return(capsule.radius * scale);
			}
			SphereCollider sphere = prefab.GetComponentInChildren<SphereCollider>(true);
			return((sphere != null) ? sphere.radius * scale : 0f);
		}

		/// <summary>
		/// Checks whether a crop grows on ground of a biome, the way Plant.UpdateHealth checks it - a biome it grows in,
		/// and not the Ashlands unless it stands the heat, or the Mountains or the Deep North unless it stands the cold,
		/// but for ground inside a shield generator's dome, which keeps both off
		/// </summary>
		/// <param name="grows">The biomes it grows in</param>
		/// <param name="heat">Whether it stands the Ashlands' heat</param>
		/// <param name="cold">Whether it stands the cold</param>
		/// <param name="ground">The ground's biome</param>
		/// <param name="shielded">Whether the ground is inside a dome, which no village has one of</param>
		/// <returns>True when it grows there</returns>
		internal static bool GrowsOn(Heightmap.Biome grows, bool heat, bool cold, Heightmap.Biome ground, bool shielded = false)
		{
			if ((grows & ground) == 0)
			{
				return(false);
			}
			if (shielded)
			{
				return(true);
			}
			if (!heat && ground == Heightmap.Biome.AshLands)
			{
				return(false);
			}
			return(cold || (ground != Heightmap.Biome.DeepNorth && ground != Heightmap.Biome.Mountain));
		}

		/// <summary>
		/// Lays out the spots of a square bed's rows across it - as many as fit a spacing apart, centered on the bed's
		/// middle
		/// </summary>
		/// <param name="size">How far across the bed is, in meters</param>
		/// <param name="spacing">How far apart the plants stand, in meters</param>
		/// <returns>Each spot's place from the bed's middle, across and along it, with its column and row</returns>
		internal static List<KeyValuePair<Vector2, Vector2Int>> RowSpots(float size, float spacing)
		{
			List<KeyValuePair<Vector2, Vector2Int>> spots = new List<KeyValuePair<Vector2, Vector2Int>>();
			int count = Mathf.Max(1, Mathf.FloorToInt(size / Mathf.Max(0.1f, spacing)));
			float start = -(count - 1) * spacing / 2f;
			for (int row = 0; row < count; row++)
			{
				for (int column = 0; column < count; column++)
				{
					spots.Add(new KeyValuePair<Vector2, Vector2Int>(new Vector2(start + column * spacing, start + row * spacing), new Vector2Int(column, row)));
				}
			}
			return(spots);
		}

		/// <summary>
		/// Checks whether a spot of a bed grows seed plants, for a crop grown from seeds - spread across the rows, as many
		/// as give back the seeds the whole bed takes at 3 a seed plant: one in four, or one in three for a crop whose
		/// seed plants take seeds themselves
		/// </summary>
		/// <param name="crop">The bed's crop, or null when it isn't known</param>
		/// <param name="column">The spot's column</param>
		/// <param name="row">Its row</param>
		/// <returns>True when it does</returns>
		internal static bool IsSeedSpot(Crop crop, int column, int row)
		{
			if (crop != null && crop.SeedsFromSeeds)
			{
				return((column + row) % 3 == 0);
			}
			return((column + row * 2) % 4 == 0);
		}

		/// <summary>
		/// Where a bed of vines is planted, from the bed's middle - eight spots in from the fence on every side, far enough
		/// apart for each vine to spread and close enough to the fence for it to climb (see Plant.m_attachDistance)
		/// </summary>
		internal static readonly Vector2[] VineSpots =
		{
			new Vector2(-1f, 2.6f),
			new Vector2(1f, 2.6f),
			new Vector2(-1f, -2.6f),
			new Vector2(1f, -2.6f),
			new Vector2(2.6f, -1f),
			new Vector2(2.6f, 1f),
			new Vector2(-2.6f, -1f),
			new Vector2(-2.6f, 1f)
		};
	}
}
