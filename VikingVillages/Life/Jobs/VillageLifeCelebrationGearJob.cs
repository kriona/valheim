using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's vikings fetching their Celebratory Cap and Tankard for a celebration, and taking them back after (see
	/// CityFestiveGear and CelebrationGearJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// When this viking next looks for an errand for its celebration gear, in Time.time seconds, and the celebration
		/// stage and day it last spread its errands out for
		/// </summary>
		private float nextCelebrationGearLook;
		private CityCelebration.Stage celebrationGearStage;
		private long celebrationGearDay = -1L;

		/// <summary>
		/// Seconds between a viking's looks for an errand, and the most its first look in a stage waits, so the city's
		/// vikings don't all go at once
		/// </summary>
		private const float CelebrationGearLook = 20f;
		private const float CelebrationGearSpread = 240f;

		/// <summary>
		/// Works out the errand the viking has for its celebration gear now (see CityFestiveGear.ErrandFor), spreading the
		/// first look of a stage out over CelebrationGearSpread seconds for errands run in free time
		/// </summary>
		/// <param name="wanted">Set to the items it wants for the celebration</param>
		/// <returns>The errand, or None when it has none it can run now</returns>
		private CityFestiveGear.Errand CelebrationGearErrand(out string[] wanted)
		{
			wanted = new string[0];
			if (village == null || !village.IsCity() || EnvMan.instance == null)
			{
				return(CityFestiveGear.Errand.None);
			}
			CitySchedule.Activity? activity = CityActivity();
			if (!activity.HasValue || IsTraveler())
			{
				return(CityFestiveGear.Errand.None);
			}
			ZDO zdo = nview.GetZDO();
			CityCelebration.Stage stage = CityCelebration.Of(village);
			bool jarl = (CityProfessions.Of(zdo) == CityProfessions.Profession.Jarl);
			bool partyMember = CityCelebration.InWeddingParty(village, zdo);
			wanted = CityFestiveGear.Wanted(stage, CityFestiveGear.LivesShared(village, zdo), jarl, partyMember, partyMember && !jarl);
			Inventory inventory = humanoid.GetInventory();
			bool lacking = System.Array.Exists(wanted, (string item) => CityFestiveGear.Own(inventory, item) == null);
			bool holding = (CityFestiveGear.Own(inventory, null, !jarl) != null);
			CityFestiveGear.Errand errand = CityFestiveGear.ErrandFor(stage, lacking, holding);
			if (!CityFestiveGear.RunsAt(errand, activity.Value))
			{
				return(CityFestiveGear.Errand.None);
			}
			long today = EnvMan.instance.GetDay();
			if (errand != CityFestiveGear.Errand.FetchNow && (stage != celebrationGearStage || today != celebrationGearDay))
			{
				celebrationGearStage = stage;
				celebrationGearDay = today;
				nextCelebrationGearLook = Time.time + Random.Range(0f, CelebrationGearSpread);
			}
			return(errand);
		}

		/// <summary>
		/// Checks whether the viking is celebrating now, so it wears its celebration gear - through the Harvest Festival
		/// or a wedding's day while it's up and not resting, until it heads for bed
		/// </summary>
		/// <returns>True when it is</returns>
		private bool Celebrating()
		{
			if (village == null || !village.IsCity())
			{
				return(false);
			}
			CityCelebration.Stage stage = CityCelebration.Of(village);
			if (stage != CityCelebration.Stage.Harvest && stage != CityCelebration.Stage.Wedding)
			{
				return(false);
			}
			CitySchedule.Activity? activity = CityActivity();
			return(activity.HasValue && activity.Value != CitySchedule.Activity.Sleep && (job == null || !job.Resting()));
		}

		/// <summary>
		/// Checks whether the viking wears its Celebratory Cap in place of its helmet now - all through the Harvest
		/// Festival while it's celebrating (see Celebrating), and on a wedding's day from when the city gathers for it
		/// </summary>
		/// <returns>True when it does</returns>
		public bool WearsCelebrationCap()
		{
			if (!Celebrating())
			{
				return(false);
			}
			return(CityCelebration.Of(village) != CityCelebration.Stage.Wedding || EnvMan.instance.GetDayFraction() * 24f >= CityCelebration.WeddingGathers);
		}

		/// <summary>
		/// Checks whether the viking wears its Tankard at its belt now, in place of its sheathed weapon - while it's
		/// celebrating (see Celebrating)
		/// </summary>
		/// <returns>True when it does</returns>
		public bool WearsTankard()
		{
			return(Celebrating());
		}

		/// <summary>
		/// Checks whether the viking has an errand for its celebration gear due now, so it leaves the tavern's gathering
		/// for it
		/// </summary>
		/// <returns>True when it does</returns>
		private bool CelebrationGearDue()
		{
			// The errand is worked out first, as it spreads a stage's first look out
			CityFestiveGear.Errand errand = CelebrationGearErrand(out string[] _);
			return(errand != CityFestiveGear.Errand.None && Time.time >= nextCelebrationGearLook);
		}

		/// <summary>
		/// Finds a city viking's errand for its celebration gear (see CityFestiveGear) - the first item it lacks of what
		/// it wants, from the chest that holds one nearest it, or the first it holds, to the chest with room for it nearest
		/// it - looking every CelebrationGearLook seconds. One of a wedding's couple the Jarl couldn't hand its Midsummer
		/// Crown to takes it from a chest of its own home, where the Jarl leaves it (see FindWeddingCrownsWork), and after
		/// the wedding gives it back to the Jarl (see CrownJarl), who puts it away. One getting ready for a quest leaves it
		/// until it's back, so the others don't wait for it
		/// </summary>
		/// <returns>The job, or null when it has none</returns>
		private Job FindCelebrationGearWork()
		{
			if (IsDvergr() || Time.time < nextCelebrationGearLook)
			{
				return(null);
			}
			CityFestiveGear.Errand errand = CelebrationGearErrand(out string[] wanted);
			if (errand == CityFestiveGear.Errand.None || Time.time < nextCelebrationGearLook)
			{
				return(null);
			}
			nextCelebrationGearLook = Time.time + CelebrationGearLook;
			QuestRecord quest = VillageQuests.ReadFor(village, VikingIdentity.Get(nview.GetZDO()));
			if (quest != null && quest.Leaves)
			{
				return(null);
			}
			VillagePaths.House? house = null;
			if (!CityFestiveGear.LivesShared(village, nview.GetZDO()) && Home(out VillagePaths.House home))
			{
				house = home;
			}
			List<Container> chests = UsableChests();
			Inventory inventory = humanoid.GetInventory();
			bool jarl = (CityProfessions.Of(nview.GetZDO()) == CityProfessions.Profession.Jarl);
			if (errand == CityFestiveGear.Errand.Return)
			{
				ItemDrop.ItemData held = CityFestiveGear.Own(inventory, null, !jarl);
				// A crown from a wedding goes back to the Jarl, wherever they are, rather than up to their wardrobe
				if (held.m_dropPrefab.name == CityCrafts.Crown)
				{
					VillageLife crownJarl = CrownJarl();
					return((crownJarl != null) ? new HandCrownJob(this, crownJarl, true) : null);
				}
				Container store = Nearest(CityFestiveGear.SourcesOf(chests, held.m_dropPrefab.name, house).FindAll((Container chest) => CityChests.KeepsOf(chest) != null && CityChests.RoomIn(CityChests.KeepsOf(chest), chest, held) > 0));
				return((store != null) ? new CelebrationGearJob(this, store, held.m_dropPrefab.name, false) : null);
			}
			foreach (string item in wanted)
			{
				if (CityFestiveGear.Own(inventory, item) != null)
				{
					continue;
				}
				VillagePaths.House? from = house;
				if (item == CityCrafts.Crown)
				{
					from = (Home(out VillagePaths.House own) ? own : (VillagePaths.House?)null);
					if (!from.HasValue)
					{
						continue;
					}
				}
				Container source = Nearest(CityFestiveGear.SourcesOf(chests, item, from).FindAll((Container chest) => CityChests.Held(chest, item) > 0));
				if (source != null)
				{
					return(new CelebrationGearJob(this, source, item, true));
				}
			}
			return(null);
		}

		/// <summary>
		/// A city viking fetching a piece of its celebration gear from a chest, or taking one back to one - or its Jarl
		/// fetching a Midsummer Crown to keep (see FindJarlCrownWork)
		/// </summary>
		private class CelebrationGearJob : Job
		{
			private readonly Container chest;
			private readonly string item;
			private readonly bool fetch;
			private readonly bool keeps;
			private float actAt = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="store">The chest</param>
			/// <param name="prefab">The item's prefab name</param>
			/// <param name="fetching">True to take one from the chest, false to put back every one it holds</param>
			/// <param name="toKeep">True for the Jarl fetching a crown to keep, rather than for the celebration</param>
			public CelebrationGearJob(VillageLife owner, Container store, string prefab, bool fetching, bool toKeep = false) : base(owner)
			{
				chest = store;
				item = prefab;
				fetch = fetching;
				keeps = toKeep;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return((fetch ? "Fetching " : "Taking back ") + CityFestiveGear.NameOf(item) + (keeps ? " to wear as Jarl" : " for the celebration"));
			}

			/// <summary>
			/// Walks to the chest and takes the item or puts it back
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has, or it can't</returns>
			public override bool Tick(float dt)
			{
				if (chest == null)
				{
					return(true);
				}
				if (actAt >= 0f)
				{
					if (Time.time < actAt)
					{
						return(false);
					}
					Act();
					return(true);
				}
				if (!life.AtChest(chest))
				{
					life.GoToChest(dt, chest);
					return(life.moveFailed);
				}
				life.Face(chest.transform.position);
				VikingPoses.Interact(life.humanoid);
				life.ShowChestOpen(chest);
				actAt = Time.time + ReachTime;
				return(false);
			}

			/// <summary>
			/// Takes one of the item from the chest as the viking's own, or puts back every one of it the viking holds as
			/// its own that fits
			/// </summary>
			private void Act()
			{
				if (!life.OpenChest(chest))
				{
					return;
				}
				Inventory store = chest.GetInventory();
				Inventory inventory = life.humanoid.GetInventory();
				if (fetch)
				{
					ItemDrop.ItemData taken = store.GetAllItems().Find((ItemDrop.ItemData stored) => stored.m_dropPrefab != null && stored.m_dropPrefab.name == item && !Kriona.Vikings.VikingItems.IsCarried(stored));
					if (taken == null)
					{
						return;
					}
					ItemDrop.ItemData one = taken.Clone();
					one.m_stack = 1;
					if (!inventory.AddItem(one))
					{
						return;
					}
					store.RemoveItem(taken, 1);
					if (keeps)
					{
						Plugin.Log.LogInfo("City: " + life.LogName() + " had no crown and takes " + CityFestiveGear.NameOf(item) + " to wear as Jarl");
						TestLog.Count("City crowns", "taken by a Jarl with none");
						return;
					}
					Plugin.Log.LogInfo("City: " + life.LogName() + " fetches " + CityFestiveGear.NameOf(item) + " for the celebration");
					TestLog.Count("City celebrations", item + " fetched");
					return;
				}
				ItemDrop.ItemData held;
				while ((held = CityFestiveGear.Own(inventory, item)) != null)
				{
					life.humanoid.UnequipItem(held, false);
					inventory.RemoveItem(held);
					if (!store.AddItem(held))
					{
						inventory.AddItem(held);
						return;
					}
				}
				Plugin.Log.LogInfo("City: " + life.LogName() + " takes back " + CityFestiveGear.NameOf(item) + " after the celebration");
				TestLog.Count("City celebrations", item + " taken back");
			}
		}
	}
}
