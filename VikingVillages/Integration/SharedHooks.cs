using System.Collections.Generic;
using VikingVillages;

namespace Kriona.Vikings
{
	/// <summary>
	/// What Viking Villages adds to each world once its PC viking's prefab is in - the NPC viking's, dvergr viking's, PC
	/// Dvergr's and NPC Dvergr's prefabs, and the Ashlands' Dvergr mage's
	/// </summary>
	internal static partial class VikingPrefabPatch
	{
		/// <summary>
		/// Adds the NPC viking's, dvergr viking's, PC and NPC Dvergr's and Ashlands mage's prefabs once the PC viking's is in
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		static partial void AfterRegister(ZNetScene scene)
		{
			VikingCore.RegisterNPC(scene);
			VikingCore.RegisterDvergr(scene);
			VikingCore.RegisterPCDvergr(scene);
			VikingCore.RegisterNPCDvergr(scene);
			AshlandsMage.Register(scene);
		}
	}

	/// <summary>
	/// What Viking Villages adds that's held back in a world whose server doesn't have it
	/// </summary>
	internal static partial class CommandGuard
	{
		/// <summary>
		/// Names its console commands, all starting "vv_", the anchor of a village a player started, the Viking ward,
		/// the PC, NPC and dvergr vikings, the PC and NPC Dvergr, and the Ashlands' Dvergr mage with its spells - it has no raids of its own
		/// </summary>
		/// <param name="commandPrefixes">The starts of its commands' names, added to</param>
		/// <param name="prefabs">Its prefabs and items, added to</param>
		/// <param name="raids">Its raids, added to</param>
		static partial void AddOwned(List<string> commandPrefixes, List<string> prefabs, List<string> raids)
		{
			commandPrefixes.Add("vv_");
			if (VikingCore.OwnPrefabName().Length > 0)
			{
				prefabs.Add(VikingCore.OwnPrefabName());
			}
			prefabs.Add(VillageFounding.PrefabName);
			prefabs.Add(CityAnchor.PrefabName);
			prefabs.Add(CityGround.PrefabName);
			prefabs.Add(VikingWard.PrefabName);
			prefabs.Add(VikingCore.NPCPrefabName);
			prefabs.Add(VikingCore.DvergrPrefabName);
			prefabs.Add(VikingCore.PCDvergrPrefabName);
			prefabs.Add(VikingCore.NPCDvergrPrefabName);
			prefabs.AddRange(AshlandsMage.Names());
		}
	}

	/// <summary>
	/// What Viking Villages forgets as it leaves a world
	/// </summary>
	internal static partial class ServerCheck
	{
		/// <summary>
		/// Forgets what was noted in the world - the villages' timers, what was read from them and the server's answers
		/// about them, which are by the world's ZDOs, the training dummies and who spars with them, the dvergr outposts
		/// players were near, and how the crops grow and which do the villages good
		/// </summary>
		static partial void OnLeave()
		{
			VillageSwitch.ForgetNoted();
		}
	}
}
