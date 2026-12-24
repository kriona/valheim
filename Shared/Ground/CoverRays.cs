using System.Collections.Generic;
using HarmonyLib;
using Unity.Collections;
using UnityEngine;

namespace Kriona.Ground
{
	/// <summary>
	/// The rays the game casts from a point to work out how covered it is (see Cover.GetCoverForPoint), like those that
	/// decide whether a beehive's bees are happy (see Beehive.HaveFreeSpace), and what they hit
	/// </summary>
	internal static class CoverRays
	{
		/// <summary>
		/// How far the game looks around a point for what covers it along a ray of length 1, and how far out along it the
		/// ray starts, in meters (see Cover.GetCoverForPoint). Both grow with the ray's length, since the game's rays
		/// aren't normalized - one along an axis reaches Reach from the point, one slanting along two axes 1.4 times
		/// that, and one along all three FarReach
		/// </summary>
		internal const float Reach = 30f;
		internal const float StartOut = 0.5f;
		internal const float FarReach = Reach * 1.7320508f;

		/// <summary>
		/// One of the game's cover rays cast from a point - where it starts, the way it goes, not normalized since its
		/// length sets how far the ray reaches (see Reach), and whether it's blocked, with where and by what (see Cast)
		/// </summary>
		internal struct Ray
		{
			public Vector3 Start;
			public Vector3 Direction;
			public bool Blocked;
			public Vector3 HitPoint;
			public Collider HitCollider;
		}

		/// <summary>
		/// Casts the game's cover rays from a point the way Cover.GetCoverForPoint casts them - a batch of raycast
		/// commands with its own query parameters, a ray blocked when its hit lies past where it starts - so the share
		/// blocked is the share it finds. Its rays aren't normalized (its Normalize turns copies), so they're cast as
		/// they are
		/// </summary>
		/// <param name="point">The point, like a hive's cover point</param>
		/// <returns>The rays, none when the game hasn't set them up</returns>
		internal static List<Ray> Cast(Vector3 point)
		{
			List<Ray> cast = new List<Ray>();
			Traverse cover = Traverse.Create(typeof(Cover));
			Vector3[] rays = cover.Field<Vector3[]>("m_coverRays").Value;
			if (rays == null)
			{
				return(cast);
			}
			QueryParameters query = cover.Field<QueryParameters>("m_queryParameters").Value;
			NativeArray<RaycastCommand> commands = new NativeArray<RaycastCommand>(rays.Length, Allocator.TempJob);
			NativeArray<RaycastHit> results = new NativeArray<RaycastHit>(rays.Length, Allocator.TempJob);
			try
			{
				for (int i = 0; i < rays.Length; i++)
				{
					commands[i] = new RaycastCommand(point + rays[i] * StartOut, rays[i], query, Reach - StartOut);
				}
				RaycastCommand.ScheduleBatch(commands, results, 1).Complete();
				for (int i = 0; i < results.Length; i++)
				{
					bool blocked = (results[i].distance > 0f);
					cast.Add(new Ray { Start = point + rays[i] * StartOut, Direction = rays[i], Blocked = blocked, HitPoint = (blocked ? results[i].point : Vector3.zero), HitCollider = (blocked ? results[i].collider : null) });
				}
			}
			finally
			{
				commands.Dispose();
				results.Dispose();
			}
			return(cast);
		}

		/// <summary>
		/// Finds where a cover ray that isn't blocked ends, as far out as the game looks along it - farther the more axes
		/// it slants along (see Reach)
		/// </summary>
		/// <param name="ray">The ray</param>
		/// <returns>Where it ends</returns>
		internal static Vector3 ClearEnd(Ray ray)
		{
			return(ray.Start + ray.Direction * (Reach - StartOut));
		}

		/// <summary>
		/// Counts what cover rays hit
		/// </summary>
		/// <param name="rays">The rays (see Cast)</param>
		/// <returns>How many rays hit each thing, by name (see HitName)</returns>
		internal static Dictionary<string, int> CountHits(List<Ray> rays)
		{
			Dictionary<string, int> hits = new Dictionary<string, int>();
			foreach (Ray ray in rays)
			{
				if (ray.Blocked)
				{
					string name = HitName(ray.HitCollider);
					hits.TryGetValue(name, out int count);
					hits[name] = count + 1;
				}
			}
			return(hits);
		}

		/// <summary>
		/// Names what a cover ray hit - the prefab of the object it's part of, the ground, or the collider's own name
		/// </summary>
		/// <param name="collider">What it hit, or null when its collider is gone</param>
		/// <returns>The name</returns>
		internal static string HitName(Collider collider)
		{
			if (collider == null)
			{
				return("a collider that's gone");
			}
			ZNetView view = collider.GetComponentInParent<ZNetView>();
			if (view != null)
			{
				return(Utils.GetPrefabName(view.gameObject));
			}
			if (collider.GetComponentInParent<Heightmap>() != null)
			{
				return("the ground");
			}
			return(collider.name);
		}

		/// <summary>
		/// Lists what the cover rays hit with how many each, the most first, then by name
		/// </summary>
		/// <param name="hits">How many rays hit each thing, by name</param>
		/// <param name="listed">How many to name, the rest counted together</param>
		/// <returns>The list, like "wood_roof 9, the ground 4, 2 more", or "nothing"</returns>
		internal static string ListHits(Dictionary<string, int> hits, int listed)
		{
			List<KeyValuePair<string, int>> sorted = new List<KeyValuePair<string, int>>(hits);
			sorted.Sort((KeyValuePair<string, int> a, KeyValuePair<string, int> b) => ((a.Value != b.Value) ? b.Value.CompareTo(a.Value) : string.CompareOrdinal(a.Key, b.Key)));
			if (sorted.Count == 0)
			{
				return("nothing");
			}
			List<string> parts = new List<string>();
			int rest = 0;
			for (int i = 0; i < sorted.Count; i++)
			{
				if (i < listed)
				{
					parts.Add(sorted[i].Key + " " + sorted[i].Value);
				}
				else
				{
					rest += sorted[i].Value;
				}
			}
			if (rest > 0)
			{
				parts.Add(rest + " more");
			}
			return(string.Join(", ", parts));
		}
	}
}
