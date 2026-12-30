using Kriona.Shared;
using UnityEngine;
using VikingVillages;

namespace Kriona.Vikings
{
	/// <summary>
	/// What only an NPC Dvergr's core does - its prefab and how it's rolled up - since it lives and works with an NPC
	/// viking's otherwise
	/// </summary>
	internal partial class VikingCore
	{
		/// <summary>
		/// The NPC Dvergr's prefab, once it's built
		/// </summary>
		private static GameObject npcDvergrPrefab;

		/// <summary>
		/// Adds the NPC Dvergr's prefab to a world's prefabs, building it the first time, with its Dvergr kept out of the
		/// world while the mod is turned off (see HiddenPrefabs)
		/// </summary>
		/// <param name="scene">The world's ZNetScene, as it wakes</param>
		public static void RegisterNPCDvergr(ZNetScene scene)
		{
			if (npcDvergrPrefab == null)
			{
				npcDvergrPrefab = BuildPrefab<NPCDvergrBody, NPCVikingAI>(scene, NPCDvergrPrefabName, Character.Faction.Dverger, (GameObject viking, MonsterAI ai) => FinishVillageDvergr(scene, viking, ai));
			}
			if (npcDvergrPrefab == null)
			{
				VikingMod.Log.LogWarning("Couldn't build the NPC Dvergr - the Player or Draugr prefab is missing");
				return;
			}
			AddToScene(scene, npcDvergrPrefab);
			HiddenPrefabs.Hide(VikingMod.Guid, NPCDvergrPrefabName);
		}

		/// <summary>
		/// Rolls a new NPC Dvergr's look, health and gear for the biome it comes from (see DvergrHome) - an NPC viking's
		/// knife of that biome, maybe silver-lined with Zombie Apocalypse, a hammer, a wisp light in the Mistlands, and a
		/// little food and a healing mead for its wounds
		/// </summary>
		private void GenerateNPCDvergr()
		{
			ZDO zdo = nview.GetZDO();
			int index = DvergrHome();
			VikingData rolled = RollDvergrData(index);
			Inventory gear = new Inventory(ZombiePrefabName, null, rolled.Width, rolled.Height);
			ItemDrop.ItemData knife = VikingGear.MakeItem(NPCVikings.KnifeFor(index), 1, 1);
			if (knife != null && gear.AddItem(knife))
			{
				rolled.WeaponSlot = knife.m_gridPos;
			}
			VikingSilver.Arm(gear, index);
			VikingHammers.Give(zdo, gear, index, Random.value);
			if (!PCDvergr.PastMistlands(index))
			{
				VikingGear.AddWisp(gear);
			}
			Traveler.AddHook(zdo, gear);
			VikingStartFood.Pack(gear, VikingStartFood.FoodsFor(index), VikingStartFood.CarriedMin, VikingStartFood.CarriedMax);
			gear.AddItem(DvergrMead, 1, 1, 0, 0L, "", false);
			SaveGenerated(rolled, gear);
			if (TestLog.On)
			{
				Plugin.Log.LogInfo("New NPC Dvergr: " + TestLog.Name(humanoid) + ", rolled up for the " + VikingGear.Biomes[index].Biome);
			}
		}
	}
}
