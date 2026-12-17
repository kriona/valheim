using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A Sailing ship keeping clear of what's in its way on the water - sea ice, rocks, other ships and the shore - which
	/// its way, planned from the world's shape alone, knows nothing of
	/// </summary>
	internal partial class SailingShip
	{
		/// <summary>
		/// How often the ship looks ahead for what's in its way, in seconds
		/// </summary>
		private const float AvoidEvery = 0.25f;

		/// <summary>
		/// How far ahead the ship looks, in meters - as far as it sails in LookSeconds, but no less than LookLeast and no
		/// more than LookMost, and never past where it makes for
		/// </summary>
		private const float LookSeconds = 5f;
		private const float LookLeast = 15f;
		private const float LookMost = 45f;

		/// <summary>
		/// How wide the ship looks, about half its beam, so a way clear of the look is clear of its hull, and how high
		/// above the sea, in meters
		/// </summary>
		private const float LookRadius = 3f;
		private const float LookHeight = 1.5f;

		/// <summary>
		/// How near something straight ahead has to be for the ship to take in sail to Slow, and how far at most it can
		/// sail the clearest way it finds for it to back off, in meters
		/// </summary>
		private const float CloseReach = 15f;
		private const float BoxedReach = 8f;

		/// <summary>
		/// How much of something the ship's look already touches as it looks has to lie ahead for it to count as in the
		/// way - the dot of the way to it and the way looked
		/// </summary>
		private const float AheadDot = 0.3f;

		/// <summary>
		/// What the ship's look met, reused each look
		/// </summary>
		private static readonly RaycastHit[] lookHits = new RaycastHit[32];

		/// <summary>
		/// When the ship next looks ahead, in Time.time seconds, the turn it last picked, in degrees, the side it last
		/// turned to, whether something is close ahead and whether it's boxed in
		/// </summary>
		private float nextAvoid;
		private float avoidTurn;
		private int avoidSide = 1;
		private bool avoidClose;
		private bool avoidBoxed;

		/// <summary>
		/// Bends a point the ship makes for around what's in its way, looking ahead every AvoidEvery seconds - straight
		/// on when the way is clear, otherwise turned off it as little as gets it clear (see SailingRules.PickTurn)
		/// </summary>
		/// <param name="target">The point it makes for</param>
		/// <param name="close">Set to whether something is close ahead, within CloseReach</param>
		/// <param name="boxed">Set to whether it can't sail BoxedReach any way it looks, so it backs off</param>
		/// <returns>The point it steers for</returns>
		public Vector3 Avoid(Vector3 target, out bool close, out bool boxed)
		{
			close = false;
			boxed = false;
			Vector3 flat = target - transform.position;
			flat.y = 0f;
			float distance = flat.magnitude;
			if (distance < 1f || ZoneSystem.instance == null)
			{
				return(target);
			}
			Vector3 way = flat / distance;
			if (Time.time >= nextAvoid)
			{
				nextAvoid = Time.time + AvoidEvery;
				Look(way, distance);
			}
			close = avoidClose;
			boxed = avoidBoxed;
			if (avoidTurn == 0f)
			{
				return(target);
			}
			return(transform.position + Quaternion.AngleAxis(avoidTurn, Vector3.up) * way * distance);
		}

		/// <summary>
		/// Looks ahead along the way the ship wants to go and around it, picking the turn it steers by, and notes in the
		/// log when it starts turning around something and when it's boxed in
		/// </summary>
		/// <param name="way">The way it wants to go, flat and of length 1</param>
		/// <param name="distance">How far the point it makes for is, in meters</param>
		private void Look(Vector3 way, float distance)
		{
			float reach = Mathf.Min(distance, Mathf.Clamp(boat.FlatSpeed() * LookSeconds, LookLeast, LookMost));
			Collider ahead = null;
			float straight = FreeAhead(way, reach, ref ahead);
			Collider ignored = null;
			float turn = SailingRules.PickTurn(straight, (float angle) => FreeAhead(Quaternion.AngleAxis(angle, Vector3.up) * way, reach, ref ignored), reach, avoidSide, out float clear);
			if (turn != 0f && avoidTurn == 0f && ahead != null)
			{
				Plugin.Log.LogInfo("Sailing: " + boat.Key + " at " + Coords.Of(transform.position) + " steers " + Mathf.Abs(turn).ToString("F0") + " degrees " + ((turn > 0f) ? "right" : "left") + " around " + Utils.GetPrefabName(ahead.transform.root.gameObject) + " " + straight.ToString("F0") + "m ahead");
			}
			bool boxed = (clear < BoxedReach && clear < reach);
			if (boxed && !avoidBoxed)
			{
				Plugin.Log.LogInfo("Sailing: " + boat.Key + " at " + Coords.Of(transform.position) + " is boxed in" + ((ahead != null) ? " by " + Utils.GetPrefabName(ahead.transform.root.gameObject) : "") + ", and backs off");
				TestLog.Count("Events", "Sailing ships boxed in");
			}
			avoidTurn = turn;
			avoidSide = ((turn > 0f) ? 1 : ((turn < 0f) ? -1 : avoidSide));
			avoidClose = (straight < CloseReach && straight < reach);
			avoidBoxed = boxed;
		}

		/// <summary>
		/// Measures how far the ship can sail a way before its hull meets something - a sphere LookRadius wide swept along
		/// it LookHeight above the sea, leaving out the ship itself, creatures, players, items and fish. Something the
		/// sphere already touches as it starts counts only when it lies ahead (see AheadDot), and the ground it touches
		/// there not at all, as its bounds don't say where it lies
		/// </summary>
		/// <param name="way">The way, flat and of length 1</param>
		/// <param name="reach">How far it looks, in meters</param>
		/// <param name="met">Set to what it meets first, when it meets something</param>
		/// <returns>How far it can sail, or reach when nothing's in the way, in meters</returns>
		private float FreeAhead(Vector3 way, float reach, ref Collider met)
		{
			Vector3 from = new Vector3(transform.position.x, ZoneSystem.instance.m_waterLevel + LookHeight, transform.position.z);
			int count = Physics.SphereCastNonAlloc(from, LookRadius, way, lookHits, reach, ~0, QueryTriggerInteraction.Ignore);
			float free = reach;
			for (int i = 0; i < count; i++)
			{
				RaycastHit hit = lookHits[i];
				Collider collider = hit.collider;
				if (collider == null || Ignored(collider))
				{
					continue;
				}
				if (hit.distance <= 0f)
				{
					Vector3 to = collider.bounds.center - from;
					to.y = 0f;
					if (collider.GetComponentInParent<Heightmap>() != null || to.sqrMagnitude < 0.01f || Vector3.Dot(to.normalized, way) < AheadDot)
					{
						continue;
					}
				}
				if (hit.distance < free)
				{
					free = Mathf.Max(0f, hit.distance);
					met = collider;
				}
			}
			return(free);
		}

		/// <summary>
		/// Checks whether the ship's look passes through something - the ship itself, or a creature, player, item or fish,
		/// which move out of its way or don't stop it
		/// </summary>
		/// <param name="collider">What it met</param>
		/// <returns>True when it passes through</returns>
		private bool Ignored(Collider collider)
		{
			if (collider.transform.IsChildOf(transform))
			{
				return(true);
			}
			return(collider.GetComponentInParent<Character>() != null || collider.GetComponentInParent<ItemDrop>() != null || collider.GetComponentInParent<Fish>() != null || collider.GetComponentInParent<Ragdoll>() != null);
		}
	}
}
