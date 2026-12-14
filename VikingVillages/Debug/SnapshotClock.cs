namespace VikingVillages
{
	/// <summary>
	/// Adds up where the time goes inside the snapshot's villages and vikings parts (see TestLog.Snapshot), by the
	/// smaller parts each is made of - the time between two switches going to the part switched from, so a part
	/// switched to inside another takes its time from that one rather than both counting it
	/// </summary>
	/// <remarks>
	/// Nothing is counted outside a snapshot: Switch does nothing and gives -1 until Begin is called
	/// </remarks>
	internal static class SnapshotClock
	{
		/// <summary>
		/// The parts of the snapshot's villages part, in the order its timing line writes them, with each one's place
		/// </summary>
		internal static readonly string[] VillageParts = { "farm: plots", "farm: city fields", "farm: pens", "summary: beds", "summary: fuel", "summary: fire and cooking", "summary: noted pieces", "summary: quests and arrivals", "summary: enemies", "summary: the rest", "food", "food flow", "gold flow", "chests", "lying loot", "pieces", "writing" };
		internal const int VillageFarmPlots = 0;
		internal const int VillageCityFields = 1;
		internal const int VillagePens = 2;
		internal const int VillageSummaryBeds = 3;
		internal const int VillageSummaryFuel = 4;
		internal const int VillageSummaryFire = 5;
		internal const int VillageSummaryNotedPieces = 6;
		internal const int VillageSummaryQuests = 7;
		internal const int VillageSummaryEnemies = 8;
		internal const int VillageSummaryRest = 9;
		internal const int VillageFood = 10;
		internal const int VillageFoodFlow = 11;
		internal const int VillageGoldFlow = 12;
		internal const int VillageChests = 13;
		internal const int VillageLyingLoot = 14;
		internal const int VillagePieces = 15;
		internal const int VillageWriting = 16;

		/// <summary>
		/// The parts of the snapshot's vikings part, in the order its timing line writes them, with each one's place
		/// </summary>
		internal static readonly string[] VikingParts = { "role", "summary: beds", "summary: loot", "summary: the rest", "gear", "writing" };
		internal const int VikingRole = 0;
		internal const int VikingSummaryBeds = 1;
		internal const int VikingSummaryLoot = 2;
		internal const int VikingSummaryRest = 3;
		internal const int VikingGear = 4;
		internal const int VikingWriting = 5;

		/// <summary>
		/// Each part's time so far, in Stopwatch ticks, by its place, or null outside a snapshot's part
		/// </summary>
		private static long[] ticks;

		/// <summary>
		/// The part the time goes to now, or -1 for none
		/// </summary>
		private static int current = -1;

		/// <summary>
		/// When the part the time goes to now was switched to, as a Stopwatch timestamp
		/// </summary>
		private static long since;

		/// <summary>
		/// Starts counting the time of a part of the snapshot by its parts, with none of them counting until one is
		/// switched to
		/// </summary>
		/// <param name="into">Each part's time, in Stopwatch ticks, by its place, added to</param>
		public static void Begin(long[] into)
		{
			ticks = into;
			current = -1;
			since = System.Diagnostics.Stopwatch.GetTimestamp();
		}

		/// <summary>
		/// Gives the time since the last switch to the part it went to, and has it go to another part from now on -
		/// doing nothing outside a snapshot
		/// </summary>
		/// <param name="part">The part's place, or -1 for none</param>
		/// <returns>The part the time went to until now, to switch back to, or -1 for none or outside a snapshot</returns>
		public static int Switch(int part)
		{
			if (ticks == null)
			{
				return(-1);
			}
			long now = System.Diagnostics.Stopwatch.GetTimestamp();
			if (current >= 0 && current < ticks.Length)
			{
				ticks[current] += now - since;
			}
			int was = current;
			current = part;
			since = now;
			return(was);
		}

		/// <summary>
		/// Gives the time since the last switch to the part it went to, and stops counting
		/// </summary>
		public static void End()
		{
			Switch(-1);
			ticks = null;
		}
	}
}
