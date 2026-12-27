using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Keeps a Dvergr piece's full detail out to DetailDistance - the game's wood pieces switch to a low detail mesh
	/// within a few dozen meters, which shows the Dvergr planks as a nearly solid color, and its Dvergr props within as
	/// little as 5
	/// </summary>
	internal static class FarDetail
	{
		/// <summary>
		/// How far off a piece keeps its full detail, in meters at the game's level of detail setting as it loads, and the
		/// field of view the distance is worked out with when there's no game camera
		/// </summary>
		internal const float DetailDistance = 100f;
		private const float DefaultFov = 65f;

		/// <summary>
		/// Stretches each of a piece's LOD groups so its first level shows out to DetailDistance, then any lower level the
		/// game shows past that, until the game hides it. A level left out of a group has its renderers hidden, since the
		/// group no longer hides them
		/// </summary>
		/// <param name="gameObject">The piece</param>
		/// <param name="before">Gets each group with its levels before, and each renderer hidden, or null to keep none</param>
		/// <param name="shownFar">Whether a group the game hides sooner than DetailDistance shows out to it too</param>
		public static void Keep(GameObject gameObject, List<DvergrSkin.Swapped> before, bool shownFar = false)
		{
			float fov = ((GameCamera.instance != null) ? GameCamera.instance.m_fov : DefaultFov);
			foreach (LODGroup group in gameObject.GetComponentsInChildren<LODGroup>(true))
			{
				LOD[] lods = group.GetLODs();
				if (lods.Length < 2)
				{
					continue;
				}
				Vector3 scale = group.transform.lossyScale;
				float size = group.size * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
				float[] heights = new float[lods.Length];
				for (int i = 0; i < lods.Length; i++)
				{
					heights[i] = lods[i].screenRelativeTransitionHeight;
				}
				float[] stretched = Stretch(heights, Height(size, DetailDistance, fov, QualitySettings.lodBias), shownFar);
				if (stretched == null)
				{
					continue;
				}
				List<LOD> kept = new List<LOD>();
				HashSet<Renderer> shown = new HashSet<Renderer>();
				for (int i = 0; i < lods.Length; i++)
				{
					if (stretched[i] < 0f)
					{
						continue;
					}
					LOD lod = lods[i];
					lod.screenRelativeTransitionHeight = stretched[i];
					kept.Add(lod);
					shown.UnionWith(lod.renderers);
				}
				before?.Add(new DvergrSkin.Swapped { Group = group, Lods = lods });
				group.SetLODs(kept.ToArray());
				HideLeftOut(lods, shown, before);
			}
		}

		/// <summary>
		/// Hides the renderers of a group's levels left out of it, those that showed and aren't in a level kept
		/// </summary>
		/// <param name="lods">The group's levels before</param>
		/// <param name="shown">The renderers of the levels kept</param>
		/// <param name="before">Gets each renderer hidden, or null to keep none</param>
		private static void HideLeftOut(LOD[] lods, HashSet<Renderer> shown, List<DvergrSkin.Swapped> before)
		{
			foreach (LOD lod in lods)
			{
				foreach (Renderer renderer in lod.renderers)
				{
					MeshRenderer mesh = renderer as MeshRenderer;
					if (mesh == null || !mesh.enabled || shown.Contains(mesh))
					{
						continue;
					}
					mesh.enabled = false;
					before?.Add(new DvergrSkin.Swapped { Renderer = mesh, Hidden = true });
				}
			}
		}

		/// <summary>
		/// Works out the share of the screen's height an LOD group takes up at a distance, as Unity measures it to pick
		/// its level, with the level of detail setting's bias worked in, so a level switching at it switches at that
		/// distance
		/// </summary>
		/// <param name="size">The group's size in the world, in meters</param>
		/// <param name="distance">The distance, in meters</param>
		/// <param name="fov">The camera's vertical field of view, in degrees</param>
		/// <param name="lodBias">The level of detail setting's bias (QualitySettings.lodBias)</param>
		/// <returns>The share of the screen's height</returns>
		internal static float Height(float size, float distance, float fov, float lodBias)
		{
			return(size * 0.5f * lodBias / (distance * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad)));
		}

		/// <summary>
		/// Works out the heights a group's levels switch at once its first level is kept down to a height - the first
		/// level switching there, or at the last level's height when the game hides the group sooner and it isn't shown
		/// far, and each later level kept only while it still shows below the level before
		/// </summary>
		/// <param name="heights">The share of the screen's height each level switches at, from the first, each lower
		/// than the last</param>
		/// <param name="detail">The height the first level is kept down to</param>
		/// <param name="shownFar">Whether a group the game hides above that height shows down to it too</param>
		/// <returns>The height each level switches at, -1 for a level left out, or null when the first level already
		/// shows down to that height</returns>
		internal static float[] Stretch(float[] heights, float detail, bool shownFar)
		{
			if (heights.Length < 2 || heights[0] <= detail)
			{
				return(null);
			}
			float[] stretched = new float[heights.Length];
			float last = (shownFar ? detail : Mathf.Max(detail, heights[heights.Length - 1]));
			stretched[0] = last;
			for (int i = 1; i < heights.Length; i++)
			{
				if (heights[i] < last)
				{
					stretched[i] = heights[i];
					last = heights[i];
				}
				else
				{
					stretched[i] = -1f;
				}
			}
			return(stretched);
		}
	}
}
