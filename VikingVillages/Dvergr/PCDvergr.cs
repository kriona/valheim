using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The PC and NPC Dvergr, who live and work as PC and NPC vikings do in a Dvergr's body (see PCDvergrBody,
	/// NPCDvergrBody and PCDvergrLook), with their own words (see VillageDvergrSpeech) - how each one looks, and what they
	/// start with
	/// </summary>
	internal static class PCDvergr
	{
		/// <summary>
		/// On a PC or NPC Dvergr, and on its corpse, how it looks, by the values below - missing on anyone else. A PC
		/// Dvergr is a rogue, a man or a woman, and an NPC Dvergr a man in Haldor's model or a woman in Hildir's
		/// </summary>
		public static readonly int Key = "kriona.VikingVillages.pcDvergr".GetStableHashCode();
		internal const int Man = 1;
		internal const int Woman = 2;
		internal const int Haldor = 3;
		internal const int Hildir = 4;

		/// <summary>
		/// On an NPC Dvergr, and on its corpse, the color of its robe or dress, by its place in HaldorRobe.Robes or
		/// DvergrTraderDress.Dresses, and on a PC Dvergr the color of its suit - from the Deep North by its place in
		/// DvergrDyes.Dyes, and on a rogue from the Mistlands or the Ashlands as DvergrDyes.PickMuted gives it
		/// </summary>
		public static readonly int ColorKey = "kriona.VikingVillages.dvergrColor".GetStableHashCode();

		/// <summary>
		/// On a PC or NPC Dvergr, and on its corpse, the biome it's from (see HomeOf), by its index in VikingGear's tables,
		/// which its health, gear, looks and lines go by
		/// </summary>
		public static readonly int HomeKey = "kriona.VikingVillages.dvergrHome".GetStableHashCode();

		/// <summary>
		/// A PC or NPC Dvergr's health, as much as the game's Dvergr have, from the Mistlands, the Ashlands and the Deep
		/// North
		/// </summary>
		internal const float Health = 350f;
		internal const float AshlandsHealth = 1000f;
		internal const float DeepNorthHealth = 1500f;

		/// <summary>
		/// The melee weapons a PC Dvergr of the Mistlands may carry, and the bows and crossbows - any the players make
		/// there
		/// </summary>
		internal static readonly string[] MistlandsMelee = { "SwordMistwalker", "SpearCarapace", "AxeJotunBane", "AtgeirHimminAfl", "SledgeDemolisher", "THSwordKrom", "BattleaxeSkullSplittur", "KnifeSkollAndHati" };
		internal static readonly string[] MistlandsRanged = { "BowSpineSnap", "CrossbowArbalest" };

		/// <summary>
		/// The melee weapons a PC Dvergr of the Ashlands may carry, and the bows and crossbows
		/// </summary>
		internal static readonly string[] AshlandsMelee = { "AxeBerzerkr", "MaceEldner", "SwordNiedhogg", "SpearSplitner" };
		internal static readonly string[] AshlandsRanged = { "BowAshlands", "CrossbowRipper" };

		/// <summary>
		/// The melee weapons a PC Dvergr of the Deep North may carry, and the bows and crossbows - the bloodgold ones, but
		/// for the fists, which are gloves fitted to a player's hands
		/// </summary>
		internal static readonly string[] DeepNorthMelee = { "AxeGold", "BattleaxeGold", "MaceGold", "SledgeGold", "AtgeirGold", "SpearGold", "SwordGold", "THSwordGold", "KnifeGold" };
		internal static readonly string[] DeepNorthRanged = { "BowGold", "CrossbowGold" };

		/// <summary>
		/// Checks whether an item is a tool, which a PC or NPC Dvergr drops as it dies, rather than a weapon it fights with
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		internal static bool IsTool(ItemDrop.ItemData item)
		{
			if (item == null || item.m_dropPrefab == null)
			{
				return(false);
			}
			return(IsTool(PrefabNames.Of(item.m_dropPrefab), item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Tool, VikingCore.IsPickaxe(item), CityGear.Chops(item)));
		}

		/// <summary>
		/// Checks whether an item is a tool - what the game counts as one, like a hammer or hoe, a pickaxe, a scythe or
		/// butcher knife, or an axe that isn't one of the weapons a Dvergr starts with
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="toolType">Whether the game counts it as a tool</param>
		/// <param name="pickaxe">Whether it's a pickaxe</param>
		/// <param name="chops">Whether it chops trees</param>
		/// <returns>True when it is</returns>
		internal static bool IsTool(string prefab, bool toolType, bool pickaxe, bool chops)
		{
			if (toolType || pickaxe || CityTools.KeptAsTool(CityTools.SmithyChest, prefab))
			{
				return(true);
			}
			return(chops && System.Array.IndexOf(MistlandsMelee, prefab) < 0 && System.Array.IndexOf(AshlandsMelee, prefab) < 0 && System.Array.IndexOf(DeepNorthMelee, prefab) < 0);
		}

		/// <summary>
		/// The Dvergr's own beds - Dvergr Build Pieces' and the one in the Dvergr's towns it's made from
		/// </summary>
		private static readonly HashSet<int> Beds = new HashSet<int> { "DvergrWoodBed".GetStableHashCode(), DvergrBed.PropPrefab.GetStableHashCode() };

		/// <summary>
		/// Checks whether a viking sleeps in beds of a kind - a PC or NPC Dvergr only in a Dvergr's bed, and any other
		/// viking only in the rest
		/// </summary>
		/// <param name="dvergr">Whether it's a PC or NPC Dvergr</param>
		/// <param name="bed">The bed's prefab hash</param>
		/// <returns>True when it does</returns>
		internal static bool SleepsIn(bool dvergr, int bed)
		{
			return(Beds.Contains(bed) == dvergr);
		}

		/// <summary>
		/// Checks whether a biome is past the Mistlands, by VikingGear's order - the Ashlands or the Deep North, whose
		/// Dvergr mages cast every kind of magic
		/// </summary>
		/// <param name="biome">The biome's index</param>
		/// <returns>True when it is</returns>
		internal static bool PastMistlands(int biome)
		{
			return(biome > VikingGear.IndexOf(Heightmap.Biome.Mistlands));
		}

		/// <summary>
		/// Checks whether a PC or NPC Dvergr, or its corpse, is from a biome past the Mistlands
		/// </summary>
		/// <param name="zdo">Its ZDO, or null</param>
		/// <returns>True when it is</returns>
		public static bool PastMistlands(ZDO zdo)
		{
			return(PastMistlands(Home(zdo)));
		}

		/// <summary>
		/// Checks whether a biome is the Deep North
		/// </summary>
		/// <param name="biome">The biome's index</param>
		/// <returns>True when it is</returns>
		internal static bool OfDeepNorth(int biome)
		{
			return(biome == VikingGear.IndexOf(Heightmap.Biome.DeepNorth));
		}

		/// <summary>
		/// Gets the biome a PC or NPC Dvergr, or its corpse, is from (see HomeKey)
		/// </summary>
		/// <param name="zdo">Its ZDO, or null</param>
		/// <returns>The biome's index, the Mistlands' for one with none noted</returns>
		public static int Home(ZDO zdo)
		{
			int mistlands = VikingGear.IndexOf(Heightmap.Biome.Mistlands);
			return((zdo != null) ? HomeOf(zdo.GetInt(HomeKey, mistlands)) : mistlands);
		}

		/// <summary>
		/// Gets the biome a PC or NPC Dvergr is rolled for - the one it comes from from the Mistlands on, and the Mistlands
		/// for one from any easier biome
		/// </summary>
		/// <param name="biome">The index of the biome it comes from</param>
		/// <returns>The biome's index</returns>
		internal static int HomeOf(int biome)
		{
			return(Mathf.Clamp(biome, VikingGear.IndexOf(Heightmap.Biome.Mistlands), VikingGear.Biomes.Length - 1));
		}

		/// <summary>
		/// Gets the health a PC or NPC Dvergr has with no stars
		/// </summary>
		/// <param name="home">The index of the biome it's from</param>
		/// <returns>The health</returns>
		internal static float HealthOf(int home)
		{
			if (OfDeepNorth(home))
			{
				return(DeepNorthHealth);
			}
			return(PastMistlands(home) ? AshlandsHealth : Health);
		}

		/// <summary>
		/// Gets the melee weapons a PC Dvergr may carry
		/// </summary>
		/// <param name="home">The index of the biome it's from</param>
		/// <returns>The weapons' prefab names</returns>
		internal static string[] MeleeOf(int home)
		{
			if (OfDeepNorth(home))
			{
				return(DeepNorthMelee);
			}
			return(PastMistlands(home) ? AshlandsMelee : MistlandsMelee);
		}

		/// <summary>
		/// Gets the bows and crossbows a PC Dvergr may carry
		/// </summary>
		/// <param name="home">The index of the biome it's from</param>
		/// <returns>The weapons' prefab names</returns>
		internal static string[] RangedOf(int home)
		{
			if (OfDeepNorth(home))
			{
				return(DeepNorthRanged);
			}
			return(PastMistlands(home) ? AshlandsRanged : MistlandsRanged);
		}

		/// <summary>
		/// Notes the biome a PC or NPC Dvergr being rolled is from (see HomeOf), and picks the color of an NPC Dvergr's
		/// robe or dress by the biome it comes from, or of a PC Dvergr's suit, each as likely
		/// </summary>
		/// <param name="zdo">Its ZDO, marked with its look (see Key)</param>
		/// <param name="origin">The index of the biome it comes from, which may be easier than the Mistlands</param>
		public static void NoteHome(ZDO zdo, int origin)
		{
			int home = HomeOf(origin);
			zdo.Set(HomeKey, home);
			int mark = zdo.GetInt(Key, 0);
			if (mark == Haldor)
			{
				zdo.Set(ColorKey, HaldorRobe.Pick(origin, Random.value));
			}
			else if (mark == Hildir)
			{
				zdo.Set(ColorKey, DvergrTraderDress.Pick(origin, Random.value));
			}
			else if (mark == Man || mark == Woman)
			{
				zdo.Set(ColorKey, (OfDeepNorth(home) ? DvergrDyes.Pick(Random.value) : DvergrDyes.PickMuted(VikingGear.Biomes[home].Biome, Random.value)));
			}
		}

		/// <summary>
		/// Decides what a new PC or NPC Dvergr looks like, a man or a woman as likely, and gives it a Dvergr's name, on the
		/// client that just made it - one already decided is left as it is
		/// </summary>
		/// <param name="view">Its net view, or one with no ZDO for its prefab</param>
		/// <param name="npc">Whether it's an NPC Dvergr</param>
		public static void MakeIfNew(ZNetView view, bool npc)
		{
			ZDO zdo = ((view != null) ? view.GetZDO() : null);
			if (zdo == null || !view.IsOwner() || HasLook(zdo))
			{
				return;
			}
			bool woman = (Random.value < 0.5f);
			zdo.Set(Key, MarkFor(woman, npc));
			VikingNames.Preset(zdo, DvergrNames.Pick((woman ? DvergrNames.WomenNames : DvergrNames.Names), TakenNames(), Random.value));
		}

		/// <summary>
		/// Gets the look a PC or NPC Dvergr is marked with (see Key)
		/// </summary>
		/// <param name="woman">Whether it's a woman</param>
		/// <param name="npc">Whether it's an NPC Dvergr</param>
		/// <returns>The mark</returns>
		internal static int MarkFor(bool woman, bool npc)
		{
			if (npc)
			{
				return(woman ? Hildir : Haldor);
			}
			return(woman ? Woman : Man);
		}

		/// <summary>
		/// Gathers the names of the PC and NPC Dvergr loaded on this client
		/// </summary>
		/// <returns>The names</returns>
		private static HashSet<string> TakenNames()
		{
			HashSet<string> taken = new HashSet<string>();
			foreach (Character character in Character.GetAllCharacters())
			{
				if (VikingCore.IsVillageDvergr(character))
				{
					VikingNames.ReadRaw(character.m_nview.GetZDO(), out string name, out string _);
					taken.Add(name);
				}
			}
			return(taken);
		}

		/// <summary>
		/// Checks whether a viking is a PC or NPC Dvergr
		/// </summary>
		/// <param name="zdo">The viking's ZDO, or null</param>
		/// <returns>True when it is</returns>
		public static bool Is(ZDO zdo)
		{
			return(zdo != null && VikingCore.IsVillageDvergrPrefab(zdo.GetPrefab()));
		}

		/// <summary>
		/// Checks whether a viking or a corpse is marked with the look of a PC or NPC Dvergr (see Key)
		/// </summary>
		/// <param name="zdo">Its ZDO, or null</param>
		/// <returns>True when it is</returns>
		public static bool HasLook(ZDO zdo)
		{
			return(zdo != null && zdo.GetInt(Key, 0) != 0);
		}

		/// <summary>
		/// Gets the player's model a PC or NPC Dvergr is rolled with, which its voice goes by
		/// </summary>
		/// <param name="mark">What Key holds</param>
		/// <returns>1 for a woman, 0 for a man, or -1 for anyone who isn't a PC or NPC Dvergr</returns>
		internal static int ModelOf(int mark)
		{
			if (mark == Woman || mark == Hildir)
			{
				return(1);
			}
			return((mark == Man || mark == Haldor) ? 0 : -1);
		}

		/// <summary>
		/// Works out a PC or NPC Dvergr's max health - multiplied by its stars like any creature's
		/// </summary>
		/// <param name="health">Its health with no stars (see HealthOf)</param>
		/// <param name="level">Its level, 1 with no stars</param>
		/// <returns>The max health</returns>
		internal static float MaxHealth(float health, int level)
		{
			return(health * Mathf.Max(1, level));
		}

		/// <summary>
		/// Gives a PC or NPC Dvergr's corpse its look, marked in the corpse's ZDO so every client's has it
		/// </summary>
		/// <param name="dying">The viking</param>
		/// <param name="ragdoll">Its corpse, just made by this client</param>
		public static void DressCorpse(Character dying, Ragdoll ragdoll)
		{
			ZDO zdo = ((dying != null && dying.m_nview != null) ? dying.m_nview.GetZDO() : null);
			ZDO corpse = ((ragdoll != null && ragdoll.m_nview != null) ? ragdoll.m_nview.GetZDO() : null);
			if (!Is(zdo) || corpse == null)
			{
				return;
			}
			corpse.Set(Key, zdo.GetInt(Key, 0));
			corpse.Set(ColorKey, zdo.GetInt(ColorKey, 0));
			corpse.Set(HomeKey, Home(zdo));
			corpse.Set(PCDvergrMage.Key, PCDvergrMage.Of(zdo));
			corpse.Set(ZDOVars.s_level, dying.GetLevel());
			PCDvergrLook.Attach(ragdoll.gameObject);
		}
	}
}
