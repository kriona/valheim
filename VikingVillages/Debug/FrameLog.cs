using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine.LowLevel;
using UnityEngine.Profiling;

namespace VikingVillages
{
	/// <summary>
	/// Times each step of a frame while a test run is going - physics, animation, scripts, rendering, waiting for the
	/// graphics card and the rest of what Unity runs in its player loop - so the time outside the sections PerfLog times
	/// is accounted for too, written with each snapshot (see PerfLog.Report)
	/// </summary>
	/// <remarks>
	/// A marker goes in the player loop before each step, and another at the loop's end. Each ends the step before it and
	/// starts its own, so the steps never overlap and add up to the whole frame. A step in FixedUpdate runs as many times
	/// a frame as the game has fixed updates to catch up on
	/// </remarks>
	internal static class FrameLog
	{
		/// <summary>
		/// The name of the time between one frame's loop and the next
		/// </summary>
		internal const string BetweenFrames = "between frames";

		/// <summary>
		/// A marker in the player loop, whose class tells the log's own markers from everyone else's systems
		/// </summary>
		internal class Marker
		{
			private readonly PerfLog.Section step;

			/// <summary>
			/// Makes the marker
			/// </summary>
			/// <param name="step">The time spent in the step it starts</param>
			public Marker(PerfLog.Section step)
			{
				this.step = step;
			}

			/// <summary>
			/// Ends the step before and starts the marker's own - doing nothing while no run is going, in case another mod
			/// puts back a player loop it kept with the marker in it
			/// </summary>
			public void Run()
			{
				if (timing)
				{
					Enter(step, Stopwatch.GetTimestamp(), Profiler.GetMonoUsedSizeLong());
				}
			}
		}

		/// <summary>
		/// Whether the steps are being timed
		/// </summary>
		private static bool timing;

		/// <summary>
		/// The time spent in each step since it was last taken (see Take), by name
		/// </summary>
		private static readonly Dictionary<string, PerfLog.Section> steps = new Dictionary<string, PerfLog.Section>();

		/// <summary>
		/// The step the frame is in, or null before the first marker, and the Stopwatch timestamp and the managed heap in
		/// use as it started
		/// </summary>
		private static PerfLog.Section current;
		private static long currentSince;
		private static long currentHeap;

		/// <summary>
		/// Puts the markers in the player loop as a run starts, leaving the frame's steps untimed when it can't
		/// </summary>
		public static void Start()
		{
			try
			{
				steps.Clear();
				current = null;
				PlayerLoopSystem loop = WithMarkers(PlayerLoop.GetCurrentPlayerLoop(), StepNamed);
				PlayerLoop.SetPlayerLoop(loop);
				timing = true;
			}
			catch (Exception exception)
			{
				Plugin.Log.LogWarning("Couldn't time the frame's steps for the test run: " + exception.Message);
			}
		}

		/// <summary>
		/// Takes the markers out of the player loop as a run ends, however it ends, leaving the rest of the loop as it is
		/// now - what was timed can still be taken (see Take)
		/// </summary>
		public static void Stop()
		{
			if (!timing)
			{
				return;
			}
			timing = false;
			current = null;
			try
			{
				PlayerLoop.SetPlayerLoop(WithoutMarkers(PlayerLoop.GetCurrentPlayerLoop()));
			}
			catch (Exception exception)
			{
				Plugin.Log.LogWarning("Couldn't take the test run's markers out of the frame's steps: " + exception.Message);
			}
		}

		/// <summary>
		/// Ends the step the frame is in and starts the next
		/// </summary>
		/// <param name="step">The time spent in the next step</param>
		/// <param name="now">The Stopwatch timestamp</param>
		/// <param name="heap">The managed heap in use, in bytes</param>
		internal static void Enter(PerfLog.Section step, long now, long heap)
		{
			if (current != null)
			{
				long ticks = now - currentSince;
				current.Ticks += ticks;
				current.Bytes += PerfLog.HeapGrowth(currentHeap, heap);
				current.Calls++;
				if (ticks > current.Worst)
				{
					current.Worst = ticks;
				}
			}
			current = step;
			currentSince = now;
			currentHeap = heap;
		}

