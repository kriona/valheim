using BepInEx;
using BepInEx.Configuration;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace ZombieApocalypse
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.ZombieApocalypse";
		public const string PluginName = "Zombie Apocalypse";
		public const string PluginVersion = "1.0.0";

		private const string RisingSection = "Rising";
		private const string ZombiesSection = "Zombies";
		private const string DeathSection = "Death";
		private const string VikingGearSection = "Viking Gear";
		private const string PowersSection = "Forsaken Powers";
		private const string RaidsSection = "Raids";
		private const string SafeCircleSection = "Safe Circle";

		/// <summary>
		/// Undead creatures outside the Undead faction, and creatures that were never alive
		/// </summary>
		private const string DefaultExcludedCreatures = "Charred_*, Skeleton_DeepNorth, BonemawSerpent, FallenValkyrie, ShadowPerson, StoneGolem, Mistile";

		public static ConfigEntry<int> RiseChance;
		public static ConfigEntry<int> FireStaysDead;
		public static ConfigEntry<float> RiseDelay;
		public static ConfigEntry<float> RiseDuration;
		public static ConfigEntry<bool> WakeUpAnimation;
		public static ConfigEntry<bool> TamedCreaturesRise;
		public static ConfigEntry<bool> AnimalsRise;
		public static ConfigEntry<float> AnimalDamage;
		public static ConfigEntry<string> ExcludedCreatures;
		public static ConfigEntry<int> ZombieHealth;
		public static ConfigEntry<int> WoundedSpeed;
		public static ConfigEntry<int> ZombieLurch;
		public static ConfigEntry<float> PoisonCloudChance;
		public static ConfigEntry<bool> UndeadWeaknesses;
		public static ConfigEntry<string> ZombieName;
		public static ConfigEntry<Color> ZombieColor;
		public static ConfigEntry<float> ZombieSaturation;
		public static ConfigEntry<float> ZombieMottling;
		public static ConfigEntry<float> ZombieMottleSize;
		public static ConfigEntry<bool> ZombieEyes;
		public static ConfigEntry<Color> ZombieEyeColor;
		public static ConfigEntry<bool> ZombieFlies;
		public static ConfigEntry<float> ZombieBuzzVolume;
		public static ConfigEntry<int> ZombieHazeStrength;
		public static ConfigEntry<bool> TombstoneZombies;
		public static ConfigEntry<bool> VikingRaids;
		public static ConfigEntry<float> GearDropChance;
		public static ConfigEntry<int> GearDropMax;
		public static ConfigEntry<float> WorldPowerChance;
		public static ConfigEntry<float> TombstonePowerChance;
		public static ConfigEntry<float> PowerCooldown;
		public static ConfigEntry<float> SafeRadius;

		/// <summary>
		/// The plugin's log
		/// </summary>
		internal static BepInEx.Logging.ManualLogSource Log;

		private ConfigWatcher watcher;

		/// <summary>
		/// Binds the settings, watches the config file for changes and applies the patches
		/// </summary>
		private void Awake()
		{
			Log = Logger;
			VikingMod.Init(PluginGuid, PluginName, PluginVersion, Logger);
			ModSwitch.Bind(Config, true);
			RiseChance = Config.Bind(RisingSection, "RiseChance", 100, new ConfigDescription("Percent chance that a slain creature rises as a zombie - with Viking Villages, PC vikings talk of the dead rising and stand ready over their village's dead while it's above 0", new AcceptableValueRange<int>(0, 100)));
			FireStaysDead = Config.Bind(RisingSection, "FireStaysDead", 25, new ConfigDescription("A creature that took at least this percent of the damage that killed it as fire (e.g., burning, fire arrows or a fire staff) stays dead - 0 to let burned creatures rise too, and to keep Viking Villages' PC vikings from talking of burning the dead", new AcceptableValueRange<int>(0, 100)));
			RiseDelay = Config.Bind(RisingSection, "RiseDelay", 5f, new ConfigDescription("Seconds a corpse lies on the ground before it starts to get up", new AcceptableValueRange<float>(0f, 120f)));
			RiseDuration = Config.Bind(RisingSection, "RiseDuration", 2.5f, new ConfigDescription("Seconds a corpse takes to get up", new AcceptableValueRange<float>(0.5f, 10f)));
			WakeUpAnimation = Config.Bind(RisingSection, "WakeUpAnimation", true, "Creatures that can sleep (e.g., trolls and bears) get up with their own wake-up animation");
			TamedCreaturesRise = Config.Bind(RisingSection, "TamedCreaturesRise", true, "Tamed creatures rise too, as wild zombies that attack their old owners - false leaves them dead");
			ExcludedCreatures = Config.Bind(RisingSection, "ExcludedCreatures", DefaultExcludedCreatures, "Creatures that never rise, as a comma-separated list of prefab names - a name ending in * matches every prefab starting with it. Creatures in the Undead faction, bosses and summons never rise either way");
			AnimalsRise = Config.Bind(RisingSection, "AnimalsRise", true, "Animals that only flee (e.g., deer and hares) rise too, as zombies that run at their enemies and ram them");
			AnimalDamage = Config.Bind(ZombiesSection, "AnimalDamage", 10f, new ConfigDescription("Blunt damage a zombie animal's ram does, plus half as much again for each star", new AcceptableValueRange<float>(0f, 500f)));
			ZombieHealth = Config.Bind(ZombiesSection, "ZombieHealth", 100, new ConfigDescription("A zombie's health as a percent of the creature's", new AcceptableValueRange<int>(10, 1000)));
			WoundedSpeed = Config.Bind(ZombiesSection, "WoundedSpeed", 66, new ConfigDescription("How fast a zombie moves as its health runs out, as a percent of its full speed - it moves at full speed down to half health, then slows steadily to this", new AcceptableValueRange<int>(10, 100)));
			ZombieLurch = Config.Bind(ZombiesSection, "ZombieLurch", 100, new ConfigDescription("How much zombies lurch as they walk - on two legs hunched over with their head lolling, dragging a stiff leg with the arm on that side hanging, and on four limping on a stiff front leg with their head hung low - from 0, which leaves them walking as the creature does, to 100. Each zombie lurches somewhere between this and twice this", new AcceptableValueRange<int>(0, 100)));
			PoisonCloudChance = Config.Bind(ZombiesSection, "PoisonCloudChance", 25f, new ConfigDescription("Percent chance that a zombie's corpse leaves a small cloud of weak poison for a few seconds when it rots away, from the Black Forest on", new AcceptableValueRange<float>(0f, 100f)));
			UndeadWeaknesses = Config.Bind(ZombiesSection, "UndeadWeaknesses", true, "Zombies take damage like the undead - immune to poison, weak to spirit (silver) and fire, and tougher against arrows and other pierce damage");
			ZombieName = Config.Bind(ZombiesSection, "ZombieName", "Zombie", "Word put in front of a zombie's name, or empty to leave its name as it is");
			ZombieColor = Config.Bind(ZombiesSection, "ZombieColor", (Color)new Color32(178, 217, 153, 255), "Color a zombie's skin is multiplied by, as RRGGBBAA hex - white leaves the color as it is");
			ZombieSaturation = Config.Bind(ZombiesSection, "ZombieSaturation", -1f, new ConfigDescription("How much a zombie's colors are washed out - 0 leaves them as they are and -1 makes them gray", new AcceptableValueRange<float>(-1f, 1f)));
			ZombieMottling = Config.Bind(ZombiesSection, "ZombieMottling", 0.25f, new ConfigDescription("How dark the rotten patches on a zombie's skin are - 0 leaves none and 1 makes them black", new AcceptableValueRange<float>(0f, 1f)));
			ZombieMottleSize = Config.Bind(ZombiesSection, "ZombieMottleSize", 6f, new ConfigDescription("How many rotten patches fit across a creature's texture - higher makes smaller patches", new AcceptableValueRange<float>(1f, 32f)));
			ZombieEyes = Config.Bind(ZombiesSection, "ZombieEyes", true, "Zombies' eyes glow ZombieEyeColor - creatures with glowing eyes (e.g., greydwarfs, dvergr and necks) have them recolored, and ones with eyes painted on (e.g., boars, wolves and trolls) get glowing eyeballs");
			ZombieEyeColor = Config.Bind(ZombiesSection, "ZombieEyeColor", (Color)new Color32(255, 26, 13, 255), "Color zombies' eyes glow, as RRGGBBAA hex");
			ZombieFlies = Config.Bind(ZombiesSection, "ZombieFlies", true, "Zombies carry the draugr's swarm of flies and faint green haze");
			ZombieBuzzVolume = Config.Bind(ZombiesSection, "ZombieBuzzVolume", 0.4f, new ConfigDescription("How loud zombies' flies buzz, from 0 for silent to 1 - a beehive is 0.8", new AcceptableValueRange<float>(0f, 1f)));
			ZombieHazeStrength = Config.Bind(ZombiesSection, "ZombieHazeStrength", 50, new ConfigDescription("How much green haze a zombie gives off, as a percent of a draugr's - zombies crowded together thin theirs further so a crowd's haze adds up to about three zombies' worth", new AcceptableValueRange<int>(0, 200)));
			TombstoneZombies = Config.Bind(DeathSection, "TombstoneZombies", true, "When a zombie kills you, your body gets back up as a zombie viking with your health, wearing your armor and carrying your things, and leaves them in your tombstone when it's killed - food, silver ore and ingots, and spirit weapons stay in your tombstone");
			VikingRaids = Config.Bind(RaidsSection, "VikingRaids", true, "Zombie vikings can raid your base in any biome, armed for the biome it's in - false leaves them out of the raids, though a raid already underway carries on");
			VikingRaids.SettingChanged += (sender, args) => VikingRaid.UpdateEnabled();
			SafeRadius = Config.Bind(SafeCircleSection, "SafeRadius", 100f, new ConfigDescription("Meters around the spawn stones where no zombie or other undead creature spawns, rises, walks or hunts anyone, marked by a shimmering wall at its edge, a ring on the map and a white light over the stones - 0 for none", new AcceptableValueRange<float>(0f, 5000f)));
			VikingSettings.ZombieArmorChance = Config.Bind(VikingGearSection, "ZombieArmorChance", 65, new ConfigDescription("Percent chance that a zombie viking of the world wears armor - always the set's chest and legs", new AcceptableValueRange<int>(0, 100)));
			VikingSettings.HelmetChance = Config.Bind(VikingGearSection, "HelmetChance", 50, new ConfigDescription("Percent chance that a zombie viking wearing armor also wears the set's helmet", new AcceptableValueRange<int>(0, 100)));
			VikingSettings.CapeChance = Config.Bind(VikingGearSection, "CapeChance", 50, new ConfigDescription("Percent chance that a zombie viking wearing armor also wears the set's cape - from the Mountains on, every one wears one", new AcceptableValueRange<int>(0, 100)));
			VikingSettings.ZombieWeaponChance = Config.Bind(VikingGearSection, "ZombieWeaponChance", 85, new ConfigDescription("Percent chance that a zombie viking of the world wields a weapon - without one, it fights with its fists", new AcceptableValueRange<int>(0, 100)));
			VikingSettings.ShieldChance = Config.Bind(VikingGearSection, "ShieldChance", 40, new ConfigDescription("Percent chance that a zombie viking carries a shield, unless its weapon takes both hands", new AcceptableValueRange<int>(0, 100)));
			VikingSettings.ZombieStarsUpgradeGear = Config.Bind(VikingGearSection, "ZombieStarsUpgradeGear", true, "Each of a zombie viking's stars upgrades its gear one level - false leaves it all at level 1");
			VikingSettings.ZombieDurabilityMin = Config.Bind(VikingGearSection, "ZombieDurabilityMin", 50, new ConfigDescription("Least durability a zombie viking's gear spawns with, as a percent of full", new AcceptableValueRange<int>(1, 100)));
			VikingSettings.ZombieDurabilityMax = Config.Bind(VikingGearSection, "ZombieDurabilityMax", 95, new ConfigDescription("Most durability a zombie viking's gear spawns with, as a percent of full", new AcceptableValueRange<int>(1, 100)));
			GearDropChance = Config.Bind(VikingGearSection, "GearDropChance", 5f, new ConfigDescription("Percent chance that a zombie viking drops each piece of its gear, as worn as it is, when it dies", new AcceptableValueRange<float>(0f, 100f)));
			GearDropMax = Config.Bind(VikingGearSection, "GearDropMax", 2, new ConfigDescription("Most pieces of gear a zombie viking drops", new AcceptableValueRange<int>(0, 10)));
			VikingSettings.ZombieArmorEffectiveness = Config.Bind(VikingGearSection, "ZombieArmorEffectiveness", 50, new ConfigDescription("How well armor protects a zombie viking, tombstone ones included, as a percent of how well it protects a player - armor is made for creatures' hits, so at 100 a zombie viking is about twice as hard to kill", new AcceptableValueRange<int>(0, 200)));
			WorldPowerChance = Config.Bind(PowersSection, "WorldPowerChance", 10f, new ConfigDescription("Percent chance that a zombie viking of the world uses its biome's forsaken power the first time it spots an enemy", new AcceptableValueRange<float>(0f, 100f)));
			TombstonePowerChance = Config.Bind(PowersSection, "TombstonePowerChance", 50f, new ConfigDescription("Percent chance that a tombstone zombie viking uses your forsaken power when a player first comes near, if the power was ready when you died", new AcceptableValueRange<float>(0f, 100f)));
			PowerCooldown = Config.Bind(PowersSection, "PowerCooldown", 30f, new ConfigDescription("Seconds after any zombie viking uses a forsaken power before another can - a viking whose chance comes up during it loses its chance", new AcceptableValueRange<float>(0f, 3600f)));
			watcher = new ConfigWatcher(Config, Logger, PluginName);
			ConfigSync.Init(Config, "ZombieBuzzVolume", "ZombieHazeStrength");
			ModSwitch.Start(PluginGuid, OnSwitched);
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Takes what the mod added out of the world and the game's data when it's turned off, and adds its spawns, raid
		/// and lines to what's already loaded when it's turned on, as the patches would have as it loaded
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
		private static void OnSwitched(bool on)
		{
			if (on)
			{
				SwitchOn();
			}
			else
			{
				SwitchOff();
			}
			SilverLining.RefreshForge();
		}

		/// <summary>
		/// Forgets the deaths and blocks under way, takes the vikings' spawns, Hugin's tips and the safe circle's wall,
		/// light and map ring out of the game, has the server remove the zombies, and in a world, hides the zombies and
		/// their corpses until then and takes the raid, the mages' spells and the traders' lines out of it
		/// </summary>
		private static void SwitchOff()
		{
			Dying.Reset();
			VikingCore.Pending = null;
			SilverShield.EndBlock();
			FireKills.Forget();
			SpiritKills.Forget();
			ButcherKills.Forget();
			VikingSpawns.RemoveFromBodyPiles();
			VikingSpawns.RemoveFromSpawnLists();
			SilverHint.Remove();
			SafeCircleHint.Remove();
			SafeCircleScene.Remove();
			ZombieSweep.Request();
			if (ZNet.instance == null)
			{
				return;
			}
			HiddenZombies.RemoveLoaded();
			VikingRaid.Remove();
			SpiritSpells.TakeFromMages();
			TraderTalk.RemoveFromLoaded();
		}

		/// <summary>
		/// Adds the vikings' spawns, the raid, the mages' spells and the traders' lines to the world already loaded -
		/// outside a world, the patches add them as the next one loads
		/// </summary>
		private static void SwitchOn()
		{
			if (ZNet.instance == null || ZNetScene.instance == null)
			{
				return;
			}
			VikingSpawns.AddToBodyPiles(ZNetScene.instance);
			VikingSpawns.AddToLoadedSpawnLists();
			if (RandEventSystem.instance != null)
			{
				VikingRaid.Add(RandEventSystem.instance);
			}
			SpiritSpells.GiveToMages();
			TraderTalk.AddToLoaded();
		}

		/// <summary>
		/// Reads the config file again once it has been saved, and shares or puts back the server's settings after a
		/// change, whether or not the mod is on, sweeps the zombies out of the world once it's off, and shows the safe
		/// circle while it's on
		/// </summary>
		private void Update()
		{
			watcher.Update();
			ConfigSync.Update();
			ZombieSweep.Update();
			if (ModSwitch.IsOn)
			{
				SafeCircleScene.Update();
			}
		}

		/// <summary>
		/// Stops watching the config file and removes the patches when the plugin unloads
		/// </summary>
		private void OnDestroy()
		{
			watcher?.Dispose();
			ModSwitch.Stop();
			HiddenPrefabs.Stop();
		}
	}
}
