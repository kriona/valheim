using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Whether a viking walking somewhere is getting anywhere over a longer while than VillageLife.CheckStuck looks at -
	/// a viking pacing back and forth on one spot keeps moving a meter at a time, which CheckStuck counts as moving, so
	/// this gives up once it hasn't got Nearer meters nearer the spot, or strayed Reach meters from where it was, for
	/// GiveUpAfter seconds
	/// </summary>
	/// <remarks>
	/// The times are passed in, so the rule can be tested outside the game. A way that leads away from the spot first,
	/// like around a house to its door, takes the viking farther than Reach, which starts it over
	/// </remarks>
	internal class WalkProgress
	{
		/// <summary>
		/// How far the viking has to stray from where it was, how much nearer the spot it has to get than it has been,
		/// in meters, and how long it can go without doing either before it gives up, in seconds
		/// </summary>
		internal const float Reach = 4f;
		internal const float Nearer = 0.5f;
		internal const float GiveUpAfter = 30f;

		/// <summary>
		/// How far the spot it walks to can move and still be the same spot, in meters, and how long the walk can go
		/// unnoted before it starts over, in seconds - longer means the viking stopped walking there for a while
		/// </summary>
		private const float SameTarget = 0.5f;
		internal const float Gap = 5f;

		/// <summary>
		/// Whether a walk is being followed, the spot it goes to, and when it was last noted
		/// </summary>
		private bool started;
		private Vector3 target;
		private float notedAt;

		/// <summary>
		/// Where the viking was when it last got anywhere, when that was, and how far it was from the spot then, in
		/// meters - a viking pacing toward the spot and away gets nearer a step at a time on its first pass, and then
		/// never Nearer meters nearer than that
		/// </summary>
		internal Vector3 From { get; private set; }
		internal float Since { get; private set; }
		internal float Best { get; private set; }

		/// <summary>
		/// Forgets the walk, so the next one starts over
		/// </summary>
		internal void Reset()
		{
			started = false;
		}

		/// <summary>
		/// Notes where the viking is on its walk, starting over when the spot it walks to is another (never for a spot it
		/// follows as it moves), when it's Nearer meters nearer it than it was, Reach meters from where it last got
		/// anywhere, or the walk went unnoted for more than Gap seconds
		/// </summary>
		/// <param name="position">Where the viking stands</param>
		/// <param name="spot">Where it's walking</param>
		/// <param name="distance">How far it is from the spot, in meters</param>
		/// <param name="now">The time, in seconds</param>
		/// <param name="followsMoving">True for a walk following a spot that moves, like a Farmer a guard keeps by, which
		/// stays the same walk as the spot moves</param>
		/// <returns>True when it hasn't got anywhere for GiveUpAfter seconds</returns>
		internal bool Note(Vector3 position, Vector3 spot, float distance, float now, bool followsMoving = false)
		{
			Vector2 strayed = new Vector2(position.x - From.x, position.z - From.z);
			bool gap = (now - notedAt > Gap);
			notedAt = now;
			bool otherSpot = (!followsMoving && Vector3.Distance(spot, target) > SameTarget);
			if (!started || gap || otherSpot || distance < Best - Nearer || strayed.magnitude >= Reach)
			{
				started = true;
				target = spot;
				From = position;
				Since = now;
				Best = distance;
				return(false);
			}
			return(now - Since >= GiveUpAfter);
		}
	}
}
