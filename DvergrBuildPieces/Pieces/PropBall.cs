using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Gives a demister's glowing ball a collider, which the game's prop has only on its metal base - so one placed at a
	/// ceiling hangs with the top of its ball just under it, and a built one is held up by that ceiling (see PropSkin)
	/// </summary>
	internal static class PropBall
	{
		private const string BallName = "DvergrDemisterBall";

		/// <summary>
		/// The layer the game has for the parts of pieces nobody bumps into, which are still aimed at and hit
		/// </summary>
		private const string BallLayer = "piece_nonsolid";

		/// <summary>
		/// How high the ball's middle is over a demister's origin, the same for both sizes, in meters
		/// </summary>
		internal const float Middle = 0.293f;

		/// <summary>
		/// How far the collider reaches past the ball, in meters - the marble post's ceiling hangs a centimeter lower than
		/// its own collider
		/// </summary>
		internal const float Gap = 0.02f;

		/// <summary>
		/// Adds the collider to a demister
		/// </summary>
		/// <param name="prop">The demister, built or on the hammer</param>
		/// <param name="radius">The ball's radius seen from up close, in meters</param>
		/// <returns>The object holding it</returns>
		public static GameObject AddTo(GameObject prop, float radius)
		{
			GameObject holder = new GameObject(BallName);
			holder.layer = LayerMask.NameToLayer(BallLayer);
			holder.transform.SetParent(prop.transform, false);
			SphereCollider ball = holder.AddComponent<SphereCollider>();
			ball.center = new Vector3(0f, Middle, 0f);
			ball.radius = radius + Gap;
			FindSupport(prop);
			return(holder);
		}

		/// <summary>
		/// Takes the collider off a demister
		/// </summary>
		/// <param name="prop">The demister</param>
		/// <param name="holder">The object holding it</param>
		public static void TakeOff(GameObject prop, GameObject holder)
		{
			Object.DestroyImmediate(holder);
			FindSupport(prop);
		}

		/// <summary>
		/// Has a demister gather its colliders again the next time it looks for what holds it up
		/// </summary>
		/// <param name="prop">The demister</param>
		private static void FindSupport(GameObject prop)
		{
			WearNTear wear = prop.GetComponent<WearNTear>();
			if (wear != null)
			{
				wear.m_colliders = null;
				wear.ClearCachedSupport();
			}
		}
	}
}
