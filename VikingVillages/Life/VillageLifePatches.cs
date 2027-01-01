using HarmonyLib;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;
using UnityEngine.UI;

namespace VikingVillages
{
	/// <summary>
	/// Counts a chair a PC viking sits on, or holds on to like a boat's mast, as in use, so a player can't sit on
	/// it too and the two overlap - the game turning them away the way it does from a chair another player sits on
	/// </summary>
	[HarmonyPatch(typeof(Chair), nameof(Chair.IsInUse))]
	public static class VikingChairPatch
	{
		/// <summary>
		/// Marks the chair in use when a viking is on it
		/// </summary>
		/// <param name="__instance">The chair</param>
		/// <param name="__result">Whether it's in use</param>
		private static void Postfix(Chair __instance, ref bool __result)
		{
			if (!__result && __instance.m_attachPoint != null && VillageLife.VikingOn(__instance.m_attachPoint.position))
			{
				__result = true;
			}
		}
	}

	/// <summary>
	/// Listens for the village's calls for help, alarms and effects in each world - also while the mod is turned off,
	/// since an RPC can't be registered again once it's back on, with those that come in meanwhile dropped (see
	/// SwitchRpcs)
	/// </summary>
	[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
	[KeepPatched]
	public static class VillageSignalsPatch
	{
		/// <summary>
		/// Registers the village's RPCs once the world's routed RPC is up
		/// </summary>
		private static void Postfix()
		{
			SwitchRpcs.Track(VillageSignals.Register);
		}
	}

	/// <summary>
	/// Keeps PC vikings from picking fights with monsters that aren't a threat, or that are out in water too deep
	/// to fight them in, that enough of their fellows are already after (see VillageLife.LeavesToOthers), or that they'd
	/// let go of at once (see VillageLife.LetsGoOfTarget) - each goes after the nearest one it can fight instead, or
	/// none. A viking archer slightly prefers enemy archers (see VillageLife.NearestThreat)
	/// </summary>
	/// <remarks>
	/// A monster that attacks a viking is still fought, since the AI takes on its attacker without looking for an
	/// enemy, and so is one the vikings are called to help against
	/// </remarks>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.FindEnemy))]
	public static class CalmEnemyPatch
	{
		/// <summary>
		/// Swaps an enemy that isn't a threat for the nearest one that is, and an archer's pick for the threat it
		/// prefers
		/// </summary>
		/// <param name="__instance">The AI looking for an enemy</param>
		/// <param name="__result">The enemy it found, or null</param>
		private static void Postfix(BaseAI __instance, ref Character __result)
		{
			if (__result == null || !__instance.TryGetComponent(out VillageLife life) || !life.PicksFightsWithThreats())
			{
				return;
			}
			if (!life.PrefersArchers() && life.IsThreat(__result) && !life.OutOfReach(__result) && !life.LeavesToOthers(__result) && !life.LetsGoOfTarget(__result))
			{
				return;
			}
			__result = life.NearestThreat();
		}
	}

	/// <summary>
	/// Has right-clicking an item in an open viking's inventory make the viking take it off when it wears it, or put it
	/// on when it doesn't, rather than the player using it (see VikingInventory.Toggle) - unless its village doesn't
	/// welcome the player, when the inventory is only to look at (see ViewOnlyChests)
	/// </summary>
	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnRightClickItem))]
	public static class VikingInventoryRightClickPatch
	{
		/// <summary>
		/// Has the viking take the item off or put it on, and skips the game's use of it, in the viking's inventory
		/// </summary>
		/// <param name="__instance">The game's inventory window</param>
		/// <param name="grid">The grid clicked in</param>
		/// <param name="item">The item, or null</param>
		/// <returns>False in a viking's inventory, to skip the game's use</returns>
		private static bool Prefix(InventoryGui __instance, InventoryGrid grid, ItemDrop.ItemData item)
		{
			if (grid == null || !VikingInventory.IsVikingInventory(grid.GetInventory()))
			{
				return(true);
			}
			if (!ViewOnlyChests.Showing(__instance))
			{
				VikingInventory.Toggle(item);
			}
			return(false);
		}
	}

	/// <summary>
	/// Marks what an open viking wears in its inventory the way a player's equipped items are marked - the game only
	/// marks them in a player's own inventory
	/// </summary>
	[HarmonyPatch(typeof(InventoryGrid), nameof(InventoryGrid.UpdateGui))]
	public static class VikingInventoryWornPatch
	{
		/// <summary>
		/// Marks the viking's worn items once the grid has drawn them
		/// </summary>
		/// <param name="__instance">The grid</param>
		private static void Postfix(InventoryGrid __instance)
		{
			Inventory inventory = __instance.m_inventory;
			if (!VikingInventory.IsVikingInventory(inventory))
			{
				return;
			}
			int width = inventory.GetWidth();
			foreach (ItemDrop.ItemData item in inventory.GetAllItems())
			{
				InventoryElement element = __instance.GetElement(item.m_gridPos.x, item.m_gridPos.y, width);
				if (element != null)
				{
					element.m_equiped.enabled = VikingInventory.IsWorn(item);
					element.m_queued.enabled = VikingInventory.IsQueued(item);
				}
			}
		}
	}

	/// <summary>
	/// Leaves out a chest's take-all and place-stacks buttons while a viking's inventory or a chest shown only to look
	/// at (see ViewOnlyChests) is open, and only the place-stacks button while a vikings' cart is, and puts them back for a
	/// chest
	/// </summary>
	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.UpdateContainer))]
	public static class VikingInventoryButtonsPatch
	{
		/// <summary>
		/// Hides or shows the buttons as the window shows a viking's inventory or a chest only to look at or not -
		/// leaving them as they are while it shows no container, since the game lets go of the container as the window
		/// closes but keeps its panel showing while it fades out
		/// </summary>
		/// <param name="__instance">The game's inventory window</param>
		private static void Postfix(InventoryGui __instance)
		{
			if (__instance.m_currentContainer == null)
			{
				return;
			}
			bool shown = !(VikingInventory.Showing(__instance) || ViewOnlyChests.Showing(__instance));
			Show(__instance.m_takeAllButton, shown);
			Show(__instance.m_stackAllButton, shown && !VikingVehicles.IsCartBox(__instance.m_currentContainer));
		}

		/// <summary>
		/// Shows or hides a button, going by whether it shows now, since each world has a window of its own
		/// </summary>
		/// <param name="button">The button, or null</param>
		/// <param name="shown">Whether it shows</param>
		private static void Show(Button button, bool shown)
		{
			if (button != null && button.gameObject.activeSelf != shown)
			{
				button.gameObject.SetActive(shown);
			}
		}
	}

	/// <summary>
	/// Leaves out placing stacks by holding the use key while a viking's inventory or the village's stock is open, the
	/// way a chest's are placed, and at a city's chest while the city doesn't welcome the player (see ViewOnlyChests)
	/// </summary>
	[HarmonyPatch(typeof(Container), nameof(Container.StackAll))]
	public static class VikingInventoryStackPatch
	{
		/// <summary>
		/// Skips placing stacks into the viking's inventory, the village's stock or a city's chest only to look at, telling
		/// the player why for the city's chest
		/// </summary>
		/// <param name="__instance">The chest</param>
		/// <returns>False for any of them, to skip it</returns>
		private static bool Prefix(Container __instance)
		{
			if (VikingInventory.IsVikingInventory(__instance.m_inventory) || VillageStock.IsStock(__instance.m_inventory))
			{
				return(false);
			}
			string why = ViewOnlyChests.WhyNot(__instance);
			if (why == null)
			{
				return(true);
			}
			VillageFavor.Refuse(why);
			return(false);
		}
	}

	/// <summary>
	/// Shows how much an open viking can carry beside what its inventory weighs, the way the player's weight shows -
	/// flashing red when it carries more
	/// </summary>
	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.UpdateContainerWeight))]
	public static class VikingInventoryWeightPatch
	{
		/// <summary>
		/// Puts the viking's carry weight after its inventory's weight
		/// </summary>
		/// <param name="__instance">The game's inventory window</param>
		private static void Postfix(InventoryGui __instance)
		{
			if (VikingInventory.Showing(__instance) && VikingInventory.OpenViking() is PlayerLikeVikingBody viking)
			{
				__instance.m_containerWeight.text = viking.WeightText();
			}
		}
	}

	/// <summary>
	/// Shows what vikings say to each other under their health bars, keeping a speaking viking's bar showing (see
	/// VikingChatterHud)
	/// </summary>
	[HarmonyPatch(typeof(EnemyHud), nameof(EnemyHud.UpdateHuds))]
	public static class VikingChatterHudPatch
	{
		/// <summary>
		/// Keeps the bars of speaking vikings showing
		/// </summary>
		/// <param name="__instance">The game's health bars</param>
		private static void Prefix(EnemyHud __instance)
		{
			VikingChatterHud.BeforeUpdate(__instance);
		}

		/// <summary>
		/// Shows the speaking vikings' lines under their bars
		/// </summary>
		/// <param name="__instance">The game's health bars</param>
		private static void Postfix(EnemyHud __instance)
		{
			VikingChatterHud.AfterUpdate(__instance);
		}
	}

	/// <summary>
	/// Keeps a PC viking's name over its health bar clear of the bar while it has its job under it (see
	/// VikingHudName)
	/// </summary>
	[HarmonyPatch(typeof(EnemyHud), nameof(EnemyHud.UpdateHuds))]
	public static class VikingHudNamePatch
	{
		/// <summary>
		/// Lifts the names once the game has set them
		/// </summary>
		/// <param name="__instance">The game's health bars</param>
		private static void Postfix(EnemyHud __instance)
		{
			VikingHudName.AfterUpdate(__instance);
		}
	}

	/// <summary>
	/// Shows a viking's stamina under its health bar in debug mode (see VikingStaminaBar), its adrenaline under that (see
	/// VikingAdrenalineBar), and the skills it trains under both (see VikingSkillBars)
	/// </summary>
	[HarmonyPatch(typeof(EnemyHud), nameof(EnemyHud.UpdateHuds))]
	public static class VikingAdrenalineBarPatch
	{
		/// <summary>
		/// Shows the stamina and adrenaline once the game has updated its health bars, then the skill bars, which go under
		/// them
		/// </summary>
		/// <param name="__instance">The game's health bars</param>
		/// <param name="dt">Seconds since the last update</param>
		private static void Postfix(EnemyHud __instance, float dt)
		{
			VikingStaminaBar.AfterUpdate(__instance);
			VikingAdrenalineBar.AfterUpdate(__instance, dt);
			VikingSkillBars.AfterUpdate(__instance);
		}
	}

	/// <summary>
	/// Notes the local player in the world as they spawn, so no viking takes their name
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.OnSpawned))]
	public static class VikingNamePlayerPatch
	{
		/// <summary>
		/// Notes the player once they've spawned
		/// </summary>
		/// <param name="__instance">The player</param>
		private static void Postfix(Player __instance)
		{
			if (__instance == Player.m_localPlayer)
			{
				VikingNames.NotePlayer(__instance);
			}
		}
	}

	/// <summary>
	/// Keeps a PC viking fighting hand to hand from taking a root, or any other monster that can't move, as an
	/// enemy, so its AI never walks into the root's reach to strike it - it keeps clear and calls an archer instead
	/// (see VillageLife.UpdateRoots). The root still takes the viking as an enemy, and an archer shoots it. A village's
	/// training dummy, which can't move either, is left to TrainingDummyEnemyPatch
	/// </summary>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.IsEnemy), typeof(Character), typeof(Character))]
	public static class RootEnemyPatch
	{
		/// <summary>
		/// Turns the viking's side of it down for a root
		/// </summary>
		/// <param name="a">The creature looking</param>
		/// <param name="b">The creature looked at</param>
		/// <param name="__result">Whether a takes b as an enemy</param>
		private static void Postfix(Character a, Character b, ref bool __result)
		{
			if (__result && MonsterThreat.IsRoot(b) && VikingCore.IsPlayerLikeViking(a) && !VillageLife.HasBow(a) && !VillageTraining.IsDummy(b))
			{
				__result = false;
			}
		}
	}

	/// <summary>
	/// Makes a hunting viking and its prey enemies, so its AI goes for prey it would otherwise leave alone, like a deer,
	/// and keeps the PC vikings and the village's livestock at peace otherwise - the livestock never takes a viking
	/// for an enemy, so it doesn't fight back when it's slaughtered, and a viking only takes the animal it's
	/// slaughtering for one
	/// </summary>
	/// <remarks>
	/// The PC vikings are of the Dverger faction, which the game sets against tamed animals while it's aggravated,
	/// as a viking is after a player hurts it
	/// </remarks>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.IsEnemy), typeof(Character), typeof(Character))]
	public static class HuntEnemyPatch
	{
		/// <summary>
		/// Turns the pair into enemies when one hunts the other, and keeps a PC viking and livestock apart unless
		/// the viking hunts it
		/// </summary>
		/// <param name="a">One creature</param>
		/// <param name="b">The other</param>
		/// <param name="__result">Whether they're enemies</param>
		private static void Postfix(Character a, Character b, ref bool __result)
		{
			if (a == null || b == null)
			{
				return;
			}
			bool vikingAndLivestock = (VikingCore.IsPlayerLikeViking(a) && FarmSpawns.IsLivestock(b));
			bool livestockAndViking = (!vikingAndLivestock && VikingCore.IsPlayerLikeViking(b) && FarmSpawns.IsLivestock(a));
			__result = Enemies(vikingAndLivestock, livestockAndViking, VillageLife.Hunts(a, b), VillageLife.Hunts(b, a), __result);
		}

		/// <summary>
		/// Works out whether a pair are enemies - a PC viking and livestock only when the viking hunts it, livestock
		/// and a PC viking never, and any other pair when the game has them as enemies or one hunts the other
		/// </summary>
		/// <param name="vikingAndLivestock">Whether the first is a PC viking and the other livestock</param>
		/// <param name="livestockAndViking">Whether the first is livestock and the other a PC viking</param>
		/// <param name="firstHunts">Whether the first hunts the other</param>
		/// <param name="otherHunts">Whether the other hunts the first</param>
		/// <param name="enemies">Whether the game has them as enemies</param>
		/// <returns>True when they're enemies</returns>
		internal static bool Enemies(bool vikingAndLivestock, bool livestockAndViking, bool firstHunts, bool otherHunts, bool enemies)
		{
			if (vikingAndLivestock)
			{
				return(firstHunts);
			}
			if (livestockAndViking)
			{
				return(false);
			}
			return(enemies || firstHunts || otherHunts);
		}
	}

	/// <summary>
	/// Keeps the village's livestock calm when a PC viking hurts it - slaughtering it, or with a stray blow - so it
	/// doesn't turn on the viking or run from it, as it would from anything else that hurts it
	/// </summary>
	/// <remarks>
	/// A hurt creature is alerted and takes what hurt it as its target here, and every way an animal runs away goes by
	/// its target, so with none it stays where it is
	/// </remarks>
	[HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.OnDamaged))]
	public static class LivestockCalmPatch
	{
		/// <summary>
		/// Skips the creature's reaction when it's livestock and a PC viking hurt it
		/// </summary>
		/// <param name="__instance">The AI of the creature hurt</param>
		/// <param name="attacker">Who hurt it, or null</param>
		/// <returns>False for livestock hurt by a PC viking, to skip its reaction</returns>
		private static bool Prefix(MonsterAI __instance, Character attacker)
		{
			return(attacker == null || !VikingCore.IsPlayerLikeViking(attacker) || !FarmSpawns.IsLivestock(__instance));
		}
	}

	/// <summary>
	/// Calls the PC vikings to help when a player or PC viking is hurt by a zombie or monster
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
	public static class VillageDistressPatch
	{
		/// <summary>
		/// Calls for help once the hit has landed, on the client that owns the victim
		/// </summary>
		/// <param name="__instance">The creature hit</param>
		/// <param name="hit">The hit</param>
		private static void Postfix(Character __instance, HitData hit)
		{
			if (__instance == null || hit == null || __instance.m_nview == null || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner())
			{
				return;
			}
			VillageSignals.OnHurt(__instance, hit.GetAttacker());
		}
	}

	/// <summary>
	/// Wakes a sleeping monster for a PC viking that comes near, the way it wakes for a player (see MonsterWake)
	/// </summary>
	[HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.UpdateSleep))]
	public static class MonsterWakePatch
	{
		/// <summary>
		/// Looks for PC vikings near the monster once the game has checked for players
		/// </summary>
		/// <param name="__instance">The monster's AI</param>
		private static void Postfix(MonsterAI __instance)
		{
			MonsterWake.Check(__instance);
		}
	}

	/// <summary>
	/// Calls the PC vikings to help when a zombie or monster hits a building piece in a village
	/// </summary>
	[HarmonyPatch(typeof(WearNTear), nameof(WearNTear.RPC_Damage))]
	public static class VillagePieceDistressPatch
	{
		/// <summary>
		/// Calls for help as the hit lands, on the client that owns the piece, while the piece still stands
		/// </summary>
		/// <param name="__instance">The piece hit</param>
		/// <param name="hit">The hit</param>
		private static void Prefix(WearNTear __instance, HitData hit)
		{
			if (__instance == null || hit == null || __instance.m_nview == null || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner())
			{
				return;
			}
			VillageSignals.OnPieceHit(__instance, hit.GetAttacker());
		}
	}

	/// <summary>
	/// Holds a PC viking still on the bed or chair it's on, or one of a Dvergr envoy on its chair, after the
	/// game's motion update, which turns its gravity back on
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.UpdateMotion))]
	public static class VillageSeatHoldPatch
	{
		/// <summary>
		/// Holds the viking on its seat
		/// </summary>
		/// <param name="__instance">The creature that moved</param>
		private static void Postfix(Character __instance)
		{
			if (!(__instance is Humanoid))
			{
				return;
			}
			if (__instance.TryGetComponent(out VillageLife life))
			{
				life.AfterMotion();
			}
			if (EnvoyLife.All.Count > 0 && __instance.TryGetComponent(out EnvoyLife envoy))
			{
				envoy.AfterMotion();
			}
		}
	}

	/// <summary>
	/// Tells an archer of each arrow as it leaves its bow, in test or debug mode, for the tally of its shots at an enemy
	/// (see VillageLife.NoteArrowFlying)
	/// </summary>
	[HarmonyPatch(typeof(Projectile), nameof(Projectile.Setup))]
	public static class ArrowFlyingPatch
	{
		/// <summary>
		/// Hands the arrow to the viking that loosed it
		/// </summary>
		/// <param name="__instance">The projectile</param>
		/// <param name="owner">Who loosed it, or null</param>
		/// <param name="item">The weapon it was loosed from, or null</param>
		private static void Postfix(Projectile __instance, Character owner, ItemDrop.ItemData item)
		{
			if (!(TestLog.On || Player.m_debugMode) || owner == null || !VikingCore.IsRanged(item) || !owner.TryGetComponent(out VillageLife life))
			{
				return;
			}
			life.NoteArrowFlying(__instance);
		}
	}

	/// <summary>
	/// Tells an archer where its arrow landed, in test or debug mode, for the tally of its shots at an enemy (see
	/// VillageLife.NoteArrowLanded)
	/// </summary>
	[HarmonyPatch(typeof(Projectile), nameof(Projectile.OnHit))]
	public static class ArrowLandedPatch
	{
		/// <summary>
		/// Hands the arrow and the collider that stopped it to the viking that loosed it. The game calls OnHit for
		/// everyone an arrow meets, and only sets m_didHit when it stops there rather than flying on through a friend
		/// </summary>
		/// <param name="__instance">The projectile</param>
		/// <param name="collider">The collider it met, or null</param>
		private static void Postfix(Projectile __instance, Collider collider)
		{
			if (!(TestLog.On || Player.m_debugMode) || !__instance.m_didHit || __instance.m_owner == null || !__instance.m_owner.TryGetComponent(out VillageLife life))
			{
				return;
			}
			life.NoteArrowLanded(__instance, collider);
		}
	}
}
