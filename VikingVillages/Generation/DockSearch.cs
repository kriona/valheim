using System;
using System.Collections.Generic;
using System.Diagnostics;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The look for where a village's or city's boat goes and the dock out to it - the boat's spot nearest the village
	/// that a dock reaches (see VillageShoreBoat.FindSpotSteps) - which can take over a second in all where no dock
	/// reaches spot after spot, so a village's is taken a few milliseconds a frame
	/// </summary>
	internal class DockSearch
	{
		/// <summary>
		/// How long a frame's share of the search takes, and how long the whole search takes to be written to the log, in
		/// milliseconds
		/// </summary>
		private const double FrameShare = 8.0;
		private const double TimingLogMin = 10.0;

		/// <summary>
		/// What each part of the search is called in the log, by VillageBoatSite.Stage
		/// </summary>
		private static readonly string[] stageNames = { "reading the ground", "fitting docks", "following the water to the sea" };

		/// <summary>
		/// Where the village's farm or city's anchor stands, the ground as the search reads it, the boat's spot and the dock
		/// as far as they're found, and the search's steps, or null when the village gets no dock
		/// </summary>
		private readonly Vector3 farm;
		private readonly GroundHeights heights = new GroundHeights();
		private readonly VillageBoatSite.Site site = new VillageBoatSite.Site();
		private readonly VillageDocks.Fitting fitting = new VillageDocks.Fitting();
		private readonly IEnumerator<bool> steps;

		/// <summary>
		/// How long each part took, the whole took and the longest frame's share took, in milliseconds, and over how many
		/// frames
		/// </summary>
		private readonly double[] stageTimes = new double[stageNames.Length];
		private double total;
		private double worst;
		private int frames;

		/// <summary>
		/// The dock, once the search is done - null when the village has no boat, or no dock reaches its boat
		/// </summary>
		public VillageDocks.Plan Plan { get; private set; }

		/// <summary>
		/// Starts a search, with nothing looked at until its first step
		/// </summary>
		/// <param name="farm">Where the village's farm or city's anchor stands</param>
		/// <param name="middle">The village's middle</param>
		/// <param name="radius">How far from its middle it reaches, in meters</param>
		/// <param name="outside">How far past the village's edge a point is, 0 inside it</param>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		public DockSearch(Vector3 farm, Vector3 middle, float radius, Func<Vector3, float> outside, int biome)
		{
			this.farm = farm;
			if (!VillageDocks.MaterialsOf(biome, out VillageDocks.Materials _) || ZoneSystem.instance == null || WorldGenerator.instance == null)
			{
				return;
			}
			float water = ZoneSystem.instance.m_waterLevel;
			Func<string, Vector3, IEnumerator<bool>> accept = (string prefab, Vector3 spot) => VillageDocks.FindStepsFor(prefab, spot, water, heights.Height, outside, fitting);
			steps = VillageShoreBoat.FindSpotSteps(middle, radius, outside, biome, heights.Height, accept, site);
		}

		/// <summary>
		/// Takes a frame's share of the search
		/// </summary>
		/// <returns>True once it's done</returns>
		public bool Step()
		{
			return(Step(FrameShare));
		}

		/// <summary>
		/// Takes all that's left of the search at once
		/// </summary>
		public void Finish()
		{
			Step(double.MaxValue);
		}

		/// <summary>
		/// Goes on with the search for a time, timing its parts, and writes how long it took to the log once it's done
		/// </summary>
		/// <param name="share">How long to go on for, in milliseconds</param>
		/// <returns>True once it's done</returns>
		private bool Step(double share)
		{
			if (steps == null)
			{
				return(true);
			}
			heights.StartFrame();
			Stopwatch watch = Stopwatch.StartNew();
			double spent = 0.0;
			bool found = false;
			bool more = true;
			while (more && !found && spent < share)
			{
				VillageBoatSite.Stage stage = site.Stage;
				more = steps.MoveNext();
				found = (more && steps.Current);
				double now = watch.Elapsed.TotalMilliseconds;
				stageTimes[(int)stage] += now - spent;
				spent = now;
			}
			frames++;
			total += spent;
			worst = Math.Max(worst, spent);
			if (more && !found)
			{
				return(false);
			}
			if (found)
			{
				Plan = fitting.Plan;
				Plan.Boat = site.Boat;
			}
			LogTiming();
			return(true);
		}

		/// <summary>
		/// Writes how long the search took and what it went through to the log, when it took TimingLogMin or longer
		/// </summary>
		private void LogTiming()
		{
			if (total < TimingLogMin)
			{
				return;
			}
			List<string> parts = new List<string>();
			for (int i = 0; i < stageNames.Length; i++)
			{
				parts.Add(stageNames[i] + " " + StepTimer.Format(stageTimes[i]));
			}
			Plugin.Log.LogInfo("Timing: finding the dock of the village at " + Coords.Of(farm) + " took " + StepTimer.Format(total) + " over " + frames + " frames, the slowest " + StepTimer.Format(worst) + " - " + string.Join(", ", parts) + " - spots tried for a dock: " + site.Tried + ", waters followed: " + site.Floods + ", heights read: " + heights.Reads + ", of them where no ground is loaded: " + heights.UnloadedReads + " - " + ((Plan != null) ? "found a " + Plan.Length.ToString("F0") + "m dock" : "found no dock"));
		}
	}
}
