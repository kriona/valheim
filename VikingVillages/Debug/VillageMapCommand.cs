using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The vv_villagemap command - pins every village and city in the world on the player's map, found or not, for
	/// seeing how densely the world is settled - villages with the game's Home pin, cities with the city's icon (see
	/// CityMapIcon) - and takes the pins off when it's run again. Only the server knows every
	/// farm the world plans, so an admin's game asks the server for them
	/// </summary>
	/// <remarks>
	/// The pins aren't saved, so they're gone once the player leaves the world
	/// </remarks>
	internal static class VillageMapCommand
	{
		private const string Command = "vv_villagemap";

		/// <summary>
		/// The routed RPCs an admin's game asks the server for the world's villages and cities with, and the server
		/// answers with
		/// </summary>
		private const string AskRpc = Plugin.PluginGuid + ".VillageMapAsk";
		private const string AnswerRpc = Plugin.PluginGuid + ".VillageMapAnswer";


		/// <summary>
		/// What a city's pin says after its name, and what's counted as its biome
		/// </summary>
		private const string CityWord = "City";

		/// <summary>
		/// What the command says while the world's cities and villages are still being placed
		/// </summary>
		private const string StillPlacing = "The world's cities and villages are still being placed - try again in a moment";

		/// <summary>
		/// One village or city to pin - where it stands, its name and its biome, or CityWord for a city
		/// </summary>
		internal struct Mark
		{
			public Vector3 Spot;
			public string Name;
			public string Biome;
		}

		/// <summary>
		/// The pins put on the map
		/// </summary>
		private static readonly List<Minimap.PinData> shown = new List<Minimap.PinData>();

		/// <summary>
		/// Registers the command
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "- pins every village and city in the world on your map, with its name and biome, or takes the pins off again (single player, host or admin)", Run, isCheat: true);
		}

		/// <summary>
		/// Registers the RPCs with a world's routed RPC
		/// </summary>
		public static void RegisterRpc()
		{
			ZRoutedRpc.instance.Register(AskRpc, OnAsk);
			ZRoutedRpc.instance.Register<ZPackage>(AnswerRpc, OnAnswer);
		}

		/// <summary>
		/// Takes the pins off the map, as the world is left or the mod is turned off
		/// </summary>
		public static void Forget()
		{
			TakeOff();
		}

		/// <summary>
		/// Runs the command - taking the pins off when they're shown, or else pinning the world's villages and cities, at
		/// once on the server and by asking it on a client
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			if (Player.m_localPlayer == null || Minimap.instance == null || ZNet.instance == null)
			{
				args.Context.AddString("Load a world first");
				return;
			}
			if (shown.Count > 0)
			{
				int count = shown.Count;
				TakeOff();
				args.Context.AddString("Took the " + count + " village and city pins off your map");
				return;
			}
			if (ZNet.instance.IsServer())
			{
				args.Context.AddString(VillageSites.Placing ? StillPlacing : Show(Marks()));
				return;
			}
			if (!ServerCheck.Active)
			{
				args.Context.AddString("The server doesn't run " + Plugin.PluginName);
				return;
			}
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), AskRpc);
			args.Context.AddString("Asked the server for the world's villages and cities");
		}

		/// <summary>
		/// Lists the world's villages and cities, on the server - every farm it plans that isn't left abandoned, every
		/// village a player started and every city - with the name each goes by or has settled for it
		/// </summary>
		/// <returns>The villages and cities</returns>
		internal static List<Mark> Marks()
		{
			List<Mark> marks = new List<Mark>();
			foreach (Vector3 farm in FarmSpawns.PlannedFarms())
			{
				string name = VillageNames.AtFire(VillageRespawn.FindGenerator(farm));
				if (name.Length == 0)
				{
					name = VillagePlannedNames.For(farm) ?? "";
				}
				marks.Add(new Mark { Spot = farm, Name = name, Biome = BiomeAt(farm) });
			}
			foreach (ZDO anchor in AllWithPrefab(VillageFounding.PrefabName))
			{
				marks.Add(new Mark { Spot = anchor.GetPosition(), Name = VillageNames.AtFire(anchor), Biome = BiomeAt(anchor.GetPosition()) });
			}
			foreach (ZDO anchor in CitySites.All())
			{
				marks.Add(new Mark { Spot = anchor.GetPosition(), Name = VillageNames.AtFire(anchor), Biome = CityWord });
			}
			return(marks);
		}

		/// <summary>
		/// Gets the name of the biome of the village whose farm or anchor stands at a spot
		/// </summary>
		/// <param name="spot">Where it stands</param>
		/// <returns>The biome's name</returns>
		private static string BiomeAt(Vector3 spot)
		{
			return(VikingGear.BiomeName(VillageCooking.BiomeAt(spot)));
		}

		/// <summary>
		/// Lists every ZDO of a prefab the server has
		/// </summary>
		/// <param name="prefab">The prefab's name</param>
		/// <returns>The ZDOs</returns>
		private static List<ZDO> AllWithPrefab(string prefab)
		{
			List<ZDO> found = new List<ZDO>();
			int index = 0;
			while (!ZDOMan.instance.GetAllZDOsWithPrefabIterative(prefab, found, ref index))
			{
			}
			return(found);
		}

		/// <summary>
		/// Pins villages and cities on the map, taking off any pinned before
		/// </summary>
		/// <param name="marks">The villages and cities</param>
		/// <returns>How many were pinned, by biome, for the console</returns>
		private static string Show(List<Mark> marks)
		{
			TakeOff();
			if (Minimap.instance == null)
			{
				return("Load a world first");
			}
			foreach (Mark mark in marks)
			{
				bool city = (mark.Biome == CityWord);
				string name = ((mark.Name.Length > 0) ? mark.Name : (city ? "Unnamed" : "Unnamed village"));
				Minimap.PinData pin = Minimap.instance.AddPin(mark.Spot, Minimap.PinType.Icon1, name + " (" + mark.Biome + ")", false, false);
				if (city)
				{
					CityMapIcon.Apply(pin);
				}
				shown.Add(pin);
			}
			return(Summary(marks));
		}

		/// <summary>
		/// Describes how many villages there are in each biome and how many cities, for the console - like "Pinned 12
		/// villages - 10 Meadows, 2 Black Forest - and 3 cities"
		/// </summary>
		/// <param name="marks">The villages and cities</param>
		/// <returns>The description</returns>
		private static string Summary(List<Mark> marks)
		{
			int villages = 0;
			List<string> parts = new List<string>();
			for (int i = 0; i < VikingGear.Biomes.Length; i++)
			{
				string biome = VikingGear.BiomeName(i);
				int count = marks.FindAll((Mark mark) => mark.Biome == biome).Count;
				villages += count;
				if (count > 0)
				{
					parts.Add(count + " " + biome);
				}
			}
			int cities = marks.FindAll((Mark mark) => mark.Biome == CityWord).Count;
			string described = "Pinned " + villages + " villages";
			if (parts.Count > 0)
			{
				described += " - " + string.Join(", ", parts) + " -";
			}
			return(described + " and " + cities + " cities");
		}

		/// <summary>
		/// Takes the pins put on the map off it
		/// </summary>
		private static void TakeOff()
		{
			if (Minimap.instance != null)
			{
				foreach (Minimap.PinData pin in shown)
				{
					Minimap.instance.RemovePin(pin);
				}
			}
			shown.Clear();
		}

		/// <summary>
		/// Answers an admin's game asking for the world's villages and cities, on the server, with them or with why it
		/// won't - including while they're still being placed
		/// </summary>
		/// <param name="sender">The peer who asked</param>
		private static void OnAsk(long sender)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer())
			{
				return;
			}
			ZPackage pkg = new ZPackage();
			if (!CommandAdmin.IsAdmin(sender))
			{
				pkg.Write(CommandAdmin.NotAdmin);
			}
			else if (!ModSwitch.IsOn)
			{
				pkg.Write(Plugin.PluginName + " is turned off on the server");
			}
			else if (VillageSites.Placing)
			{
				pkg.Write(StillPlacing);
			}
			else
			{
				List<Mark> marks = Marks();
				pkg.Write("");
				pkg.Write(marks.Count);
				foreach (Mark mark in marks)
				{
					pkg.Write(mark.Spot);
					pkg.Write(mark.Name);
					pkg.Write(mark.Biome);
				}
			}
			ZRoutedRpc.instance.InvokeRoutedRPC(sender, AnswerRpc, pkg);
		}

		/// <summary>
		/// Pins the villages and cities the server answered with, or shows why it wouldn't, in the console
		/// </summary>
		/// <param name="sender">The server's peer</param>
		/// <param name="pkg">Why it wouldn't, or "" followed by the villages and cities</param>
		private static void OnAnswer(long sender, ZPackage pkg)
		{
			string refused = pkg.ReadString();
			string answer = refused;
			if (refused.Length == 0)
			{
				List<Mark> marks = new List<Mark>();
				int count = pkg.ReadInt();
				for (int i = 0; i < count; i++)
				{
					marks.Add(new Mark { Spot = pkg.ReadVector3(), Name = pkg.ReadString(), Biome = pkg.ReadString() });
				}
				answer = Show(marks);
			}
			if (Console.instance != null)
			{
				Console.instance.Print(answer);
			}
		}
	}
}
