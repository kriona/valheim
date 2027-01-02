using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Having a viking take up a job at once, for the vv_job console command (see JobCommand)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// A job a viking can be made to take up - its name in the command, what it does, whether only PC vikings do it,
		/// and what finds the work for it, the way the viking finds it for itself, or null when there's none now
		/// </summary>
		private class ForcedJob
		{
			public string Name;
			public string What;
			public bool PCOnly;
			public System.Func<VillageLife, Job> Find;
		}

		/// <summary>
		/// Every job a viking can be made to take up, in the order the command lists them
		/// </summary>
		private static readonly List<ForcedJob> ForcedJobs = new List<ForcedJob>
		{
			new ForcedJob { Name = "eat", What = "eat from the chests", Find = (VillageLife life) => life.ForcedEat() },
			new ForcedJob { Name = "loot", What = "put away loot", Find = (VillageLife life) => life.FindLootWork(false) },
			new ForcedJob { Name = "trade", What = "trade with a wandering trader", Find = (VillageLife life) => life.FindMerchantTradeWork() },
			new ForcedJob { Name = "cook", What = "cook", Find = (VillageLife life) => life.FindCookWork() },
			new ForcedJob { Name = "meal", What = "make a meal at the cauldron", Find = (VillageLife life) => life.FindMealWork() },
			new ForcedJob { Name = "food", What = "get food for chests short of it", Find = (VillageLife life) => life.FindFoodWork() },
			new ForcedJob { Name = "paths", What = "make paths", Find = (VillageLife life) => life.FindPathWork() },
			new ForcedJob { Name = "bridge", What = "build a bridge to a place they'd swim to", Find = (VillageLife life) => life.FindBridgeWork() },
			new ForcedJob { Name = "repair", What = "repair the village", Find = (VillageLife life) => life.FindRepairWork(false) },
			new ForcedJob { Name = "fire", What = "see to a fire that's out", Find = (VillageLife life) => life.FindFireOutWork() },
			new ForcedJob { Name = "gear", What = "repair or put on gear", Find = (VillageLife life) => life.FindGearWork() },
			new ForcedJob { Name = "cart", What = "look after the cart", Find = (VillageLife life) => life.FindCartWork() },
			new ForcedJob { Name = "boat", What = "build back a boat lost on a quest", Find = (VillageLife life) => life.FindBoatWork() },
			new ForcedJob { Name = "chests", What = "build more chests", Find = (VillageLife life) => life.FindChestWork() },
			new ForcedJob { Name = "refinerygate", What = "shut a refinery's gate left open", Find = (VillageLife life) => life.FindRefineryGateWork() },
			new ForcedJob { Name = "rebuild", What = "rebuild the village or stack the fire", Find = (VillageLife life) => life.FindWoodWork() },
			new ForcedJob { Name = "lights", What = "fuel or add lights", Find = (VillageLife life) => life.FindLightWork(out string _) },
			new ForcedJob { Name = "trees", What = "plant a city's trees again", Find = (VillageLife life) => life.FindTreeWork() },
			new ForcedJob { Name = "resin", What = "get resin for the lights", PCOnly = true, Find = (VillageLife life) => life.FindLightSupplyWork() },
			new ForcedJob { Name = "arrows", What = "craft arrows", PCOnly = true, Find = (VillageLife life) => life.FindArrowWork() },
			new ForcedJob { Name = "torch", What = "craft a torch", Find = (VillageLife life) => life.FindTorchWork() },
			new ForcedJob { Name = "sidearm", What = "craft a second weapon", PCOnly = true, Find = (VillageLife life) => life.FindSidearmWork() },
			new ForcedJob { Name = "craftgear", What = "craft better gear", PCOnly = true, Find = (VillageLife life) => life.FindGearCraftWork() },
			new ForcedJob { Name = "upgrade", What = "upgrade gear", PCOnly = true, Find = (VillageLife life) => life.FindUpgradeWork() },
			new ForcedJob { Name = "goal", What = "work toward the village's goal", Find = (VillageLife life) => life.FindGoalWork() },
			new ForcedJob { Name = "mill", What = "fuel the oven, grind barley or spin flax", Find = (VillageLife life) => life.ForcedMill() },
			new ForcedJob { Name = "tools", What = "stock tools", Find = (VillageLife life) => life.FindToolStockWork() },
			new ForcedJob { Name = "lining", What = "line a weapon with silver", PCOnly = true, Find = (VillageLife life) => life.FindLiningWork() },
			new ForcedJob { Name = "silverarrows", What = "take or craft silver arrows", PCOnly = true, Find = (VillageLife life) => life.FindSilverArrowWork() },
			new ForcedJob { Name = "farm", What = "tend the fields", Find = (VillageLife life) => life.ForcedFarm() },
			new ForcedJob { Name = "feed", What = "feed the hens", Find = (VillageLife life) => life.ForcedFeed() },
			new ForcedJob { Name = "feedvalkyrie", What = "feed a hurt, hungry valkyrie", Find = (VillageLife life) => life.ForcedValkyrieFeed() },
			new ForcedJob { Name = "shield", What = "fuel a shield generator", Find = (VillageLife life) => life.ShieldToFuel() },
			new ForcedJob { Name = "hive", What = "build a beehive", Find = (VillageLife life) => life.FindHiveWork() },
			new ForcedJob { Name = "teach", What = "teach a forsaken power", Find = (VillageLife life) => life.FindTeachWork() },
			new ForcedJob { Name = "talk", What = "talk with another viking", Find = (VillageLife life) => life.ForcedTalk() },
			new ForcedJob { Name = "pet", What = "pet one of the village's animals", Find = (VillageLife life) => life.ForcedPet() },
			new ForcedJob { Name = "stock", What = "stock the chests with wood", Find = (VillageLife life) => life.ForcedStock() },
			new ForcedJob { Name = "forage", What = "forage", Find = (VillageLife life) => life.ForcedForage() },
			new ForcedJob { Name = "hunt", What = "hunt", PCOnly = true, Find = (VillageLife life) => life.ForcedHunt() },
			new ForcedJob { Name = "slaughter", What = "slaughter livestock", Find = (VillageLife life) => new HuntJob(life, HasBow(life.humanoid), null, true) },
			new ForcedJob { Name = "train", What = "train on the training dummy", PCOnly = true, Find = (VillageLife life) => life.ForcedTrain() },
			new ForcedJob { Name = "lookout", What = "keep a lookout from the tower", Find = (VillageLife life) => life.ForcedLookout() },
			new ForcedJob { Name = "rest", What = "get rested again by the fire", Find = (VillageLife life) => new GatherJob(life, true) },
			new ForcedJob { Name = "gather", What = "gather at the fire", Find = (VillageLife life) => new GatherJob(life, false) },
			new ForcedJob { Name = "sleep", What = "sleep", Find = (VillageLife life) => new RestJob(life) },
			new ForcedJob { Name = "watch", What = "keep watch", PCOnly = true, Find = (VillageLife life) => new WatchJob(life) },
			new ForcedJob { Name = "wisps", What = "pick wisps on watch", PCOnly = true, Find = (VillageLife life) => life.FindWispWork() },
			new ForcedJob { Name = "stroll", What = "stroll", Find = (VillageLife life) => new StrollJob(life) },
			new ForcedJob { Name = "idle", What = "stand about", Find = (VillageLife life) => new IdleJob(life, IdleTimeMax) }
		};

		/// <summary>
		/// Lists the names of the jobs a viking can be made to take up (see Force)
		/// </summary>
		/// <returns>The names, in order</returns>
		public static List<string> ForcedJobNames()
		{
			return(ForcedJobs.ConvertAll((ForcedJob each) => each.Name));
		}

		/// <summary>
		/// Has the viking drop what it's doing and take up a job at once, whatever comes first and whatever its turn - as
		/// long as there's that work for it to do now, found the way it finds it for itself, so the job claims what it
		/// works on as usual. A job only PC vikings do isn't given to an NPC viking. The work is looked for once it has
		/// stopped, so what its old job held is free for it - should there be none, it picks its next job as usual - or,
		/// keeping its job until the work is found, looked for first, so a viking with none for it carries on as it was
		/// </summary>
		/// <param name="name">The job's name (see ForcedJobNames), in any case</param>
		/// <param name="result">Set to what it took up, or why it didn't</param>
		/// <param name="keepUntilFound">True to keep its job until the work is found</param>
		/// <returns>True when it took the job up</returns>
		public bool Force(string name, out string result, bool keepUntilFound = false)
		{
			ForcedJob forced = ForcedJobs.Find((ForcedJob each) => string.Equals(each.Name, name, System.StringComparison.OrdinalIgnoreCase));
			if (forced == null)
			{
				result = "there's no job called " + name;
				return(false);
			}
			if (!active)
			{
				result = "its village life doesn't run on this client";
				return(false);
			}
			if (forced.PCOnly && Peaceful())
			{
				result = "NPC Vikings don't " + forced.What;
				return(false);
			}
			// Stopped first, so what it held for its old job is let go before the new one claims its work
			if (!keepUntilFound)
			{
				Interrupt("a console command");
			}
			Job found = forced.Find(this);
			if (found == null)
			{
				result = "found nothing to " + forced.What + " now";
				return(false);
			}
			if (keepUntilFound)
			{
				Interrupt("a console command");
			}
			refusedJobs.Remove(JobName(found));
			job = found;
			job.Begin();
			result = found.Describe();
			Plugin.Log.LogInfo("Job: " + LogName() + " was made to " + forced.What + " by a console command - " + result);
			return(true);
		}

		/// <summary>
		/// Finds a chest with food for the viking to eat from, as when it's wounded
		/// </summary>
		/// <returns>The job, or null when the chests hold no food for it</returns>
		private Job ForcedEat()
		{
			Container pantry = FindFoodChest(false);
			return((pantry != null) ? new EatJob(this, pantry, false) : null);
		}

		/// <summary>
		/// Finds another viking to talk with, the way the viking picks one with no work to do (see FindPartner)
		/// </summary>
		/// <returns>The job, or null when no viking near is free to talk</returns>
		private Job ForcedTalk()
		{
			VillageLife partner = FindPartner();
			if (partner == null)
			{
				return(null);
			}
			TalkSession session = new TalkSession(this, partner, Random.Range(TalkTimeMin, TalkTimeMax));
			partner.JoinTalk(session);
			return(new TalkJob(this, session));
		}

		/// <summary>
		/// Finds one of the village's animals for the viking to pet (see FindPetAnimal)
		/// </summary>
		/// <returns>The job, or null when there's none</returns>
		private Job ForcedPet()
		{
			Character animal = FindPetAnimal();
			return((animal != null) ? new PetJob(this, animal) : null);
		}

		/// <summary>
		/// Finds a chest with room for wood for the viking to stock (see FindStockChest)
		/// </summary>
		/// <returns>The job, or null when none has room</returns>
		private Job ForcedStock()
		{
			Container store = FindStockChest();
			return((store != null) ? new StockJob(this, store) : null);
		}

		/// <summary>
		/// Has the viking forage, when there's honey in a hive or something to forage
		/// </summary>
		/// <returns>The job, or null when there's nothing to forage</returns>
		private Job ForcedForage()
		{
			return((FindHive() != null || FindForage(null, out Vector3 _) != null) ? new ForageJob(this) : null);
		}

		/// <summary>
		/// Has the viking hunt, when it may and there's prey, or a bird for an archer
		/// </summary>
		/// <returns>The job, or null when there's nothing to hunt</returns>
		private Job ForcedHunt()
		{
			if (!MayHunt(out bool archer) || (FindPrey(archer, null, false) == null && !(archer && FindBird(null) != null)))
			{
				return(null);
			}
			return(new HuntJob(this, archer, null, false));
		}

		/// <summary>
		/// Has the viking train on one of the village's training dummies, however lately it last trained, when it has a
		/// melee weapon or a bow fit to train with - a free one (see FreeDummy), or the first when others train on them all
		/// </summary>
		/// <returns>The job, or its gear to repair first when it has nothing fit to train with (see FitToTrain) - or null
		/// when that has no station either, or the village has no dummy standing that it can train on (see
		/// TrainableDummies)</returns>
		private Job ForcedTrain()
		{
			if (!HasTrainingWeapon())
			{
				return(FindGearWork());
			}
			List<VillageTraining.Stand> standing = TrainableDummies(VillageTraining.Standing(village));
			if (standing.Count == 0)
			{
				return(null);
			}
			return(new TrainJob(this, FreeDummy(standing) ?? standing[0]));
		}

		/// <summary>
		/// Has the viking keep a lookout from one of the village's towers, however lately it last kept one
		/// </summary>
		/// <returns>The job, or null when the village has no tower standing</returns>
		private Job ForcedLookout()
		{
			return(VillageLookout.Pick(village, out Vector3 spot) ? new LookoutJob(this, spot) : null);
		}
	}
}
