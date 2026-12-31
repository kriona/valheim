using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Clears the world's rocks and cliffs out of a harbor's way - those standing up through its decks, by its stairs, on
	/// the way inland from them, and in the water its boats lie in and leave by. A rock that's part of a location's own
	/// scenery can't be taken away alone, so the harbor keeps off it
	/// </summary>
	internal static class HarborRocks
	{
		/// <summary>
		/// How far past the harbor's pieces a rock is cleared, and how high over the decks one is looked for, higher than
		/// any cliff stands, in meters
		/// </summary>
		private const float Margin = 1f;
		private const float Over = 100f;

		/// <summary>
		/// How far over and under a spot what stands there is looked for, in meters
		/// </summary>
		private const float RayReach = 1000f;

		private static readonly RaycastHit[] hits = new RaycastHit[64];

		/// <summary>
		/// Checks whether a prefab is a rock or a cliff, by its name - not the giants' remains, which Vikings mine
		/// </summary>
		/// <param name="prefab">The prefab's name</param>
		/// <returns>True when it is</returns>
		internal static bool IsRock(string prefab)
		{
			string name = prefab.ToLowerInvariant();
			return(name.Contains("rock") || name.Contains("cliff"));
		}

		/// <summary>
		/// Finds the height of the ground, or of what stands on it that a harbor can't clear away
		/// </summary>
		/// <param name="point">The spot</param>
		/// <param name="ground">The ground's height there</param>
		/// <returns>The height</returns>
		internal static float KeptHeight(Vector3 point, float ground)
		{
			int count = Physics.RaycastNonAlloc(new Vector3(point.x, ground + RayReach, point.z), Vector3.down, hits, RayReach * 2f, ZoneSystem.instance.m_staticSolidRayMask);
			float highest = ground;
			for (int i = 0; i < count; i++)
			{
				if (hits[i].point.y > highest && hits[i].collider.attachedRigidbody == null && RockOf(hits[i].collider) == null)
				{
					highest = hits[i].point.y;
				}
			}
			return(highest);
		}

		/// <summary>
		/// Takes away the rocks in a harbor's way
		/// </summary>
		/// <param name="layout">The harbor's layout, its stairs carried on down</param>
		/// <param name="lanes">Its boats' ways out, or null when it has no boats</param>
		/// <param name="origin">Where the layout stands</param>
		/// <param name="turn">How it's turned</param>
		/// <param name="water">The sea's level</param>
		/// <returns>How many were taken away</returns>
		internal static int Clear(HarborTryLayout layout, HarborLanes lanes, Vector3 origin, Quaternion turn, float water)
		{
			HashSet<ZNetView> rocks = new HashSet<ZNetView>();
			List<HarborTryLayout.Box> boxes = new List<HarborTryLayout.Box>(layout.InWater);
			boxes.AddRange(layout.OnLand);
			HarborTryLayout.Box? landing = layout.Landing();
			if (landing != null)
			{
				boxes.Add(landing.Value);
			}
			foreach (HarborTryLayout.Box box in boxes)
			{
				Find(origin + turn * ((box.Min + box.Max) / 2f), (box.Max - box.Min) / 2f, turn, water, origin.y + Over, rocks);
			}
			float deepest = layout.Deepest();
			foreach (HarborTryLayout.Hull hull in layout.Moored)
			{
				Find(origin + turn * ((hull.Min + hull.Max) / 2f), (hull.Max - hull.Min) / 2f, turn, water - hull.Draft, origin.y + Over, rocks);
			}
			if (lanes != null)
			{
				foreach (HarborLanes.Stretch stretch in lanes.Stretches())
				{
					Vector2 along = stretch.To - stretch.From;
					Vector2 middle = (stretch.From + stretch.To) / 2f;
					Quaternion way = turn * HarborTryLayout.Turn(Vector3.forward, new Vector3(along.x, 0f, along.y));
					Find(origin + turn * new Vector3(middle.x, 0f, middle.y), new Vector3(stretch.Room, 0f, along.magnitude / 2f), way, water - deepest, origin.y + Over, rocks);
				}
			}
			foreach (ZNetView rock in rocks)
			{
				CityClearing.Remove(rock.GetZDO());
			}
			return(rocks.Count);
		}

		/// <summary>
		/// Finds the rocks reaching into a box
		/// </summary>
		/// <param name="middle">The box's middle, seen from above</param>
		/// <param name="half">How far it reaches from there, across by x and along by z</param>
		/// <param name="turn">How it's turned</param>
		/// <param name="bottom">The height it starts at</param>
		/// <param name="top">The height it ends at</param>
		/// <param name="rocks">The rocks, added to</param>
		private static void Find(Vector3 middle, Vector3 half, Quaternion turn, float bottom, float top, HashSet<ZNetView> rocks)
		{
			middle.y = (bottom + top) / 2f;
			foreach (Collider collider in Physics.OverlapBox(middle, new Vector3(half.x + Margin, (top - bottom) / 2f, half.z + Margin), turn, ZoneSystem.instance.m_staticSolidRayMask))
			{
				ZNetView rock = RockOf(collider);
				if (rock != null)
				{
					rocks.Add(rock);
				}
			}
		}

		/// <summary>
		/// Finds the rock a collider belongs to
		/// </summary>
		/// <param name="collider">The collider</param>
		/// <returns>The rock, or null when it's something else, or part of a location that isn't an object by itself</returns>
		private static ZNetView RockOf(Collider collider)
		{
			ZNetView view = collider.GetComponentInParent<ZNetView>();
			if (view == null || !view.IsValid() || !IsRock(Utils.GetPrefabName(view.gameObject)) || view.GetComponent<Piece>() != null)
			{
				return(null);
			}
			bool broken = view.GetComponent<Destructible>() != null || view.GetComponent<MineRock>() != null || view.GetComponent<MineRock5>() != null || view.GetComponent<StaticPhysics>() != null;
			return(broken ? view : null);
		}
	}
}
