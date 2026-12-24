using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Describes the ladders the vikings climb for Kriona Dev Tools' navmesh command (see Link.DescribeLadders)
	/// </summary>
	internal static class LadderReport
	{
		/// <summary>
		/// How far from a ladder link's end the navmesh is looked for, in meters
		/// </summary>
		private const float NavmeshReach = 1.5f;

		/// <summary>
		/// Describes the ladder runs within a radius of a spot, for the console (see LadderLinks.Notes) - each run's ends
		/// and how many ladders make it up, and either where its link's ends were set down, how far its foot is sunk under
		/// the floor it comes up out of, and how near the humanoids' navmesh is to each end, which the link has to meet to
		/// join it, or why it was left unlinked
		/// </summary>
		/// <param name="at">The spot</param>
		/// <param name="radius">How far out from it to look, in meters</param>
		/// <returns>The description</returns>
		public static string Describe(Vector3 at, float radius)
		{
			Pathfinding.AgentSettings settings = Pathfinding.instance.GetSettings(Pathfinding.AgentType.Humanoid);
			List<string> runs = new List<string>();
			foreach (LadderLinks.RunNote note in LadderLinks.Notes())
			{
				if (Utils.DistanceXZ(note.Run.Foot, at) > radius && Utils.DistanceXZ(note.Run.Head, at) > radius)
				{
					continue;
				}
				string run = "the run of " + note.Ladders + " from " + Coords.Of(note.Run.Foot, "F1") + " up to " + Coords.Of(note.Run.Head, "F1");
				if (note.Why != null)
				{
					runs.Add(run + " is unlinked, with " + note.Why + " - looked for at " + Coords.Of(note.Below, "F1") + " and " + Coords.Of(note.Above, "F1"));
					continue;
				}
				string sunk = ((note.Sunk > 0f) ? ", its foot sunk " + note.Sunk.ToString("F1") + "m under the floor at " + note.Below.y.ToString("F1") + ", so it starts where its steps come up out of it" : "");
				runs.Add(run + " is linked from " + Coords.Of(note.Below, "F1") + " to " + Coords.Of(note.Above, "F1") + sunk + ", " + note.Made + " of " + NavmeshRoofs.VikingAgents.Length + " links taken - its foot " + MeetsNavmesh(note.Below, settings) + ", its head " + MeetsNavmesh(note.Above, settings));
			}
			if (runs.Count == 0)
			{
				return("Ladders: no runs within " + radius.ToString("F0") + " meters, of the " + LadderLinks.LoadedCount() + " ladders loaded");
			}
			return("Ladders, of the " + LadderLinks.LoadedCount() + " loaded: " + string.Join(" | ", runs));
		}

		/// <summary>
		/// Says how near the navmesh is to a ladder link's end
		/// </summary>
		/// <param name="end">The end</param>
		/// <param name="settings">The agent whose navmesh it's looked for on</param>
		/// <returns>The description</returns>
		private static string MeetsNavmesh(Vector3 end, Pathfinding.AgentSettings settings)
		{
			NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = settings.m_build.agentTypeID, areaMask = NavMesh.AllAreas };
			if (!NavMesh.SamplePosition(end, out NavMeshHit hit, NavmeshReach, filter))
			{
				return("has no navmesh within " + NavmeshReach.ToString("F1") + "m");
			}
			return("has the navmesh " + Utils.DistanceXZ(hit.position, end).ToString("F1") + "m across and " + (hit.position.y - end.y).ToString("+0.0;-0.0") + "m up from it, at " + Coords.Of(hit.position, "F1"));
		}
	}
}
