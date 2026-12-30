using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;
using VikingVillages;

namespace Kriona.Vikings
{
	/// <summary>
	/// What only a PC Dvergr's core does - its prefab, how it's rolled up and what it drops - since it lives, works and
	/// fights with a PC viking's otherwise
	/// </summary>
	internal partial class VikingCore
	{
		/// <summary>
		/// The PC Dvergr's prefab, once it's built
		/// </summary>
		private static GameObject pcDvergrPrefab;

		/// <summary>
		/// Adds the PC Dvergr's prefab to a world's prefabs, building it the first time, with its Dvergr kept out of the
		/// world while the mod is turned off (see HiddenPrefabs)
		/// </summary>
		/// <param name="scene">The world's ZNetScene, as it wakes</param>
		public static void RegisterPCDvergr(ZNetScene scene)
		{
			if (pcDvergrPrefab == null)
			{
				pcDvergrPrefab = BuildPrefab<PCDvergrBody, PCVikingAI>(scene, PCDvergrPrefabName, Character.Faction.Dverger, (GameObject viking, MonsterAI ai) => FinishVillageDvergr(scene, viking, ai));
			}
			if (pcDvergrPrefab == null)
			{
				VikingMod.Log.LogWarning("Couldn't build the PC Dvergr - the Player or Draugr prefab is missing");
				return;
			}
			AddToScene(scene, pcDvergrPrefab);
			HiddenPrefabs.Hide(VikingMod.Guid, PCDvergrPrefabName);
		}

		/// <summary>
		/// Sets up what only a PC or NPC Dvergr's prefab has - everything a PC viking's does (see FinishPC), and the
		/// game's Dvergr's name and drops
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="viking">The prefab</param>
		/// <param name="ai">Its AI</param>
		private static void FinishVillageDvergr(ZNetScene scene, GameObject viking, MonsterAI ai)
		{
			FinishPC(viking, ai);
			GameObject source = scene.GetPrefab(DvergrSourcePrefab);
			if (source == null)
			{
				return;
			}
			viking.GetComponent<Character>().m_name = source.GetComponent<Character>().m_name;
			AddDvergrDrops(source, viking);
		}

		/// <summary>
		/// Has a prefab drop what the game's Dvergr do as it dies - its coins, black marble, soft tissue and trophy
		/// </summary>
		/// <param name="source">The game's Dvergr's prefab</param>
		/// <param name="viking">The prefab given its drops</param>
		private static void AddDvergrDrops(GameObject source, GameObject viking)
		{
			CharacterDrop drops = source.GetComponent<CharacterDrop>();
			if (drops != null)
			{
				CopyFields(typeof(CharacterDrop), drops, viking.AddComponent<CharacterDrop>());
			}
		}

		/// <summary>
		/// Finds the biome a new PC or NPC Dvergr comes from - the one a traveler or an envoy is from, or it's spawned for or
		/// in, which may be easier than the Mistlands
		/// </summary>
		/// <returns>The biome's index</returns>
		private int DvergrOrigin()
		{
			ZDO zdo = nview.GetZDO();
			if (Envoy.Is(zdo))
			{
				return(Envoy.HomeIndex(zdo.GetInt(Envoy.BiomeKey, -1)));
			}
			int mistlands = VikingGear.IndexOf(Heightmap.Biome.Mistlands);
			int from = (Traveler.Is(zdo) ? zdo.GetInt(Traveler.OriginKey, mistlands) : VikingGear.IndexOf(WorldGenerator.instance.GetBiome(transform.position)));
			return(VikingSpawnCommand.BiomeFor(zdo, from));
		}

		/// <summary>
		/// Finds the biome a new PC or NPC Dvergr is rolled for - the one it comes from, and the Mistlands for any easier
		/// biome (see PCDvergr.HomeOf)
		/// </summary>
		/// <returns>The biome's index</returns>
		private int DvergrHome()
		{
			return(PCDvergr.HomeOf(DvergrOrigin()));
		}

		/// <summary>
		/// Starts rolling up a PC or NPC Dvergr - a man or a woman by its look, with the game's Dvergr's health of its
		/// biome, no skills or forsaken power - and notes the biome it's from (see PCDvergr.HomeKey) and which of the
		/// game's Dvergr it rises as with Zombie Apocalypse
		/// </summary>
		/// <param name="index">The index of its biome</param>
		/// <returns>Its data</returns>
		private VikingData RollDvergrData(int index)
		{
			ZDO zdo = nview.GetZDO();
			bool pastMistlands = PCDvergr.PastMistlands(index);
			int mage = PCDvergrMage.Of(zdo);
			PCDvergr.NoteHome(zdo, DvergrOrigin());
			VikingData rolled = VikingGear.RollData(index);
			VikingGear.SetModel(rolled, Mathf.Max(0, VikingNames.PresetModel(zdo)));
			rolled.MaxHealth = PCDvergr.HealthOf(index);
			rolled.Skills.Clear();
			rolled.Skill = 0f;
			rolled.Power = 0;
			if (mage != PCDvergrMage.None)
			{
				zdo.Set(DvergrRisesKey, PCDvergrMage.GameMage(mage, pastMistlands).GetStableHashCode());
			}
			else if (pastMistlands)
			{
				// The game's own rogue of the Deep North is a prisoner, named as one, so one from there rises as the Ashlands'
				zdo.Set(DvergrRisesKey, AshlandsMage.RoguePrefab.GetStableHashCode());
			}
			return(rolled);
		}

