using System.Collections.Generic;
using Kriona.Shared;
using ZombieApocalypse;

namespace Kriona.Vikings
{
	/// <summary>
	/// What Zombie Apocalypse adds to each world once its zombie viking prefab is in - its poison cloud, ram
	/// sound and spirit spell prefabs, the zombie viking in the draugr's body piles, and the message that a viking has
	/// used a forsaken power
	/// </summary>
	/// <remarks>
	/// The prefabs go in whether or not the mod is on, so a server never drops their objects as unknown - while the mod
	/// is off they're kept out of the world (see HiddenPrefabs) until the server removes them (see ZombieSweep). The
	/// body piles only get the viking while the mod is on, and get it when it's turned on
	/// </remarks>
	internal static partial class VikingPrefabPatch
	{
		/// <summary>
		/// Adds the mod's other prefabs and messages once the zombie viking's prefab is in
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		static partial void AfterRegister(ZNetScene scene)
		{
			PoisonCloud.Register(scene);
			RamSounds.Register(scene);
			SpiritSpells.Register(scene);
			HiddenPrefabs.Hide(VikingMod.Guid, PoisonCloud.PrefabName);
			foreach (string name in RamSounds.PrefabNames())
			{
				HiddenPrefabs.Hide(VikingMod.Guid, name);
			}
			foreach (string name in SpiritSpells.PrefabNames())
			{
				HiddenPrefabs.Hide(VikingMod.Guid, name);
			}
			if (ModSwitch.IsOn)
			{
				VikingSpawns.AddToBodyPiles(scene);
			}
			ZRoutedRpc.instance?.Register<long>(VikingCore.PowerRpc, VikingCore.OnPowerUsed);
		}
	}

	/// <summary>
	/// What Zombie Apocalypse adds that's held back in a world whose server doesn't have it
	/// </summary>
	internal static partial class CommandGuard
	{
		/// <summary>
		/// Names the zombie viking, the poison cloud, the zombie animals' sounds, the spirit spells and what they use, and the
		/// zombie viking raid - it has no console commands
		/// </summary>
		/// <param name="commandPrefixes">The starts of its commands' names, added to</param>
		/// <param name="prefabs">Its prefabs and items, added to</param>
		/// <param name="raids">Its raids, added to</param>
		static partial void AddOwned(List<string> commandPrefixes, List<string> prefabs, List<string> raids)
		{
			if (VikingCore.OwnPrefabName().Length > 0)
			{
				prefabs.Add(VikingCore.OwnPrefabName());
			}
			prefabs.Add(PoisonCloud.PrefabName);
			prefabs.AddRange(RamSounds.PrefabNames());
			prefabs.AddRange(SpiritSpells.Names());
			raids.Add(VikingRaid.EventName);
		}
	}

	/// <summary>
	/// What Zombie Apocalypse forgets as it leaves a world
	/// </summary>
	internal static partial class ServerCheck
	{
		/// <summary>
		/// Forgets the forsaken power's cooldown, which is in the world's time
		/// </summary>
		static partial void OnLeave()
		{
			VikingCore.ResetPowerCooldown();
		}
	}
}
