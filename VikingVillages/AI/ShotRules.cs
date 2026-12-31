using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules an archer weighs a shot by before it looses it - how an arrow flies, step by step, the way the game
	/// moves one (see Projectile.FixedUpdate), the arrows it tries in the spread of its bow, how likely the shot is to
	/// hit, and the spots it tries for a clear shot when it isn't
	/// </summary>
	internal static class ShotRules
	{
		/// <summary>
		/// How long each step of a tried arrow's flight is, in seconds, and the most steps it's followed for
		/// </summary>
		public const float StepTime = 0.05f;
		public const int MaxSteps = 60;

		/// <summary>
		/// How far an arrow is tried off where the archer aims, as a share of the bow's spread either way - the game
		/// strays each arrow anywhere within the spread, so this is about where most of them land
		/// </summary>
		public const float SpreadShare = 0.6f;

		/// <summary>
		/// The least share of the tried arrows that has to hit the target for the archer to shoot
		/// </summary>
		public const float MinChance = 0.6f;

		/// <summary>
		/// How far an arrow is followed past the target before it counts as a miss, in meters
		/// </summary>
		public const float PastTarget = 1f;

		/// <summary>
		/// How far apart the rings of spots an archer tries for a clear shot are, in meters, how many rings, and how many
		/// spots on each
		/// </summary>
		public const float SpotRingStep = 3f;
		public const int SpotRings = 3;
		public const int SpotsPerRing = 8;

		/// <summary>
		/// The nearest an archer stands to its target for a clear shot, past the target's size, in meters - farther than
		/// a viking draws its melee weapon from
		/// </summary>
		public const float SpotMinRange = 4f;

		/// <summary>
		/// How far above an archer an enemy it can't walk to has to stand to count as up high, like a Fuling in its
		/// camp's tower, in meters, and how many spots the archer tries on each ring around it (see SpotsAround)
		/// </summary>
		public const float UpHighLeast = 2.5f;
		public const int SpotsPerRingAround = 16;

		/// <summary>
		/// Where an archer aims at an enemy whose middle is hidden, as shares of the way from its middle to its top - its
		/// chest, then its head
		/// </summary>
		public static readonly float[] HigherAims = { 0.45f, 0.8f };

		/// <summary>
		/// How much farther than its arrow needs an archer stands from livestock it slaughters, in meters
		/// </summary>
		public const float LivestockMargin = 0.25f;

		/// <summary>
		/// The farthest an archer stands from its target for a clear shot, as a share of its bow's range in a fight
		/// </summary>
		public const float SpotRangeShare = 0.9f;

		/// <summary>
		/// The chance an archer aims ahead of a moving enemy, from no skill with its bow to full skill
		/// </summary>
		public const float LeadChanceMin = 0.2f;
		public const float LeadChanceMax = 0.95f;

		/// <summary>
		/// The most an archer aiming ahead misjudges how far by, too near or too far, as a share of it, from no skill with
		/// its bow to full skill
		/// </summary>
		public const float LeadOffMin = 0.5f;
		public const float LeadOffMax = 0.1f;

		/// <summary>
		/// How fast an enemy has to move for an archer to aim ahead of it, in meters a second, and the longest flight it
		/// aims ahead for, in seconds, since an enemy seldom keeps to its way for longer
		/// </summary>
		public const float LeadSpeedLeast = 1f;
		public const float LeadTimeMost = 0.5f;

		/// <summary>
		/// How many times the flight to where the enemy will be is worked out again, each time to where the last put it
		/// </summary>
		private const int LeadPasses = 3;

		/// <summary>
		/// How much farther off than its bow a target has to be, seen from above, for an archer to aim from the bow, in
		/// meters, and how many times the aim is worked out again for how long the shot flies (see LookToHit)
		/// </summary>
		public const float AimPastStart = 1f;
		private const int AimPasses = 5;

		/// <summary>
		/// Works out the chance an archer aims ahead of a moving enemy
		/// </summary>
		/// <param name="level">Its skill with its bow, from 0 to 100</param>
		/// <returns>The chance, from 0 to 1</returns>
		public static float LeadChance(float level)
		{
			return(Mathf.Lerp(LeadChanceMin, LeadChanceMax, Mathf.Clamp01(level / 100f)));
		}

		/// <summary>
		/// Works out the most an archer aiming ahead misjudges how far by
		/// </summary>
		/// <param name="level">Its skill with its bow, from 0 to 100</param>
		/// <returns>The share of it, from 0 to 1</returns>
		public static float LeadOff(float level)
		{
			return(Mathf.Lerp(LeadOffMin, LeadOffMax, Mathf.Clamp01(level / 100f)));
		}

		/// <summary>
		/// Works out how far ahead of a moving enemy an archer aims its next arrow, as a share of the way the enemy goes
		/// while the arrow flies
		/// </summary>
		/// <param name="level">Its skill with its bow, from 0 to 100</param>
		/// <param name="tries">A roll from 0 to 1 for whether it aims ahead</param>
		/// <param name="judges">A roll from -1 to 1 for how it misjudges it, too near to too far</param>
		/// <returns>The share - 0 when it aims at where the enemy is, and 1 for a perfect aim</returns>
		public static float LeadShare(float level, float tries, float judges)
		{
			return((tries < LeadChance(level)) ? 1f + judges * LeadOff(level) : 0f);
		}

		/// <summary>
		/// Works out how far an enemy goes while an arrow flies to it, if it keeps to its way
		/// </summary>
		/// <param name="toTarget">The way from where the arrow is loosed to the enemy's middle</param>
		/// <param name="velocity">How fast the enemy is moving, in meters a second</param>
		/// <param name="speed">How fast the arrow leaves the bow, in meters a second</param>
		/// <returns>The way it goes, in meters - none for one slower than LeadSpeedLeast</returns>
		public static Vector3 Lead(Vector3 toTarget, Vector3 velocity, float speed)
		{
			if (velocity.magnitude < LeadSpeedLeast || speed <= 0f)
			{
				return(Vector3.zero);
			}
			Vector3 lead = Vector3.zero;
			for (int pass = 0; pass < LeadPasses; pass++)
			{
				lead = velocity * Mathf.Min(LeadTimeMost, (toTarget + lead).magnitude / speed);
			}
			return(lead);
		}

		/// <summary>
		/// Moves a flying arrow one step, the way the game does - gravity pulls it down, then drag slows it by the square
		/// of its speed, then it moves on at its new speed
		/// </summary>
		/// <param name="position">Where it is, moved here</param>
		/// <param name="velocity">How fast it's flying, in meters a second, changed here</param>
		/// <param name="gravity">The arrow's gravity, in meters a second squared</param>
		/// <param name="drag">The arrow's drag</param>
		/// <param name="dt">How long the step is, in seconds</param>
		public static void Step(ref Vector3 position, ref Vector3 velocity, float gravity, float drag, float dt)
		{
			velocity += Vector3.down * (gravity * dt);
			float slowed = velocity.sqrMagnitude * drag * dt;
			if (velocity.sqrMagnitude > 0f)
			{
				velocity += slowed * -velocity.normalized;
			}
			position += velocity * dt;
		}

		/// <summary>
		/// Turns a direction about an axis, by Rodrigues' rotation formula
		/// </summary>
		/// <param name="direction">The direction</param>
		/// <param name="axis">The axis, which needn't be of unit length</param>
		/// <param name="degrees">How far to turn it, in degrees, by the right-hand rule</param>
		/// <returns>The turned direction</returns>
		public static Vector3 Turn(Vector3 direction, Vector3 axis, float degrees)
		{
			if (axis.sqrMagnitude < 0.000001f)
			{
				return(direction);
			}
			Vector3 k = axis.normalized;
			float radians = degrees * Mathf.Deg2Rad;
			float cos = Mathf.Cos(radians);
			float sin = Mathf.Sin(radians);
			return(direction * cos + Vector3.Cross(k, direction) * sin + k * (Vector3.Dot(k, direction) * (1f - cos)));
		}

		/// <summary>
		/// Lifts an aim by a launch angle, the way the game tips a shot up before it flies (see
		/// Attack.FireProjectileBurst)
		/// </summary>
		/// <param name="aim">Where the shot is aimed</param>
		/// <param name="launchAngle">The attack's launch angle, in degrees</param>
		/// <returns>The direction it flies off in</returns>
		public static Vector3 Launch(Vector3 aim, float launchAngle)
		{
			if (launchAngle == 0f)
			{
				return(aim);
			}
			return(Turn(aim, Vector3.Cross(Vector3.up, aim), launchAngle));
		}

		/// <summary>
		/// Lists the directions of the arrows an archer tries before it shoots - straight where it aims, and SpreadShare
		/// of its bow's spread to the left, right, above and below, the ways the game strays an arrow
		/// </summary>
		/// <param name="aim">Where it aims, of unit length</param>
		/// <param name="spread">How far its arrows stray either way, in degrees</param>
		/// <returns>The directions</returns>
		public static List<Vector3> Tries(Vector3 aim, float spread)
		{
			List<Vector3> tries = new List<Vector3> { aim };
			float off = spread * SpreadShare;
			if (off <= 0f)
			{
				return(tries);
			}
			Vector3 side = Vector3.Cross(aim, Vector3.up);
			tries.Add(Turn(aim, Vector3.up, off));
			tries.Add(Turn(aim, Vector3.up, -off));
			tries.Add(Turn(aim, side, off));
			tries.Add(Turn(aim, side, -off));
			return(tries);
		}

		/// <summary>
		/// Works out the chance of a shot hitting, from how many of the arrows tried hit
		/// </summary>
		/// <param name="hits">How many hit the target</param>
		/// <param name="tries">How many were tried</param>
		/// <returns>The chance, from 0 to 1</returns>
		public static float Chance(int hits, int tries)
		{
			return((tries > 0) ? Mathf.Clamp01((float)hits / tries) : 0f);
		}

		/// <summary>
		/// Checks whether a shot is worth loosing - at least MinChance of it hitting
		/// </summary>
		/// <param name="chance">The chance of it hitting, from 0 to 1</param>
		/// <returns>True when it is</returns>
		public static bool WorthShooting(float chance)
		{
			return(chance >= MinChance);
		}

		/// <summary>
		/// Checks whether an archer aims at an enemy's weak spot rather than its middle - only when the arrow loosed
		/// straight at the spot lands on it, enough of its arrows would hit the enemy at all, and they'd hurt it more
		/// </summary>
		/// <param name="straightOn">Whether the arrow loosed straight at the weak spot lands on it</param>
		/// <param name="chance">The chance of hitting the enemy anywhere when aiming at the spot, from 0 to 1</param>
		/// <param name="damage">What an arrow aimed at the spot deals on average, misses included</param>
		/// <param name="middleDamage">What an arrow aimed at the enemy's middle deals on average, misses included</param>
		/// <returns>True when it does</returns>
		public static bool AimsAtWeakSpot(bool straightOn, float chance, float damage, float middleDamage)
		{
			return(straightOn && WorthShooting(chance) && damage > middleDamage);
		}

		/// <summary>
		/// Works out how far gravity pulls an arrow down on its way, leaving out its drag
		/// </summary>
		/// <param name="distance">How far it flies, in meters</param>
		/// <param name="speed">How fast it leaves the bow, in meters a second</param>
		/// <param name="gravity">The arrow's gravity, in meters a second squared</param>
		/// <returns>How far it drops, in meters</returns>
		public static float Drop(float distance, float speed, float gravity)
		{
			if (speed <= 0f)
			{
				return(0f);
			}
			float time = distance / speed;
			return(0.5f * gravity * time * time);
		}

		/// <summary>
		/// Works out the point an archer looks at for its shot to hit a target, when the game looses the shot the way its
		/// eyes look (see Humanoid.GetAimDir) but from its bow, lower than its eyes and ahead of them - allowing for how
		/// far the target moves and the arrow drops on the way, and for the launch angle the game tips the shot up by
		/// </summary>
		/// <remarks>
		/// With the target less than AimPastStart farther off than the bow, seen from above, it aims from its eyes
		/// instead, since the way from the bow could point off to the side or back at the archer
		/// </remarks>
		/// <param name="eye">Where its eyes are</param>
		/// <param name="start">Where the shot is loosed from</param>
		/// <param name="target">Where the target is</param>
		/// <param name="velocity">How fast the target is moving, in meters a second</param>
		/// <param name="speed">How fast the shot flies off, in meters a second</param>
		/// <param name="gravity">The shot's gravity, in meters a second squared</param>
		/// <param name="launchAngle">The attack's launch angle, in degrees</param>
		/// <returns>The point, as far from its eyes as the shot is aimed from the bow</returns>
		public static Vector3 LookToHit(Vector3 eye, Vector3 start, Vector3 target, Vector3 velocity, float speed, float gravity, float launchAngle)
		{
			Vector3 ahead = start - eye;
			Vector3 off = target - eye;
			ahead.y = 0f;
			off.y = 0f;
			Vector3 from = ((off.magnitude < ahead.magnitude + AimPastStart) ? eye : start);
			Vector3 way = target - from;
			if (speed > 0f)
			{
				Vector3 toTarget = way;
				for (int pass = 0; pass < AimPasses; pass++)
				{
					float distance = way.magnitude;
					way = toTarget + velocity * (distance / speed) + Vector3.up * Drop(distance, speed, gravity);
				}
			}
			return(eye + Launch(way, -launchAngle));
		}

		/// <summary>
		/// Works out the nearest an archer stands to livestock it slaughters, from its middle - just far enough for its
		/// arrow to start outside the animal, since one that starts inside it flies on through. The animal doesn't fight
		/// back, so there's no need to keep SpotMinRange from it, which a pen seldom has the room for
		/// </summary>
		/// <param name="targetRadius">The animal's radius, in meters</param>
		/// <param name="ahead">How far ahead of the archer its arrow starts, in meters</param>
		/// <returns>The distance, in meters</returns>
		public static float NearestToLivestock(float targetRadius, float ahead)
		{
			return(targetRadius + Mathf.Max(0f, ahead) + LivestockMargin);
		}

		/// <summary>
		/// Checks whether an archer keeping clear of a monster may shoot from a spot - one no nearer the monster than it
		/// already stands, or any spot the monster is shut away from, like one by the gate of the pen it's in
		/// </summary>
		/// <param name="spotDistance">How far the spot is from the monster, in meters</param>
		/// <param name="standing">How far the archer stands from the monster, in meters</param>
		/// <param name="shutAway">Whether the monster has no way to the spot</param>
		/// <returns>True when it may</returns>
		public static bool SpotKeepsClear(float spotDistance, float standing, bool shutAway)
		{
			return(spotDistance >= standing || shutAway);
		}

		/// <summary>
		/// Checks whether an arrow has flown past its target, so it's no use following it farther - by how far it's gone
		/// across the ground from where it was loosed
		/// </summary>
		/// <param name="flown">How far it's gone across the ground, in meters</param>
		/// <param name="toTarget">How far the target's middle is across the ground from where it was loosed, in meters</param>
		/// <param name="targetRadius">The target's radius, in meters</param>
		/// <returns>True once it has</returns>
		public static bool FlownPast(float flown, float toTarget, float targetRadius)
		{
			return(flown > toTarget + targetRadius + PastTarget);
		}

		/// <summary>
		/// Lists the spots an archer tries for a clear shot - rings SpotRingStep apart around where it stands, SpotsPerRing
		/// spots on each, nearest ring first, each ring starting with the spots most to the side of the line to the
		/// target, which most often see past what's in the way - keeping only the ones between the nearest and farthest it
		/// shoots from
		/// </summary>
		/// <param name="from">Where the archer stands</param>
		/// <param name="target">Where the target stands</param>
		/// <param name="minRange">The nearest a spot can be to the target, in meters</param>
		/// <param name="maxRange">The farthest a spot can be from the target, in meters</param>
		/// <returns>The spots, in the order they're tried, at the archer's height</returns>
		public static List<Vector3> Spots(Vector3 from, Vector3 target, float minRange, float maxRange)
		{
			List<Vector3> spots = new List<Vector3>();
			Vector3 toward = target - from;
			toward.y = 0f;
			toward = ((toward.sqrMagnitude < 0.0001f) ? Vector3.forward : toward.normalized);
			for (int ring = 1; ring <= SpotRings; ring++)
			{
				List<Vector3> onRing = new List<Vector3>();
				for (int i = 0; i < SpotsPerRing; i++)
				{
					Vector3 spot = from + Turn(toward, Vector3.up, 360f * i / SpotsPerRing) * (SpotRingStep * ring);
					float distance = Vector2.Distance(new Vector2(spot.x, spot.z), new Vector2(target.x, target.z));
					if (distance >= minRange && distance <= maxRange)
					{
						onRing.Add(spot);
					}
				}
				onRing.Sort((Vector3 a, Vector3 b) => Sideways(a - from, toward).CompareTo(Sideways(b - from, toward)));
				spots.AddRange(onRing);
			}
			return(spots);
		}

		/// <summary>
		/// Checks whether an enemy an archer can't walk to stands up high over it, so the floor under it hides it from
		/// nearer by and closing in only takes the shot away
		/// </summary>
		/// <param name="above">How far above the archer's feet the enemy stands, in meters</param>
		/// <param name="flying">Whether the enemy is flying, with no floor under it</param>
		/// <returns>True when it does</returns>
		public static bool IsUpHigh(float above, bool flying)
		{
			return(!flying && above >= UpHighLeast);
		}

		/// <summary>
		/// Lists the spots an archer tries for a clear shot at an enemy up high - rings SpotRingStep apart around the
		/// enemy, SpotsPerRingAround spots on each, from the farthest it shoots from in to as far from the enemy as the
		/// enemy is high, so it never looks up at it steeper than halfway - keeping those no farther from the archer than
		/// it shoots, nearest to it first
		/// </summary>
		/// <param name="from">Where the archer stands</param>
		/// <param name="target">Where the target stands</param>
		/// <param name="minRange">The nearest a spot can be to the target, seen from above, in meters</param>
		/// <param name="maxRange">The farthest a spot can be from the target, seen from above, in meters</param>
		/// <returns>The spots, in the order they're tried, at the archer's height</returns>
		public static List<Vector3> SpotsAround(Vector3 from, Vector3 target, float minRange, float maxRange)
		{
			List<Vector3> spots = new List<Vector3>();
			Vector3 middle = new Vector3(target.x, from.y, target.z);
			Vector3 away = from - middle;
			away = ((away.sqrMagnitude < 0.0001f) ? Vector3.forward : away.normalized);
			// From lower down than bowshot reaches across, only the farthest ring is tried
			float nearest = Mathf.Max(minRange, Mathf.Min(target.y - from.y, maxRange));
			for (float ring = maxRange; ring >= nearest; ring -= SpotRingStep)
			{
				for (int i = 0; i < SpotsPerRingAround; i++)
				{
					Vector3 spot = middle + Turn(away, Vector3.up, 360f * i / SpotsPerRingAround) * ring;
					// From right below the enemy, the farthest ring is just that far off, give or take rounding
					if (Vector3.Distance(spot, from) <= maxRange + 0.01f)
					{
						spots.Add(spot);
					}
				}
			}
			spots.Sort((Vector3 a, Vector3 b) => (a - from).sqrMagnitude.CompareTo((b - from).sqrMagnitude));
			return(spots);
		}

		/// <summary>
		/// Measures how far a step points along the line to the target rather than across it, for ordering the spots on a
		/// ring - 0 straight across it, 1 along it either way
		/// </summary>
		/// <param name="step">The step from where the archer stands</param>
		/// <param name="toward">The flat direction to the target, of unit length</param>
		/// <returns>The measure, from 0 to 1</returns>
		private static float Sideways(Vector3 step, Vector3 toward)
		{
			step.y = 0f;
			return((step.sqrMagnitude < 0.0001f) ? 1f : Mathf.Abs(Vector3.Dot(step.normalized, toward)));
		}
	}
}