		/// <summary>
		/// Rolls a new PC Dvergr's look, health and gear for the biome it comes from (see DvergrHome) - a melee weapon and
		/// a bow or crossbow of that biome's with ammo that never runs out, and a shield beside a one-handed weapon, or a
		/// mage's staff in place of them, then a hammer, a wisp light in the Mistlands, a little food for its wounds and its
		/// meads
		/// </summary>
		private void GeneratePCDvergr()
		{
			ZDO zdo = nview.GetZDO();
			int index = DvergrHome();
			bool pastMistlands = PCDvergr.PastMistlands(index);
			VikingData rolled = RollDvergrData(index);
			Inventory gear = new Inventory(ZombiePrefabName, null, rolled.Width, rolled.Height);
			int mage = PCDvergrMage.Of(zdo);
			if (mage != PCDvergrMage.None)
			{
				ItemDrop.ItemData staff = AddOneOf(gear, new[] { PCDvergrMage.Staff(mage, pastMistlands) });
				if (staff != null)
				{
					rolled.WeaponSlot = staff.m_gridPos;
				}
			}
			else
			{
				AddRogueWeapons(gear, rolled, index);
			}
			VikingHammers.Give(zdo, gear, index, Random.value);
			if (!pastMistlands)
			{
				VikingGear.AddWisp(gear);
			}
			Traveler.AddHook(zdo, gear);
			VikingStartFood.Pack(gear, VikingStartFood.FoodsFor(index), VikingStartFood.CarriedMin, VikingStartFood.CarriedMax);
			gear.AddItem(DvergrMead, 1, 1, 0, 0L, "", false);
			gear.AddItem(CityBrewing.PoisonMead, 1, 1, 0, 0L, "", false);
			SaveGenerated(rolled, gear);
			if (TestLog.On)
			{
				Plugin.Log.LogInfo("New PC Dvergr: " + TestLog.Name(humanoid) + ((mage != PCDvergrMage.None) ? ", a mage like " + PCDvergrMage.GameMage(mage, pastMistlands) : "") + ", rolled up for the " + VikingGear.Biomes[index].Biome);
			}
		}

		/// <summary>
		/// Adds a rogue's weapons to the gear of a PC Dvergr being rolled - a melee weapon and a bow or crossbow with its
		/// ammo, and a shield beside a one-handed weapon
		/// </summary>
		/// <param name="gear">Its inventory</param>
		/// <param name="rolled">Its data, given the melee weapon's slot</param>
		/// <param name="index">The index of its biome</param>
		private static void AddRogueWeapons(Inventory gear, VikingData rolled, int index)
		{
			ItemDrop.ItemData melee = AddOneOf(gear, PCDvergr.MeleeOf(index));
			ItemDrop.ItemData ranged = AddOneOf(gear, PCDvergr.RangedOf(index));
			if (melee != null)
			{
				rolled.WeaponSlot = melee.m_gridPos;
			}
			if (ranged != null)
			{
				AddOneOf(gear, VikingGear.AmmoFor(index, ranged));
			}
			if (melee == null || !melee.IsTwoHanded())
			{
				string[] shields = VikingGear.Get(index).Shields;
				VikingGear.AddWorn(gear, shields[Random.Range(0, shields.Length)]);
			}
			// With Zombie Apocalypse, its weapons may be silver-lined and its bow come with silver arrows
			VikingSilver.Arm(gear, index);
		}

		/// <summary>
		/// Finds the staff a PC Dvergr mage holds in place of a weapon (see PCDvergrMage.Staff)
		/// </summary>
		/// <param name="staff">Set to the staff, or left as it is for anyone else</param>
		partial void MageStaff(ref ItemDrop.ItemData staff)
		{
			if (PCDvergrMage.Is(humanoid))
			{
				staff = humanoid.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => item.m_dropPrefab != null && PCDvergrMage.IsStaff(item.m_dropPrefab.name) && !VikingItems.IsCarried(item));
			}
		}

		/// <summary>
		/// Adds one of a list of items to a viking's gear being rolled, each as likely, leaving out any the game doesn't
		/// have - a stack of ammo, or a single weapon
		/// </summary>
		/// <param name="gear">Its inventory</param>
		/// <param name="names">The items' prefab names</param>
		/// <returns>The item, or null when none could be added</returns>
		private static ItemDrop.ItemData AddOneOf(Inventory gear, IEnumerable<string> names)
		{
			List<ItemDrop.ItemData> items = new List<ItemDrop.ItemData>();
			foreach (string name in names)
			{
				ItemDrop.ItemData item = VikingGear.MakeItem(name, 1, VikingGear.AmmoStack);
				if (item != null)
				{
					items.Add(item);
				}
			}
			ItemDrop.ItemData picked = ((items.Count > 0) ? items[Random.Range(0, items.Count)] : null);
			return((picked != null && gear.AddItem(picked)) ? picked : null);
		}
	}
}
