using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Fits the path blockers of the fires in a village to their flames as each navmesh tile is built (see
	/// NavmeshRoofs.UpdateNavMeshDataAsync), so creatures walk up to a fire whose flames they can't walk into
	/// </summary>
	/// <remarks>
	/// A lit fire turns on a sphere on the game's pathblocker layer that the navmesh is kept a creature's width clear of
	/// - 2 meters around a floor brazier, though its flames reach only 0.6 meters from the middle of its bowl, so a
	/// brazier on a landing cuts off the stairs beside it. In a village each blocker bigger than the fire's flames is
	/// swapped for one around each of its flames, BlockerMargin past them, which still keeps every creature's body out of
	/// them, and the fire area keeps the vikings' paths half a meter past them as before (see NavmeshRoofs.MarkFires).
	/// A fire whose flames are encased, out of reach of anyone standing by it, keeps the floor around it open the same
	/// way. Only a fire whose flames are all spheres is fitted, and one outside a village keeps the game's blockers
	/// </remarks>
	internal static class FireBlockers
	{
		/// <summary>
		/// How far past a fire's flames its fitted blocker reaches, in meters - on top of the creature's width the navmesh
		/// is kept clear of it by, so a creature at the navmesh's edge stands this far clear of the flames
		/// </summary>
		internal const float BlockerMargin = 0.25f;

		/// <summary>
		/// The name of the game's layer for colliders that only keep the navmesh away
		/// </summary>
		private const string BlockerLayerName = "pathblocker";

		/// <summary>
		/// The game's pathblocker layer, or -1 before it's looked up or when there's none
		/// </summary>
		private static int blockerLayer = -2;

		/// <summary>
		/// The fires whose fitted blockers have been written to the log, so each is written once
		/// </summary>
		private static readonly HashSet<ZDOID> logged = new HashSet<ZDOID>();

		/// <summary>
		/// A sphere of a fire's flames, in the world
		/// </summary>
		private struct Flame
		{
			public Vector3 Center;
			public float Radius;
		}

		/// <summary>
		/// Works out the radius of a fire's blocker fitted to one of its flames - BlockerMargin past the flame - when that's
		/// smaller than the game's blocker
		/// </summary>
		/// <param name="blocker">The game's blocker's radius, in meters</param>
		/// <param name="flame">The flame's radius, in meters</param>
		/// <param name="radius">Set to the fitted blocker's radius, in meters, or the game's when it isn't fitted</param>
		/// <returns>True when the fitted blocker is smaller, so it takes the game's place</returns>
		internal static bool Fit(float blocker, float flame, out float radius)
		{
			radius = blocker;
			if (flame <= 0f || flame + BlockerMargin >= blocker)
			{
				return(false);
			}
			radius = flame + BlockerMargin;
			return(true);
		}

		/// <summary>
		/// Swaps each path blocker of a village's fire in a tile's sources for blockers fitted to the fire's flames (see
		/// Fit), the sources left as they were where a blocker isn't bigger than every flame's fitted one
		/// </summary>
		/// <param name="sources">The tile's sources</param>
		public static void FitAll(List<NavMeshBuildSource> sources)
		{
			if (blockerLayer == -2)
			{
				blockerLayer = LayerMask.NameToLayer(BlockerLayerName);
			}
			if (blockerLayer < 0)
			{
				return;
			}
			Dictionary<Fireplace, List<Flame>> flamesOf = new Dictionary<Fireplace, List<Flame>>();
			HashSet<Fireplace> fitted = new HashSet<Fireplace>();
			List<NavMeshBuildSource> added = new List<NavMeshBuildSource>();
			for (int i = sources.Count - 1; i >= 0; i--)
			{
				NavMeshBuildSource source = sources[i];
				SphereCollider sphere = source.component as SphereCollider;
				if (source.shape != NavMeshBuildSourceShape.Sphere || sphere == null || sphere.gameObject.layer != blockerLayer)
				{
					continue;
				}
				Fireplace fire = sphere.GetComponentInParent<Fireplace>();
				if (fire == null)
				{
					continue;
				}
				if (!flamesOf.TryGetValue(fire, out List<Flame> flames))
				{
					flames = (InVillage(fire) ? Flames(fire) : null);
					flamesOf[fire] = flames;
				}
				if (flames == null || !Bigger(sphere, flames, out float blocker))
				{
					continue;
				}
				sources.RemoveAt(i);
				// A fire with more than one oversized blocker gets its fitted ones once
				if (!fitted.Add(fire))
				{
					continue;
				}
				foreach (Flame flame in flames)
				{
					Fit(blocker, flame.Radius, out float radius);
					NavMeshBuildSource fit = source;
					Matrix4x4 transform = source.transform;
					transform.SetColumn(3, new Vector4(flame.Center.x, flame.Center.y, flame.Center.z, 1f));
					fit.transform = transform;
					fit.size = source.size * (radius / blocker);
					added.Add(fit);
				}
				LogFitted(fire, blocker, flames);
			}
			sources.AddRange(added);
		}

		/// <summary>
		/// Checks whether a fire stands in a village, where its blockers are fitted to its flames
		/// </summary>
		/// <param name="fire">The fire</param>
		/// <returns>True when it does</returns>
		private static bool InVillage(Fireplace fire)
		{
			return(Village.Find(fire.transform.position) != null);
		}

		/// <summary>
		/// Finds the spheres of a fire's flames that burn and are switched on, as its lit blocker is
		/// </summary>
		/// <param name="fire">The fire</param>
		/// <returns>The spheres, or null when it has none or a flame that isn't a sphere, so its blockers are kept</returns>
		private static List<Flame> Flames(Fireplace fire)
		{
			List<Flame> flames = new List<Flame>();
			foreach (EffectArea area in fire.GetComponentsInChildren<EffectArea>())
			{
				if ((area.m_type & EffectArea.Type.Burning) == 0)
				{
					continue;
				}
				SphereCollider sphere = area.GetComponent<SphereCollider>();
				if (sphere == null)
				{
					return(null);
				}
				flames.Add(new Flame { Center = sphere.transform.TransformPoint(sphere.center), Radius = Radius(sphere) });
			}
			return((flames.Count > 0) ? flames : null);
		}

		/// <summary>
		/// Checks whether a blocker is bigger than the fitted blocker of each of the fire's flames (see Fit)
		/// </summary>
		/// <param name="sphere">The blocker</param>
		/// <param name="flames">The fire's flames</param>
		/// <param name="blocker">Set to the blocker's radius, in meters</param>
		/// <returns>True when it is</returns>
		private static bool Bigger(SphereCollider sphere, List<Flame> flames, out float blocker)
		{
			blocker = Radius(sphere);
			foreach (Flame flame in flames)
			{
				if (!Fit(blocker, flame.Radius, out float _))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Measures a sphere collider's radius in the world
		/// </summary>
		/// <param name="sphere">The collider</param>
		/// <returns>The radius, in meters</returns>
		private static float Radius(SphereCollider sphere)
		{
			Vector3 scale = sphere.transform.lossyScale;
			return(sphere.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
		}

		/// <summary>
		/// Writes to the log, in test or debug mode, a fire whose blocker is fitted to its flames, the first time for each
		/// fire, and counts it by the fire's prefab
		/// </summary>
		/// <param name="fire">The fire</param>
		/// <param name="blocker">The game's blocker's radius, in meters</param>
		/// <param name="flames">The fire's flames</param>
		private static void LogFitted(Fireplace fire, float blocker, List<Flame> flames)
		{
			ZNetView view = fire.GetComponent<ZNetView>();
			if (view == null || !view.IsValid() || !logged.Add(view.GetZDO().m_uid))
			{
				return;
			}
			string name = Utils.GetPrefabName(fire.gameObject);
			TestLog.Count("Fire path blockers fitted to their flames", name);
			if (!TestLog.On && !Player.m_debugMode)
			{
				return;
			}
			List<string> fits = flames.ConvertAll((Flame flame) =>
			{
				Fit(blocker, flame.Radius, out float radius);
				return(radius.ToString("F2") + "m around its flames at " + Coords.Of(flame.Center, "F1"));
			});
			Plugin.Log.LogInfo("Fire blocker: the " + name + " at " + Coords.Of(fire.transform.position, "F1") + " keeps creatures out of " + string.Join(" and ", fits) + ", in place of the game's " + blocker.ToString("F2") + "m, so the floor around it stays open");
		}

		/// <summary>
		/// Forgets which fires were written to the log when leaving a world
		/// </summary>
		public static void Forget()
		{
			logged.Clear();
		}
	}
}