		/// <summary>
		/// Takes the time spent in each step since it was last taken, starting them again from nothing
		/// </summary>
		/// <returns>The steps that ran, by PerfLog.FrameGroup and name</returns>
		internal static Dictionary<(string Group, string Name), PerfLog.Section> Take()
		{
			Dictionary<(string Group, string Name), PerfLog.Section> taken = new Dictionary<(string Group, string Name), PerfLog.Section>();
			foreach (KeyValuePair<string, PerfLog.Section> entry in steps)
			{
				PerfLog.Section step = entry.Value;
				if (step.Calls > 0)
				{
					taken[(PerfLog.FrameGroup, entry.Key)] = new PerfLog.Section { Ticks = step.Ticks, Worst = step.Worst, Calls = step.Calls, Bytes = step.Bytes };
				}
				step.Ticks = 0L;
				step.Worst = 0L;
				step.Calls = 0;
				step.Bytes = 0L;
			}
			return(taken);
		}

		/// <summary>
		/// Gets the time spent in a step by its name, from nothing for one not seen before - steps of the same name share it
		/// </summary>
		/// <param name="name">The step's name</param>
		/// <returns>The time spent in it</returns>
		internal static PerfLog.Section StepNamed(string name)
		{
			if (!steps.TryGetValue(name, out PerfLog.Section step))
			{
				step = new PerfLog.Section();
				steps[name] = step;
			}
			return(step);
		}

		/// <summary>
		/// Copies a player loop with a marker before each of its steps and one at its end, and none of the log's markers it
		/// already had
		/// </summary>
		/// <param name="loop">The player loop</param>
		/// <param name="stepNamed">Gets the time spent in a step by its name</param>
		/// <returns>The copy</returns>
		internal static PlayerLoopSystem WithMarkers(PlayerLoopSystem loop, Func<string, PerfLog.Section> stepNamed)
		{
			PlayerLoopSystem marked = Mark(WithoutMarkers(loop), "", stepNamed);
			List<PlayerLoopSystem> systems = new List<PlayerLoopSystem>(marked.subSystemList ?? new PlayerLoopSystem[0]);
			systems.Add(MarkerFor(BetweenFrames, stepNamed));
			marked.subSystemList = systems.ToArray();
			return(marked);
		}

		/// <summary>
		/// Copies a system with a marker before each step in it - each system with none inside it, however deep
		/// </summary>
		/// <param name="system">The system</param>
		/// <param name="path">What its steps' names start with, like "FixedUpdate."</param>
		/// <param name="stepNamed">Gets the time spent in a step by its name</param>
		/// <returns>The copy</returns>
		private static PlayerLoopSystem Mark(PlayerLoopSystem system, string path, Func<string, PerfLog.Section> stepNamed)
		{
			if (system.subSystemList == null)
			{
				return(system);
			}
			List<PlayerLoopSystem> systems = new List<PlayerLoopSystem>();
			foreach (PlayerLoopSystem inner in system.subSystemList)
			{
				string name = path + ((inner.type != null) ? inner.type.Name : "unnamed");
				if (inner.subSystemList == null || inner.subSystemList.Length == 0)
				{
					systems.Add(MarkerFor(name, stepNamed));
					systems.Add(inner);
				}
				else
				{
					systems.Add(Mark(inner, name + ".", stepNamed));
				}
			}
			system.subSystemList = systems.ToArray();
			return(system);
		}

		/// <summary>
		/// Makes the marker that starts a step
		/// </summary>
		/// <param name="name">The step's name</param>
		/// <param name="stepNamed">Gets the time spent in a step by its name</param>
		/// <returns>The marker, as a system for the player loop</returns>
		private static PlayerLoopSystem MarkerFor(string name, Func<string, PerfLog.Section> stepNamed)
		{
			return(new PlayerLoopSystem { type = typeof(Marker), updateDelegate = new Marker(stepNamed(name)).Run });
		}

		/// <summary>
		/// Copies a player loop without the log's markers, with everything else in it as it was
		/// </summary>
		/// <param name="system">The player loop, or a system in it</param>
		/// <returns>The copy</returns>
		internal static PlayerLoopSystem WithoutMarkers(PlayerLoopSystem system)
		{
			if (system.subSystemList == null)
			{
				return(system);
			}
			List<PlayerLoopSystem> systems = new List<PlayerLoopSystem>();
			foreach (PlayerLoopSystem inner in system.subSystemList)
			{
				if (inner.type != typeof(Marker))
				{
					systems.Add(WithoutMarkers(inner));
				}
			}
			system.subSystemList = systems.ToArray();
			return(system);
		}
	}
}
