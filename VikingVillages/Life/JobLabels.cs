using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The short name of each job a viking can be doing, shown under its name once it knows the player (see
	/// VillageLife.JobLabel) - just what it's doing, like "cook", with none of the detail debug mode shows
	/// </summary>
	internal static class JobLabels
	{
		/// <summary>
		/// The short name of each job, by its class's name, "" for standing about, which shows nothing - a job that goes by
		/// more than one is worked out by For
		/// </summary>
		internal static readonly Dictionary<string, string> Names = new Dictionary<string, string>
		{
			{ "AddedJob", "work" },
			{ "AmmoJob", "fill quiver" },
			{ "ArrowJob", "make arrows" },
			{ "BoatRebuildJob", "build boat" },
			{ "BridgeJob", "build bridge" },
			{ "CartBuildJob", "build cart" },
			{ "CartFetchJob", "fetch cart" },
			{ "CartTakeDownJob", "take down cart" },
			{ "CartUnloadJob", "unload cart" },
			{ "ChestBuildJob", "build chest" },
			{ "ComeJob", "come over" },
			{ "CookJob", "cook" },
			{ "DanceJob", "dance" },
			{ "DeliverJob", "deliver" },
			{ "EatJob", "eat" },
			{ "EnvoyTalkJob", "talk with Dvergr" },
			{ "FarmJob", "tend fields" },
			{ "FeastEatJob", "eat from a feast" },
			{ "FeastServeJob", "set out feasts" },
			{ "FeedJob", "feed hens" },
			{ "ValkyrieFeedJob", "feed valkyrie" },
			{ "ShieldFuelJob", "fuel shield generator" },
			{ "OvenFuelJob", "fuel oven" },
			{ "ForageJob", "forage" },
			{ "HoneyJob", "take honey" },
			{ "FuelJob", "tend fire" },
			{ "GatherJob", "gather at fire" },
			{ "GearJob", "repair gear" },
			{ "GearUpgradeJob", "upgrade gear" },
			{ "GuardJob", "guard" },
			{ "HammerJob", "get a hammer" },
			{ "CityRaidJob", "defend the city" },
			{ "GreetGuestJob", "welcome a traveler" },
			{ "WelcomePlayerJob", "welcome a newcomer" },
			{ "GateWaitJob", "wait at the gate" },
			{ "SpouseKissJob", "kiss their spouse" },
			{ "ShakeHandsJob", "shake hands" },
			{ "KissPlayerJob", "kiss a player" },
			{ "HostEnvoyJob", "host the Dvergr envoy" },
			{ "AwaitEnvoyJob", "wait for the Dvergr envoy" },
			{ "SeeOffEnvoyJob", "see the Dvergr envoy out" },
			{ "HiveJob", "build beehive" },
			{ "WildHiveJob", "wild beehive" },
			{ "SpawnerJob", "take out spawner" },
			{ "HuntJob", "hunt" },
			{ "IdleJob", "" },
			{ "KeepByJob", "guard trader" },
			{ "LeaveJob", "leave" },
			{ "LightBuildJob", "add lighting" },
			{ "LightFuelJob", "fuel lights" },
			{ "LookoutJob", "keep lookout" },
			{ "WatchPostJob", "keep watch" },
			{ "EscortJob", "guard a Farmer" },
			{ "GateWorkJob", "work the gates" },
			{ "CapeJob", "swap capes" },
			{ "CelebrationGearJob", "fetch or take back celebration gear" },
			{ "CelebrateJob", "celebrate in the plaza" },
			{ "FireworksJob", "fetch or put back the fireworks" },
			{ "WeddingCrownsJob", "bring the crowns for a wedding" },
			{ "HandCrownJob", "hand over a wedding crown" },
			{ "FoodGiftJob", "give their food to a city low on food" },
			{ "LootJob", "put away loot" },
			{ "MealJob", "cook meal" },
			{ "MerchantTradeJob", "trade with trader" },
			{ "CityTraderDealJob", "deal with trader" },
			{ "MindShopJob", "mind shop" },
			{ "SortChestsJob", "sort chests" },
			{ "RestockJob", "restock" },
			{ "RespawnAidJob", "bring food to a player" },
			{ "AidPutBackJob", "put back food" },
			{ "BrewJob", "brew" },
			{ "MournJob", "mourn" },
			{ "OutpostGuardJob", "guard the Farmer" },
			{ "OutpostTripJob", "go to or from the Meadows farm" },
			{ "PartnerMournJob", "mourn" },
			{ "PartyArriveJob", "arrive" },
			{ "PartyLeaveJob", "leave" },
			{ "PathJob", "make paths" },
			{ "PetJob", "pet animals" },
			{ "PlantTreeJob", "plant tree" },
			{ "PlayMusicJob", "play music" },
			{ "QuestLeaveJob", "leave on quest" },
			{ "QuestLootJob", "put away loot" },
			{ "RebuildJob", "rebuild" },
			{ "RefineryGateJob", "shut gate" },
			{ "RepairJob", "repair" },
			{ "RestJob", "sleep" },
			{ "SitJob", "sit" },
			{ "MillJob", "grind barley" },
			{ "SmeltJob", "smelt" },
			{ "SnowGroundJob", "clear snow" },
			{ "SnowJob", "clear snow" },
			{ "StockJob", "gather wood" },
			{ "StrollJob", "stroll" },
			{ "TakeDownJob", "take down log" },
			{ "TakeTorchJob", "take torch" },
			{ "TalkJob", "talk" },
			{ "TeachJob", "teach power" },
			{ "TorchJob", "make torch" },
			{ "TrainJob", "train" },
			{ "TradeJob", "trade food" },
			{ "UnburdenJob", "lighten load" },
			{ "UpgradeJob", "gear up" },
			{ "WatchJob", "keep watch" },
			{ "WeaponJob", "make weapon" },
			{ "WispJob", "pick wisps" }
		};

		/// <summary>
		/// How the description of minding a building starts, before what the building is called and a comma
		/// </summary>
		private const string MindStart = "Mind the ";

		/// <summary>
		/// Gets a job's short name - by its class, but for sitting at the fire to warm up, rest or linger, a traveler
		/// resting the night there, gathering indoors or in a city's tavern rather than at the fire, slaughtering
		/// livestock rather than hunting, which building is minded, spinning flax rather than grinding barley,
		/// and a merchant standing at its spot to trade, which its description tells apart. A job another mod added goes by
		/// the name its mod gives it, which is its description
		/// </summary>
		/// <param name="job">The name of the job's class</param>
		/// <param name="description">The job's description for debug mode (see VillageLife.DebugJob)</param>
		/// <param name="trading">Whether the viking is a merchant trading now</param>
		/// <returns>The short name, or "" for a job it has none for</returns>
		internal static string For(string job, string description, bool trading)
		{
			description = (description ?? "");
			if (trading && (job == "IdleJob" || job == "KeepByJob"))
			{
				return("trade");
			}
			if (job == "AddedJob" && description.Length > 0)
			{
				return(description);
			}
			if (job == "GatherJob")
			{
				if (description.StartsWith("Warm up"))
				{
					return("warm up");
				}
				if (description.StartsWith("Rest the night"))
				{
					return("rest by fire");
				}
				if (description.StartsWith("Rest"))
				{
					return("rest");
				}
				if (description.StartsWith("Sit"))
				{
					return("sit by fire");
				}
				// Said with where, so it doesn't read as gathering wood or stone
				if (description.StartsWith("Gather inside the tavern"))
				{
					return("gather at tavern");
				}
				return((description.StartsWith("Gather inside") ? "gather indoors" : "gather at fire"));
			}
			if (job == "MindShopJob" && description.StartsWith(MindStart))
			{
				return("mind " + description.Substring(MindStart.Length).Split(',')[0].ToLowerInvariant());
			}
			if (job == "SortChestsJob")
			{
				if (description.StartsWith("Fetching"))
				{
					return("fetch from farm");
				}
				if (description.StartsWith("Taking in"))
				{
					return("take in pelts");
				}
				return((description.StartsWith("Stocking") ? "stock shop wood" : "sort chests"));
			}
			if (job == "HuntJob" && description.StartsWith("Slaughter"))
			{
				return("slaughter");
			}
			if (job == "MillJob" && description.Contains(VillageLife.SpinningWheelPrefab))
			{
				return("spin flax");
			}
			return(Names.TryGetValue(job, out string name) ? name : "");
		}
	}
}
