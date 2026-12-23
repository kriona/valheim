using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// A kind of creature PC vikings hunt - its prefab, the biome it's the prey of, whether only an archer goes
	/// after it, and whether it's dangerous
	/// </summary>
	internal struct PreyKind
	{
		public string Prefab;
		public Heightmap.Biome Biome;

		/// <summary>
		/// Whether only an archer hunts it - one that flies, or runs too fast to catch
		/// </summary>
		public bool ArcherOnly;

		/// <summary>
		/// Whether it fights back hard enough that a hunter only goes after one with no other enemy near - and for one
		/// that herds, no other of its kind either, since a fight with one could turn into a fight with all of them
		/// </summary>
		public bool Dangerous;

		/// <summary>
		/// Whether others of its kind come to its aid, so another near it rules a hunt out like any other enemy - not a
		/// leech, which keeps to itself
		/// </summary>
		public bool Herds;

		/// <summary>
		/// Makes a kind of prey
		/// </summary>
		/// <param name="prefab">Its prefab name</param>
		/// <param name="biome">The biome it's the prey of</param>
		/// <param name="archerOnly">Whether only an archer hunts it</param>
		/// <param name="dangerous">Whether it's dangerous</param>
		/// <param name="herds">Whether others of its kind come to its aid</param>
		public PreyKind(string prefab, Heightmap.Biome biome, bool archerOnly, bool dangerous, bool herds)
		{
			Prefab = prefab;
			Biome = biome;
			ArcherOnly = archerOnly;
			Dangerous = dangerous;
			Herds = herds;
		}
	}

	/// <summary>
	/// The prey PC vikings hunt in each biome, and which of it a viking takes on - prey of its own biome and the
	/// biomes before it, by the biome its gear comes from (see VikingCore.BiomeIndex), so a Black Forest viking hunts
	/// greylings but not the Swamp's leeches and draugr. A Meadows viking hunts greylings too, but only for their resin,
	/// and a viking from the Black Forest on hunts greydwarfs, only for theirs
	/// </summary>
	/// <remarks>
	/// The young of a herd, like a lox calf or a wolf cub, aren't hunted. The Swamp's prey is the leech, which an archer
	/// shoots from the bank (see VikingCore.UpdatePathing), with no other enemy near but other leeches, and a lone
	/// draugr, with no other enemy near it - not even another draugr - for the entrails it drops, which sausages take
	/// </remarks>
	internal static class HuntPrey
	{
		/// <summary>
		/// The monster a hunter fights on the way rather than running from, by prefab name
		/// </summary>
		public const string FoughtOnTheWay = "Greyling";

		/// <summary>
		/// The monster hunted only for its resin (see ResinDrop), by prefab name - a plain greydwarf, never a brute or a
		/// shaman
		/// </summary>
		public const string OnlyForResin = "Greydwarf";

		/// <summary>
		/// What a Meadows viking hunts greylings for, though they're only a Black Forest viking's prey for anything else,
		/// and what greydwarfs are hunted for - the resin its village's lights burn and its torch is made with
		/// </summary>
		public const string ResinDrop = "Resin";

		/// <summary>
		/// Every kind of prey, in the order of its biomes
		/// </summary>
		internal static readonly PreyKind[] Kinds = new PreyKind[]
		{
			new PreyKind("Boar", Heightmap.Biome.Meadows, false, false, false),
			new PreyKind("Neck", Heightmap.Biome.Meadows, false, false, false),
			new PreyKind("Deer", Heightmap.Biome.Meadows, true, false, false),
			new PreyKind(FoughtOnTheWay, Heightmap.Biome.BlackForest, false, false, false),
			new PreyKind(OnlyForResin, Heightmap.Biome.BlackForest, false, true, true),
			new PreyKind("Leech", Heightmap.Biome.Swamp, true, true, false),
			new PreyKind("Draugr", Heightmap.Biome.Swamp, false, true, true),
			new PreyKind("Wolf", Heightmap.Biome.Mountain, false, true, true),
			new PreyKind("Hatchling", Heightmap.Biome.Mountain, true, true, true),
			new PreyKind("Lox", Heightmap.Biome.Plains, false, true, true),
			new PreyKind("Deathsquito", Heightmap.Biome.Plains, true, true, true),
			new PreyKind("Hare", Heightmap.Biome.Mistlands, false, false, false),
			new PreyKind("Seeker", Heightmap.Biome.Mistlands, false, true, true),
			new PreyKind("Asksvin", Heightmap.Biome.AshLands, false, true, true),
			new PreyKind("Volture", Heightmap.Biome.AshLands, true, true, true),
			new PreyKind("Moose", Heightmap.Biome.DeepNorth, false, true, true),
			new PreyKind("Seal", Heightmap.Biome.DeepNorth, false, false, false)
		};

		/// <summary>
		/// Finds a kind of prey by its prefab name
		/// </summary>
		/// <param name="prefab">The prefab name</param>
		/// <param name="kind">The kind</param>
		/// <returns>False when the creature isn't prey</returns>
		internal static bool Find(string prefab, out PreyKind kind)
		{
			foreach (PreyKind candidate in Kinds)
			{
				if (candidate.Prefab == prefab)
				{
					kind = candidate;
					return(true);
				}
			}
			kind = new PreyKind();
			return(false);
		}

		/// <summary>
		/// Checks whether a viking hunts prey of a biome - one of its own biome or before it
		/// </summary>
		/// <param name="preyBiome">The index of the prey's biome (see VikingGear.IndexOf)</param>
		/// <param name="vikingBiome">The index of the biome the viking's gear comes from</param>
		/// <returns>True when it does</returns>
		internal static bool InReach(int preyBiome, int vikingBiome)
		{
			return(preyBiome <= vikingBiome);
		}

		/// <summary>
		/// Checks whether a viking hunts a kind of creature - prey within its reach (see InReach), a greydwarf only when
		/// it's after its resin (see ResinDrop), or a greyling out of its reach when it's after that one's, and for prey
		/// only an archer hunts, one that's an archer
		/// </summary>
		/// <param name="prefab">The creature's prefab name</param>
		/// <param name="archer">Whether the viking is an archer</param>
		/// <param name="vikingBiome">The index of the biome the viking's gear comes from</param>
		/// <param name="wanted">The prefab name of what the prey has to drop, or null for any prey</param>
		/// <returns>True when it does</returns>
		public static bool Hunts(string prefab, bool archer, int vikingBiome, string wanted = null)
		{
			if (!Find(prefab, out PreyKind kind) || (kind.ArcherOnly && !archer))
			{
				return(false);
			}
			if (prefab == FoughtOnTheWay && wanted == ResinDrop)
			{
				return(true);
			}
			if (prefab == OnlyForResin && wanted != ResinDrop)
			{
				return(false);
			}
			return(InReach(VikingGear.IndexOf(kind.Biome), vikingBiome));
		}

		/// <summary>
		/// Checks whether a hunting quest takes a kind of prey - any but greylings and greydwarfs, which have quests for
		/// their resin (see QuestKind.HuntGreylings and QuestKind.HuntGreydwarfs)
		/// </summary>
		/// <param name="prefab">The creature's prefab name</param>
		/// <returns>True when it does</returns>
		internal static bool OnHuntQuests(string prefab)
		{
			return(prefab != FoughtOnTheWay && prefab != OnlyForResin);
		}

		/// <summary>
		/// Compares two prey a viking could go for, the one it goes for first - the one expected to drop more of what
		/// it's after, or the nearer of two expected to drop as much
		/// </summary>
		/// <param name="expected">How many the first is expected to drop, or 0 when only the distance counts</param>
		/// <param name="distance">How far the first is, in meters</param>
		/// <param name="otherExpected">How many the second is expected to drop, or 0 when only the distance counts</param>
		/// <param name="otherDistance">How far the second is, in meters</param>
		/// <returns>Below 0 when the first goes first, above 0 when the second does, and 0 when they're even</returns>
		internal static int Compare(float expected, float distance, float otherExpected, float otherDistance)
		{
			int more = otherExpected.CompareTo(expected);
			return((more != 0) ? more : distance.CompareTo(otherDistance));
		}

		/// <summary>
		/// Checks whether a kind of creature is prey that vikings from the Plains on only hunt as a party (see
		/// VillageLife.GroupHunts) - any but what only an archer hunts, which flies or runs too fast for a party
		/// </summary>
		/// <param name="prefab">The creature's prefab name</param>
		/// <returns>True when it is</returns>
		public static bool ForParty(string prefab)
		{
			return(Find(prefab, out PreyKind kind) && !kind.ArcherOnly);
		}

		/// <summary>
		/// Checks whether a kind of creature is prey that isn't dangerous, which a hunter doesn't mind near the prey it's
		/// after or near itself
		/// </summary>
		/// <param name="prefab">The creature's prefab name</param>
		/// <returns>True when it is</returns>
		public static bool IsHarmless(string prefab)
		{
			return(Find(prefab, out PreyKind kind) && !kind.Dangerous);
		}

		/// <summary>
		/// Checks whether a hunter doesn't mind a creature near the prey it's after or near itself - prey that isn't
		/// dangerous, or another of the prey's own kind when that kind doesn't herd, like another leech
		/// </summary>
		/// <param name="prey">The prey's prefab name, or null with no prey picked yet</param>
		/// <param name="other">The other creature's prefab name</param>
		/// <returns>True when it doesn't mind it</returns>
		public static bool Ignores(string prey, string other)
		{
			if (IsHarmless(other))
			{
				return(true);
			}
			return(prey != null && other == prey && Find(prey, out PreyKind kind) && !kind.Herds);
		}
	}
}
