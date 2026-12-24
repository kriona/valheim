using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Who each of a city's gates is held open for, on the client that owns the city's anchor (see CityGates.Check) - the
	/// players, vikings and guests who waved at it at night, the rest of a waving guest's party (see CityGateParty), or a
	/// player who asked its guard. A gate is held from the wave until the one it opened for is through, or for HoldOpen
	/// once it's open, so at night outside a raid no gate opens without a wave, and only the one waved at does
	/// </summary>
	internal static class CityGateHolds
	{
		/// <summary>
		/// How long a gate stays open for someone who isn't through it yet, from when it opened or they last waved, and
		/// how long it's held for them while it waits for a guard to open it, in seconds
		/// </summary>
		internal const float HoldOpen = 20f;
		internal const float OpenWait = 120f;

		/// <summary>
		/// How far inside the walls' line someone coming in is through the gate, clear of it with a cart behind them, in
		/// meters
		/// </summary>
		internal const float ThroughIn = 8f;

		/// <summary>
		/// One gate held open for one player, viking or guest - the gate's index, who, whether they're a player, whether they
		/// head out rather than in, whether their ZDO has been found, and when they last waved and when the gate was first
		/// seen open for them, in Time.time seconds, the last below 0 until it is
		/// </summary>
		private class Hold
		{
			public int Gate;
			public ZDOID Who;
			public bool Player;
			public bool Leaving;
			public bool Seen;
			public float WavedAt;
			public float OpenedAt = -1f;
		}

		/// <summary>
		/// The gates held open, by the city's anchor
		/// </summary>
		private static readonly Dictionary<ZDOID, List<Hold>> holds = new Dictionary<ZDOID, List<Hold>>();

		/// <summary>
		/// Forgets the gates held open as the world is left
		/// </summary>
		internal static void Forget()
		{
			holds.Clear();
		}

		/// <summary>
		/// Lets go of every gate of a city held open
		/// </summary>
		/// <param name="city">The city's anchor</param>
		internal static void Clear(ZDOID city)
		{
			holds.Remove(city);
		}

		/// <summary>
		/// Holds one of a city's gates open for someone who waved at it or asked its guard, or for longer when it's held
		/// for them already - and only that gate, letting go of any other they had
		/// </summary>
		/// <param name="city">The city's anchor</param>
		/// <param name="gate">The gate's index</param>
		/// <param name="who">Who waved</param>
		/// <param name="player">Whether they're a player</param>
		/// <param name="leaving">Whether they head out rather than in</param>
		internal static void Add(ZDOID city, int gate, ZDOID who, bool player, bool leaving)
		{
			if (!holds.TryGetValue(city, out List<Hold> held))
			{
				held = new List<Hold>();
				holds[city] = held;
			}
			held.RemoveAll((Hold other) => other.Who == who && (other.Gate != gate || other.Leaving != leaving));
			Hold hold = held.Find((Hold other) => other.Who == who);
			if (hold == null)
			{
				hold = new Hold { Gate = gate, Who = who, Player = player, Leaving = leaving };
				held.Add(hold);
			}
			hold.WavedAt = Time.time;
		}

		/// <summary>
		/// Lets go of the gates of a city held open for someone
		/// </summary>
		/// <param name="city">The city's anchor</param>
		/// <param name="who">Who they're held for</param>
		internal static void LetGo(ZDOID city, ZDOID who)
		{
			if (holds.TryGetValue(city, out List<Hold> held))
			{
				held.RemoveAll((Hold hold) => hold.Who == who);
			}
		}

		/// <summary>
		/// Works out which of a city's gates are held open for someone, letting go of those that no longer are (see
		/// EndedBy) and writing why in the log
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="plan">Its plan</param>
		/// <param name="raid">Whether a raid is on it, when the gates are held only for players, for HoldOpen</param>
		/// <param name="isOpen">Checks whether every piece of the gate of an index is open</param>
		/// <returns>A bit for each gate, set for one held open</returns>
		internal static int Wanted(Village city, CityPlan plan, bool raid, System.Predicate<int> isOpen)
		{
			ZDOID id = city.Zdo.m_uid;
			if (!holds.TryGetValue(id, out List<Hold> held))
			{
				return(0);
			}
			int wanted = 0;
			for (int i = held.Count - 1; i >= 0; i--)
			{
				Hold hold = held[i];
				if (hold.OpenedAt < 0f && isOpen(hold.Gate))
				{
					hold.OpenedAt = Time.time;
				}
				ZDO zdo = ZDOMan.instance.GetZDO(hold.Who);
				string why = EndedBy(city, plan, raid, hold, zdo);
				if (why == null)
				{
					wanted |= (1 << hold.Gate);
					continue;
				}
				held.RemoveAt(i);
				if (TestLog.On || Player.m_debugMode)
				{
					string who = ((zdo == null) ? "someone gone" : (hold.Player ? zdo.GetString(ZDOVars.s_playerName) : TestLog.Name(zdo)));
					Plugin.Log.LogInfo("City: no longer holds the gate at " + Coords.Of(CityGates.GateAt(city, plan, hold.Gate)) + " open for " + who + " heading " + (hold.Leaving ? "out" : "in") + " - " + why);
				}
				TestLog.Count("Gates no longer held open for someone, by why", why);
			}
			if (held.Count == 0)
			{
				holds.Remove(id);
			}
			return(wanted);
		}

		/// <summary>
		/// Works out why a gate is no longer held open for someone - they're gone, through it (see Through), an enemy near
		/// it keeps it shut for a viking (see CityGates.CountsPassing), or their time is up (see TimeLeft). Through a raid
		/// it's held for players only, until their time is up
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="plan">Its plan</param>
		/// <param name="raid">Whether a raid is on it</param>
		/// <param name="hold">The gate held</param>
		/// <param name="zdo">Their ZDO, or null when it isn't found</param>
		/// <returns>Why, for the log and the count, or null while it's held</returns>
		private static string EndedBy(Village city, CityPlan plan, bool raid, Hold hold, ZDO zdo)
		{
			if (raid && !hold.Player)
			{
				return("a raid came");
			}
			if (zdo != null)
			{
				hold.Seen = true;
			}
			else if (hold.Seen)
			{
				return("they're gone");
			}
			if (!raid && zdo != null)
			{
				Vector3 anchor = city.Zdo.GetPosition();
				Vector3 position = zdo.GetPosition();
				Vector2 here = new Vector2(position.x - anchor.x, position.z - anchor.z);
				if (Through(plan.Walls.Line, plan.MoatTo, here, hold.Leaving))
				{
					return("they're through");
				}
				if (!hold.Player)
				{
					float level = city.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
					bool outside = CityGates.ShutOut(plan.Walls.Line, plan.MoatFrom, here, position.y - level);
					CityGates.EnemyNearGate(city, plan, hold.Gate, out float? enemyFromGate);
					if (!CityGates.CountsPassing(outside, Vector2.Distance(plan.Walls.Gates[hold.Gate], here), enemyFromGate))
					{
						return("an enemy near it");
					}
				}
			}
			bool held = TimeLeft(Time.time - hold.WavedAt, ((hold.OpenedAt < 0f) ? (float?)null : Time.time - hold.OpenedAt));
			return(held ? null : ((hold.OpenedAt < 0f) ? "no guard opened it" : "they didn't get through in time"));
		}

		/// <summary>
		/// Works out whether someone a gate is held open for is through it - ThroughIn inside the walls' line coming in,
		/// and past where those shut out call from, beyond the moat, heading out
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="moatTo">How far out from the line the moat's far bank is, in meters</param>
		/// <param name="here">Where they stand, in the city's coordinates</param>
		/// <param name="leaving">Whether they head out rather than in</param>
		/// <returns>True when they are</returns>
		internal static bool Through(CityLayout.Box line, float moatTo, Vector2 here, bool leaving)
		{
			return(leaving ? !line.Grow(moatTo + CityGates.CallPast).Contains(here) : CityGates.InsideBy(line, here, ThroughIn));
		}

		/// <summary>
		/// Works out whether a gate is still held open for someone not through it yet - until HoldOpen after it opened or
		/// they last waved, whichever is later, and while it hasn't opened, until OpenWait after they last waved
		/// </summary>
		/// <param name="sinceWave">How long since they last waved, in seconds</param>
		/// <param name="sinceOpen">How long since it was first seen open for them, in seconds, or null before it was</param>
		/// <returns>True while it is</returns>
		internal static bool TimeLeft(float sinceWave, float? sinceOpen)
		{
			return(sinceOpen.HasValue ? (Mathf.Min(sinceWave, sinceOpen.Value) < HoldOpen) : (sinceWave < OpenWait));
		}
	}
}
