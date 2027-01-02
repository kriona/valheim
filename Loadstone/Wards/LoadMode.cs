namespace Loadstone.Wards
{
	/// <summary>
	/// What a ward keeps loaded - nothing, the area around it while a player is near, the area around it while a player
	/// is near the other end of a portal in its circle, or the area around it always. The numbers are saved on wards, so
	/// they never change
	/// </summary>
	internal enum LoadMode
	{
		Off = 0,
		Near = 1,
		Always = 2,
		Portal = 3
	}

	/// <summary>
	/// Reads, cycles and names a ward's LoadMode - apart from the game, so it can be tested
	/// </summary>
	internal static class LoadModes
	{
		/// <summary>
		/// Reads a mode as it's saved on a ward, Off for anything it doesn't know
		/// </summary>
		/// <param name="value">The saved value</param>
		/// <returns>The mode</returns>
		internal static LoadMode Read(int value)
		{
			return(((value >= (int)LoadMode.Near && value <= (int)LoadMode.Portal) ? (LoadMode)value : LoadMode.Off));
		}

		/// <summary>
		/// Gets the mode after one, as the key cycles them - Off, then Near, then Portal, then Always, then Off
		/// again
		/// </summary>
		/// <param name="mode">The mode</param>
		/// <returns>The next</returns>
		internal static LoadMode Next(LoadMode mode)
		{
			switch (mode)
			{
				case LoadMode.Off:
				{
					return(LoadMode.Near);
				}
				case LoadMode.Near:
				{
					return(LoadMode.Portal);
				}
				case LoadMode.Portal:
				{
					return(LoadMode.Always);
				}
				default:
				{
					return(LoadMode.Off);
				}
			}
		}

		/// <summary>
		/// Gets what a ward keeps loaded while it's on or off - its mode while it's on, and nothing while it's off
		/// </summary>
		/// <param name="mode">The ward's mode</param>
		/// <param name="enabled">Whether the ward is on</param>
		/// <returns>What it keeps loaded</returns>
		internal static LoadMode Effective(LoadMode mode, bool enabled)
		{
			return((enabled ? mode : LoadMode.Off));
		}

		/// <summary>
		/// Describes a ward's mode, as its hover text and the message on changing it show it - saying that a ward that's
		/// off keeps nothing loaded until it's turned on
		/// </summary>
		/// <param name="mode">The ward's mode</param>
		/// <param name="enabled">Whether the ward is on</param>
		/// <returns>The description</returns>
		internal static string Describe(LoadMode mode, bool enabled)
		{
			if (mode != LoadMode.Off && !enabled)
			{
				return(Name(mode) + " once the ward is on");
			}
			return(Name(mode));
		}

		/// <summary>
		/// Names a mode, as the ward's hover text and the message on changing it show it
		/// </summary>
		/// <param name="mode">The mode</param>
		/// <returns>The name</returns>
		internal static string Name(LoadMode mode)
		{
			switch (mode)
			{
				case LoadMode.Near:
				{
					return("Loaded when a player is near");
				}
				case LoadMode.Portal:
				{
					return("Loaded through a portal");
				}
				case LoadMode.Always:
				{
					return("Always loaded");
				}
				default:
				{
					return("Not kept loaded");
				}
			}
		}
	}
}
