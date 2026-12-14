using System.Collections.Generic;
using UnityEngine;

namespace Kriona.Ground
{
	/// <summary>
	/// Keeps creatures out of fires' flames - their paths bend around a lit fire, PathMargin clear of its flames, and
	/// they find where flames are, to run out of them (see FlameEscape)
	/// </summary>
	/// <remarks>
	/// The navmesh every creature shares only keeps a creature about half a meter clear of a bonfire's flames, which
	/// one cutting a corner around it clips, so the path of a creature that keeps out of them is bent around the fire
	/// as it's found, leaving the navmesh and other creatures' paths as they are. Each mod notes the fires on its own
	/// (see FireRegisterPatch) and says whose paths bend
	/// </remarks>
	internal static partial class FireSafety
	{
		/// <summary>
		/// How far clear of a fire's flames a creature's body keeps as it walks past, in meters
		/// </summary>
		private const float PathMargin = 1f;

		/// <summary>
		/// The most a bend around a fire turns between its corners, in degrees - the corners stand just far enough out
		/// that the path between them keeps clear too
		/// </summary>
		private const float BendStep = 30f;

		/// <summary>
		/// How far past the distance a path keeps from a fire a corner pushed out to it stands, in meters, so the legs to
		/// and from it count as keeping that distance despite float rounding (see PushOut)
		/// </summary>
		private const float PushSlack = 0.01f;

		/// <summary>
		/// How far above or below a spot a fire's middle can stand for the fire to be on the spot's story, in meters - so
		/// a hearth upstairs, or the fire pit on a tower's top over the ladders up to it, counts for nothing on the floor
		/// below it. A spot above a fire whose flames rise higher, like a bonfire's, is on its story up to their top (see
		/// SameStory)
		/// </summary>
		private const float ByFireHeight = 2f;

		/// <summary>
		/// The turns from straight out of a fire's flames a creature blocked running out of them tries, in degrees,
		/// nearest straight out first, to either side
		/// </summary>
		private static readonly float[] EscapeTurns = { 45f, -45f, 90f, -90f, 135f, -135f };

		/// <summary>
		/// A fire loaded on this client, how far its flames reach from its middle across the ground and how high they
		/// rise above it, in meters
		/// </summary>
		private struct NotedFire
		{
			public Fireplace Fire;
			public float Reach;
			public float Top;
		}

		/// <summary>
		/// The fires loaded on this client
		/// </summary>
		private static readonly List<NotedFire> fires = new List<NotedFire>();

		/// <summary>
		/// Notes a fire as it wakes, so paths bend around it while it burns
		/// </summary>
		/// <param name="fire">The fire</param>
		public static void Register(Fireplace fire)
		{
			float reach = AreaReach(fire, EffectArea.Type.Burning);
			if (reach > 0f)
			{
				fires.Add(new NotedFire { Fire = fire, Reach = reach, Top = AreaTop(fire, EffectArea.Type.Burning) });
			}
		}

		/// <summary>
		/// Notes every fire loaded again, for when the mod is turned on, as those that woke while it was off weren't
		/// </summary>
		public static void RegisterLoaded()
		{
			fires.Clear();
			foreach (Fireplace fire in Object.FindObjectsByType<Fireplace>(FindObjectsSortMode.None))
			{
				Register(fire);
			}
		}

