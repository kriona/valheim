using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which updates of the scripts the test log times, whose they're listed as, and how it adds up and describes
	/// their time without what the timing costs
	/// </summary>
	public class ScriptLogTests
	{
		/// <summary>
		/// A script with one of each update, and methods of the same names Unity doesn't call
		/// </summary>
		private class Mover : MonoBehaviour
		{
			/// <summary>
			/// Does nothing, as each frame starts
			/// </summary>
			protected virtual void Update()
			{
			}

			/// <summary>
			/// Does nothing, as each frame ends
			/// </summary>
			private void LateUpdate()
			{
			}

			/// <summary>
			/// Does nothing, at a fixed rate
			/// </summary>
			public void FixedUpdate()
			{
			}

			/// <summary>
			/// Does nothing, with a parameter
			/// </summary>
			/// <param name="deltaTime">Seconds since the last</param>
			public void Update(float deltaTime)
			{
			}
		}

		/// <summary>
		/// A script that inherits its updates but for one
		/// </summary>
		private class Runner : Mover
		{
			/// <summary>
			/// Does nothing, as each frame starts
			/// </summary>
			protected override void Update()
			{
			}
		}

		/// <summary>
		/// A class that isn't a script
		/// </summary>
		private class Plain
		{
			/// <summary>
			/// Does nothing
			/// </summary>
			public void Update()
			{
			}
		}

		/// <summary>
		/// What the timing costs in the tests - 10 ticks a call, 4 of them in what's measured
		/// </summary>
		private static readonly ScriptLog.Cost cost = new ScriptLog.Cost { Call = 10.0, Inside = 4.0 };

		/// <summary>
		/// Makes a script's time
		/// </summary>
		/// <param name="mod">The mod it's listed under</param>
		/// <param name="name">Its name</param>
		/// <param name="ticks">The Stopwatch ticks it took</param>
		/// <param name="calls">How many calls that was over</param>
		/// <returns>The script's time</returns>
		private static ScriptLog.Script Script(string mod, string name, double ticks, int calls)
		{
			return(new ScriptLog.Script { Mod = mod, Name = name, Ticks = ticks, Worst = ticks, Calls = calls });
		}

		/// <summary>
		/// Checks that a script's own updates are found, and not those it inherits, one with a parameter or those of a
		/// class that isn't a script
		/// </summary>
		[Fact]
		public void FindsUpdates()
		{
			Assert.Equal(new[] { 0, 1, 2 }, ScriptLog.UpdatesOf(typeof(Mover)).Select(((System.Reflection.MethodInfo Method, int Update) found) => found.Update).OrderBy((int update) => update));
			(System.Reflection.MethodInfo method, int update) = Assert.Single(ScriptLog.UpdatesOf(typeof(Runner)));
			Assert.Equal(typeof(Runner), method.DeclaringType);
			Assert.Equal("Update", ScriptLog.Updates[update]);
			Assert.Empty(ScriptLog.UpdatesOf(typeof(Plain)));
		}

		/// <summary>
		/// Checks that the game's assemblies are listed as the game's, a plugin's and those in the plugins' folder by
		/// their names, and that no other's scripts are timed
		/// </summary>
		[Fact]
		public void NamesMods()
		{
			const string plugins = "C:\\Game\\BepInEx\\plugins";
			Assert.Equal(ScriptLog.GameName, ScriptLog.ModOf("assembly_valheim", "C:\\Game\\Managed\\assembly_valheim.dll", false, plugins));
			Assert.Equal("Loadstone", ScriptLog.ModOf("Loadstone", "", true, plugins));
			Assert.Equal("Helper", ScriptLog.ModOf("Helper", "c:\\game\\bepinex\\Plugins\\Mod\\Helper.dll", false, plugins));
			Assert.Null(ScriptLog.ModOf("UnityEngine.UI", "C:\\Game\\Managed\\UnityEngine.UI.dll", false, plugins));
			Assert.Null(ScriptLog.ModOf("Loose", "", false, plugins));
			Assert.Null(ScriptLog.ModOf("Loose", "C:\\Game\\Loose.dll", false, null));
		}

		/// <summary>
		/// Checks that a class inside another is named with it
		/// </summary>
		[Fact]
		public void NamesClasses()
		{
			Assert.Equal("ScriptLogTests", ScriptLog.ClassName(typeof(ScriptLogTests)));
			Assert.Equal("ScriptLogTests.Mover", ScriptLog.ClassName(typeof(Mover)));
		}

		/// <summary>
		/// Checks that a script that runs inside another counts only in its own time, with what timing it cost in neither,
		/// so the two add up to what they took
		/// </summary>
		[Fact]
		public void LeavesOutScriptsInside()
		{
			ScriptLog.Script outer = Script("Mod", "Outer.Update", 0.0, 0);
			ScriptLog.Script inner = Script("Mod", "Inner.Update", 0.0, 0);
			// The outer runs for 100 ticks and the inner for 30, with 4 measured in each and 6 more around the inner
			ScriptLog.Started outerStarted = new ScriptLog.Started { At = 1000L, Timed = 500.0 };
			ScriptLog.Started innerStarted = new ScriptLog.Started { At = 1050L, Timed = 500.0 };
			double clock = ScriptLog.Add(inner, innerStarted, 1084L, 500.0, cost);
			Assert.Equal(540.0, clock, 6);
			clock = ScriptLog.Add(outer, outerStarted, 1144L, clock, cost);
			Assert.Equal(650.0, clock, 6);
			Assert.Equal(30.0, ScriptLog.Without(inner, cost), 6);
			Assert.Equal(100.0, ScriptLog.Without(outer, cost), 6);
			Assert.Equal((1, 1), (inner.Calls, outer.Calls));
		}

		/// <summary>
		/// Checks that a script that threw before its time was added doesn't throw off those after it
		/// </summary>
		[Fact]
		public void KeepsCountAfterThrow()
		{
			ScriptLog.Script after = Script("Mod", "After.Update", 0.0, 0);
			// The one that threw noted its start at 1000 and was never ended
			double clock = ScriptLog.Add(after, new ScriptLog.Started { At = 2000L, Timed = 500.0 }, 2054L, 500.0, cost);
			Assert.Equal(50.0, ScriptLog.Without(after, cost), 6);
			Assert.Equal(560.0, clock, 6);
		}

		/// <summary>
		/// Checks that a part stays in the time of the script it's in, which leaves out only what timing the part cost
		/// </summary>
		[Fact]
		public void KeepsPartsInTheirScript()
		{
			ScriptLog.Script outer = Script("Mod", "Outer.Update", 0.0, 0);
			ScriptLog.Script part = Script("Mod", "Outer.Work", 0.0, 0);
			double clock = ScriptLog.AddPart(part, new ScriptLog.Started { At = 1050L, Timed = 500.0 }, 1084L, 500.0, cost);
			Assert.Equal(510.0, clock, 6);
			ScriptLog.Add(outer, new ScriptLog.Started { At = 1000L, Timed = 500.0 }, 1114L, clock, cost);
			Assert.Equal(30.0, ScriptLog.Without(part, cost), 6);
			Assert.Equal(100.0, ScriptLog.Without(outer, cost), 6);
		}

		/// <summary>
		/// Checks that the costliest scripts are described first, without what the timing added, with the rest counted, and
		/// that a script quicker than its timing takes nothing rather than less
		/// </summary>
		[Fact]
		public void DescribesCostliest()
		{
			List<ScriptLog.Script> all = new List<ScriptLog.Script>
			{
				Script("Loadstone", "Quick.Update", 30.0, 10),
				Script("VikingVillages", "VikingPoses.LateUpdate", 1040.0, 10),
				Script(ScriptLog.GameName, "Hud.Update", 604.0, 1)
			};
			List<string> lines = ScriptLog.Lines(ScriptLog.ScriptGroup, all, 2.0, 1000.0, cost, 2);
			Assert.Equal(new[]
			{
				"Scripts: the game Hud.Update - 300.00ms a second, 1 calls, 600000.00us on average, 600.00ms at most",
				"Scripts: VikingVillages VikingPoses.LateUpdate - 500.00ms a second, 10 calls, 100000.00us on average, 1036.00ms at most"
			}.Reverse(), lines.Take(2));
			Assert.Equal("Scripts: 1 more, each 0.00ms a second or less", lines[2]);
			Assert.Equal(3, lines.Count);
			Assert.Equal(3, ScriptLog.Lines(ScriptLog.ScriptGroup, all, 2.0, 1000.0, cost, 3).Count);
			Assert.Empty(ScriptLog.Lines(ScriptLog.PartGroup, new List<ScriptLog.Script>(), 2.0, 1000.0, cost, 4));
		}

		/// <summary>
		/// Checks that a step is divided between the mods, the costliest first, with what's left of it once the scripts and
		/// their timing are out, and without that when the step wasn't timed
		/// </summary>
		[Fact]
		public void DescribesStep()
		{
			List<ScriptLog.Script> all = new List<ScriptLog.Script>
			{
				Script("VikingVillages", "VikingCore.Update", 240.0, 10),
				Script(ScriptLog.GameName, "Hud.Update", 540.0, 10),
				Script("VikingVillages", "Plugin.Update", 440.0, 10)
			};
			Assert.Equal("scripts' Update, ms a frame: VikingVillages 60.00, the game 50.00 - 60.00 left of the step's 170.00", ScriptLog.StepLine("Update", all, 2000L, 10, 1000.0, cost));
			Assert.Equal("scripts' Update, ms a frame: VikingVillages 60.00, the game 50.00", ScriptLog.StepLine("Update", all, 0L, 10, 1000.0, cost));
			Assert.Equal("scripts' FixedUpdate, ms a frame: none", ScriptLog.StepLine("FixedUpdate", new List<ScriptLog.Script>(), 0L, 0, 1000.0, cost));
		}

		/// <summary>
		/// Checks that what the timing cost is described a frame and a call
		/// </summary>
		[Fact]
		public void DescribesCost()
		{
			string line = ScriptLog.CostLine(5000, 10, 10000000.0, new ScriptLog.Cost { Call = 2.0, Inside = 1.0 });
			Assert.StartsWith("timing the scripts took at least 0.10ms a frame, for 500 calls a frame at 0.20us - ", line);
			Assert.StartsWith("timing the scripts took at least 0.00ms a frame, for 0 calls a frame at ", ScriptLog.CostLine(0, 0, 10000000.0, cost));
		}

		/// <summary>
		/// Checks that everything left untimed is counted and named, by why
		/// </summary>
		[Fact]
		public void DescribesNotTimed()
		{
			List<string> none = new List<string>();
			Assert.Equal("not timed: Unity's own scripts", ScriptLog.NotTimedNote(none, none));
			Assert.Equal("not timed: Unity's own scripts; 1 of other mods' with no script loaded yet, even once there is one (Mod B.Update); 2 that couldn't be patched (Mod A.Update, Mod C.Update)", ScriptLog.NotTimedNote(new List<string> { "Mod A.Update", "Mod C.Update" }, new List<string> { "Mod B.Update" }));
		}
	}
}
