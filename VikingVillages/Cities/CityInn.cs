using System.Collections.Generic;
using System.Globalization;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's taverns renting their beds to players for the night (see CITIES.md's Homes and Beds) - any tavern bed but
	/// the Tavernkeeper's, while no one else has it, for Rent coins paid into the city's treasury. The player can sleep in
	/// it and it's their spawn point until the next morning, when the spawn point they had before comes back, and the
	/// vikings leave it alone that night, the one who calls it their own sleeping elsewhere
	/// </summary>
	/// <remarks>
	/// No player can claim a city's beds (see CityHomes.PlayerMayClaim), and the game respawns a player only at a bed
	/// they own, so a bed rented to the local player counts as their own for that (see RentedBedCurrentPatch). The
	/// spawn point they had before is kept on their character for each world (see RestoreKey) and given back in
	/// Update, as long as the rented bed is still their spawn point then
	/// </remarks>
	internal static class CityInn
	{
		/// <summary>
		/// What a night costs, in coins
		/// </summary>
		internal const int Rent = 10;

		/// <summary>
		/// On a rented bed, the ID and name of the player who rented it and when the rent runs out, in the world's time
		/// in whole seconds
		/// </summary>
		public static readonly int RenterKey = "kriona.VikingVillages.innRenter".GetStableHashCode();
		public static readonly int RenterNameKey = "kriona.VikingVillages.innRenterName".GetStableHashCode();
		public static readonly int RentUntilKey = "kriona.VikingVillages.innRentUntil".GetStableHashCode();

		/// <summary>
		/// The start of the key on a player's character, followed by the world's UID, of the bed they rent in that world,
		/// when the rent runs out and the spawn point they had before (see WriteRent)
		/// </summary>
		internal const string RestoreKey = "kriona.VikingVillages.innRent.";

		/// <summary>
		/// How far through a day the game's morning starts, which a rent runs to, as EnvMan.GetMorningStartSec has it
		/// </summary>
		internal const double MorningShare = 0.15;

		/// <summary>
		/// How near a spawn point has to be to a bed's to be that bed, in meters, as Bed.IsCurrent has it
		/// </summary>
		private const float SpawnMatch = 1f;

		/// <summary>
		/// How often Update looks at whether the local player's rent has run out, in seconds
		/// </summary>
		private const float RestoreInterval = 2f;
		private static float nextRestore;

		/// <summary>
		/// How long whether a bed can be rented is kept before it's looked at again, in seconds, since a bed's hover text
		/// asks every frame
		/// </summary>
		private const float RentableRecheck = 1f;

		/// <summary>
		/// Each bed's last answer to whether it can be rented, and when, by its ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<float, bool>> rentable = new Dictionary<ZDOID, KeyValuePair<float, bool>>();

		/// <summary>
		/// What a player is told - the rent on the use key, a rented bed's lines, and on using one they can't have
		/// </summary>
		internal static readonly string RentPrompt = "Rent for the night (" + Rent + " coins)";
		internal const string RentedLine = "Rented for the night";
		internal const string RentedByLine = "Rented by {0} for the night";
		internal const string TooFewCoins = "You need {0} coins to rent this bed";
		internal const string Occupied = "Someone is sleeping in this bed";
		internal const string RentedByOther = "Someone else has rented this bed for the night";
		internal const string AlreadyRenting = "You've already rented a bed for the night";
		internal const string Rented = "You've rented this bed for the night";
		internal const string NightOver = "Your night at the tavern is over - your spawn point is back where it was";

		/// <summary>
		/// Works out when a rent paid at a moment runs out - the start of the next morning, the way EnvMan.SkipToMorning
		/// works it out, so a bed rented before dawn runs to that dawn
		/// </summary>
		/// <param name="now">The world's time, in seconds</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <returns>When it runs out, in the world's time in whole seconds</returns>
		internal static long RentUntil(double now, long dayLength)
		{
			if (dayLength <= 0L)
			{
				return((long)now);
			}
			double morning = dayLength * MorningShare;
			long day = (long)System.Math.Floor((now - morning) / dayLength);
			return((long)System.Math.Ceiling((day + 1) * (double)dayLength + morning));
		}

		/// <summary>
		/// Checks whether a bed is rented at a moment
		/// </summary>
		/// <param name="renter">The ID of the player who last rented it, or 0</param>
		/// <param name="until">When their rent runs out, in the world's time in whole seconds</param>
		/// <param name="now">The world's time, in seconds</param>
		/// <returns>True while it is</returns>
		internal static bool RentedAt(long renter, long until, double now)
		{
			return(renter != 0L && now < until);
		}

		/// <summary>
		/// Gets the player a bed is rented to now
		/// </summary>
		/// <param name="bed">The bed's ZDO</param>
		/// <returns>Their ID, or 0 when it isn't rented</returns>
		internal static long RenterNow(ZDO bed)
		{
			long renter = bed.GetLong(RenterKey, 0L);
			if (renter == 0L || ZNet.instance == null)
			{
				return(0L);
			}
			return(RentedAt(renter, bed.GetLong(RentUntilKey, 0L), ZNet.instance.GetTimeSeconds()) ? renter : 0L);
		}

		/// <summary>
		/// Checks whether a bed can be rented - one of a city's taverns' beds, but not the one a sign marks as the
		/// Tavernkeeper's (see CityMarks.WorkBeds) nor one a Tavernkeeper holds - from its last answer when that's within
		/// RentableRecheck
		/// </summary>
		/// <param name="bed">The bed</param>
		/// <returns>True when it can</returns>
		internal static bool Rentable(Bed bed)
		{
			ZDO zdo = bed.m_nview.GetZDO();
			float now = Time.time;
			if (rentable.TryGetValue(zdo.m_uid, out KeyValuePair<float, bool> kept) && now - kept.Key < RentableRecheck)
			{
				return(kept.Value);
			}
			if (rentable.Count > 256)
			{
				rentable.Clear();
			}
			bool answer = TavernBed(bed, zdo);
			rentable[zdo.m_uid] = new KeyValuePair<float, bool>(now, answer);
			return(answer);
		}

		/// <summary>
		/// Checks whether a bed is one of a city's taverns' beds that isn't its Tavernkeeper's (see Rentable) or a
		/// Dvergr's, which only the Dvergr sleep in
		/// </summary>
		/// <param name="bed">The bed</param>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True when it is</returns>
		private static bool TavernBed(Bed bed, ZDO zdo)
		{
			Vector3 position = bed.transform.position;
			Village village = Village.Find(position);
			if (village == null || !village.IsCity() || !village.Contains(position) || !PCDvergr.SleepsIn(false, zdo.GetPrefab()))
			{
				return(false);
			}
			string design = CityHomes.DesignAt(CityHomes.Places(village), position, 0.5f);
			if (design == null || !CityDesigns.Is(design, CityDesigns.TavernName))
			{
				return(false);
			}
			if (CityMarks.IsWorkBed(CityMarks.WorkBeds(village), zdo, out CityHomes.Place _))
			{
				return(false);
			}
			ZDO holder = VillageBeds.Holder(zdo, village);
			return(holder == null || CityProfessions.OwnOf(holder) != CityProfessions.Profession.Tavernkeeper);
		}

		/// <summary>
		/// Gets the lines a tavern's bed adds to its hover text - who has rented it, and the use key's rent, sleep or
		/// set spawn point
		/// </summary>
		/// <param name="bed">The bed, one that can be rented (see Rentable)</param>
		/// <returns>The lines, each starting with a line break</returns>
		internal static string HoverLines(Bed bed)
		{
			ZDO zdo = bed.m_nview.GetZDO();
			long renter = RenterNow(zdo);
			string use = Localization.instance.Localize("\n[<color=yellow><b>$KEY_Use</b></color>] ");
			if (renter == 0L)
			{
				return(use + RentPrompt);
			}
			if (renter != Game.instance.GetPlayerProfile().GetPlayerID())
			{
				return("\n" + string.Format(RentedByLine, zdo.GetString(RenterNameKey, "someone")));
			}
			return("\n" + RentedLine + use + Localization.instance.Localize(bed.IsCurrent() ? "$piece_bed_sleep" : "$piece_bed_setspawn"));
		}

		/// <summary>
		/// Uses a tavern's bed - renting it, when no one has it, no one is sleeping in it and the player rents no other
		/// bed, for Rent coins paid into the city's treasury, those it can't take gone (see VillageLife.LoseCoins), and
		/// making it the player's spawn point, lying down in it at once when it's time to sleep;
		/// sleeping in it, once it's rented to them and is their spawn point, as the game's own bed does; or making it
		/// their spawn point again. Runs on the player's own client
		/// </summary>
		/// <param name="bed">The bed, one that can be rented (see Rentable)</param>
		/// <param name="player">The player using it</param>
		internal static void Use(Bed bed, Player player)
		{
			ZNetView view = bed.m_nview;
			ZDO zdo = view.GetZDO();
			PlayerProfile profile = Game.instance.GetPlayerProfile();
			long me = profile.GetPlayerID();
			long renter = RenterNow(zdo);
			if (renter != 0L && renter != me)
			{
				player.Message(MessageHud.MessageType.Center, RentedByOther);
				return;
			}
			if (renter == me)
			{
				if (bed.IsCurrent())
				{
					Sleep(bed, player);
					return;
				}
				if (bed.CheckExposure(player))
				{
					SetSpawn(bed, player, profile);
				}
				return;
			}
			if (RentsABed(player))
			{
				player.Message(MessageHud.MessageType.Center, AlreadyRenting);
				return;
			}
			if (!VillageLife.FreeFor(view, ZDOID.None))
			{
				player.Message(MessageHud.MessageType.Center, Occupied);
				return;
			}
			if (!bed.CheckExposure(player))
			{
				return;
			}
			ItemDrop.ItemData coin = CityPlayerHouse.CoinData();
			Inventory inventory = player.GetInventory();
			int coins = ((coin != null) ? inventory.CountItems(coin.m_shared.m_name) : 0);
			if (coins < Rent)
			{
				player.Message(MessageHud.MessageType.Center, string.Format(TooFewCoins, Rent));
				return;
			}
			inventory.RemoveItem(coin.m_shared.m_name, Rent);
			Village village = Village.Find(bed.transform.position);
			int lost = CityPlayerHouse.Pay(village, CityPlayerHouse.FreeTreasury(village), Rent, "a night in the tavern's bed");
			VillageLife.LoseCoins(village, lost, "a night in the tavern's bed");
			double now = ZNet.instance.GetTimeSeconds();
			long until = RentUntil(now, EnvMan.instance.m_dayLengthSec);
			view.ClaimOwnership();
			zdo.Set(RenterKey, me);
			zdo.Set(RenterNameKey, player.GetPlayerName());
			zdo.Set(RentUntilKey, until);
			RememberSpawn(player, bed.GetSpawnPoint(), until, profile);
			profile.SetCustomSpawnPoint(bed.GetSpawnPoint());
			player.Message(MessageHud.MessageType.Center, Rented);
			if (StoreGui.instance != null)
			{
				StoreGui.instance.m_buyEffects.Create(player.transform.position, Quaternion.identity);
			}
			Plugin.Log.LogInfo("City: " + player.GetPlayerName() + " rented the tavern bed at " + Coords.Of(bed.transform.position) + " in " + VillageNames.Get(village) + " for " + Rent + " coins until " + until + ((lost == 0) ? ", paid into the treasury" : ", " + lost + " of them gone with the treasury not loaded, in use or full"));
			// Renting it at night is going to bed, so the player lies down at once when they can sleep
			if (EnvMan.CanSleep())
			{
				Sleep(bed, player);
			}
		}

		/// <summary>
		/// Checks whether a player already rents a bed in this world whose rent hasn't run out, as their character notes
		/// it (see RememberSpawn), since a player rents one bed at a time
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>True when they do</returns>
		private static bool RentsABed(Player player)
		{
			string key = RestoreKey + ZNet.instance.GetWorldUID();
			if (!player.m_customData.TryGetValue(key, out string noted) || !ReadRent(noted, out Vector3 _, out long until, out bool _, out Vector3 _))
			{
				return(false);
			}
			return(ZNet.instance.GetTimeSeconds() < until);
		}

		/// <summary>
		/// Lies down in a rented bed, after the game's own checks for sleeping - it's night, no enemies are near, it's
		/// sheltered, there's a fire and the player isn't wet - as Bed.Interact does for a player's own bed
		/// </summary>
		/// <param name="bed">The bed</param>
		/// <param name="player">The player</param>
		private static void Sleep(Bed bed, Player player)
		{
			if (!EnvMan.CanSleep())
			{
				player.Message(MessageHud.MessageType.Center, "$msg_cantsleep");
				return;
			}
			if (!bed.CheckEnemies(player) || !bed.CheckExposure(player) || !bed.CheckFire(player) || !bed.CheckWet(player))
			{
				return;
			}
			player.AttachStart(bed.m_spawnPoint, bed.gameObject, true, true, false, "attach_bed", new Vector3(0f, 0.5f, 0f));
		}

		/// <summary>
		/// Makes a rented bed the player's spawn point again, after they set it elsewhere
		/// </summary>
		/// <param name="bed">The bed</param>
		/// <param name="player">The player</param>
		/// <param name="profile">Their profile</param>
		private static void SetSpawn(Bed bed, Player player, PlayerProfile profile)
		{
			RememberSpawn(player, bed.GetSpawnPoint(), bed.m_nview.GetZDO().GetLong(RentUntilKey, 0L), profile);
			profile.SetCustomSpawnPoint(bed.GetSpawnPoint());
			player.Message(MessageHud.MessageType.Center, "$msg_spawnpointset");
		}

		/// <summary>
		/// Notes on the player's character the bed they rent in this world and when the rent runs out, with the spawn
		/// point to give back then - the one they have now, or for a player who already rents a bed, the one noted then,
		/// so renting again doesn't lose it
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="bedSpawn">The rented bed's spawn point</param>
		/// <param name="until">When the rent runs out, in the world's time in whole seconds</param>
		/// <param name="profile">Their profile</param>
		private static void RememberSpawn(Player player, Vector3 bedSpawn, long until, PlayerProfile profile)
		{
			string key = RestoreKey + ZNet.instance.GetWorldUID();
			bool had = profile.HaveCustomSpawnPoint();
			Vector3 spawn = profile.GetCustomSpawnPoint();
			if (player.m_customData.TryGetValue(key, out string noted) && ReadRent(noted, out Vector3 _, out long _, out bool notedHad, out Vector3 notedSpawn))
			{
				had = notedHad;
				spawn = notedSpawn;
			}
			// A spawn point already at a tavern bed is the rent's, not one to give back
			else if (had && Vector3.Distance(spawn, bedSpawn) < SpawnMatch)
			{
				had = false;
			}
			player.m_customData[key] = WriteRent(bedSpawn, until, had, spawn);
		}

		/// <summary>
		/// Gives the local player back the spawn point they had before renting a bed once the rent has run out - when the
		/// rented bed is still their spawn point, telling them so - and forgets the rent. Looks every RestoreInterval
		/// </summary>
		public static void Update()
		{
			if (Time.time < nextRestore)
			{
				return;
			}
			nextRestore = Time.time + RestoreInterval;
			Player player = Player.m_localPlayer;
			if (player == null || ZNet.instance == null || Game.instance == null)
			{
				return;
			}
			string key = RestoreKey + ZNet.instance.GetWorldUID();
			if (!player.m_customData.TryGetValue(key, out string noted))
			{
				return;
			}
			if (!ReadRent(noted, out Vector3 bedSpawn, out long until, out bool had, out Vector3 spawn))
			{
				player.m_customData.Remove(key);
				return;
			}
			if (ZNet.instance.GetTimeSeconds() < until)
			{
				return;
			}
			player.m_customData.Remove(key);
			PlayerProfile profile = Game.instance.GetPlayerProfile();
			if (!profile.HaveCustomSpawnPoint() || Vector3.Distance(profile.GetCustomSpawnPoint(), bedSpawn) >= SpawnMatch)
			{
				return;
			}
			if (had)
			{
				profile.SetCustomSpawnPoint(spawn);
			}
			else
			{
				profile.ClearCustomSpawnPoint();
			}
			player.Message(MessageHud.MessageType.TopLeft, NightOver);
			Plugin.Log.LogInfo("City: the night " + player.GetPlayerName() + " rented a tavern bed for is over, so their spawn point is " + (had ? "back at " + Coords.Of(spawn) : "the world's spawn again"));
		}

		/// <summary>
		/// Checks whether a bed is rented to the local player and is their spawn point, so the game respawns them there as
		/// at a bed they own (see RentedBedCurrentPatch)
		/// </summary>
		/// <param name="bed">The bed</param>
		/// <returns>True when it is</returns>
		internal static bool IsCurrent(Bed bed)
		{
			ZNetView view = bed.m_nview;
			if (view == null || !view.IsValid() || Game.instance == null || ZNet.instance == null)
			{
				return(false);
			}
			long renter = view.GetZDO().GetLong(RenterKey, 0L);
			PlayerProfile profile = Game.instance.GetPlayerProfile();
			if (renter == 0L || renter != profile.GetPlayerID() || !profile.HaveCustomSpawnPoint())
			{
				return(false);
			}
			return(Vector3.Distance(bed.GetSpawnPoint(), profile.GetCustomSpawnPoint()) < SpawnMatch);
		}

		/// <summary>
		/// Writes what a player's character keeps of the bed they rent - its spawn point, when the rent runs out, and the
		/// spawn point to give back then, if they had one
		/// </summary>
		/// <param name="bedSpawn">The rented bed's spawn point</param>
		/// <param name="until">When the rent runs out, in the world's time in whole seconds</param>
		/// <param name="had">Whether they had a spawn point before</param>
		/// <param name="spawn">That spawn point</param>
		/// <returns>The text</returns>
		internal static string WriteRent(Vector3 bedSpawn, long until, bool had, Vector3 spawn)
		{
			return(WriteVector(bedSpawn) + "|" + until.ToString(CultureInfo.InvariantCulture) + "|" + (had ? "1" : "0") + "|" + WriteVector(spawn));
		}

		/// <summary>
		/// Reads what WriteRent wrote
		/// </summary>
		/// <param name="text">The text</param>
		/// <param name="bedSpawn">Set to the rented bed's spawn point</param>
		/// <param name="until">Set to when the rent runs out</param>
		/// <param name="had">Set to whether they had a spawn point before</param>
		/// <param name="spawn">Set to that spawn point</param>
		/// <returns>False when the text can't be read</returns>
		internal static bool ReadRent(string text, out Vector3 bedSpawn, out long until, out bool had, out Vector3 spawn)
		{
			bedSpawn = Vector3.zero;
			until = 0L;
			had = false;
			spawn = Vector3.zero;
			string[] parts = (text ?? "").Split('|');
			if (parts.Length != 4 || !ReadVector(parts[0], out bedSpawn) || !long.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out until) || !ReadVector(parts[3], out spawn))
			{
				return(false);
			}
			had = (parts[2] == "1");
			return(true);
		}

		/// <summary>
		/// Writes a point as its three numbers, separated by commas
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The text</returns>
		private static string WriteVector(Vector3 point)
		{
			return(point.x.ToString("R", CultureInfo.InvariantCulture) + "," + point.y.ToString("R", CultureInfo.InvariantCulture) + "," + point.z.ToString("R", CultureInfo.InvariantCulture));
		}

		/// <summary>
		/// Reads a point WriteVector wrote
		/// </summary>
		/// <param name="text">The text</param>
		/// <param name="point">Set to the point</param>
		/// <returns>False when the text can't be read</returns>
		private static bool ReadVector(string text, out Vector3 point)
		{
			point = Vector3.zero;
			string[] numbers = text.Split(',');
			if (numbers.Length != 3)
			{
				return(false);
			}
			float[] read = new float[3];
			for (int i = 0; i < 3; i++)
			{
				if (!float.TryParse(numbers[i], NumberStyles.Float, CultureInfo.InvariantCulture, out read[i]))
				{
					return(false);
				}
			}
			point = new Vector3(read[0], read[1], read[2]);
			return(true);
		}
	}
}
