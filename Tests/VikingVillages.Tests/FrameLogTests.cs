using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.LowLevel;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the test log marks the steps of Unity's player loop, takes only its own markers out again, and adds up the
	/// time between them
	/// </summary>
	public class FrameLogTests
	{
		/// <summary>
		/// The classes that name the systems of the loop the tests mark (see Loop)
		/// </summary>
		private class Fixed
		{
		}

		private class Physics
		{
		}

		private class Scripts
		{
		}

		private class OtherMod
		{
		}

		/// <summary>
		/// Does nothing, for a system of another mod's
		/// </summary>
		private static void OtherUpdate()
		{
		}

		/// <summary>
		/// Makes a small player loop - a phase with a loop condition and two steps, and another mod's step beside it
		/// </summary>
		/// <returns>The loop</returns>
		private static PlayerLoopSystem Loop()
		{
			PlayerLoopSystem physics = new PlayerLoopSystem { type = typeof(Physics), updateFunction = new IntPtr(11) };
			PlayerLoopSystem scripts = new PlayerLoopSystem { type = typeof(Scripts), updateFunction = new IntPtr(12) };
			PlayerLoopSystem phase = new PlayerLoopSystem { type = typeof(Fixed), loopConditionFunction = new IntPtr(13), subSystemList = new[] { scripts, physics } };
			PlayerLoopSystem other = new PlayerLoopSystem { type = typeof(OtherMod), updateDelegate = OtherUpdate };
			return(new PlayerLoopSystem { subSystemList = new[] { phase, other } });
		}

		/// <summary>
		/// Lists the names of the classes of a system's inner systems
		/// </summary>
		/// <param name="system">The system</param>
		/// <returns>The names, in order</returns>
		private static List<string> Names(PlayerLoopSystem system)
		{
			return(system.subSystemList.Select((PlayerLoopSystem inner) => inner.type.Name).ToList());
		}

		/// <summary>
		/// Checks that each step gets a marker before it, named by its phase, with one at the loop's end, and that the rest
		/// of the loop keeps its functions
		/// </summary>
		[Fact]
		public void MarksEachStep()
		{
			List<string> steps = new List<string>();
			PlayerLoopSystem marked = FrameLog.WithMarkers(Loop(), (string name) =>
			{
				steps.Add(name);
				return(new PerfLog.Section());
			});
			Assert.Equal(new[] { "Fixed.Scripts", "Fixed.Physics", "OtherMod", FrameLog.BetweenFrames }, steps);
			Assert.Equal(new[] { "Fixed", "Marker", "OtherMod", "Marker" }, Names(marked));
			PlayerLoopSystem phase = marked.subSystemList[0];
			Assert.Equal(new[] { "Marker", "Scripts", "Marker", "Physics" }, Names(phase));
			Assert.Equal(new IntPtr(13), phase.loopConditionFunction);
			Assert.Equal(new IntPtr(11), phase.subSystemList[3].updateFunction);
		}

		/// <summary>
		/// Checks that marking a loop that's already marked doesn't add the markers twice
		/// </summary>
		[Fact]
		public void MarksOnlyOnce()
		{
			PlayerLoopSystem twice = FrameLog.WithMarkers(FrameLog.WithMarkers(Loop(), (string name) => new PerfLog.Section()), (string name) => new PerfLog.Section());
			Assert.Equal(new[] { "Fixed", "Marker", "OtherMod", "Marker" }, Names(twice));
			Assert.Equal(new[] { "Marker", "Scripts", "Marker", "Physics" }, Names(twice.subSystemList[0]));
		}

		/// <summary>
		/// Checks that only the log's own markers are taken out, leaving a system another mod added since
		/// </summary>
		[Fact]
		public void TakesOutOnlyItsOwn()
		{
			PlayerLoopSystem marked = FrameLog.WithMarkers(Loop(), (string name) => new PerfLog.Section());
			marked.subSystemList = marked.subSystemList.Append(new PlayerLoopSystem { type = typeof(OtherMod), updateDelegate = OtherUpdate }).ToArray();
			PlayerLoopSystem cleared = FrameLog.WithoutMarkers(marked);
			Assert.Equal(new[] { "Fixed", "OtherMod", "OtherMod" }, Names(cleared));
			Assert.Equal(new[] { "Scripts", "Physics" }, Names(cleared.subSystemList[0]));
			Assert.Equal(new IntPtr(13), cleared.subSystemList[0].loopConditionFunction);
			Assert.Equal((PlayerLoopSystem.UpdateFunction)OtherUpdate, cleared.subSystemList[1].updateDelegate);
		}

		/// <summary>
		/// Checks that each step gets the time and the heap's growth up to the next, and starts from nothing once taken
		/// </summary>
		[Fact]
		public void AddsUpEachStep()
		{
			FrameLog.Take();
			PerfLog.Section physics = FrameLog.StepNamed("Fixed.Physics");
			PerfLog.Section scripts = FrameLog.StepNamed("Fixed.Scripts");
			FrameLog.Enter(physics, 1000L, 500L);
			FrameLog.Enter(scripts, 1300L, 700L);
			FrameLog.Enter(physics, 1350L, 600L);
			FrameLog.Enter(scripts, 1450L, 600L);
			Dictionary<(string Group, string Name), PerfLog.Section> taken = FrameLog.Take();
			PerfLog.Section took = taken[(PerfLog.FrameGroup, "Fixed.Physics")];
			Assert.Equal(400L, took.Ticks);
			Assert.Equal(300L, took.Worst);
			Assert.Equal(2, took.Calls);
			Assert.Equal(200L, took.Bytes);
			Assert.Equal(50L, taken[(PerfLog.FrameGroup, "Fixed.Scripts")].Ticks);
			Assert.Equal(0L, taken[(PerfLog.FrameGroup, "Fixed.Scripts")].Bytes);
			Assert.Empty(FrameLog.Take());
		}
	}
}
