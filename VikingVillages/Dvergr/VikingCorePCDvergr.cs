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
		/// Finds the biome a new PC or NPC Dvergr is rolled for - the Ashlands for one spawned for it, or a traveler from
		/// it, and otherwise the Mistlands (see PCDvergr.HomeOf)
		/// </summary>
		/// <returns>The biome's index</returns>
		private int DvergrHome()
		{
			ZDO zdo = nview.GetZDO();
			int mistlands = VikingGear.IndexOf(Heightmap.Biome.Mistlands);
			int from = (Traveler.Is(zdo) ? zdo.GetInt(Traveler.OriginKey, mistlands) : VikingGear.IndexOf(WorldGenerator.instance.GetBiome(transform.position)));
			return(PCDvergr.HomeOf(VikingSpawnCommand.BiomeFor(zdo, from)));
		}

		/// <summary>
		/// Starts rolling up a PC or NPC Dvergr - a man or a woman by its look, with the game's Dvergr's health of its
		/// biome, no skills or forsaken power - and notes which of the game's Dvergr it rises as with Zombie Apocalypse
		/// </summary>
		/// <param name="index">The index of its biome</param>
		/// <returns>Its data</returns>
		private VikingData RollDvergrData(int index)
		{
			ZDO zdo = nview.GetZDO();
			bool ashlands = PCDvergr.OfAshlands(index);
			VikingData rolled = VikingGear.RollData(index);
			VikingGear.SetModel(rolled, Mathf.Max(0, VikingNames.PresetModel(zdo)));
			rolled.MaxHealth = (ashlands ? PCDvergr.AshlandsHealth : PCDvergr.Health);
			rolled.Skills.Clear();
			rolled.Skill = 0f;
			rolled.Power = 0;
			if (ashlands)
			{
				zdo.Set(DvergrRisesKey, Envoy.AshlandsRoguePrefab.GetStableHashCode());
			}
			return(rolled);
		}

		/// <summary>
		/// Rolls a new PC Dvergr's look, health and gear for the biome it comes from (see DvergrHome) - a melee weapon and
		/// a bow or crossbow of that biome's with ammo that never runs out, a shield beside a one-handed weapon, a hammer,
		/// a wisp light in the Mistlands, a little food for its wounds and its meads
		/// </summary>
		private void GeneratePCDvergr()
		{
			ZDO zdo = nview.GetZDO();
			int index = DvergrHome();
			bool ashlands = PCDvergr.OfAshlands(index);
			VikingData rolled = RollDvergrData(index);
			Inventory gear = new Inventory(ZombiePrefabName, null, rolled.Width, rolled.Height);
			ItemDrop.ItemData melee = AddOneOf(gear, (ashlands ? PCDvergr.AshlandsMelee : PCDvergr.MistlandsMelee));
			ItemDrop.ItemData ranged = AddOneOf(gear, (ashlands ? PCDvergr.AshlandsRanged : PCDvergr.MistlandsRanged));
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
			VikingHammers.Give(zdo, gear, index, Random.value);
			if (!ashlands)
			{
				VikingGear.AddWisp(gear);
			}
			VikingStartFood.Pack(gear, VikingStartFood.FoodsFor(index), VikingStartFood.CarriedMin, VikingStartFood.CarriedMax);
			gear.AddItem(DvergrMead, 1, 1, 0, 0L, "", false);
			gear.AddItem(CityBrewing.PoisonMead, 1, 1, 0, 0L, "", false);
			SaveGenerated(rolled, gear);
			if (TestLog.On)
			{
				Plugin.Log.LogInfo("New PC Dvergr: " + TestLog.Name(humanoid) + ", rolled up for the " + VikingGear.Biomes[index].Biome);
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
