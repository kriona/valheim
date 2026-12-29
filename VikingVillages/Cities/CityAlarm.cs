namespace VikingVillages
{
	/// <summary>
	/// A city's "too few fighting" call (see PLAINS_CITIES.md's Combat) - its sleeping vikings sleep through a fight until 5
	/// or fewer of its PC vikings are awake and in it, fewer than the enemies they're after take, when one of those
	/// shouts and wakes everyone, and the woken shout to wake the others
	/// </summary>
	internal static class CityAlarm
	{
		/// <summary>
		/// The most PC vikings awake and fighting before they call the rest up, the least time between two calls a city's
		/// vikings on one client make, and how often a fighting viking counts, in seconds
		/// </summary>
		internal const int TooFew = 5;
		internal const float CallInterval = 60f;
		internal const float CheckInterval = 2f;

		/// <summary>
		/// The most time after an alarm wakes a city's vikings that each shouts to wake the others, in seconds - each
		/// picks its own moment, since the alarm wakes them all at once
		/// </summary>
		internal const float WokenShoutSpread = 5f;

		/// <summary>
		/// What a PC viking calls out when too few are fighting, and what a woken PC and a woken NPC viking shout
		/// </summary>
		internal static readonly string[] CallLines =
		{
			"There are too few of us! Everyone up!",
			"We need more swords! Wake up!",
			"We can't hold them alone! Wake the city!"
		};
		internal static readonly string[] WokenLines =
		{
			"Up! There's fighting!",
			"Wake up! They need us!",
			"Everyone up! To arms!"
		};
		internal static readonly string[] NPCWokenLines =
		{
			"Wake up! There's trouble!",
			"Up, everyone! Something's out there!",
			"Get up, quick! And stay inside!"
		};

		/// <summary>
		/// Checks whether a city's PC vikings call the rest up - some are fighting, no more than TooFew and fewer than the
		/// enemies they're after take, and some are asleep. A lone enemy it takes one viking to fight, like a fuling, never
		/// has them call, even with one viking fighting it, while a lone tough monster can (see VikingCore.FightersNeeded)
		/// </summary>
		/// <param name="fighting">How many of its PC vikings are awake and fighting</param>
		/// <param name="needed">How many vikings the enemies they're after take together, each as many as go after it
		/// (see VillageLife.HelpWanted)</param>
		/// <param name="asleep">How many of its PC vikings are asleep</param>
		/// <returns>True when they do</returns>
		internal static bool Calls(int fighting, int needed, int asleep)
		{
			return(fighting > 0 && fighting <= TooFew && fighting < needed && needed > VillageLife.HelpWanted(1) && asleep > 0);
		}
	}
}
