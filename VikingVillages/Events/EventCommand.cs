using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The vv_event console command, for testing villages' events - saying what the village the player is in has
	/// today, or starting one of its events at once beside those it has, a traveler from a biome given or picked at
	/// random, always bringing its biome's animal, or always one of the game's Dvergr from the Mistlands or the Ashlands,
	/// when asked, a trader's party with the trader, the guards or all of them Dvergr when asked, a traveler, trader's
	/// party or envoy coming at once with "now", or setting it to have none today - and for the Sailing,
	/// Flight of the Valkyries and Valkyries Drake Raid Assist world events, saying what they have waiting, or sending a
	/// ship past the player, a flight over them or the valkyries to the drake raid they're in (see SailingEvent,
	/// ValkyrieFlightEvent and ValkyrieRaidEvent)
	/// </summary>
	/// <remarks>
	/// Only the client that runs a village keeps its roll, so only that client can see or set it
	/// </remarks>
	internal static class EventCommand
	{
		/// <summary>
		/// The command's name, the word that sets a village to have no events today, the word that has a traveler always
		/// bring its biome's animal, and the word that has a traveler from the Mistlands or the Ashlands always be one of
		/// the game's Dvergr
		/// </summary>
		private const string Command = "vv_event";
		private const string NoneWord = "none";
		private const string PetWord = "pet";
		private const string DvergrWord = "dvergr";

		/// <summary>
		/// The words that have a trader's party's trader always be an NPC Dvergr, or its guard a PC Dvergr - "dvergr" has
		/// both be
		/// </summary>
		private const string DvergrTraderWord = "dvergrtrader";
		private const string DvergrGuardWord = "dvergrguard";

		/// <summary>
		/// The word that has a traveler, trader's party or envoy come at once, from outside the fence nearest the player,
		/// in sight or not and whatever enemies are near (see VillageRespawn.ArriveNow)
		/// </summary>
		private const string NowWord = "now";

		/// <summary>
		/// The word that starts a city preparing for a wedding
		/// </summary>
		private const string WeddingWord = "wedding";

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "[" + string.Join("|", Options()) + "] [biome] [" + DvergrWord + "|" + DvergrTraderWord + "|" + DvergrGuardWord + "] [pet] [" + NowWord + "] - says what events the village you're in has today and what the Sailing, Flight of the Valkyries and Valkyries Drake Raid Assist events have waiting, or starts an event there at once beside them, or sets it to have none today - a traveler or trader's party from the biome given, or one picked at random, a traveler always bringing their biome's animal with pet, and always one of the game's Dvergr with " + DvergrWord + ", from the Mistlands or the Ashlands - or for a trader's party, all of them Dvergr with " + DvergrWord + ", or only the trader or the guards with " + DvergrTraderWord + " or " + DvergrGuardWord + ", from any biome. With " + NowWord + ", a traveler, trader's party or envoy comes at once from outside the fence nearest you, without waiting to be out of sight or for enemies to clear. " + SailingEvent.Id + " [rescue|leviathan] [biome] sends a Sailing ship of Vikings from the biome given, or one picked at random, past you as soon as you're near the sea, anywhere in the world, or with rescue, to rescue you at once, or with leviathan, past you at once as if you stood on a leviathan. " + ValkyrieFlightEvent.Id + " sends a Flight of the Valkyries over you at once, whatever the time and weather. " + ValkyrieRaidEvent.Id + " sends the Valkyries Drake Raid Assist to the drake raid you're in at once, whatever the roll", Run, isCheat: true, optionsFetcher: Options);
		}

		/// <summary>
		/// Lists the words the command takes first, with the events other mods have added by now (see AddedEvents)
		/// </summary>
		/// <returns>The words</returns>
		private static List<string> Options()
		{
			List<string> options = VillageEvents.All.ConvertAll((VillageEvent happening) => happening.Id);
			options.Add(WeddingWord);
			options.Add(NoneWord);
			options.Add(SailingEvent.Id);
			options.Add(ValkyrieFlightEvent.Id);
			options.Add(ValkyrieRaidEvent.Id);
			return(options);
		}

		/// <summary>
		/// Runs the command for the Sailing event - sending a ship past the player as soon as they're near the sea, with
		/// "rescue" to rescue them at once, or with "leviathan" past them at once as if they stood on a leviathan, its
		/// Vikings from the biome given, from the Mountains on, or one picked at random
		/// </summary>
		/// <param name="args">The command line</param>
		private static void RunSailing(Terminal.ConsoleEventArgs args)
		{
			int biome = -1;
			string word = ((args.Length >= 3) ? args.Args[2].ToLowerInvariant() : "");
			bool rescue = (word == "rescue");
			bool leviathan = (word == "leviathan");
			int first = ((rescue || leviathan) ? 3 : 2);
			if (args.Length > first)
			{
				string typed = string.Join(" ", args.Args, first, args.Args.Length - first);
				biome = BiomeNamed(typed);
				if (biome < SailingRules.FirstBiome)
				{
					args.Context.AddString("Sailing ships come from the Mountains, Plains, Mistlands, Ashlands or DeepNorth, not " + typed);
					return;
				}
			}
			if (leviathan)
			{
				SailingLeviathan.Force(biome);
				args.Context.AddString("A Sailing ship" + ((biome >= 0) ? " from " + Traveler.HomeName(biome) : "") + " sails past you as if you stood on a leviathan");
				return;
			}
			if (rescue && biome >= 0 && !TravelTime.BoatSurvivesAshlands(biome) && Player.m_localPlayer != null && SailingStranded.Boils(Player.m_localPlayer))
			{
				args.Context.AddString("Only the drakkar of the Ashlands' Vikings holds up in this boiling sea - leave out the biome, or give Ashlands");
				return;
			}
			if (rescue)
			{
				args.Context.AddString(SailingStranded.Force(biome) ? "A Sailing ship" + ((biome >= 0) ? " from " + Traveler.HomeName(biome) : "") + " comes to rescue you" : "Another Sailing ship is being sent - try again in a moment");
				return;
			}
			SailingEvent.Force(biome);
			args.Context.AddString("A Sailing ship" + ((biome >= 0) ? " from " + Traveler.HomeName(biome) : "") + " comes past you as soon as you're near the sea");
		}

		/// <summary>
		/// Starts a city preparing for a wedding at once, whatever the wait and coins it would want - for the couple
		/// engaged the longest, or with none engaged, a married couple, to see the ceremony
		/// </summary>
		/// <param name="args">The command line</param>
		/// <param name="village">The village the player is in</param>
		private static void StartWedding(Terminal.ConsoleEventArgs args, Village village)
		{
			if (!village.IsCity() || CityCelebration.Noted(village).Stage != CityCelebration.Stage.None)
			{
				args.Context.AddString("Only a city with no celebration on or waiting can prepare for a wedding");
				return;
			}
			if (!CityCelebration.FindCouple(village, true, out ZDO first, out ZDO second))
			{
				args.Context.AddString(VillageNames.Get(village) + " has no couple to wed");
				return;
			}
			CityCelebration.PrepareWedding(village, first, second);
			args.Context.AddString("Prepare for Wedding of " + VikingNames.Get(first) + " and " + VikingNames.Get(second) + " started at " + VillageNames.Get(village));
		}

		/// <summary>
		/// Finds a biome by the name typed for it - the game's own, like Mountain, or as a viking says it, like Mountains
		/// or Deep North, in any case and with or without spaces
		/// </summary>
		/// <param name="typed">The name typed</param>
		/// <returns>The biome's index in VikingGear's tables, or -1 when no biome goes by it</returns>
		private static int BiomeNamed(string typed)
		{
			string wanted = typed.Replace(" ", "").ToLowerInvariant();
			for (int i = 0; i < Kriona.Vikings.VikingGear.Biomes.Length; i++)
			{
				string own = Kriona.Vikings.VikingGear.Biomes[i].Biome.ToString().ToLowerInvariant();
				string said = Traveler.HomeName(i).Replace("the ", "").Replace(" ", "").ToLowerInvariant();
				if (wanted == own || wanted == said)
				{
					return(i);
				}
			}
			return(-1);
		}

		/// <summary>
		/// Runs the command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			Player player = Player.m_localPlayer;
			if (player == null || ZNet.instance == null)
			{
				args.Context.AddString("Load a world first");
				return;
			}
			bool now = TakeWord(args, NowWord);
			if (args.Length >= 2 && string.Equals(args[1], SailingEvent.Id, System.StringComparison.OrdinalIgnoreCase))
			{
				RunSailing(args);
				return;
			}
			if (args.Length >= 2 && string.Equals(args[1], ValkyrieFlightEvent.Id, System.StringComparison.OrdinalIgnoreCase))
			{
				if (!ValkyrieFlightEvent.Available())
				{
					args.Context.AddString(ValkyrieFlightEvent.Name + " needs Flight of the Valkyrie installed and on");
					return;
				}
				ValkyrieFlightEvent.Force();
				args.Context.AddString(ValkyrieFlightEvent.Name + " flies over you at once");
				return;
			}
			if (args.Length >= 2 && string.Equals(args[1], ValkyrieRaidEvent.Id, System.StringComparison.OrdinalIgnoreCase))
			{
				if (!ValkyrieFlightEvent.Available())
				{
					args.Context.AddString(ValkyrieRaidEvent.Name + " needs Flight of the Valkyrie installed and on");
					return;
				}
				// The server answers whether a drake raid is on for them to join
				ValkyrieRaidEvent.Force();
				return;
			}
			Village village = Village.Find(player.transform.position);
			if (args.Length < 2)
			{
				// The server answers with what the world events have waiting, beside the village's events
				SailingEvent.AskState();
				ValkyrieFlightEvent.AskState();
				ValkyrieRaidEvent.AskState();
			}
			if (village == null)
			{
				args.Context.AddString((args.Length < 2) ? "Stand in a village to see its events" : "Stand in a village first");
				return;
			}
			if (!village.IsOwner())
			{
				args.Context.AddString("Another client runs " + VillageNames.Get(village) + ", so only it knows the village's events");
				return;
			}
			if (args.Length < 2)
			{
				args.Context.AddString(VillageNames.Get(village) + " - " + VillageEvents.Describe(village).TrimEnd('\n'));
				return;
			}
			string word = args[1];
			if (string.Equals(word, NoneWord, System.StringComparison.OrdinalIgnoreCase))
			{
				VillageEvents.Force(village, null);
				args.Context.AddString(VillageNames.Get(village) + " has no events today");
				return;
			}
			if (string.Equals(word, WeddingWord, System.StringComparison.OrdinalIgnoreCase))
			{
				StartWedding(args, village);
				return;
			}
			VillageEvent happening = VillageEvents.ById(word);
			if (happening == null)
			{
				args.Context.AddString("No event called " + word + " - the events are " + string.Join(", ", VillageEvents.All.ConvertAll((VillageEvent each) => each.Id)));
				return;
			}
			if (happening == PortalTravelerEvent.Event && VillagePortals.HarderBiome(village) < 0)
			{
				args.Context.AddString(VillageNames.Get(village) + " has no portal to a village or city of a harder biome");
				return;
			}
			System.Func<Village, bool> starter = null;
			string from = "";
			if (happening == TravelerEvent.Event && args.Length >= 3)
			{
				// A last word of "pet" has the traveler always bring its biome's animal, and "dvergr" before it, or last,
				// has one from the Mistlands, the Ashlands or the Deep North always be one of the game's Dvergr
				int words = args.Args.Length - 2;
				bool pet = string.Equals(args.Args[args.Args.Length - 1], PetWord, System.StringComparison.OrdinalIgnoreCase);
				if (pet)
				{
					words--;
				}
				bool dvergr = (words > 0 && string.Equals(args.Args[1 + words], DvergrWord, System.StringComparison.OrdinalIgnoreCase));
				if (dvergr)
				{
					words--;
				}
				int origin = -1;
				if (words > 0)
				{
					string typed = string.Join(" ", args.Args, 2, words);
					origin = BiomeNamed(typed);
					if (origin < 0)
					{
						args.Context.AddString("No biome called " + typed + " - try Mountains, Plains, Mistlands, Ashlands or DeepNorth");
						return;
					}
					if (pet && TravelerPets.KindFor(origin) == null)
					{
						args.Context.AddString("Travelers from " + Traveler.HomeName(origin) + " bring no animal - the Mountains, Plains, Mistlands, Ashlands and Deep North have one");
						return;
					}
					from = " from " + Traveler.HomeName(origin);
				}
				if (dvergr)
				{
					if (origin >= 0 && !Traveler.DvergrHome(origin))
					{
						args.Context.AddString("Only travelers from the Mistlands, the Ashlands or the Deep North can be Dvergr");
						return;
					}
					// With no biome given, a Dvergr comes from one of the lands they live in, each as likely
					if (origin < 0)
					{
						Heightmap.Biome[] homes = { Heightmap.Biome.Mistlands, Heightmap.Biome.AshLands, Heightmap.Biome.DeepNorth };
						origin = Kriona.Vikings.VikingGear.IndexOf(homes[UnityEngine.Random.Range(0, homes.Length)]);
						from = " from " + Traveler.HomeName(origin);
					}
					from += " as one of the Dvergr";
				}
				starter = (Village at) => TravelerEvent.Send(at, origin, pet, dvergr, now);
				if (pet)
				{
					from += ((origin >= 0) ? " with their animal" : " with their biome's animal, if it has one");
				}
			}
			if (happening == MerchantEvent.Event)
			{
				// "dvergr" has all of the party be the game's Dvergr, "dvergrtrader" or "dvergrguard" only the trader or the
				// guards
				Merchant.DvergrParty? dvergr = null;
				bool both = TakeWord(args, DvergrWord);
				bool trader = TakeWord(args, DvergrTraderWord);
				bool guard = TakeWord(args, DvergrGuardWord);
				if (both || trader || guard)
				{
					bool traderToo = (both || trader);
					bool guardsToo = (both || guard);
					dvergr = new Merchant.DvergrParty(traderToo, guardsToo);
					from = ((traderToo && guardsToo) ? ", all of them Dvergr," : (traderToo ? " with a Dvergr trader" : " with Dvergr guards"));
				}
				int origin = -1;
				if (args.Length >= 3)
				{
					string typed = string.Join(" ", args.Args, 2, args.Args.Length - 2);
					origin = BiomeNamed(typed);
					if (origin < 0)
					{
						args.Context.AddString("No biome called " + typed + " - try Meadows, BlackForest, Swamp, Mountains, Plains, Mistlands, Ashlands or DeepNorth");
						return;
					}
					from = " from " + Traveler.HomeName(origin) + from;
				}
				if (origin >= 0 || dvergr != null)
				{
					starter = (Village at) => MerchantEvent.Send(at, origin, now, dvergr);
				}
			}
			if (now)
			{
				if (happening == TravelerEvent.Event && starter == null)
				{
					starter = (Village at) => TravelerEvent.Send(at, -1, false, false, true);
				}
				else if (happening == MerchantEvent.Event && starter == null)
				{
					starter = (Village at) => MerchantEvent.Send(at, -1, true);
				}
				else if (happening == PortalTravelerEvent.Event)
				{
					starter = (Village at) => PortalTravelerEvent.Send(at, true);
				}
				else if (happening == EnvoyEvent.Event)
				{
					starter = (Village at) => EnvoyEvent.Send(at, true);
				}
				else if (starter == null)
				{
					args.Context.AddString(NowWord + " is only for the traveler, portal traveler, trader and envoy, whose visitors wait for a clear spot to come in at");
					return;
				}
			}
			// A city's celebration starts at once, whatever the wait, food and coins its roll would want
			if (happening == HarvestEvent.Event)
			{
				if (!village.IsCity() || CityCelebration.Noted(village).Stage != CityCelebration.Stage.None)
				{
					args.Context.AddString("Only a city with no celebration on or waiting can prepare for a Harvest Festival");
					return;
				}
				CityCelebration.PrepareHarvest(village);
				village.Zdo.Set(happening.LastDayKey, (long)EnvMan.instance.GetDay());
				args.Context.AddString(happening.Name + " started at " + VillageNames.Get(village));
				return;
			}
			VillageEvents.Force(village, happening, starter);
			args.Context.AddString(happening.Name + from + " starts at " + VillageNames.Get(village) + (now ? " at once, from " + ((happening == PortalTravelerEvent.Event) ? "the portal" : "outside the fence nearest you") + " - unless a raid is on" : " as soon as it can"));
		}

		/// <summary>
		/// Takes a word out of the command line wherever it comes after the command's first word, in any case
		/// </summary>
		/// <param name="args">The command line</param>
		/// <param name="word">The word</param>
		/// <returns>True when it was there</returns>
		private static bool TakeWord(Terminal.ConsoleEventArgs args, string word)
		{
			List<string> kept = new List<string>();
			bool found = false;
			for (int i = 0; i < args.Args.Length; i++)
			{
				if (i >= 2 && string.Equals(args.Args[i], word, System.StringComparison.OrdinalIgnoreCase))
				{
					found = true;
				}
				else
				{
					kept.Add(args.Args[i]);
				}
			}
			if (found)
			{
				args.Args = kept.ToArray();
			}
			return(found);
		}
	}
}
