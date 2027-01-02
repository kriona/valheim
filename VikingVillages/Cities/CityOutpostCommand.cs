using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The vv_cityfarm console command, for trying out a city's farm in the Meadows (see CityOutpost) with any city -
	/// putting up the portal to it where the player stands and finding the farm a place. With the go option it takes the
	/// player to the farm
	/// </summary>
	internal static class CityOutpostCommand
	{
		/// <summary>
		/// The command's name and its option that takes the player to the farm
		/// </summary>
		internal const string Command = "vv_cityfarm";
		internal const string GoOption = "go";

		/// <summary>
		/// How far in front of the player the portal goes up, in meters
		/// </summary>
		private const float PortalAhead = 3f;

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "[go] - gives the city you're in a farm in the Meadows, with the portal to it where you stand, or says how far along it is - go takes you there", Run, isCheat: true, optionsFetcher: () => new System.Collections.Generic.List<string> { GoOption });
		}

		/// <summary>
		/// Runs the command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			Player player = Player.m_localPlayer;
			if (player == null || ZNet.instance == null || ZNetScene.instance == null || ZoneSystem.instance == null)
			{
				args.Context.AddString("Load a world first");
				return;
			}
			if (!ZNet.instance.IsServer())
			{
				args.Context.AddString("Only the server knows the world's locations, so this works in single player or for the host");
				return;
			}
			Village village = Village.Find(player.transform.position);
			if (village == null || !village.IsCity() || !CityBuilder.IsBuilt(village.Zdo))
			{
				args.Context.AddString("Stand in a city that's been built");
				return;
			}
			ZDO anchor = village.Zdo;
			Vector3 site = CityOutpost.SiteOf(anchor);
			if (args.Length > 1 && string.Equals(args[1], GoOption, System.StringComparison.OrdinalIgnoreCase))
			{
				if (site == Vector3.zero)
				{
					args.Context.AddString("The city has no farm yet - run " + Command + " first");
					return;
				}
				player.TeleportTo(site + Vector3.up, player.transform.rotation, true);
				return;
			}
			if (site != Vector3.zero)
			{
				args.Context.AddString("The city's farm is at " + Coords.Of(site) + ", " + Describe(CityOutpost.StageOf(anchor)));
				return;
			}
			anchor.SetOwner(ZDOMan.GetSessionID());
			if (!CityOutpostBuilder.NameOf(anchor, out string name))
			{
				args.Context.AddString("The city has no name yet - try again in a moment");
				return;
			}
			if (!CityOutpostSearch.Start(anchor))
			{
				args.Context.AddString("The world's locations or another city's farm are still being placed - try again in a minute");
				return;
			}
			string message = "Looking for a place in the Meadows for the farm of " + name;
			if (anchor.GetVec3(CityOutpost.CityPortalKey, Vector3.zero) == Vector3.zero)
			{
				Vector3 ahead = player.transform.forward;
				ahead.y = 0f;
				Vector3 at = player.transform.position + ahead.normalized * PortalAhead;
				// Facing the player
				GameObject portal = CityOutpostBuilder.PutPortal(at, Quaternion.LookRotation(-ahead.normalized), CityOutpostBuilder.TagOf(anchor, name), CityOutpostBuilder.SignFor(name));
				if (portal != null)
				{
					anchor.Set(CityOutpost.CityPortalKey, portal.transform.position);
					message += ", with the portal to it in front of you";
				}
			}
			args.Context.AddString(message + ". Run " + Command + " again to see how far along it is");
			Plugin.Log.LogInfo("City farm: " + message);
		}

		/// <summary>
		/// Describes how far a farm's building has got
		/// </summary>
		/// <param name="stage">What's done of it</param>
		/// <returns>The words, for the console</returns>
		private static string Describe(CityOutpost.Stage stage)
		{
			switch (stage)
			{
				case CityOutpost.Stage.Built:
					return("built");
				case CityOutpost.Stage.Leveled:
					return("its ground leveled, about to be built");
				default:
					return("waiting for its ground to load");
			}
		}
	}
}
