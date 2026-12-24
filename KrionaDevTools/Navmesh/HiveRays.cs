using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;
using UnityEngine.Rendering;

namespace KrionaDevTools
{
	/// <summary>
	/// While zz_navmesh shows the navmesh, a player interacting with a beehive has the game's cover rays from it
	/// drawn - the rays that decide whether its bees are happy (see Beehive.HaveFreeSpace), red up to what blocks one,
	/// with a cross where it hits, and green out as far as the game looks for one that's clear - and is told in the top
	/// left how many are blocked against the most its bees allow, and what blocks them, written to the log too. One
	/// hive's rays are drawn at a time, and taken away with the navmesh's (see NavmeshView.Stop)
	/// </summary>
	internal static class HiveRays
	{
		/// <summary>
		/// How many of the things blocking the rays are named, the most first
		/// </summary>
		private const int Listed = 4;

		/// <summary>
		/// How far out each arm of the cross where a blocked ray hits reaches, in meters
		/// </summary>
		private const float CrossArm = 0.15f;

		/// <summary>
		/// The colors of a blocked ray and a clear one
		/// </summary>
		private static readonly Color Blocked = new Color(1f, 0.25f, 0.2f);
		private static readonly Color Clear = new Color(0.2f, 1f, 0.4f);

		/// <summary>
		/// The drawing while it's shown, with its mesh and material
		/// </summary>
		private static GameObject view;
		private static Mesh mesh;
		private static Material material;

		/// <summary>
		/// Draws a beehive's cover rays and says how many are blocked, when the navmesh is shown (see NavmeshView.Shown)
		/// - in place of the last hive's
		/// </summary>
		/// <param name="hive">The beehive</param>
		public static void Show(Beehive hive)
		{
			Player player = Player.m_localPlayer;
			if (hive == null || hive.m_coverPoint == null || player == null || !NavmeshView.Shown())
			{
				return;
			}
			List<CoverRays.Ray> rays = CoverRays.Cast(hive.m_coverPoint.position);
			if (rays.Count == 0)
			{
				return;
			}
			List<Vector3> vertices = new List<Vector3>();
			List<Color> colors = new List<Color>();
			int blocked = 0;
			foreach (CoverRays.Ray ray in rays)
			{
				if (!ray.Blocked)
				{
					AddLine(vertices, colors, ray.Start, CoverRays.ClearEnd(ray), Clear);
					continue;
				}
				blocked++;
				AddLine(vertices, colors, ray.Start, ray.HitPoint, Blocked);
				AddLine(vertices, colors, ray.HitPoint - Vector3.right * CrossArm, ray.HitPoint + Vector3.right * CrossArm, Blocked);
				AddLine(vertices, colors, ray.HitPoint - Vector3.up * CrossArm, ray.HitPoint + Vector3.up * CrossArm, Blocked);
				AddLine(vertices, colors, ray.HitPoint - Vector3.forward * CrossArm, ray.HitPoint + Vector3.forward * CrossArm, Blocked);
			}
			Draw(vertices, colors);
			string text = Describe(blocked, rays.Count, hive.m_maxCover) + " - by " + CoverRays.ListHits(CoverRays.CountHits(rays), Listed);
			player.Message(MessageHud.MessageType.TopLeft, text);
			Plugin.Log.LogInfo("Beehive at " + Coords.Of(hive.transform.position, "F1") + ": " + text);
		}

		/// <summary>
		/// Describes how many of a hive's cover rays are blocked against the most its bees allow, and whether that leaves
		/// them happy - the game's bees are while the share blocked is under the hive's most cover, or always when it
		/// has none (see Beehive.HaveFreeSpace)
		/// </summary>
		/// <param name="blocked">How many rays are blocked</param>
		/// <param name="rays">How many rays there are</param>
		/// <param name="maxCover">The hive's most cover, as a share</param>
		/// <returns>The words, like "11 of 17 cover rays blocked (65%) - its bees allow 10 (under 60%), so they're too
		/// covered"</returns>
		internal static string Describe(int blocked, int rays, float maxCover)
		{
			int most = MostBlocked(maxCover, rays);
			string happy = ((blocked <= most) ? "so they're happy" : "so they're too covered");
			return(blocked + " of " + rays + " cover rays blocked (" + ((float)blocked / rays).ToString("P0") + ") - its bees allow " + most + " (under " + maxCover.ToString("P0") + "), " + happy);
		}

		/// <summary>
		/// Works out the most of a hive's cover rays that can be blocked with its bees still happy - the most whose
		/// share stays under its most cover, or every ray when it has none (see Beehive.HaveFreeSpace)
		/// </summary>
		/// <param name="maxCover">The hive's most cover, as a share</param>
		/// <param name="rays">How many rays there are</param>
		/// <returns>The most</returns>
		internal static int MostBlocked(float maxCover, int rays)
		{
			if (maxCover <= 0f)
			{
				return(rays);
			}
			int most = 0;
			while (most < rays && (float)(most + 1) / rays < maxCover)
			{
				most++;
			}
			return(most);
		}

		/// <summary>
		/// Takes the drawing away with its mesh and material - with the navmesh's, also when the world it was in has
		/// unloaded the drawing already
		/// </summary>
		public static void Remove()
		{
			if (view != null)
			{
				Object.Destroy(view);
			}
			if (mesh != null)
			{
				Object.Destroy(mesh);
			}
			if (material != null)
			{
				Object.Destroy(material);
			}
			view = null;
			mesh = null;
			material = null;
		}

		/// <summary>
		/// Draws lines in one mesh, in place of what was drawn before
		/// </summary>
		/// <param name="vertices">The lines' ends, two to a line</param>
		/// <param name="colors">Each end's color</param>
		private static void Draw(List<Vector3> vertices, List<Color> colors)
		{
			int[] indices = new int[vertices.Count];
			for (int i = 0; i < indices.Length; i++)
			{
				indices[i] = i;
			}
			if (view == null)
			{
				Remove();
				mesh = new Mesh();
				material = NavmeshView.LineMaterial();
				view = new GameObject("zz_navmesh hive rays");
				view.AddComponent<MeshFilter>().sharedMesh = mesh;
				MeshRenderer renderer = view.AddComponent<MeshRenderer>();
				renderer.sharedMaterial = material;
				renderer.shadowCastingMode = ShadowCastingMode.Off;
				renderer.receiveShadows = false;
			}
			mesh.Clear();
			mesh.SetVertices(vertices);
			mesh.SetColors(colors);
			mesh.SetIndices(indices, MeshTopology.Lines, 0);
			mesh.RecalculateBounds();
		}

		/// <summary>
		/// Adds a line from one point to another in a color to the lines being drawn
		/// </summary>
		/// <param name="vertices">The lines' ends, two to a line, added to</param>
		/// <param name="colors">Each end's color, added to</param>
		/// <param name="from">Where the line starts</param>
		/// <param name="to">Where it ends</param>
		/// <param name="color">Its color</param>
		private static void AddLine(List<Vector3> vertices, List<Color> colors, Vector3 from, Vector3 to, Color color)
		{
			vertices.Add(from);
			vertices.Add(to);
			colors.Add(color);
			colors.Add(color);
		}
	}
}
