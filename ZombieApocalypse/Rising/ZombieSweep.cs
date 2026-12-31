using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace ZombieApocalypse
{
	/// <summary>
	/// Removes the zombies and the mod's other objects from the world for good while the mod is off - on the server,
	/// over every ZDO the world has, loaded or not - leaving a player's things that a tombstone zombie viking or their
	/// rising corpse carried in a tombstone of the player's
	/// </summary>
	/// <remarks>
	/// The sweep runs once the mod is turned off in a world, and once a world starts while it's off, on the next
	/// update after either, so the world's ZDOs are loaded and ObjectDB can read the items. The server's destroys reach
	/// every client, which does nothing itself. A zombie whose things can't all be read or put in a tombstone is kept,
	/// hidden (see HiddenZombies), and logged, so a player's things are never lost. Nothing comes back when the mod is
	/// turned on again
	/// </remarks>
	internal static class ZombieSweep
	{
		/// <summary>
		/// What becomes of a ZDO in the sweep
		/// </summary>
		internal enum Fate
		{
			Keep,
			Remove,
			Tombstone
		}

		/// <summary>
		/// How far above a zombie's position its tombstone is placed, about where a player's middle is, since the
		/// tombstone falls to the ground
		/// </summary>
		private const float TombstoneHeight = 1f;

		/// <summary>
		/// Whether a sweep is waiting for the next update
		/// </summary>
		private static bool pending;

		/// <summary>
		/// Has the server sweep the world on the next update, when the mod is still off then
		/// </summary>
		public static void Request()
		{
			pending = true;
		}

		/// <summary>
		/// Sweeps the world once one has been asked for, the mod is still off and the world is ready - on the server
		/// only, a client dropping the request
		/// </summary>
		public static void Update()
		{
			if (!pending)
			{
				return;
			}
			if (ModSwitch.IsOn)
			{
				pending = false;
				return;
			}
			if (ZNet.instance == null || ZDOMan.instance == null || ZNetScene.instance == null || ObjectDB.instance == null || Game.instance == null)
			{
				return;
			}
			pending = false;
			if (ZNet.instance.IsServer())
			{
				Sweep();
			}
		}

		/// <summary>
		/// Decides what becomes of a ZDO
		/// </summary>
		/// <param name="ownPrefab">Whether it's one of the mod's own prefabs - the zombie viking, the poison cloud or a
		/// spell's projectile or effect</param>
		/// <param name="markable">Whether its prefab is a creature or a corpse</param>
		/// <param name="zombie">Whether it's marked as a zombie or a zombie's corpse</param>
		/// <param name="rising">Whether it's a corpse marked to rise</param>
		/// <param name="risen">Whether that corpse's zombie has already risen, taking its things with it</param>
		/// <param name="carriesPlayerThings">Whether it holds a player's things (see VikingCore.CarriesPlayerThings)</param>
		/// <returns>Keep for anything the mod didn't make, Tombstone for a zombie or corpse holding a player's things,
		/// and Remove for the rest</returns>
		internal static Fate Choose(bool ownPrefab, bool markable, bool zombie, bool rising, bool risen, bool carriesPlayerThings)
		{
			if (!ownPrefab && !(markable && (zombie || rising)))
			{
				return(Fate.Keep);
			}
			if (carriesPlayerThings && !(rising && risen))
			{
				return(Fate.Tombstone);
			}
			return(Fate.Remove);
		}

		/// <summary>
		/// Counts the items in an inventory saved by Inventory.Save, without loading them
		/// </summary>
		/// <param name="bytes">The saved inventory, or null</param>
		/// <returns>How many items it holds, or -1 when it can't be read or is in a format older than Inventory.Save
		/// writes now</returns>
		internal static int SavedItemCount(byte[] bytes)
		{
			if (bytes == null || bytes.Length < 6)
			{
				return(-1);
			}
			ZPackage pkg = new ZPackage(bytes);
			int version = pkg.ReadInt();
			if (version < (int)Version.Item.Smaller)
			{
				return(-1);
			}
			return(pkg.ReadUShort());
		}

		/// <summary>
		/// Goes through every ZDO of the world, removing the zombies, their corpses and the mod's own objects, and
		/// leaving a tombstone for each that holds a player's things
		/// </summary>
		private static void Sweep()
		{
			HashSet<int> own = new HashSet<int> { VikingCore.ZombiePrefabHash, PoisonCloud.PrefabHash };
			foreach (string name in RamSounds.PrefabNames())
			{
				own.Add(name.GetStableHashCode());
			}
			foreach (string name in SpiritSpells.PrefabNames())
			{
				own.Add(name.GetStableHashCode());
			}
			int removed = 0;
			int graves = 0;
			int kept = 0;
			foreach (ZDO zdo in new List<ZDO>(ZDOMan.instance.m_objectsByID.Values))
			{
				int prefab = zdo.GetPrefab();
				bool rising = (zdo.GetLong(ZombieState.RiseAtKey) != 0L);
				Fate fate = Choose(own.Contains(prefab), HiddenZombies.IsMarkable(prefab), zdo.GetBool(ZombieState.ZombieKey), rising, rising && !zdo.GetZDOID(ZombieState.ZombieIdKey).IsNone(), VikingCore.CarriesPlayerThings(zdo));
				if (fate == Fate.Keep)
				{
					continue;
				}
				if (fate == Fate.Tombstone)
				{
					if (!LeaveTombstone(zdo))
					{
						kept++;
						continue;
					}
					graves++;
				}
				Destroy(zdo);
				removed++;
			}
			if (removed > 0 || kept > 0)
			{
				Plugin.Log.LogInfo("Removed " + removed + " zombies, corpses and poison clouds or spells while turned off, leaving " + graves + " tombstones with players' things" + ((kept > 0) ? ", and kept " + kept + " hidden whose things couldn't be put in a tombstone" : ""));
			}
		}

		/// <summary>
		/// Leaves a tombstone of the player's holding the things a zombie or corpse carries for them, where it is,
		/// building the tombstone's ZDO the way the game's own death makes one, since its zone may not be loaded
		/// </summary>
		/// <remarks>
		/// Follows Player.CreateTombStone, which spawns the player prefab's m_tombstone and fills its container with
		/// Inventory.MoveInventoryToGrave, then TombStone.Setup for its owner's name and ID - with ZNetView.Awake for
		/// what a new object's ZDO is given, Container.Save for its items and Container.Awake and TombStone.Awake for
		/// what their owner writes first, the default items marked as added and the time of death and spawn point
		/// </remarks>
		/// <param name="zdo">The zombie's or corpse's ZDO</param>
		/// <returns>True when the tombstone was made or there was nothing to put in one, false when the things can't
		/// all be read or the tombstone can't be made, so the zombie is kept</returns>
		private static bool LeaveTombstone(ZDO zdo)
		{
			if (!VikingCore.ReadPlayerThings(zdo, out VikingData data, out Inventory items))
			{
				Plugin.Log.LogWarning("Kept the zombie " + zdo.m_uid + " at " + Coords.Of(zdo.GetPosition()) + " hidden - the player's things it carries couldn't all be read");
				return(false);
			}
			if (items.NrOfItems() == 0)
			{
				return(true);
			}
			Player player = ((Game.instance.m_playerPrefab != null) ? Game.instance.m_playerPrefab.GetComponent<Player>() : null);
			GameObject tombstone = ((player != null) ? player.m_tombstone : null);
			ZNetView view = ((tombstone != null) ? tombstone.GetComponent<ZNetView>() : null);
			if (view == null)
			{
				Plugin.Log.LogWarning("Kept the zombie " + zdo.m_uid + " hidden - the player's tombstone prefab is missing");
				return(false);
			}
			int hash = tombstone.name.GetStableHashCode();
			Vector3 position = zdo.GetPosition() + Vector3.up * TombstoneHeight;
			ZPackage pkg = new ZPackage();
			items.Save(pkg);
			ZDO grave = ZDOMan.instance.CreateNewZDO(position, hash);
			grave.Persistent = view.m_persistent;
			grave.Type = view.m_type;
			grave.Distant = view.m_distant;
			grave.SetPrefab(hash);
			grave.SetRotation(zdo.GetRotation());
			grave.Set(ZDOVars.s_items, pkg.GetArray());
			grave.Set(ZDOVars.s_addedDefaultItems, true);
			grave.Set(ZDOVars.s_ownerName, data.Name);
			grave.Set(ZDOVars.s_owner, data.PlayerId);
			grave.Set(ZDOVars.s_timeOfDeath, ZNet.instance.GetTime().Ticks);
			grave.Set(ZDOVars.s_spawnPoint, position);
			Plugin.Log.LogInfo("Left " + data.Name + "'s things from a tombstone zombie viking in a tombstone at " + Coords.Of(position));
			return(true);
		}

		/// <summary>
		/// Destroys a ZDO the way the game's server destroys an abandoned one, taking it over first so the destroy is
		/// sent to every client
		/// </summary>
		/// <param name="zdo">The ZDO</param>
		private static void Destroy(ZDO zdo)
		{
			zdo.SetOwner(ZDOMan.GetSessionID());
			ZDOMan.instance.DestroyZDO(zdo);
		}
	}
}
