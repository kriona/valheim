using Kriona.Shared;

namespace KrionaDevTools
{
	/// <summary>
	/// Adds the mod's commands to the console, each needing devcommands and held back while the mod is turned off
	/// </summary>
	internal static class DevCommands
	{
		/// <summary>
		/// Adds every command to the console, and the words heal takes
		/// </summary>
		public static void Register()
		{
			DevCommand.Register();
			HealCommand.Register();
			LevelGroundCommand.Register();
			MistCommand.Register();
			NavmeshView.Register();
			RedoCommand.Register();
			RepairBuildCommand.Register();
			UndoCommand.Register();
		}

		/// <summary>
		/// Adds a command to the console
		/// </summary>
		/// <param name="name">The command</param>
		/// <param name="description">What it takes and does, for the console's help</param>
		/// <param name="run">Runs it</param>
		/// <param name="options">Lists the words it takes for the console to complete, or null for none</param>
		public static void Add(string name, string description, Terminal.ConsoleEvent run, Terminal.ConsoleOptionsFetcher options = null)
		{
			Terminal.ConsoleEvent runWhileOn = (Terminal.ConsoleEventArgs args) =>
			{
				if (!ModSwitch.IsOn)
				{
					if (AllowedCharacters.IsHoldingBack)
					{
						args.Context.AddString("This character can't use " + name + " - add their name to " + AllowedCharacters.SettingName + " in " + Plugin.PluginName + "' config file");
						return;
					}
					args.Context.AddString(Plugin.PluginName + " is turned off - set Enabled = true in its config file to use " + name);
					return;
				}
				if (!CheatsAllowed(args, name))
				{
					return;
				}
				run(args);
			};
			new Terminal.ConsoleCommand(name, description, runWhileOn, isCheat: true, optionsFetcher: options);
		}

		/// <summary>
		/// Checks that cheats are allowed as a command runs, saying what it needs when they aren't. The game checks only
		/// commands marked as cheats, and Server Devcommands clears that mark from each command it runs
		/// </summary>
		/// <param name="args">The command line</param>
		/// <param name="name">The command, as the console names it</param>
		/// <returns>True when they are</returns>
		internal static bool CheatsAllowed(Terminal.ConsoleEventArgs args, string name)
		{
			if (args.Context.IsCheatsEnabled())
			{
				return(true);
			}
			args.Context.AddString(name + " needs devcommands on, and on a server, Server Devcommands and being an admin");
			return(false);
		}
	}
}
