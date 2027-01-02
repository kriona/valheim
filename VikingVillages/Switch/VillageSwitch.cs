using Kriona.Ground;
using Kriona.Shared;
using Kriona.Talk;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What the mod does as it's turned off and on again (see ModSwitch) - turned off, it ends what it had going and
	/// takes away what it showed and added to the game's own objects, and turned on, it finds again what loaded
	/// meanwhile and sets it up the way its patches would have as it loaded
	/// </summary>
	/// <remarks>
	/// The vikings and the villages' anchors are kept out of the world while it's off (see HiddenPrefabs), and come
	/// back over the frames after it's turned on, so what looks at a village's vikings waits SettleTime first (see
	/// Settling). The villages keep everything noted in their ZDOs - their records, quests, carts and news - and pick up
	/// from there, the same as after no player was near them for as long
	/// </remarks>
	internal static class VillageSwitch
	{
		/// <summary>
		/// How long after the mod is turned on what looks at a village's vikings waits for them to be back, in seconds
		/// </summary>
		private const float SettleTime = 10f;

		/// <summary>
		/// When the vikings are taken to be back after the mod was last turned on, in Time.time seconds
		/// </summary>
		private static float settledAt;

		/// <summary>
		/// Turns the mod's own parts off or on after ModSwitch has removed or applied its patches
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
		public static void OnSwitched(bool on)
		{
			if (on)
			{
				TurnOn();
				Plugin.Log.LogInfo("Turned on - the Vikings are back");
			}
			else
			{
				TurnOff();
				Plugin.Log.LogInfo("Turned off - the Vikings are kept out of the world until it's on again");
			}
		}

		/// <summary>
		/// Checks whether the vikings may still be coming back after the mod was turned on
		/// </summary>
		/// <returns>True for SettleTime after it was</returns>
		public static bool Settling()
		{
			return(Time.time < settledAt);
		}

		/// <summary>
		/// Forgets what was noted in the world - the villages' timers, what was read from them and the server's answers
		/// about them, which are by the world's ZDOs, the pieces waiting to be built back shown to the player, whether each
		/// village welcomes them, the training
		/// dummies and who spars with them, the lookout towers, the dvergr outposts
		/// players were near, how the crops grow and which do the villages good, the Viking wards and which each player
		/// reaches, the cities' sites, plans and Watch vikings, the villages counted in each biome, the vv_villagemap pins, the tour of the villages going on, the fires whose path blockers were written to the log as
		/// fitted to their flames, the ladders linked for the vikings to climb, the links across the navmesh tiles'
		/// edges and the sources each tile was built from - as the world is left, and as the
		/// mod is turned off, so it starts again from the villages' ZDOs once it's back on
		/// </summary>
		public static void ForgetNoted()
		{
			Crops.Forget();
			CropUse.Forget();
			VillageRespawn.Forget();
			VillageRecords.Forget();
			RebuildGhosts.Forget();
			VillageFavor.Forget();
			VillageLocations.Forget();
			VillagePortals.Forget();
			VillageTraining.Forget();
			VillageLookout.Forget();
			VillageDisband.Forget();
			VillageLayout.Forget();
			FireBlockers.Forget();
			ChairBlockers.Forget();
			LowEaves.Forget();
			ResourceBookGame.Forget();
			VillageLife.ForgetGoals();
			VillageLife.ForgetForage();
			VillageQuests.Forget();
			DvergrVikingSpawns.Forget();
			WardSimulation.Forget();
			CitySites.Forget();
			VillageSites.Forget();
			VillageMapCommand.Forget();
			VillageTourCommand.Forget();
			CityBuilder.Forget();
			CityOutpostSearch.Forget();
			CityOutpostBuilder.Forget();
			CalmWater.Forget();
			HarborBiome.Forget();
			CityPlanCheck.Forget();
			CitySetupQueue.Forget();
			CityHub.Forget();
			CityGates.Forget();
			CityWatch.Forget();
			CityStandIns.Forget();
			LadderLinks.RemoveAll();
			SeamLinks.RemoveAll();
			JumpLinks.RemoveAll();
			NavmeshSources.Forget();
		}

		/// <summary>
		/// Ends what the mod had going and takes away what it showed and added - its windows closed, with what was handed
		/// over for a trade still waiting on its answer given back, everything it shows on screen and on the map, the
		/// trader camps it kept off the map shown again (see CampIcons), the Ashlands Gate on the hammer, its
		/// villages' player base areas, its parts on the game's players, animals, portals, boats and carts, its lines in
		/// the traders' and Dvergr's talk and Hugin's tips, and what it changed on the farms' livestock, fires and the hover
		/// text, the raid's range (see CityRaidArea), the calm water's waves (see CalmWater), the harbors' biome (see HarborBiome), and the Viking by the main menu's fire (see MenuViking) - and forgets
		/// what it noted of the world
		/// </summary>
		private static void TurnOff()
		{
			string how = "as " + Plugin.PluginName + " was turned off";
			MenuViking.Stop();
			TestLog.EndRun(how);
			ServerVillageRun.Stop(how);
			VillageStock.Shut();
			VikingInventory.Shut();
			TraderWindow.TurnOff();
			CloseTextBox();
			VillageNameHud.Hide();
			CityRaidArea.PutBack();
			CalmWater.Restore();
			HarborBiome.Restore();
			VillageNameTags.RemoveAll();
			VillageDebugPanel.Hide();
			DebugHoverLayoutPatch.PutBack();
			SpeechBubbles.Clear();
			VillageArea.RemoveAll();
			VillageMapPins.HideAll();
			TravelMapPins.Clear();
			TraderMapSearch.RemoveShownCamps();
			CampIcons.Resend();
			AshlandsGate.RemoveFromHammer();
			VikingPvpTip.RemoveAll();
			VillageBases.RemoveAll();
			VillageFireSound.ReleaseAll();
			VillageLivestock.PutBackAll();
			CrowdPassing.Clear();
			FireDodge.Clear();
			GhostPlayers.Forget();
			TraderSpeech.RemoveFromLoaded();
			PlayerPoses.RemoveFromLoaded();
			PartnerEmotes.Clear();
			TravelerPet.RemoveAll();
			ValkyrieFlyover.Forget();
			HarborFlights.Forget();
			PortalRemarks.TurnOffAll();
			VikingBoat.TurnOffAll();
			CartObstacle.RemoveAll();
			ForgetNoted();
			SleepSkip.Forget();
			VillageCarts.ForgetLoaded();
			NeighborNews.AskAgain();
			VikingNewsStore.AskAgain();
		}

		/// <summary>
		/// Closes the box for naming a viking or a village when it's open, since what it would send the name to is gone
		/// or no longer listens
		/// </summary>
		private static void CloseTextBox()
		{
			TextInput input = TextInput.instance;
			if (input != null && (input.m_queuedSign is VillageLife || VillageNames.IsNameBox(input.m_queuedSign)))
			{
				input.Hide();
				input.m_queuedSign = null;
			}
		}

		/// <summary>
		/// Finds again what loaded while the mod was off and sets it up as its patches would have as it loaded - its parts
		/// on the game's players, animals, portals, boats and carts, what lets a player talk to the Dvergr, its lines in
		/// the traders' and Dvergr's talk and Hugin's tips, the fires, doors, beds, objects the vikings look through (see LoadedObjects), corpses and leviathans it
		/// keeps track of, the trader camps no player has found taken off the map again (see CampIcons), the Ashlands Gate put back on the hammer, and the local
		/// player's name, which no viking takes. The rest comes back through the plugin's Update
		/// </summary>
		private static void TurnOn()
		{
			settledAt = Time.time + SettleTime;
			Village.RefreshSoon();
			FireSafety.RegisterLoaded();
			VikingDoors.RegisterLoaded();
			VillageBeds.RegisterLoaded();
			VillageHazards.RegisterLoaded();
			LoadedObjects.AddLoaded();
			VillageFallen.NoteLoadedCorpses();
			VikingNewsWatch.AddLoadedLeviathans();
			VikingBoat.TakeLoaded();
			CartObstacle.AddToLoaded();
			PortalRemarks.AddToLoaded();
			TravelerPet.AddToLoaded();
			PlayerPoses.AddToLoaded();
			DvergrTalk.AddToLoaded();
			TraderSpeech.AddToLoaded();
			VikingPvpTip.PutBack();
			CampIcons.Resend();
			AshlandsGate.AddToHammer();
			if (Player.m_localPlayer != null)
			{
				VikingNames.NotePlayer(Player.m_localPlayer);
			}
		}
	}
}
