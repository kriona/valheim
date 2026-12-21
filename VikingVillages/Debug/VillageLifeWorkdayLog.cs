using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The test log's Workday line for a city viking with a profession, written as it goes to bed - what it did since it
	/// last went to bed (see WorkdayTally) - with its time at work, its time at work with no work and the jobs it
	/// finished at work counted by profession in the totals, and its profession on its snapshot line
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The longest stretch between two of the test log's checks on the viking that's counted toward its workday, in
		/// seconds - a longer one had it unloaded, run by another client or dead in between
		/// </summary>
		private const float WorkdayTickMax = 3f;

		/// <summary>
		/// How many game days a workday runs without the viking going to bed before it's written anyway
		/// </summary>
		private const int WorkdayDaysMax = 2;

		/// <summary>
		/// What the viking did since it last went to bed, and when the test log last checked on it, by Time.time
		/// </summary>
		private readonly WorkdayTally workday = new WorkdayTally();
		private float workdayTickAt;

		/// <summary>
		/// Gets the profession of a city viking whose workdays are written - one of the city's own, not a guest
		/// </summary>
		/// <returns>The profession, or None for a viking whose workdays aren't written</returns>
		private CityProfessions.Profession WorkdayProfession()
		{
			if (village == null || !village.IsCity() || nview == null || !nview.IsValid() || IsTraveler())
			{
				return(CityProfessions.Profession.None);
			}
			return(CityProfessions.Of(nview.GetZDO()));
		}

		/// <summary>
		/// Adds the time since the test log's last check on the viking to its workday, by the part of its schedule its
		/// life last saw it on and, at work, by its job, counting its time at work by profession, and writes its workday
		/// as it goes to bed - or after WorkdayDaysMax game days without going to bed - on the client that runs its life
		/// </summary>
		private void LogWorkdayTick()
		{
			float since = Time.time - workdayTickAt;
			workdayTickAt = Time.time;
			CityProfessions.Profession profession = WorkdayProfession();
			if (profession == CityProfessions.Profession.None || !lastCityActivity.HasValue || EnvMan.instance == null)
			{
				return;
			}
			CitySchedule.Activity activity = lastCityActivity.Value;
			if (activity == CitySchedule.Activity.Sleep)
			{
				if (workday.Started)
				{
					WriteWorkday(profession, "as it went to bed");
				}
				return;
			}
			int day = EnvMan.instance.GetDay();
			if (workday.Started && day - workday.Day >= WorkdayDaysMax)
			{
				WriteWorkday(profession, "after " + WorkdayDaysMax + " game days without going to bed");
			}
			if (!workday.Started)
			{
				workday.Begin(day, TestLog.Clock(DayClock.Now()));
			}
			if (since <= 0f || since > WorkdayTickMax)
			{
				return;
			}
			string job = LogJobName();
			workday.AddTime(activity.ToString(), job, since);
			if (activity != CitySchedule.Activity.Work)
			{
				return;
			}
			string name = CityProfessions.Name(profession);
			TestLog.Count("Minutes at work, by profession", name, since / 60f);
			if (WorkdayTally.IsNoWork(job))
			{
				TestLog.Count("Minutes at work with no work, by profession", name, since / 60f);
			}
			CityProfessions.Profession taken = CityDayWork.Of(nview.GetZDO(), day);
			if (taken != CityProfessions.Profession.None)
			{
				workday.DayProfession = CityProfessions.Name(taken);
			}
		}

		/// <summary>
		/// Reads a city Watch viking at work, for the watch's day (see CityWatchLog) - on the client that runs its life
		/// </summary>
		/// <param name="city">Set to its city</param>
		/// <param name="shift">Set to its shift</param>
		/// <param name="job">Set to its job, as the test log names jobs</param>
		/// <param name="name">Set to its name for the log</param>
		/// <returns>True for a living city Watch viking this client runs that's at work</returns>
		internal bool LogWatchState(out Village city, out CityProfessions.Shift shift, out string job, out string name)
		{
			city = village;
			shift = CityProfessions.Shift.Morning;
			job = "";
			name = "";
			if (!active || humanoid == null || humanoid.IsDead() || !nview.IsValid() || !nview.IsOwner() || WorkdayProfession() != CityProfessions.Profession.Watch || lastCityActivity != CitySchedule.Activity.Work)
			{
				return(false);
			}
			shift = CityProfessions.ShiftOf(nview.GetZDO());
			job = LogJobName();
			name = LogName();
			return(true);
		}

		/// <summary>
		/// Adds a job that ended while the viking was at work to its workday, and counts a finished one by profession
		/// </summary>
		/// <param name="ending">The job</param>
		/// <param name="done">Whether it finished</param>
		private void LogWorkdayEnded(Job ending, bool done)
		{
			CityProfessions.Profession profession = WorkdayProfession();
			if (profession == CityProfessions.Profession.None || lastCityActivity != CitySchedule.Activity.Work)
			{
				return;
			}
			workday.AddEnded(JobName(ending), done);
			if (done)
			{
				TestLog.Count("Jobs finished at work, by profession", CityProfessions.Name(profession));
			}
		}

		/// <summary>
		/// Adds one of the test log's totals counted while the viking's life ran to what it made or brought in during its
		/// workday, when the total is one of those (see WorkdayTally.Outputs)
		/// </summary>
		/// <param name="category">The total's category</param>
		/// <param name="key">What's counted in it, like the item</param>
		/// <param name="amount">How much</param>
		public void LogWorkdayCount(string category, string key, double amount)
		{
			if (WorkdayTally.OutputLabel(category) != null && WorkdayProfession() != CityProfessions.Profession.None)
			{
				workday.AddOutput(category, key, amount);
			}
		}

		/// <summary>
		/// Adds a creature the viking killed to its workday
		/// </summary>
		/// <param name="prefab">The creature's prefab name</param>
		public void LogWorkdayKill(string prefab)
		{
			if (WorkdayProfession() != CityProfessions.Profession.None)
			{
				workday.AddKill(prefab);
			}
		}

		/// <summary>
		/// Writes the viking's workday so far as the test run ends, when it has started one
		/// </summary>
		public void LogWorkdayEnd()
		{
			CityProfessions.Profession profession = WorkdayProfession();
			if (profession != CityProfessions.Profession.None && workday.Started)
			{
				WriteWorkday(profession, "as the run ended");
			}
		}

		/// <summary>
		/// Writes the viking's Workday line - its profession, with its shift for the Watch and the profession it took up
		/// beside its own, when the workday started and ended, how it ended and what it did (see WorkdayTally.Describe)
		/// - counts it by profession, and starts the next from nothing
		/// </summary>
		/// <param name="profession">The viking's profession</param>
		/// <param name="how">How the workday ended, like "as it went to bed"</param>
		private void WriteWorkday(CityProfessions.Profession profession, string how)
		{
			string name = CityProfessions.Name(profession);
			string shift = ((profession == CityProfessions.Profession.Watch) ? " (" + CityProfessions.ShiftOf(nview.GetZDO()) + " shift)" : "");
			string taken = ((workday.DayProfession.Length > 0) ? ", took up " + workday.DayProfession + " for the day" : "");
			string ended = ((EnvMan.instance != null) ? "day " + EnvMan.instance.GetDay() + " " + TestLog.Clock(DayClock.Now()) : "unknown");
			Plugin.Log.LogInfo("Workday: " + LogName() + ", " + name + shift + taken + ", day " + workday.Day + " " + workday.From + " to " + ended + ", " + how + " - " + workday.Describe());
			TestLog.Count("Workdays, by profession", name);
			if (workday.WorkSeconds <= 0.0)
			{
				TestLog.Count("Workdays with no time at work, by profession", name);
			}
			workday.Clear();
		}

		/// <summary>
		/// Describes a city viking's profession for its snapshot line - with its shift for the Watch, the profession it
		/// took up for the day, and the part of its schedule its life last saw it on
		/// </summary>
		/// <returns>Like "Profession: Hunter, took up Woodcutter for the day, at Work | ", or "" for a viking whose
		/// workdays aren't written</returns>
		private string LogWorkdayRole()
		{
			CityProfessions.Profession profession = WorkdayProfession();
			if (profession == CityProfessions.Profession.None)
			{
				return("");
			}
			ZDO zdo = nview.GetZDO();
			string shift = ((profession == CityProfessions.Profession.Watch) ? " (" + CityProfessions.ShiftOf(zdo) + " shift)" : "");
			CityProfessions.Profession taken = ((EnvMan.instance != null) ? CityDayWork.Of(zdo, EnvMan.instance.GetDay()) : CityProfessions.Profession.None);
			string takenText = ((taken != CityProfessions.Profession.None) ? ", took up " + CityProfessions.Name(taken) + " for the day" : "");
			string at = (lastCityActivity.HasValue ? ", at " + lastCityActivity.Value : "");
			return("Profession: " + CityProfessions.Name(profession) + shift + takenText + at + " | ");
		}
	}
}
