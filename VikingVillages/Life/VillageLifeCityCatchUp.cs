using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city viking loading as its city runs again after no player was near it for a while (see CityCatchUp), starting
	/// where its schedule has it now rather than where it stood when the city stopped
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// When the viking began waiting to start where its schedule has it, in Time.time seconds, or -1 while it isn't,
		/// and when it next looks for its spot
		/// </summary>
		private float catchUpSince = -1f;
		private float nextCatchUpTry;

		/// <summary>
		/// Starts a city viking whose city was just caught up where its schedule has it now (see
		/// CityStartSpots.CatchUpSpot), on its owner - standing still while it waits for the navmesh there, starting at
		/// the plaza once it has waited CityCatchUp.FallBackAfter for its own place, and staying where it is when there's
		/// still no spot after CityCatchUp.WaitMost. It owes its wake-up jobs (see FindOwedWakeUpWork) when it would
		/// have got up while the city was gone and isn't asleep or getting up now. A traveler, a viking with no
		/// profession and one that loads past CityCatchUp.FreshFor, coming back from away, carry on as they are, and
		/// one handed to another game while it waits is left to that game
		/// </summary>
		/// <returns>True while it waits, so it does nothing else</returns>
		private bool UpdateCityCatchUp()
		{
			ZDO zdo = nview.GetZDO();
			if (catchUpSince >= 0f && !nview.IsOwner())
			{
				catchUpSince = -1f;
				return(false);
			}
			if (catchUpSince < 0f)
			{
				if (!nview.IsOwner() || zdo.GetLong(CityCatchUp.VikingAtKey, 0L) == 0L)
				{
					return(false);
				}
				if (!CityCatchUp.Fresh(zdo.GetLong(CityCatchUp.VikingAtKey, 0L), NetTime.Now()) || IsTraveler() || !CityActivity().HasValue)
				{
					EndCityCatchUp();
					return(false);
				}
				catchUpSince = Time.time;
				nextCatchUpTry = Time.time;
				Interrupt("its city caught up");
			}
			ai.StopMoving();
			if (Time.time < nextCatchUpTry)
			{
				return(true);
			}
			nextCatchUpTry = Time.time + CityCatchUp.TryInterval;
			float waited = Time.time - catchUpSince;
			if (!CityStartSpots.CatchUpSpot(village, zdo, waited >= CityCatchUp.FallBackAfter, out Vector3 spot, out CityStartSpots.Place place))
			{
				if (waited < CityCatchUp.WaitMost)
				{
					return(true);
				}
				Plugin.Log.LogInfo("City catch-up: " + LogName() + " found no spot where its schedule has it after " + CityCatchUp.WaitMost.ToString("F0") + "s, so it starts where it stood");
				EndCityCatchUp();
				return(false);
			}
			Vector3 from = transform.position;
			CityStartSpots.Move(zdo, spot);
			humanoid.m_body.linearVelocity = Vector3.zero;
			ai.StopMoving();
			ResetStuck();
			CitySchedule.Activity activity = CityActivity() ?? CitySchedule.Activity.Free;
			wakeUpOwed = (activity != CitySchedule.Activity.Sleep && activity != CitySchedule.Activity.WakeUp && WokeWhileGone(zdo.GetLong(CityCatchUp.VikingFromKey, 0L)));
			Plugin.Log.LogInfo("City catch-up: " + LogName() + ", " + CityProfessions.Name(CityProfessions.Of(zdo)) + ", " + activity + ", starts " + CityStartSpots.DescribePlace(place) + " at " + Coords.Of(spot, "F1") + ", " + Utils.DistanceXZ(from, spot).ToString("F0") + "m from where it stood" + (wakeUpOwed ? ", owing its wake-up jobs" : ""));
			EndCityCatchUp();
			return(false);
		}

		/// <summary>
		/// Checks whether the viking would have got up from sleep while its city was gone, from when it stopped until now
		/// (see CitySchedule.WakesWithin)
		/// </summary>
		/// <param name="from">When the city stopped, in ticks of the network time</param>
		/// <returns>True when it would</returns>
		private bool WokeWhileGone(long from)
		{
			if (from <= 0L || ZNet.instance == null || EnvMan.instance == null)
			{
				return(false);
			}
			long dayLength = EnvMan.instance.m_dayLengthSec;
			double fromSeconds = from / (double)System.TimeSpan.TicksPerSecond;
			// The schedule's hours are the sun's, which run faster or slower than the clock through the day, so the
			// stretch is counted in whole days and the hours between the two times of day
			float fromHour = EnvMan.instance.RescaleDayFraction(DayClock.Fraction(fromSeconds, dayLength)) * 24f;
			double days = System.Math.Floor((ZNet.instance.GetTimeSeconds() - fromSeconds) / dayLength);
			float hours = (float)days * 24f + Mathf.Repeat(DayClock.Now() * 24f - fromHour, 24f);
			ZDO zdo = nview.GetZDO();
			return(CitySchedule.WakesWithin(CitySchedule.KeptBy(zdo), CityProfessions.ShiftOf(zdo), fromHour, hours));
		}

		/// <summary>
		/// Ends the viking's catching up, clearing the mark its city left on it
		/// </summary>
		private void EndCityCatchUp()
		{
			catchUpSince = -1f;
			ZDO zdo = nview.GetZDO();
			zdo.Set(CityCatchUp.VikingAtKey, 0L);
			zdo.Set(CityCatchUp.VikingFromKey, 0L);
		}
	}
}
