using BepInEx.Configuration;
using BepInEx.Logging;

namespace VikingVillages
{
	/// <summary>
	/// The plugin's log, which puts the time and the game's day in front of each line while a test run is going (see
	/// TestLog), so a long session's lines can be lined up with each other. Info lines only reach the BepInEx log with
	/// the DebugLog setting on, and go straight to a test run's file otherwise, while warnings and errors always do
	/// </summary>
	internal class StampedLog
	{
		/// <summary>
		/// The setting that sends the info lines to the BepInEx log
		/// </summary>
		public const string SettingName = "DebugLog";
		public static ConfigEntry<bool> Debug;

		/// <summary>
		/// The BepInEx log the lines go to
		/// </summary>
		private readonly ManualLogSource source;

		/// <summary>
		/// Wraps the plugin's BepInEx log
		/// </summary>
		/// <param name="source">The BepInEx log</param>
		public StampedLog(ManualLogSource source)
		{
			this.source = source;
		}

		/// <summary>
		/// Writes a line at the info level to the BepInEx log with DebugLog on, and otherwise only to a test run's file
		/// while one is going
		/// </summary>
		/// <param name="data">The line</param>
		public void LogInfo(object data)
		{
			long start = StartTiming();
			if (Debug == null || Debug.Value)
			{
				source.LogInfo(TestLog.Stamp() + data);
			}
			else if (TestLog.On)
			{
				TestLog.WriteLine(LogLevel.Info, TestLog.Stamp() + data);
			}
			PerfLog.End(PerfLog.ModGroup, TimingName, start);
		}

		/// <summary>
		/// Writes a line at the warning level
		/// </summary>
		/// <param name="data">The line</param>
		public void LogWarning(object data)
		{
			long start = StartTiming();
			source.LogWarning(TestLog.Stamp() + data);
			PerfLog.End(PerfLog.ModGroup, TimingName, start);
		}

		/// <summary>
		/// Writes a line at the error level
		/// </summary>
		/// <param name="data">The line</param>
		public void LogError(object data)
		{
			long start = StartTiming();
			source.LogError(TestLog.Stamp() + data);
			PerfLog.End(PerfLog.ModGroup, TimingName, start);
		}

		/// <summary>
		/// The section the lines' writing is timed in for the test log - stamping each line and handing it to the BepInEx
		/// log and the run's file, but not building the line, which its caller does
		/// </summary>
		private const string TimingName = "log lines";

		/// <summary>
		/// Starts timing a line's writing for the test log, on the game's own thread only (see PerfLog.OnMainThread)
		/// </summary>
		/// <returns>When it started, or 0 when it isn't timed</returns>
		private static long StartTiming()
		{
			return((TestLog.On && PerfLog.OnMainThread) ? PerfLog.Start() : 0L);
		}
	}
}