		/// <summary>
		/// Measures how far a fire's effect areas of some types reach from it
		/// </summary>
		/// <param name="fire">The fire</param>
		/// <param name="types">The types</param>
		/// <returns>The farthest reach, in meters, or 0 when it has none</returns>
		public static float AreaReach(Fireplace fire, EffectArea.Type types)
		{
			float reach = 0f;
			foreach (EffectArea area in fire.GetComponentsInChildren<EffectArea>(true))
			{
				if ((area.m_type & types) == 0)
				{
					continue;
				}
				Vector3 offset = area.transform.position - fire.transform.position;
				offset.y = 0f;
				Vector3 scale = area.transform.lossyScale;
				float size = 0f;
				// Measured from the collider's own size rather than its bounds, which are empty while the area is switched
				// off, as a fire's flames are while it's unlit
				SphereCollider sphere = area.GetComponent<SphereCollider>();
				CapsuleCollider capsule = area.GetComponent<CapsuleCollider>();
				BoxCollider box = area.GetComponent<BoxCollider>();
				if (sphere != null)
				{
					size = sphere.radius * Mathf.Max(scale.x, scale.z);
				}
				else if (capsule != null)
				{
					// A capsule standing up reaches its radius around, and one lying down half its height along it
					float across = capsule.radius * Mathf.Max(scale.x, scale.z);
					size = ((capsule.direction == 1) ? across : Mathf.Max(across, capsule.height / 2f * Mathf.Max(scale.x, scale.z)));
				}
				else if (box != null)
				{
					size = Mathf.Max(box.size.x * scale.x, box.size.z * scale.z) / 2f;
				}
				else
				{
					Collider collider = area.GetComponent<Collider>();
					if (collider != null)
					{
						size = Mathf.Max(collider.bounds.extents.x, collider.bounds.extents.z);
					}
				}
				reach = Mathf.Max(reach, offset.magnitude + size);
			}
			return(reach);
		}

		/// <summary>
		/// Measures how high a fire's effect areas of some types rise above its middle - a bonfire's flames, a capsule
		/// standing up, rise about 5 meters above it
		/// </summary>
		/// <param name="fire">The fire</param>
		/// <param name="types">The types</param>
		/// <returns>The highest top above the fire's middle, in meters, or 0 when it has none that high</returns>
		public static float AreaTop(Fireplace fire, EffectArea.Type types)
		{
			float top = 0f;
			foreach (EffectArea area in fire.GetComponentsInChildren<EffectArea>(true))
			{
				if ((area.m_type & types) == 0)
				{
					continue;
				}
				float rise = area.transform.position.y - fire.transform.position.y;
				Vector3 scale = area.transform.lossyScale;
				// Measured from the collider's own size rather than its bounds, which are empty while the area is switched
				// off, as a fire's flames are while it's unlit
				SphereCollider sphere = area.GetComponent<SphereCollider>();
				CapsuleCollider capsule = area.GetComponent<CapsuleCollider>();
				BoxCollider box = area.GetComponent<BoxCollider>();
				if (sphere != null)
				{
					rise += (sphere.center.y + sphere.radius) * scale.y;
				}
				else if (capsule != null)
				{
					// A capsule standing up rises half its height above its center, and one lying down its radius
					rise += (capsule.center.y + ((capsule.direction == 1) ? Mathf.Max(capsule.height / 2f, capsule.radius) : capsule.radius)) * scale.y;
				}
				else if (box != null)
				{
					rise += (box.center.y + box.size.y / 2f) * scale.y;
				}
				else
				{
					Collider collider = area.GetComponent<Collider>();
					if (collider == null)
					{
						continue;
					}
					rise = collider.bounds.max.y - fire.transform.position.y;
				}
				top = Mathf.Max(top, rise);
			}
			return(top);
		}

