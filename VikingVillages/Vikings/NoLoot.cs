using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What keeps a player from getting a harder biome's things before they reach it from vikings who die - who leaves
	/// nothing behind, and who leaves only what players gave them
	/// </summary>
	/// <remarks>
	/// Travelers and their animals, and the crews of Sailing ships, are marked to leave nothing of their own, since they
	/// come to players wherever they are. Any other PC or NPC viking who dies in an easier biome than its own leaves
	/// nothing of its own either (see OutOfBiome). All of them still leave what came from players, and while they live,
	/// that's all a player can take out of their inventories (see Locks). The zombies they rise as leave no more of it
	/// than they would have
	/// </remarks>
	internal static class NoLoot
	{
		/// <summary>
		/// On a creature, that it leaves nothing of its own behind when it dies
		/// </summary>
		private static readonly int Key = "kriona.VikingVillages.noLoot".GetStableHashCode();

		/// <summary>
		/// Custom data on an item a player put in a viking's inventory, which stays on it wherever it goes from there
		/// </summary>
		private const string GivenKey = "kriona.VikingVillages.given";

		/// <summary>
		/// How far outside its village a viking still dies at home, in meters
		/// </summary>
		private const float HomeReach = 100f;

		/// <summary>
		/// Words what the player is told when they try to take something a viking keeps out of its inventory (see Locks)
		/// </summary>
		/// <param name="name">The viking's name, as the player knows it</param>
		/// <returns>The message</returns>
		internal static string Refusal(string name)
		{
			return(name + " does not want to give that to you.");
		}

		/// <summary>
		/// Notes that a creature leaves nothing of its own behind when it dies
		/// </summary>
		/// <param name="zdo">The creature's ZDO, owned by this client</param>
		public static void Mark(ZDO zdo)
		{
			zdo.Set(Key, true);
		}

		/// <summary>
		/// Checks whether a creature leaves nothing of its own behind when it dies
		/// </summary>
		/// <param name="character">The creature, or null</param>
		/// <returns>True when it leaves nothing of its own</returns>
		public static bool Is(Character character)
		{
			return(character != null && character.m_nview != null && character.m_nview.IsValid() && character.m_nview.GetZDO().GetBool(Key));
		}

		/// <summary>
		/// Notes that a player gives a viking an item
		/// </summary>
		/// <param name="item">The item</param>
		public static void NoteGiven(ItemDrop.ItemData item)
		{
			item.m_customData[GivenKey] = "1";
		}

		/// <summary>
		/// Takes back the note that a player gave a viking an item, for what's left of a stack the player keeps
		/// </summary>
		/// <param name="item">The item</param>
		public static void ForgetGiven(ItemDrop.ItemData item)
		{
			item.m_customData.Remove(GivenKey);
		}

		/// <summary>
		/// Checks whether an item came from a player - one a player put in a viking's inventory, or one a player crafted,
		/// which a viking may have taken from a chest. What vikings make names no crafter
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it did</returns>
		internal static bool IsGiven(ItemDrop.ItemData item)
		{
			return(item.m_crafterID != 0L || item.m_customData.ContainsKey(GivenKey));
		}

		/// <summary>
		/// Checks whether a viking dies in an easier biome than its own, or its village's when that's harder
		/// </summary>
		/// <param name="own">The index of its own biome</param>
		/// <param name="home">The index of its village's biome, or -1 for one with no village</param>
		/// <param name="nearHome">Whether it dies in its village or near it, which counts as the village's biome</param>
		/// <param name="ground">The index of the biome it dies in, where the ocean counts as the Meadows</param>
		/// <returns>True when it does</returns>
		internal static bool OutOfBiome(int own, int home, bool nearHome, int ground)
		{
			int here = (nearHome ? Mathf.Max(ground, home) : ground);
			return(Mathf.Max(own, home) > here);
		}

		/// <summary>
		/// Checks whether a PC or NPC viking parts only with what came from players where it is (see OutOfBiome), in its
		/// inventory or as it dies
		/// </summary>
		/// <param name="character">The viking</param>
		/// <param name="viking">Its core</param>
		/// <returns>True when it does</returns>
		private static bool LeavesOnlyGiven(Character character, VikingCore viking)
		{
			if (WorldGenerator.instance == null)
			{
				return(false);
			}
			Vector3 spot = character.transform.position;
			Village village = VillageFavor.HomeOf(character);
			bool nearHome = (village != null && village.Within(spot, HomeReach));
			return(OutOfBiome(viking.BiomeIndex(), HomeBiome(character, village), nearHome, VikingGear.IndexOf(WorldGenerator.instance.GetBiome(spot))));
		}

		/// <summary>
		/// Works out the biome of the village a viking lives in, loaded or not
		/// </summary>
		/// <param name="character">The viking</param>
		/// <param name="village">Its village, or null when it has none or it isn't loaded</param>
		/// <returns>The biome's index, or -1 when it has no village</returns>
		private static int HomeBiome(Character character, Village village)
		{
			if (village != null)
			{
				return(VillageCooking.VillageBiome(village));
			}
			Vector3 farm = character.m_nview.GetZDO().GetVec3(Village.VillageKey, Vector3.zero);
			return((farm != Vector3.zero) ? VillageCooking.BiomeAt(farm) : -1);
		}

		/// <summary>
		/// Works out the hardest biome a PC or NPC viking's things may come from - its own, or its village's when that's
		/// harder
		/// </summary>
		/// <param name="character">The viking</param>
		/// <returns>The biome's index</returns>
		public static int HardestBiome(Character character)
		{
			int own = (character.TryGetComponent(out VikingCore viking) ? viking.BiomeIndex() : 0);
			return(Mathf.Max(own, HomeBiome(character, VillageFavor.HomeOf(character))));
		}

		/// <summary>
		/// Checks whether a player is kept from taking an item out of a living viking's inventory - anything that didn't
		/// come from players, for a viking that leaves nothing of its own (see Is), one in an easier biome than its own and
		/// a dvergr viking, whose gear only drops by a chance, and a city viking's tools, which are the city's (see
		/// CityTools.IsCitys). In debug mode they can take anything
		/// </summary>
		/// <param name="viking">The viking, or null</param>
		/// <param name="item">The item, or null</param>
		/// <returns>True when they are</returns>
		public static bool Locks(Humanoid viking, ItemDrop.ItemData item)
		{
			if (Player.m_debugMode || viking == null || item == null || IsGiven(item) || viking.m_nview == null || !viking.m_nview.IsValid())
			{
				return(false);
			}
			if (Is(viking) || VikingCore.IsDvergrViking(viking))
			{
				return(true);
			}
			if (!VikingCore.IsPlayerLikeViking(viking))
			{
				return(false);
			}
			if (CityProfessions.OwnOf(viking.m_nview.GetZDO()) != CityProfessions.Profession.None && CityTools.IsCitys(PrefabNames.Of(item), VikingItems.IsCarried(item)))
			{
				return(true);
			}
			return(viking.TryGetComponent(out VikingCore core) && LeavesOnlyGiven(viking, core));
		}

		/// <summary>
		/// Takes away what a dying creature mustn't leave, before anything is dropped, and has one that leaves no
		/// tombstone drop what came from players
		/// </summary>
		/// <param name="character">The creature, owned by this client</param>
		public static void OnDeath(Character character)
		{
			character.TryGetComponent(out VikingCore viking);
			if (Is(character) || (viking != null && VikingCore.IsPlayerLikeViking(character) && LeavesOnlyGiven(character, viking)))
			{
				StripDrops(character);
				if (viking != null)
				{
					viking.KeepItems();
				}
			}
			bool villageDvergr = VikingCore.IsVillageDvergr(character);
			if (viking != null && (villageDvergr || VikingCore.IsDvergrViking(character)))
			{
				viking.DropDvergrThings(villageDvergr);
			}
		}

		/// <summary>
		/// Takes away the drops and saddle a dying creature would leave
		/// </summary>
		/// <param name="character">The creature, owned by this client</param>
		private static void StripDrops(Character character)
		{
			if (character.TryGetComponent(out CharacterDrop drop))
			{
				drop.m_drops = new List<CharacterDrop.Drop>();
			}
			if (character.TryGetComponent(out Tameable tameable))
			{
				tameable.m_dropSaddleOnDeath = false;
			}
		}
	}
}
