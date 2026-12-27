using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// When one of a Dvergr envoy walking somewhere gives up - once it hasn't got anywhere for WalkProgress.GiveUpAfter
	/// seconds, or has walked for longer than Most in all. However far or roundabout its way is, like around a city's
	/// walls to a gate on another side, it keeps on while it's getting along it
	/// </summary>
	/// <remarks>
	/// The times are passed in, so the rule can be tested outside the game
	/// </remarks>
	internal class EnvoyWalk
	{
		/// <summary>
		/// The longest it walks to one spot, in seconds - they walk about 1.3 meters a second, and the longest way in,
		/// around a city's walls and across it, is about 270 meters
		/// </summary>
		internal const float Most = 300f;

		/// <summary>
		/// How far the spot it walks to can move from one note to the next and still be the same walk, in meters - more
		/// than an animal or viking it follows moves meanwhile
		/// </summary>
		internal const float SameWalk = 5f;

		private readonly WalkProgress progress = new WalkProgress();

		/// <summary>
		/// Whether a walk is being followed, when it started and was last noted, in seconds, and the spot it goes to
		/// </summary>
		private bool started;
		private float since;
		private float notedAt;
		private Vector3 target;

		/// <summary>
		/// Forgets the walk, so the next one starts over
		/// </summary>
		internal void Reset()
		{
			started = false;
			progress.Reset();
		}

		/// <summary>
		/// Notes where it is on its walk, starting over when it walks to another spot, or the walk went unnoted for more
		/// than WalkProgress.Gap seconds
		/// </summary>
		/// <param name="position">Where it stands</param>
		/// <param name="spot">Where it's walking</param>
		/// <param name="now">The time, in seconds</param>
		/// <param name="followsMoving">True for a walk to someone or something that moves, like an animal to pet</param>
		/// <returns>True when it gives up</returns>
		internal bool Note(Vector3 position, Vector3 spot, float now, bool followsMoving = false)
		{
			if (!started || now - notedAt > WalkProgress.Gap || Vector3.Distance(spot, target) > SameWalk)
			{
				Reset();
				started = true;
				since = now;
			}
			notedAt = now;
			target = spot;
			float distance = new Vector2(spot.x - position.x, spot.z - position.z).magnitude;
			return(progress.Note(position, spot, distance, now, followsMoving) || now - since > Most);
		}
	}
}
