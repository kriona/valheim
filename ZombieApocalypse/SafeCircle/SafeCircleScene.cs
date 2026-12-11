using UnityEngine;

namespace ZombieApocalypse
{
	/// <summary>
	/// Shows the safe circle in a player's game - the shimmering wall at its edge, the glowing line on the ground and
	/// the motes rising from it, the warding light over the spawn stones and the ring on the map - and takes them away
	/// when the circle goes
	/// </summary>
	/// <remarks>
	/// None of it is saved in the world: each player's game builds its own once the circle's center is known, and
	/// builds it again when the circle's radius changes. A dedicated server shows nothing
	/// </remarks>
	internal static class SafeCircleScene
	{
		/// <summary>
		/// What holds the wall, the glowing line, the motes and the light, which goes with the world when the player
		/// leaves it
		/// </summary>
		private static GameObject root;

		/// <summary>
		/// The center and radius the circle was built for
		/// </summary>
		private static Vector3 builtCenter;
		private static float builtRadius;

		/// <summary>
		/// Builds the circle once its center is known, builds it again when it changes, or takes it away when the circle
		/// is turned off
		/// </summary>
		public static void Update()
		{
			if (ZNet.instance == null || ZNet.instance.IsDedicated() || !SafeCircle.Active() || !SafeCircle.TryGetCenter(out Vector3 center))
			{
				Remove();
				return;
			}
			float radius = SafeCircle.Radius;
			if (root == null || center != builtCenter || radius != builtRadius)
			{
				Remove();
				Build(center, radius);
			}
			SafeCircleMap.Update(center, radius);
		}

		/// <summary>
		/// Builds the wall, the glowing line, the motes and the light for a circle
		/// </summary>
		/// <param name="center">The circle's center</param>
		/// <param name="radius">The circle's radius</param>
		private static void Build(Vector3 center, float radius)
		{
			root = new GameObject("ZombieApocalypse_SafeCircle");
			builtCenter = center;
			builtRadius = radius;
			SafeCircleWall.Build(root.transform, center, radius);
			GlowLine.Create(root.transform, center, radius);
			WallMotes.Create(root.transform, center, radius);
			WardingLight.Create(root.transform, center);
		}

		/// <summary>
		/// Takes the wall, the glowing line, the motes, the light and the map's ring away
		/// </summary>
		public static void Remove()
		{
			SafeCircleMap.Remove();
			SafeCircleWall.DestroyMeshes();
			if (root != null)
			{
				Object.Destroy(root);
			}
			root = null;
		}
	}
}
