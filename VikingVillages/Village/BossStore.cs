using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A village's hidden store of boss drops - counts noted on its ZDO, never items in the world, so no player can take
	/// them from its chests or break its pieces for them. A boss quest puts the drop it brings home here, a village piece
	/// that takes a boss drop puts it back here when it's destroyed (see PieceDropPatches), and only building (see
	/// PieceCosts.BossDropsOf) and crafting (see VillageLife.UseCraft) take from it. It also keeps the ancient seeds of
	/// the greydwarf nests the vikings break (see SeedRoom)
	/// </summary>
	/// <remarks>
	/// Only the client that owns the village's ZDO changes the counts - another asks it to (see Add)
	/// </remarks>
	internal static class BossStore
	{
		/// <summary>
		/// On a farm's generator, the boss drops its village keeps, like "FaderDrop:1;YagluthDrop:2" (see Format)
		/// </summary>
		public static readonly int StoreKey = "kriona.VikingVillages.bossStore".GetStableHashCode();

		/// <summary>
		/// The boss drops kept in the store, each the drop of a boss there's a quest to kill - Eikthyr's hard antlers, the
		/// Elder's swamp key, Bonemass's wishbone, Moder's tear, Yagluth's torn spirit, the Queen's majestic carapace and
		/// Fader's kindled ribs
		/// </summary>
		internal static readonly string[] Drops = { "HardAntler", "CryptKey", "Wishbone", "DragonTear", "YagluthDrop", "QueenDrop", "FaderDrop" };

		/// <summary>
		/// The ancient seed's prefab name, kept in the store like a boss drop, since players summon the Elder with it, and
		/// the trinket the vikings craft with it, Heart of the Forest
		/// </summary>
		internal const string Seed = "AncientSeed";
		internal const string SeedTrinket = "TrinketBronzeHealth";

		/// <summary>
		/// The routed RPC that has the client owning a village's ZDO change its store, with the ZDO, the drop and by how
		/// many
		/// </summary>
		private const string ChangeRpc = "kriona.VikingVillages.BossStoreChange";

		/// <summary>
		/// Registers the RPC that changes a village's store (see Add) - call it as the world's RPCs are set up
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance.Register<ZDOID, string, int>(ChangeRpc, OnChange);
		}

		/// <summary>
		/// Checks whether an item is a boss drop, or an ancient seed, kept in the store rather than as an item
		/// </summary>
		/// <param name="item">The item's prefab name, or null</param>
		/// <returns>True when it is</returns>
		internal static bool IsBossDrop(string item)
		{
			return(item != null && (item == Seed || System.Array.IndexOf(Drops, item) >= 0));
		}

		/// <summary>
		/// Works out how many ancient seeds a quest brings home for the store - from greydwarf nests, what one Heart of the
		/// Forest takes past what the village has, and from any other quest none
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="book">Every way to get each item, with the trinket's recipe</param>
		/// <param name="has">How many the village has, in its store and its chests</param>
		/// <returns>The most it brings home</returns>
		internal static int SeedRoom(QuestKind kind, ResourceBook book, int has)
		{
			return((kind == QuestKind.RaidGreydwarfNests) ? System.Math.Max(0, SeedsFor(book) - has) : 0);
		}

		/// <summary>
		/// Works out how many ancient seeds one Heart of the Forest takes
		/// </summary>
		/// <param name="book">Every way to get each item, with the trinket's recipe, or null before the game has loaded
		/// it</param>
		/// <returns>How many, 0 when there's no recipe for it</returns>
		internal static int SeedsFor(ResourceBook book)
		{
			int takes = 0;
			if (book == null)
			{
				return(takes);
			}
			foreach (ResourceSource source in book.SourcesOf(SeedTrinket))
			{
				if (source.Kind != SourceKind.Craft)
				{
					continue;
				}
				foreach (KeyValuePair<string, int> ingredient in source.Ingredients)
				{
					takes = System.Math.Max(takes, ((ingredient.Key == Seed) ? ingredient.Value : 0));
				}
			}
			return(takes);
		}

		/// <summary>
		/// Gets how many of a boss drop a village keeps
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="item">The drop's prefab name</param>
		/// <returns>How many, 0 when it keeps none</returns>
		public static int Count(Village village, string item)
		{
			Dictionary<string, int> kept = Read(village);
			return(kept.TryGetValue(item, out int count) ? count : 0);
		}

		/// <summary>
		/// Gets every boss drop a village keeps
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>How many of each, by prefab name, empty when it keeps none</returns>
		public static Dictionary<string, int> Read(Village village)
		{
			return(Parse((village != null && village.Zdo != null) ? village.Zdo.GetString(StoreKey, "") : ""));
		}

		/// <summary>
		/// Adds boss drops to a village's store, or takes them out with a negative count - on this client when it owns
		/// the village's ZDO, or else asking the client that does
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="item">The drop's prefab name</param>
		/// <param name="count">How many to add, or take out when negative</param>
		/// <param name="why">Why, for the log</param>
		public static void Add(Village village, string item, int count, string why)
		{
			if (village == null || village.Zdo == null || count == 0 || !IsBossDrop(item))
			{
				return;
			}
			if (village.Zdo.IsOwner())
			{
				Change(village.Zdo, item, count, why);
			}
			else if (ZRoutedRpc.instance != null)
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(village.Zdo.GetOwner(), ChangeRpc, village.Zdo.m_uid, item, count);
			}
		}

		/// <summary>
		/// Takes boss drops out of a village's store when it keeps enough of them, for building or crafting something
		/// that takes them
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="item">The drop's prefab name</param>
		/// <param name="count">How many</param>
		/// <param name="why">What they're taken for, for the log</param>
		/// <returns>False when it keeps fewer, which takes none</returns>
		public static bool Take(Village village, string item, int count, string why)
		{
			if (count <= 0)
			{
				return(true);
			}
			if (Count(village, item) < count)
			{
				return(false);
			}
			Add(village, item, -count, why);
			return(true);
		}

		/// <summary>
		/// Changes a village's store on the client that owns its ZDO, when another asks (see Add)
		/// </summary>
		/// <param name="sender">The client that asked</param>
		/// <param name="id">The village's ZDO</param>
		/// <param name="item">The drop's prefab name</param>
		/// <param name="count">How many to add, or take out when negative</param>
		private static void OnChange(long sender, ZDOID id, string item, int count)
		{
			ZDO zdo = ((ZDOMan.instance != null) ? ZDOMan.instance.GetZDO(id) : null);
			if (zdo != null && zdo.IsOwner() && IsBossDrop(item))
			{
				Change(zdo, item, count, "asked by another client");
			}
		}

		/// <summary>
		/// Changes the store noted on a village's ZDO, never below 0, and logs it
		/// </summary>
		/// <param name="zdo">The village's ZDO, owned by this client</param>
		/// <param name="item">The drop's prefab name</param>
		/// <param name="count">How many to add, or take out when negative</param>
		/// <param name="why">Why, for the log</param>
		private static void Change(ZDO zdo, string item, int count, string why)
		{
			Dictionary<string, int> kept = Parse(zdo.GetString(StoreKey, ""));
			int had = (kept.TryGetValue(item, out int found) ? found : 0);
			kept[item] = Mathf.Max(0, had + count);
			zdo.Set(StoreKey, Format(kept));
			TestLog.Count("Boss drops in village stores", item + ((count > 0) ? " added" : " taken"), Mathf.Abs(count));
			Plugin.Log.LogInfo("Boss drops: the village at " + Coords.Of(zdo.GetPosition()) + ((count > 0) ? " keeps " + count + " more " : " takes " + (-count) + " ") + item + ", " + why + " - it has " + kept[item]);
		}

		/// <summary>
		/// Reads a store as it's noted on a village's ZDO, skipping anything that isn't a count of a drop
		/// </summary>
		/// <param name="text">The store, like "FaderDrop:1;YagluthDrop:2", or ""</param>
		/// <returns>How many of each drop, by prefab name, leaving out those at 0</returns>
		internal static Dictionary<string, int> Parse(string text)
		{
			Dictionary<string, int> kept = new Dictionary<string, int>();
			if (string.IsNullOrEmpty(text))
			{
				return(kept);
			}
			foreach (string entry in text.Split(';'))
			{
				int colon = entry.LastIndexOf(':');
				if (colon <= 0 || !int.TryParse(entry.Substring(colon + 1), out int count) || count <= 0)
				{
					continue;
				}
				string item = entry.Substring(0, colon);
				kept[item] = (kept.TryGetValue(item, out int had) ? had : 0) + count;
			}
			return(kept);
		}

		/// <summary>
		/// Writes a store as it's noted on a village's ZDO, in order of the drops' names
		/// </summary>
		/// <param name="kept">How many of each drop, by prefab name</param>
		/// <returns>The store, like "FaderDrop:1;YagluthDrop:2", leaving out those at 0</returns>
		internal static string Format(Dictionary<string, int> kept)
		{
			List<string> items = new List<string>();
			foreach (KeyValuePair<string, int> entry in kept)
			{
				if (entry.Value > 0)
				{
					items.Add(entry.Key);
				}
			}
			items.Sort(System.StringComparer.Ordinal);
			return(string.Join(";", items.ConvertAll((string item) => item + ":" + kept[item])));
		}

		/// <summary>
		/// Describes a village's store for the debug display
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>A line like "Boss drop store: FaderDrop 1, YagluthDrop 2\n", or "Boss drop store: empty\n"</returns>
		public static string Describe(Village village)
		{
			return("Boss drop store: " + Describe(Read(village)) + "\n");
		}

		/// <summary>
		/// Describes the drops in a store, in order of their names
		/// </summary>
		/// <param name="kept">How many of each drop, by prefab name</param>
		/// <returns>Like "FaderDrop 1, YagluthDrop 2", or "empty"</returns>
		internal static string Describe(Dictionary<string, int> kept)
		{
			List<string> items = new List<string>(kept.Keys);
			items.Sort(System.StringComparer.Ordinal);
			return((items.Count == 0) ? "empty" : string.Join(", ", items.ConvertAll((string item) => item + " " + kept[item])));
		}
	}
}