		/// <summary>
		/// Works out how far a creature's body reaches out from its middle, which the margins it keeps from flames are
		/// measured past - its collider's radius at its size across the ground, since the game's GetRadius scales a
		/// creature that isn't a player's by the length of its scale, the square root of 3 times wider for a viking at its
		/// full size
		/// </summary>
		/// <param name="creature">The creature</param>
		/// <returns>The radius, in meters</returns>
		public static float Body(Character creature)
		{
			if (creature.m_collider == null)
			{
				return(creature.GetRadius());
			}
			Vector3 scale = creature.m_collider.transform.lossyScale;
			return(creature.m_collider.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z)));
		}

		/// <summary>
		/// Checks whether a spot is on a fire's story - the fire's middle within ByFireHeight above or below it, or below
		/// it by less than the fire's flames rise
		/// </summary>
		/// <param name="rise">How far the spot stands above the fire's middle, in meters, below zero under it</param>
		/// <param name="top">How high the fire's flames rise above its middle, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool SameStory(float rise, float top)
		{
			return(rise > -ByFireHeight && rise < Mathf.Max(ByFireHeight, top));
		}

		/// <summary>
		/// Gets how high a leg of a path is where it passes nearest a fire's middle, seen from above - its height between
		/// its ends at that point
		/// </summary>
		/// <param name="start">Where the leg starts</param>
		/// <param name="end">Where it ends</param>
		/// <param name="middle">The fire's middle</param>
		/// <returns>The height, in meters</returns>
		internal static float PassingHeight(Vector3 start, Vector3 end, Vector3 middle)
		{
			Vector2 a = new Vector2(start.x - middle.x, start.z - middle.z);
			Vector2 leg = new Vector2(end.x - start.x, end.z - start.z);
			float along = ((leg.sqrMagnitude > 0f) ? Mathf.Clamp01(-Vector2.Dot(a, leg) / leg.sqrMagnitude) : 0f);
			return(Mathf.Lerp(start.y, end.y, along));
		}

		/// <summary>
		/// Bends a creature's path around every lit fire on its story whose flames it would pass within PathMargin of,
		/// going round the fire on the shorter side (see BendAround) - stepping straight out from the fire first when the
		/// creature starts that near the flames, and leaving the path's end where it is when that's that near them, since
		/// the creature is headed for a spot by the fire that's clear of them, or when it starts in the flames, which it
		/// runs out of (see FlameEscape). Corners before a given one are left as they are, the path bending from the last
		/// of them on
		/// </summary>
		/// <param name="creature">The creature</param>
		/// <param name="path">Its path's corners, from where it stands, bent in place</param>
		/// <param name="first">The first corner that can move, with those before it kept</param>
		public static void BendPath(Character creature, List<Vector3> path, int first = 0)
		{
			if (path.Count <= first)
			{
				return;
			}
			float body = Body(creature);
			Vector3 from = ((first == 0) ? creature.transform.position : path[first - 1]);
			fires.RemoveAll((NotedFire entry) => entry.Fire == null);
			foreach (NotedFire entry in fires)
			{
				Fireplace fire = entry.Fire;
				if (fire.m_nview == null || !fire.m_nview.IsValid() || !fire.IsBurning())
				{
					continue;
				}
				BendAround(from, path, fire.transform.position, entry.Reach + body + PathMargin, entry.Reach, entry.Top, first);
			}
		}

		/// <summary>
		/// Bends a path around one fire, keeping a distance from its middle - pushing every corner but the last that
		/// stands nearer than that on the fire's story out to it first (see PushOut), since the navmesh's corners around a
		/// fire hug its flames, then bending each leg that passes the fire on its story around it (see Bend and
		/// PassingHeight). The last corner is where the creature is headed, a spot by the fire that's clear of the
		/// flames, so it stays where it is. A leg or corner a story above or below the fire is left alone, since the
		/// floor between keeps the flames off it
		/// </summary>
		/// <param name="from">Where the creature stands, or the last corner kept</param>
		/// <param name="path">Its path's corners, bent in place</param>
		/// <param name="middle">The fire's middle</param>
		/// <param name="clear">How far from the fire's middle the path keeps, in meters</param>
		/// <param name="flames">How far the fire's flames reach from its middle, in meters</param>
		/// <param name="top">How high the fire's flames rise above its middle, in meters</param>
		/// <param name="first">The first corner that can move, with those before it kept</param>
		internal static void BendAround(Vector3 from, List<Vector3> path, Vector3 middle, float clear, float flames, float top, int first = 0)
		{
			for (int i = first; i + 1 < path.Count; i++)
			{
				if (SameStory(path[i].y - middle.y, top))
				{
					path[i] = PushOut(path[i], middle, clear, flames);
				}
			}
			for (int i = first; i < path.Count; i++)
			{
				List<Vector3> bend = (SameStory(PassingHeight(from, path[i], middle) - middle.y, top) ? Bend(from, path[i], middle, clear, flames) : null);
				from = path[i];
				if (bend != null)
				{
					path.InsertRange(i, bend);
					i += bend.Count;
				}
			}
		}

		/// <summary>
		/// Moves a path's corner that stands nearer a fire's middle than a distance, outside its flames, straight out
		/// from the middle to PushSlack past that distance, at the same height
		/// </summary>
		/// <param name="corner">The corner</param>
		/// <param name="middle">The fire's middle</param>
		/// <param name="clear">How far from the fire's middle the path keeps, in meters</param>
		/// <param name="flames">How far the fire's flames reach from its middle, in meters</param>
		/// <returns>The corner moved out, or as it is when it stands that far out already or in the flames</returns>
		internal static Vector3 PushOut(Vector3 corner, Vector3 middle, float clear, float flames)
		{
			Vector2 offset = new Vector2(corner.x - middle.x, corner.z - middle.z);
			float distance = offset.magnitude;
			if (distance >= clear || distance < flames || distance < 0.0001f)
			{
				return(corner);
			}
			Vector2 pushed = offset / distance * (clear + PushSlack);
			return(new Vector3(middle.x + pushed.x, corner.y, middle.z + pushed.y));
		}

		/// <summary>
		/// Works out the corners that take a leg of a path around a fire, keeping a distance from its middle - a leg that
		/// starts nearer the fire than its corners stand, outside the flames, steps straight out to them first, and one
		/// that ends nearer than them, though no nearer than the distance, goes round to the end's side and steps
		/// straight in
		/// </summary>
		/// <param name="start">Where the leg starts</param>
		/// <param name="end">Where it ends</param>
		/// <param name="middle">The fire's middle</param>
		/// <param name="clear">How far from the fire's middle the leg keeps, in meters</param>
		/// <param name="flames">How far the fire's flames reach from its middle, in meters</param>
		/// <returns>The corners to put between the leg's ends, or null when it keeps clear already, heads away from the
		/// fire from nearer than the distance, starts in the flames or ends nearer than the distance</returns>
		internal static List<Vector3> Bend(Vector3 start, Vector3 end, Vector3 middle, float clear, float flames)
		{
			Vector2 a = new Vector2(start.x - middle.x, start.z - middle.z);
			Vector2 b = new Vector2(end.x - middle.x, end.z - middle.z);
			if (a.magnitude < flames || a.sqrMagnitude < 0.0001f || b.magnitude < clear)
			{
				return(null);
			}
			Vector2 leg = b - a;
			bool near = (a.magnitude < clear);
			if (near)
			{
				// Heading away from the fire, it only gets clearer of the flames as it goes
				if (Vector2.Dot(a, leg) >= 0f)
				{
					return(null);
				}
				a = a.normalized * clear;
				leg = b - a;
			}
			List<Vector3> corners = new List<Vector3>();
			float along = ((leg.sqrMagnitude > 0f) ? Mathf.Clamp01(-Vector2.Dot(a, leg) / leg.sqrMagnitude) : 0f);
			// Nearest the fire where it starts, it keeps the distance all along
			if (along <= 0f || (a + leg * along).magnitude >= clear)
			{
				if (!near)
				{
					return(null);
				}
				corners.Add(new Vector3(middle.x + a.x, start.y, middle.z + a.y));
				return(corners);
			}
			float from = Mathf.Atan2(a.y, a.x) * Mathf.Rad2Deg;
			float turn = Mathf.DeltaAngle(from, Mathf.Atan2(b.y, b.x) * Mathf.Rad2Deg);
			int steps = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(turn) / BendStep));
			// Standing out by this much, the straight path between corners keeps the distance all along
			float radius = clear / Mathf.Cos(Mathf.Abs(turn) / steps / 2f * Mathf.Deg2Rad);
			// Starting inside that, the way to the first corner would cut in toward the fire, so it steps straight out
			if (a.magnitude < radius)
			{
				corners.Add(new Vector3(middle.x + Mathf.Cos(from * Mathf.Deg2Rad) * radius, start.y, middle.z + Mathf.Sin(from * Mathf.Deg2Rad) * radius));
			}
			for (int i = 1; i < steps; i++)
			{
				float angle = (from + turn * i / steps) * Mathf.Deg2Rad;
				Vector3 corner = new Vector3(middle.x + Mathf.Cos(angle) * radius, Mathf.Lerp(start.y, end.y, (float)i / steps), middle.z + Mathf.Sin(angle) * radius);
				corners.Add(corner);
			}
			// Ending inside that, the way from the last corner would cut in toward the fire, so it goes round to the end's
			// side first and steps straight in
			if (b.magnitude < radius)
			{
				float angle = (from + turn) * Mathf.Deg2Rad;
				corners.Add(new Vector3(middle.x + Mathf.Cos(angle) * radius, end.y, middle.z + Mathf.Sin(angle) * radius));
			}
			return(corners);
		}

		/// <summary>
		/// Finds the fire loaded on this client whose middle is nearest a point, seen from above, lit or not
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="fire">The fire, or null when there's none</param>
		/// <param name="reach">How far its flames reach from its middle, in meters</param>
		/// <returns>False when no fire is loaded</returns>
		public static bool NearestFire(Vector3 point, out Fireplace fire, out float reach)
		{
			fire = null;
			reach = 0f;
			float best = float.MaxValue;
			foreach (NotedFire entry in fires)
			{
				if (entry.Fire == null)
				{
					continue;
				}
				float distance = Utils.DistanceXZ(entry.Fire.transform.position, point);
				if (distance < best)
				{
					best = distance;
					fire = entry.Fire;
					reach = entry.Reach;
				}
			}
			return(fire != null);
		}

		/// <summary>
		/// Finds flames reaching within some distance of a point
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="radius">How far from it to look, in meters</param>
		/// <param name="middle">The middle of the fire the flames are part of, or of the flames when they're no fire's</param>
		/// <param name="reach">How far the fire's flames reach from its middle, in meters</param>
		/// <returns>False when there are none</returns>
		public static bool FlamesNear(Vector3 point, float radius, out Vector3 middle, out float reach)
		{
			middle = point;
			reach = 0f;
			EffectArea area = EffectArea.IsPointInsideArea(point, EffectArea.Type.Burning, radius);
			if (area == null)
			{
				return(false);
			}
			Fireplace fire = area.GetComponentInParent<Fireplace>();
			if (fire != null)
			{
				middle = fire.transform.position;
				reach = AreaReach(fire, EffectArea.Type.Burning);
				return(true);
			}
			middle = area.transform.position;
			Collider collider = area.GetComponent<Collider>();
			reach = ((collider != null) ? Mathf.Max(collider.bounds.extents.x, collider.bounds.extents.z) : 0f);
			return(true);
		}

		/// <summary>
		/// The layers of what's solid that walls a fire or a creature in, looked up on first use
		/// </summary>
		private static int wallMask;

		/// <summary>
		/// Checks whether something solid stands between two spots, along the way between them a height above each -
		/// leaving out what stands in a fire's flames, like a cauldron on a hearth
		/// </summary>
		/// <param name="from">The first spot</param>
		/// <param name="to">The other spot</param>
		/// <param name="height">How high above each spot the way is looked along, in meters</param>
		/// <param name="middle">The fire's middle</param>
		/// <param name="flames">How far the fire's flames reach from its middle, in meters</param>
		/// <returns>True when something does</returns>
		public static bool Walled(Vector3 from, Vector3 to, float height, Vector3 middle, float flames)
		{
			if (wallMask == 0)
			{
				wallMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece");
			}
			Vector3 start = from + Vector3.up * height;
			Vector3 way = to - from;
			if (way.sqrMagnitude < 0.0001f)
			{
				return(false);
			}
			foreach (RaycastHit hit in Physics.RaycastAll(start, way, way.magnitude, wallMask, QueryTriggerInteraction.Ignore))
			{
				if (Utils.DistanceXZ(hit.point, middle) > flames)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Works out the ways a creature blocked running straight out of a fire's flames tries instead - turned 45, 90
		/// and then 135 degrees from straight out, to either side, on the ground (see FlameEscape)
		/// </summary>
		/// <param name="away">Straight out from the fire's middle</param>
		/// <returns>The ways, flat and a meter long, nearest straight out first - none when away points straight up or
		/// down</returns>
		internal static Vector3[] EscapeHeadings(Vector3 away)
		{
			Vector2 flat = new Vector2(away.x, away.z);
			if (flat.sqrMagnitude < 0.0001f)
			{
				return(new Vector3[0]);
			}
			flat.Normalize();
			Vector3[] headings = new Vector3[EscapeTurns.Length];
			for (int i = 0; i < EscapeTurns.Length; i++)
			{
				float cos = Mathf.Cos(EscapeTurns[i] * Mathf.Deg2Rad);
				float sin = Mathf.Sin(EscapeTurns[i] * Mathf.Deg2Rad);
				headings[i] = new Vector3(flat.x * cos - flat.y * sin, 0f, flat.x * sin + flat.y * cos);
			}
			return(headings);
		}
	}
}
