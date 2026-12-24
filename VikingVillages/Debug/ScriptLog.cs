using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Bootstrap;
using HarmonyLib;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Times the Update, LateUpdate and FixedUpdate of every script of the game's and of every mod's while a test run is
	/// going, by class and mod, so the time in the frame's script steps (see FrameLog) can be told apart - written with
	/// each snapshot (see PerfLog.Report)
	/// </summary>
	/// <remarks>
	/// The methods are patched through a Harmony instance that's only used here, as a run starts, and only its patches are
	/// removed as the run ends. A patch is on the method, so a script made during the run is timed like the rest of its
	/// class, and the assemblies loaded since are looked for with each snapshot (see FindLoaded). The only classes left
	/// out until the next run are other mods' that there was no script of yet (see PatchClass), which the log names. A
	/// script's time holds the other mods' patches of its method, and leaves out the scripts whose updates ran inside it,
	/// so the times add up. What the mods do in the game's own update lists counts as the game's MonoUpdaters here, and
	/// is in PerfLog's sections. There's no finalizer, so a script that throws does so as it would without the patches,
	/// and that call goes untimed
	/// </remarks>
	internal static class ScriptLog
	{
		/// <summary>
		/// The groups of the lines - the scripts, and the parts of them that are timed too (see PatchParts)
		/// </summary>
		internal const string ScriptGroup = "Scripts";
		internal const string PartGroup = "Script part";

		/// <summary>
		/// What the game's own scripts are listed under, in place of a mod's name
		/// </summary>
		internal const string GameName = "the game";

		/// <summary>
		/// What the names of the assemblies holding the game's scripts start with
		/// </summary>
		private const string GameAssemblyStart = "assembly_";

		/// <summary>
		/// The ID of the Harmony instance the patches are applied and removed through
		/// </summary>
		private const string HarmonyId = Plugin.PluginGuid + ".scriptlog";

		/// <summary>
		/// How many scripts a snapshot writes at most, the costliest
		/// </summary>
		private const int ReportMost = 30;

		/// <summary>
		/// How many batches of calls the timing's own cost is measured over, and how many calls each has (see Calibrate)
		/// </summary>
		private const int CalibrationBatches = 6;
		private const int CalibrationCalls = 2000;

		/// <summary>
		/// The methods that are timed, and the frame's step Unity calls each in (see FrameLog), in the same order
		/// </summary>
		internal static readonly string[] Updates = { "Update", "LateUpdate", "FixedUpdate" };
		internal static readonly string[] Steps = { "Update.ScriptRunBehaviourUpdate", "PreLateUpdate.ScriptRunBehaviourLateUpdate", "FixedUpdate.ScriptRunBehaviourFixedUpdate" };

		/// <summary>
		/// The time spent in one class's update since the last snapshot, in Stopwatch ticks - in all, in its slowest call,
		/// and how many calls, with a class that calls the update it inherits counting both
		/// </summary>
		internal class Script
		{
			public string Mod;
			public string Name;
			public double Ticks;
			public double Worst;
			public int Calls;
		}

		/// <summary>
		/// When a call started, as a Stopwatch timestamp, and what the clock of timed calls stood at then (see timed)
		/// </summary>
		internal struct Started
		{
			public long At;
			public double Timed;
		}

		/// <summary>
		/// What the timing itself costs a call, in Stopwatch ticks - in all, and how much of it falls between the two times
		/// noted, so it's in what's measured
		/// </summary>
		internal struct Cost
		{
			public double Call;
			public double Inside;
		}

		/// <summary>
		/// A class with an update that does nothing, patched like the scripts' to measure what the timing costs, and the
		/// same left unpatched to compare it with
		/// </summary>
		private class Probe
		{
			/// <summary>
			/// Does nothing, patched
			/// </summary>
			[MethodImpl(MethodImplOptions.NoInlining)]
			public void Update()
			{
			}

			/// <summary>
			/// Does nothing, unpatched
			/// </summary>
			[MethodImpl(MethodImplOptions.NoInlining)]
			public void Unpatched()
			{
			}
		}

		/// <summary>
		/// Applies and removes the patches, or null while no run is going
		/// </summary>
		private static Harmony harmony;

		/// <summary>
		/// The methods patched, to remove the patches from, how many of them are the scripts' updates, the assemblies gone
		/// through, what couldn't be patched, and the updates of other mods' classes there was no script of (see
		/// PatchClass)
		/// </summary>
		private static readonly List<MethodBase> patched = new List<MethodBase>();
		private static int updatesPatched;
		private static readonly HashSet<Assembly> seen = new HashSet<Assembly>();
		private static readonly List<string> notTimed = new List<string>();
		private static readonly List<string> unused = new List<string>();

		/// <summary>
		/// The time spent in each class's updates since it was last taken (see Take), by class, in the order of Updates
		/// </summary>
		private static readonly Dictionary<Type, Script>[] scripts = { new Dictionary<Type, Script>(), new Dictionary<Type, Script>(), new Dictionary<Type, Script>() };

		/// <summary>
		/// The parts of the scripts that are timed too - ones that can be costly for each Viking, each inside one of the
		/// scripts or the game's update lists
		/// </summary>
		private static readonly Script sheath = new Script { Name = "VikingCore.UpdateSheath" };
		private static readonly Script torch = new Script { Name = "VikingCore.UpdateTorch" };
		private static readonly Script inventory = new Script { Name = "VikingCore.SaveInventory" };
		private static readonly Script huds = new Script { Name = "EnemyHud.UpdateHuds" };
		private static readonly Script[] parts = { sheath, torch, inventory, huds };

		/// <summary>
		/// A clock of the time the timed calls took, with what timing them cost, in Stopwatch ticks. What it went up by
		/// during a call is the time of the scripts that ran inside it
		/// </summary>
		private static double timed;

		/// <summary>
		/// What the timing costs a call, measured as the run starts (see Calibrate)
		/// </summary>
		private static Cost cost;

		/// <summary>
		/// How long the patches took to apply, in Stopwatch ticks
		/// </summary>
		private static long patchingTook;

		/// <summary>
		/// Patches the scripts' updates as a run starts, leaving them untimed when it can't - before PerfLog and FrameLog
		/// start, so the time it takes isn't in theirs
		/// </summary>
		public static void Start()
		{
			Stop();
			long start = Stopwatch.GetTimestamp();
			seen.Clear();
			notTimed.Clear();
			unused.Clear();
			updatesPatched = 0;
			timed = 0.0;
			cost = new Cost();
			Clear();
			try
			{
				harmony = new Harmony(HarmonyId);
				Calibrate();
				PatchLoaded();
				PatchParts();
			}
			catch (Exception exception)
			{
				Plugin.Log.LogWarning("Couldn't time the scripts' updates for the test run: " + exception.Message);
				Stop();
				Clear();
			}
			patchingTook = Stopwatch.GetTimestamp() - start;
		}

		/// <summary>
		/// Removes the patches as a run ends, however it ends, leaving every other patch of the methods as it is - what was
		/// timed can still be taken (see Take). The time it takes is left out of PerfLog's
		/// </summary>
		public static void Stop()
		{
			if (harmony == null)
			{
				return;
			}
			long start = Stopwatch.GetTimestamp();
			Harmony applied = harmony;
			harmony = null;
			int left = 0;
			// One at a time, since a method another mod's patch is broken on throws, and the rest still have to be cleared
			foreach (MethodBase method in patched)
			{
				try
				{
					applied.Unpatch(method, HarmonyPatchType.All, HarmonyId);
				}
				catch (Exception)
				{
					left++;
				}
			}
			patched.Clear();
			if (left > 0)
			{
				Plugin.Log.LogWarning("Couldn't take the test run's timing off " + left + " of the scripts' updates");
			}
			PerfLog.LeaveOut(Stopwatch.GetTimestamp() - start);
		}

		/// <summary>
		/// Writes what's timed, once as a run starts - how many updates, what timing one costs and what's left untimed
		/// </summary>
		public static void ReportStart()
		{
			if (harmony == null)
			{
				return;
			}
			Plugin.Log.LogInfo("Perf: timing " + updatesPatched + " updates of the game's and the mods' scripts, patched in " + PerfLog.Milliseconds((double)patchingTook / Stopwatch.Frequency) + "ms, at " + Microseconds(cost.Call / Stopwatch.Frequency) + "us a call or more - " + NotTimedNote(notTimed, unused));
		}

		/// <summary>
		/// Patches the updates of the scripts in the mods and game assemblies loaded since they were last looked for, and
		/// writes which they were - for a mod loaded partway through a run
		/// </summary>
		public static void FindLoaded()
		{
			if (harmony == null)
			{
				return;
			}
			int before = updatesPatched;
			int notBefore = notTimed.Count;
			int unusedBefore = unused.Count;
			List<string> loaded = PatchLoaded();
			if (loaded.Count > 0)
			{
				Plugin.Log.LogInfo("Perf: timing " + (updatesPatched - before) + " more updates, of scripts loaded since the run started, in " + string.Join(", ", loaded) + " - " + NotTimedNote(notTimed.GetRange(notBefore, notTimed.Count - notBefore), unused.GetRange(unusedBefore, unused.Count - unusedBefore)));
			}
		}

		/// <summary>
		/// Takes the scripts' lines for a snapshot - the costliest scripts, the parts, each step's time by mod with what's
		/// left of it, and what the timing cost - starting their times again from nothing
		/// </summary>
		/// <param name="steps">The frame's steps over the same time (see FrameLog.Take)</param>
		/// <param name="seconds">How long the times were added up over, in seconds</param>
		/// <param name="frames">How many frames that was</param>
		/// <returns>The lines, without their "Perf: ", or none when nothing was timed</returns>
		public static List<string> Take(Dictionary<(string Group, string Name), PerfLog.Section> steps, double seconds, int frames)
		{
			List<string> lines = new List<string>();
			List<Script> all = new List<Script>();
			List<Script> partsRun = new List<Script>();
			int calls = 0;
			for (int i = 0; i < scripts.Length; i++)
			{
				foreach (Script script in scripts[i].Values)
				{
					all.Add(script);
					calls += script.Calls;
				}
			}
			foreach (Script part in parts)
			{
				if (part.Calls > 0)
				{
					partsRun.Add(part);
					calls += part.Calls;
				}
			}
			if (all.Count == 0)
			{
				return(lines);
			}
			lines.AddRange(Lines(ScriptGroup, all, seconds, Stopwatch.Frequency, cost, ReportMost));
			lines.AddRange(Lines(PartGroup, partsRun, seconds, Stopwatch.Frequency, cost, parts.Length));
			for (int i = 0; i < scripts.Length; i++)
			{
				steps.TryGetValue((PerfLog.FrameGroup, Steps[i]), out PerfLog.Section step);
				lines.Add(StepLine(Updates[i], scripts[i].Values, ((step != null) ? step.Ticks : 0L), frames, Stopwatch.Frequency, cost));
			}
			lines.Add(CostLine(calls, frames, Stopwatch.Frequency, cost));
			Clear();
			return(lines);
		}

		/// <summary>
		/// Forgets the times added up so far
		/// </summary>
		private static void Clear()
		{
			foreach (Dictionary<Type, Script> step in scripts)
			{
				step.Clear();
			}
			foreach (Script part in parts)
			{
				part.Ticks = 0.0;
				part.Worst = 0.0;
				part.Calls = 0;
			}
		}

		/// <summary>
		/// Notes when an update starts, before every other patch of it
		/// </summary>
		/// <param name="__state">When it started, for the patch that ends it</param>
		public static void Before(out Started __state)
		{
			__state.Timed = timed;
			__state.At = Stopwatch.GetTimestamp();
		}

		/// <summary>
		/// Adds an Update's time to its class's
		/// </summary>
		/// <param name="__instance">The script</param>
		/// <param name="__state">When it started</param>
		public static void AfterUpdate(object __instance, Started __state)
		{
			long now = Stopwatch.GetTimestamp();
			timed = Add(ScriptOf(0, __instance.GetType()), __state, now, timed, cost);
		}

		/// <summary>
		/// Adds a LateUpdate's time to its class's
		/// </summary>
		/// <param name="__instance">The script</param>
		/// <param name="__state">When it started</param>
		public static void AfterLateUpdate(object __instance, Started __state)
		{
			long now = Stopwatch.GetTimestamp();
			timed = Add(ScriptOf(1, __instance.GetType()), __state, now, timed, cost);
		}

		/// <summary>
		/// Adds a FixedUpdate's time to its class's
		/// </summary>
		/// <param name="__instance">The script</param>
		/// <param name="__state">When it started</param>
		public static void AfterFixedUpdate(object __instance, Started __state)
		{
			long now = Stopwatch.GetTimestamp();
			timed = Add(ScriptOf(2, __instance.GetType()), __state, now, timed, cost);
		}

		/// <summary>
		/// Adds the time of a VikingCore.UpdateSheath
		/// </summary>
		/// <param name="__state">When it started</param>
		public static void AfterSheath(Started __state)
		{
			timed = AddPart(sheath, __state, Stopwatch.GetTimestamp(), timed, cost);
		}

		/// <summary>
		/// Adds the time of a VikingCore.UpdateTorch
		/// </summary>
		/// <param name="__state">When it started</param>
		public static void AfterTorch(Started __state)
		{
			timed = AddPart(torch, __state, Stopwatch.GetTimestamp(), timed, cost);
		}

		/// <summary>
		/// Adds the time of a VikingCore.SaveInventory
		/// </summary>
		/// <param name="__state">When it started</param>
		public static void AfterInventory(Started __state)
		{
			timed = AddPart(inventory, __state, Stopwatch.GetTimestamp(), timed, cost);
		}

		/// <summary>
		/// Adds the time of an EnemyHud.UpdateHuds
		/// </summary>
		/// <param name="__state">When it started</param>
		public static void AfterHuds(Started __state)
		{
			timed = AddPart(huds, __state, Stopwatch.GetTimestamp(), timed, cost);
		}

		/// <summary>
		/// Adds an update's time to its class's, leaving out the scripts that ran inside it and what timing them cost
		/// </summary>
		/// <param name="script">The class's time</param>
		/// <param name="started">When the update started</param>
		/// <param name="now">When it ended, as a Stopwatch timestamp</param>
		/// <param name="clock">The clock of timed calls (see timed)</param>
		/// <param name="timing">What the timing costs a call</param>
		/// <returns>What the clock of timed calls stands at after it</returns>
		internal static double Add(Script script, Started started, long now, double clock, Cost timing)
		{
			long whole = now - started.At;
			double ticks = whole - (clock - started.Timed);
			script.Ticks += ticks;
			script.Calls++;
			if (ticks > script.Worst)
			{
				script.Worst = ticks;
			}
			return(started.Timed + whole + timing.Call - timing.Inside);
		}

		/// <summary>
		/// Adds a part's time to it, which stays in the time of the script it's in, less what timing it cost
		/// </summary>
		/// <param name="part">The part's time</param>
		/// <param name="started">When it started</param>
		/// <param name="now">When it ended, as a Stopwatch timestamp</param>
		/// <param name="clock">The clock of timed calls (see timed)</param>
		/// <param name="timing">What the timing costs a call</param>
		/// <returns>What the clock of timed calls stands at after it</returns>
		internal static double AddPart(Script part, Started started, long now, double clock, Cost timing)
		{
			double ticks = now - started.At;
			part.Ticks += ticks;
			part.Calls++;
			if (ticks > part.Worst)
			{
				part.Worst = ticks;
			}
			return(clock + timing.Call);
		}

		/// <summary>
		/// Gets the time spent in a class's update, from nothing for one that hasn't run since it was last taken
		/// </summary>
		/// <param name="update">Which update, by its place in Updates</param>
		/// <param name="type">The class</param>
		/// <returns>The time spent in it</returns>
		private static Script ScriptOf(int update, Type type)
		{
			if (!scripts[update].TryGetValue(type, out Script script))
			{
				string name = type.Assembly.GetName().Name;
				script = new Script { Mod = (name.StartsWith(GameAssemblyStart, StringComparison.Ordinal) ? GameName : name), Name = ClassName(type) + "." + Updates[update] };
				scripts[update][type] = script;
			}
			return(script);
		}

		/// <summary>
		/// Measures what timing a call costs, by calling an update that does nothing with and without the patches - over a
		/// few batches, taking the quickest, so one something else interrupted doesn't count. The cost is taken as nothing
		/// until it's measured
		/// </summary>
		private static void Calibrate()
		{
			PatchUpdate(AccessTools.Method(typeof(Probe), nameof(Probe.Update)), 0);
			Probe probe = new Probe();
			Cost measured = new Cost();
			double quickest = double.MaxValue;
			// The first batch only gets everything compiled
			for (int batch = 0; batch <= CalibrationBatches; batch++)
			{
				Script script = ScriptOf(0, typeof(Probe));
				script.Ticks = 0.0;
				long start = Stopwatch.GetTimestamp();
				for (int i = 0; i < CalibrationCalls; i++)
				{
					probe.Unpatched();
				}
				long middle = Stopwatch.GetTimestamp();
				for (int i = 0; i < CalibrationCalls; i++)
				{
					probe.Update();
				}
				long end = Stopwatch.GetTimestamp();
				double call = Math.Max(0.0, (double)((end - middle) - (middle - start)) / CalibrationCalls);
				if (batch > 0 && call < quickest)
				{
					quickest = call;
					measured = new Cost { Call = call, Inside = Math.Min(call, script.Ticks / CalibrationCalls) };
				}
			}
			cost = measured;
			scripts[0].Remove(typeof(Probe));
		}

		/// <summary>
		/// Patches the updates of the scripts in each assembly that's timed and hasn't been gone through yet
		/// </summary>
		/// <returns>The names of the mods the assemblies are listed under</returns>
		private static List<string> PatchLoaded()
		{
			HashSet<Assembly> plugins = new HashSet<Assembly>();
			foreach (BepInEx.PluginInfo info in Chainloader.PluginInfos.Values)
			{
				if (info.Instance != null)
				{
					plugins.Add(info.Instance.GetType().Assembly);
				}
			}
			HashSet<Type> used = null;
			List<string> loaded = new List<string>();
			foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
			{
				if (assembly.IsDynamic || seen.Contains(assembly))
				{
					continue;
				}
				string mod = ModOf(assembly.GetName().Name, assembly.Location, plugins.Contains(assembly), BepInEx.Paths.PluginPath);
				if (mod == null)
				{
					continue;
				}
				seen.Add(assembly);
				loaded.Add(mod);
				used = (used ?? ClassesUsed());
				bool other = (mod != GameName && assembly != typeof(ScriptLog).Assembly);
				foreach (Type type in ClassesOf(assembly, mod))
				{
					PatchClass(type, mod, (other ? used : null));
				}
			}
			return(loaded);
		}

		/// <summary>
		/// Finds the classes of the scripts there are, in the world or in a prefab, with the classes they inherit from
		/// </summary>
		/// <returns>The classes</returns>
		private static HashSet<Type> ClassesUsed()
		{
			HashSet<Type> used = new HashSet<Type>();
			foreach (MonoBehaviour script in Resources.FindObjectsOfTypeAll<MonoBehaviour>())
			{
				Type type = script.GetType();
				while (type != null && type != typeof(MonoBehaviour) && used.Add(type))
				{
					type = type.BaseType;
				}
			}
			return(used);
		}

		/// <summary>
		/// Gets an assembly's classes, noting how many can't be loaded, like those that need a mod that isn't installed
		/// </summary>
		/// <param name="assembly">The assembly</param>
		/// <param name="mod">What it's listed under</param>
		/// <returns>The classes that load</returns>
		private static List<Type> ClassesOf(Assembly assembly, string mod)
		{
			try
			{
				return(new List<Type>(assembly.GetTypes()));
			}
			catch (ReflectionTypeLoadException exception)
			{
				List<Type> classes = new List<Type>();
				foreach (Type type in exception.Types)
				{
					if (type != null)
					{
						classes.Add(type);
					}
				}
				notTimed.Add(mod + "'s " + (exception.Types.Length - classes.Count) + " classes that didn't load");
				return(classes);
			}
		}

		/// <summary>
		/// Works out what an assembly's scripts are listed under - the game for its own assemblies, and the assembly's name
		/// for a plugin's and those beside the plugins
		/// </summary>
		/// <param name="name">The assembly's name</param>
		/// <param name="location">The file it was loaded from, or nothing when it wasn't from one</param>
		/// <param name="isPlugin">Whether a plugin is in it</param>
		/// <param name="pluginFolder">The folder the plugins are in</param>
		/// <returns>The name, or null for an assembly whose scripts aren't timed, like Unity's own</returns>
		internal static string ModOf(string name, string location, bool isPlugin, string pluginFolder)
		{
			if (name.StartsWith(GameAssemblyStart, StringComparison.Ordinal))
			{
				return(GameName);
			}
			if (isPlugin || (!string.IsNullOrEmpty(location) && !string.IsNullOrEmpty(pluginFolder) && location.StartsWith(pluginFolder, StringComparison.OrdinalIgnoreCase)))
			{
				return(name);
			}
			return(null);
		}

		/// <summary>
		/// Patches the updates a class has, noting those that aren't
		/// </summary>
		/// <remarks>
		/// Patching a method compiles it, which runs the static constructors of the classes it uses. Another mod's may not
		/// be ready to run before the mod makes its first script of the class, and a class whose static constructor fails
		/// stays broken, so another mod's class is only patched once there's a script of it
		/// </remarks>
		/// <param name="type">The class</param>
		/// <param name="mod">What its assembly is listed under</param>
		/// <param name="used">The classes there are scripts of, or null to patch the class either way</param>
		private static void PatchClass(Type type, string mod, HashSet<Type> used)
		{
			string name = mod;
			try
			{
				name = mod + " " + ClassName(type);
				foreach ((MethodInfo method, int update) in UpdatesOf(type))
				{
					name = mod + " " + ClassName(type) + "." + method.Name;
					if (type.ContainsGenericParameters)
					{
						notTimed.Add(name);
						continue;
					}
					if (used != null && !used.Contains(type))
					{
						unused.Add(name);
						continue;
					}
					PatchUpdate(method, update);
					updatesPatched++;
				}
			}
			catch (Exception)
			{
				// Another mod's broken patch of the method, or a class that needs a mod that isn't installed
				notTimed.Add(name);
			}
		}

		/// <summary>
		/// Finds the updates a script's own class has that Unity calls - with no parameters and nothing returned, and not
		/// those it inherits, which are patched where they are
		/// </summary>
		/// <param name="type">The class</param>
		/// <returns>The methods, each with its place in Updates, or none when the class isn't a script</returns>
		internal static List<(MethodInfo Method, int Update)> UpdatesOf(Type type)
		{
			List<(MethodInfo Method, int Update)> updates = new List<(MethodInfo Method, int Update)>();
			if (!type.IsClass || !typeof(MonoBehaviour).IsAssignableFrom(type))
			{
				return(updates);
			}
			foreach (MethodInfo method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
			{
				int update = Array.IndexOf(Updates, method.Name);
				if (update >= 0 && !method.IsAbstract && !method.IsGenericMethodDefinition && method.ReturnType == typeof(void) && method.GetParameters().Length == 0)
				{
					updates.Add((method, update));
				}
			}
			return(updates);
		}

		/// <summary>
		/// Patches an update to be timed
		/// </summary>
		/// <param name="method">The method</param>
		/// <param name="update">Which update it is, by its place in Updates</param>
		private static void PatchUpdate(MethodBase method, int update)
		{
			Patch(method, ((update == 0) ? nameof(AfterUpdate) : ((update == 1) ? nameof(AfterLateUpdate) : nameof(AfterFixedUpdate))));
		}

		/// <summary>
		/// Patches the parts of the scripts that are timed too
		/// </summary>
		private static void PatchParts()
		{
			string mod = typeof(ScriptLog).Assembly.GetName().Name;
			sheath.Mod = mod;
			torch.Mod = mod;
			inventory.Mod = mod;
			huds.Mod = GameName;
			PatchPart(sheath, typeof(VikingCore), nameof(VikingCore.UpdateSheath), nameof(AfterSheath));
			PatchPart(torch, typeof(VikingCore), nameof(VikingCore.UpdateTorch), nameof(AfterTorch));
			PatchPart(inventory, typeof(VikingCore), "SaveInventory", nameof(AfterInventory));
			PatchPart(huds, typeof(EnemyHud), nameof(EnemyHud.UpdateHuds), nameof(AfterHuds));
		}

		/// <summary>
		/// Patches a part of a script to be timed, noting it when it can't be
		/// </summary>
		/// <param name="part">The part</param>
		/// <param name="type">The class it's in</param>
		/// <param name="method">The method's name</param>
		/// <param name="after">The name of the patch that ends it</param>
		private static void PatchPart(Script part, Type type, string method, string after)
		{
			try
			{
				Patch(AccessTools.Method(type, method), after);
			}
			catch (Exception)
			{
				notTimed.Add(part.Mod + " " + part.Name);
			}
		}

		/// <summary>
		/// Patches a method to be timed, starting before every other patch of it and ending after them
		/// </summary>
		/// <param name="method">The method</param>
		/// <param name="after">The name of the patch that ends it</param>
		private static void Patch(MethodBase method, string after)
		{
			// Listed first, so a patch that fails partway is still removed
			patched.Add(method);
			try
			{
				harmony.Patch(method, new HarmonyMethod(AccessTools.Method(typeof(ScriptLog), nameof(Before))) { priority = Priority.First }, new HarmonyMethod(AccessTools.Method(typeof(ScriptLog), after)) { priority = Priority.Last });
			}
			catch (Exception)
			{
				patched.Remove(method);
				RemoveQuietly(method);
				throw;
			}
		}

		/// <summary>
		/// Removes what a patch that failed left on a method
		/// </summary>
		/// <param name="method">The method</param>
		private static void RemoveQuietly(MethodBase method)
		{
			try
			{
				harmony.Unpatch(method, HarmonyPatchType.All, HarmonyId);
			}
			catch (Exception)
			{
				// Another mod's broken patch fails this too, after the test run's are out of the list Harmony keeps
			}
		}

		/// <summary>
		/// Writes a class's name, with the class it's inside in front of it
		/// </summary>
		/// <param name="type">The class</param>
		/// <returns>The name, like "Hud" or "Outer.Inner"</returns>
		internal static string ClassName(Type type)
		{
			return((type.DeclaringType != null) ? ClassName(type.DeclaringType) + "." + type.Name : type.Name);
		}

		/// <summary>
		/// Works out a script's time without what the timing added to it, never under nothing
		/// </summary>
		/// <param name="script">The script</param>
		/// <param name="timing">What the timing costs a call</param>
		/// <returns>The time, in Stopwatch ticks</returns>
		internal static double Without(Script script, Cost timing)
		{
			return(Math.Max(0.0, script.Ticks - script.Calls * timing.Inside));
		}

		/// <summary>
		/// Describes the costliest scripts, one a line - how many milliseconds a second each took, how many calls and how
		/// long they took on average and at most
		/// </summary>
		/// <param name="group">What the lines start with, like ScriptGroup</param>
		/// <param name="all">The scripts</param>
		/// <param name="seconds">How long they were added up over, in seconds</param>
		/// <param name="frequency">Stopwatch ticks a second</param>
		/// <param name="timing">What the timing costs a call, taken out of the times</param>
		/// <param name="most">How many to describe at most, leaving out the rest with a line counting them</param>
		/// <returns>The lines, the costliest first</returns>
		internal static List<string> Lines(string group, List<Script> all, double seconds, double frequency, Cost timing, int most)
		{
			List<Script> sorted = new List<Script>(all);
			sorted.Sort((Script a, Script b) => Without(b, timing).CompareTo(Without(a, timing)));
			List<string> lines = new List<string>();
			double perSecond = ((seconds > 0.0) ? 1.0 / seconds : 0.0);
			for (int i = 0; i < sorted.Count && i < most; i++)
			{
				Script script = sorted[i];
				double total = Without(script, timing) / frequency;
				double average = ((script.Calls > 0) ? total / script.Calls : 0.0);
				lines.Add(group + ": " + script.Mod + " " + script.Name + " - " + PerfLog.Milliseconds(total * perSecond) + "ms a second, " + script.Calls + " calls, " + Microseconds(average) + "us on average, " + PerfLog.Milliseconds(Math.Max(0.0, script.Worst - timing.Inside) / frequency) + "ms at most");
			}
			if (most > 0 && sorted.Count > most)
			{
				lines.Add(group + ": " + (sorted.Count - most) + " more, each " + PerfLog.Milliseconds(Without(sorted[most], timing) / frequency * perSecond) + "ms a second or less");
			}
			return(lines);
		}

		/// <summary>
		/// Describes how a step of the frame that runs the scripts divides between the mods and the game, the costliest
		/// first, and what's left of it - Unity's own scripts, coroutines, those not timed, what calling them all takes and
		/// what timing the parts took
		/// </summary>
		/// <param name="update">The step's update, like "LateUpdate"</param>
		/// <param name="all">The scripts timed in it</param>
		/// <param name="stepTicks">The Stopwatch ticks the step took, or 0 when it wasn't timed</param>
		/// <param name="frames">How many frames they were added up over</param>
		/// <param name="frequency">Stopwatch ticks a second</param>
		/// <param name="timing">What the timing costs a call, taken out of the times</param>
		/// <returns>The line</returns>
		internal static string StepLine(string update, IEnumerable<Script> all, long stepTicks, int frames, double frequency, Cost timing)
		{
			Dictionary<string, double> mods = new Dictionary<string, double>();
			double timedTicks = 0.0;
			int calls = 0;
			foreach (Script script in all)
			{
				double ticks = Without(script, timing);
				mods.TryGetValue(script.Mod, out double had);
				mods[script.Mod] = had + ticks;
				timedTicks += ticks;
				calls += script.Calls;
			}
			List<KeyValuePair<string, double>> sorted = new List<KeyValuePair<string, double>>(mods);
			sorted.Sort((KeyValuePair<string, double> a, KeyValuePair<string, double> b) => b.Value.CompareTo(a.Value));
			double perFrame = ((frames > 0) ? 1.0 / frames / frequency : 0.0);
			List<string> words = new List<string>();
			foreach (KeyValuePair<string, double> mod in sorted)
			{
				words.Add(mod.Key + " " + PerfLog.Milliseconds(mod.Value * perFrame));
			}
			string left = "";
			if (stepTicks > 0L)
			{
				double without = Math.Max(0.0, stepTicks - calls * timing.Call);
				left = " - " + PerfLog.Milliseconds(Math.Max(0.0, without - timedTicks) * perFrame) + " left of the step's " + PerfLog.Milliseconds(without * perFrame);
			}
			return("scripts' " + update + ", ms a frame: " + ((words.Count > 0) ? string.Join(", ", words) : "none") + left);
		}

		/// <summary>
		/// Describes what timing the scripts cost - at least that, since a call takes longer among a frame's other work
		/// than one after another as it's measured (see Calibrate)
		/// </summary>
		/// <param name="calls">How many calls were timed</param>
		/// <param name="frames">How many frames that was over</param>
		/// <param name="frequency">Stopwatch ticks a second</param>
		/// <param name="timing">What the timing costs a call</param>
		/// <returns>The line</returns>
		internal static string CostLine(int calls, int frames, double frequency, Cost timing)
		{
			double callsPerFrame = ((frames > 0) ? (double)calls / frames : 0.0);
			return("timing the scripts took at least " + PerfLog.Milliseconds(callsPerFrame * timing.Call / frequency) + "ms a frame, for " + callsPerFrame.ToString("F0", CultureInfo.InvariantCulture) + " calls a frame at " + Microseconds(timing.Call / frequency) + "us - taken out of the scripts' lines, but still in the steps' and the sections'");
		}

		/// <summary>
		/// Describes what isn't timed
		/// </summary>
		/// <param name="failed">What couldn't be patched</param>
		/// <param name="withoutScripts">The updates of other mods' classes there's no script of yet</param>
		/// <returns>The words</returns>
		internal static string NotTimedNote(List<string> failed, List<string> withoutScripts)
		{
			string note = "not timed: Unity's own scripts";
			if (withoutScripts.Count > 0)
			{
				note += "; " + withoutScripts.Count + " of other mods' with no script loaded yet, even once there is one (" + string.Join(", ", withoutScripts) + ")";
			}
			if (failed.Count > 0)
			{
				note += "; " + failed.Count + " that couldn't be patched (" + string.Join(", ", failed) + ")";
			}
			return(note);
		}

		/// <summary>
		/// Writes a time in seconds as microseconds, to a hundredth of one
		/// </summary>
		/// <param name="seconds">The time, in seconds</param>
		/// <returns>The microseconds</returns>
		internal static string Microseconds(double seconds)
		{
			return((seconds * 1000000.0).ToString("F2", CultureInfo.InvariantCulture));
		}
	}
}
