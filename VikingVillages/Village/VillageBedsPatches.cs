using System.Collections.Generic;
using HarmonyLib;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps track of the beds in the world, for the vikings to look through when they go to bed - also while the mod is
	/// turned off, since it only notes what loads
	/// </summary>
	[HarmonyPatch(typeof(Bed), nameof(Bed.Awake))]
	[KeepPatched]
	public static class VillageBedsLoadPatch
	{
		/// <summary>
		/// Adds the bed that woke, leaving out a bed with no ZDO, such as the ghost of one being placed, which the game
		/// sets up nothing for either
		/// </summary>
		/// <param name="__instance">The bed</param>
		private static void Postfix(Bed __instance)
		{
			if (__instance.m_nview == null || __instance.m_nview.GetZDO() == null)
			{
				return;
			}
			VillageBeds.Register(__instance);
		}
	}

	/// <summary>
	/// Shows whose a bed is when a PC viking sleeps in it, whether it's sheltered enough to claim, and the key for
	/// unclaiming a player's own bed (see BedUnclaimPatch)
	/// </summary>
	[HarmonyPatch(typeof(Bed), nameof(Bed.GetHoverText))]
	public static class BedHoverPatch
	{
		/// <summary>
		/// Seconds a bed's shelter is kept before it's checked again, since it's looked up with rays every frame it's
		/// looked at otherwise
		/// </summary>
		private const float ShelterRecheck = 1f;

		/// <summary>
		/// Each bed's shelter as last checked, and when, by its ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<float, bool>> shelter = new Dictionary<ZDOID, KeyValuePair<float, bool>>();

		/// <summary>
		/// Names an unclaimed bed after the viking that sleeps in it - "Ella's Bed", or "Viking Bed" for one with no
		/// name or one that hasn't met the local player yet, as its own hover name doesn't show its name until then, or
		/// for a city's bed that none holds - marks one that isn't sheltered, and adds the unclaim key to the player's
		/// own. A city's bed shows only its name, since no player can claim it (see CityBedClaimPatch), and for a tavern's
		/// bed who has rented it and the key to rent it, sleep in it or set it as the spawn point (see CityInn)
		/// </summary>
		/// <param name="__instance">The bed looked at</param>
		/// <param name="__result">Its hover text</param>
		private static void Postfix(Bed __instance, ref string __result)
		{
			ZNetView view = __instance.m_nview;
			if (view == null || !view.IsValid() || string.IsNullOrEmpty(__result))
			{
				return;
			}
			ZDO zdo = view.GetZDO();
			string[] lines = __result.Split('\n');
			bool vikings = false;
			if (zdo.GetLong(ZDOVars.s_owner, 0L) == 0L)
			{
				Village village = Village.Find(__instance.transform.position);
				vikings = CityHomes.Unclaimable(zdo, village, __instance.transform.position);
				ZDO holder = VillageBeds.Holder(zdo, village);
				if (holder != null || vikings)
				{
					lines[0] = NameOf(holder, "Viking");
				}
			}
			if (vikings)
			{
				__result = lines[0] + (CityInn.Rentable(__instance) ? CityInn.HoverLines(__instance) : "");
				return;
			}
			if (!Sheltered(__instance, zdo.m_uid))
			{
				lines[0] += " (not sheltered)";
			}
			__result = string.Join("\n", lines);
			if (__instance.IsMine())
			{
				__result += "\n" + VillageArea.AltUsePrompt("Unclaim");
			}
		}

		/// <summary>
		/// Names a bed after who sleeps in it, like "Ella's Bed"
		/// </summary>
		/// <param name="holder">The ZDO of who holds it, or null for none</param>
		/// <param name="kind">Whose bed it is when none holds it, or the holder has no name or hasn't met the local player
		/// yet, like "Viking"</param>
		/// <returns>The name</returns>
		internal static string NameOf(ZDO holder, string kind)
		{
			Player player = Player.m_localPlayer;
			bool stranger = (holder == null || (player != null && !VikingSpeech.Knows(holder, player.GetPlayerID())));
			string name = (stranger ? "" : VikingNames.Get(holder));
			return(((name.Length > 0) ? name + "'s " : kind + " ") + Localization.instance.Localize("$piece_bed"));
		}

		/// <summary>
		/// Checks whether a bed is sheltered enough to claim (see VillageBeds.Sheltered), from its last check when that's
		/// recent
		/// </summary>
		/// <param name="bed">The bed</param>
		/// <param name="id">Its ZDO</param>
		/// <returns>True when it is</returns>
		internal static bool Sheltered(Bed bed, ZDOID id)
		{
			float now = UnityEngine.Time.time;
			if (shelter.TryGetValue(id, out KeyValuePair<float, bool> kept) && now - kept.Key < ShelterRecheck)
			{
				return(kept.Value);
			}
			if (shelter.Count > 256)
			{
				shelter.Clear();
			}
			bool sheltered = VillageBeds.Sheltered(bed);
			shelter[id] = new KeyValuePair<float, bool>(now, sheltered);
			return(sheltered);
		}
	}

	/// <summary>
	/// Keeps a player from claiming a city's beds - any outside its Player House once it's sold (see
	/// CityHomes.Unclaimable) - while a village's beds stay theirs to claim, and rents them a tavern's bed instead (see
	/// CityInn)
	/// </summary>
	[HarmonyPatch(typeof(Bed), nameof(Bed.Interact))]
	public static class CityBedClaimPatch
	{
		/// <summary>
		/// What a player is told on trying to claim one
		/// </summary>
		private const string Refusal = "This bed is for the Vikings";

		/// <summary>
		/// Rents a tavern's bed, sleeps in or sets the spawn point at one rented, or says why the bed can't be claimed,
		/// instead of claiming it
		/// </summary>
		/// <param name="__instance">The bed</param>
		/// <param name="human">Who's using it</param>
		/// <param name="repeat">Whether the key is held down</param>
		/// <param name="__result">Whether it was used</param>
		/// <returns>False when it can't be claimed, skipping the game's own use</returns>
		private static bool Prefix(Bed __instance, Humanoid human, bool repeat, ref bool __result)
		{
			ZNetView view = __instance.m_nview;
			if (repeat || view == null || !view.IsValid() || __instance.GetOwner() != 0L)
			{
				return(true);
			}
			Vector3 position = __instance.transform.position;
			if (!CityHomes.Unclaimable(view.GetZDO(), Village.Find(position), position))
			{
				return(true);
			}
			__result = false;
			if (human is Player player && CityInn.Rentable(__instance))
			{
				CityInn.Use(__instance, player);
				return(false);
			}
			human.Message(MessageHud.MessageType.Center, Refusal);
			return(false);
		}
	}

	/// <summary>
	/// Lets a player unclaim their own bed with the alternate use key, so a viking can sleep in it or another player
	/// can claim it
	/// </summary>
	[HarmonyPatch(typeof(Bed), nameof(Bed.Interact))]
	public static class BedUnclaimPatch
	{
		/// <summary>
		/// Unclaims the player's own bed on the alternate use key, taking away their spawn point when it's there
		/// </summary>
		/// <param name="__instance">The bed</param>
		/// <param name="human">Who's using it</param>
		/// <param name="repeat">Whether the key is held down</param>
		/// <param name="alt">Whether the alternate use key is held</param>
		/// <param name="__result">Whether it was used</param>
		/// <returns>False when it was unclaimed, skipping the game's own use</returns>
		private static bool Prefix(Bed __instance, Humanoid human, bool repeat, bool alt, ref bool __result)
		{
			if (!AltKey.Use(alt) || repeat || __instance.m_nview == null || __instance.m_nview.GetZDO() == null || !__instance.IsMine())
			{
				return(true);
			}
			bool current = __instance.IsCurrent();
			__instance.SetOwner(0L, "");
			if (current)
			{
				Game.instance.GetPlayerProfile().ClearCustomSpawnPoint();
			}
			human.Message(MessageHud.MessageType.Center, "Unclaimed");
			__result = false;
			return(false);
		}
	}
}
