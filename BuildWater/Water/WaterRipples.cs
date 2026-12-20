using System;
using UnityEngine;

namespace BuildWater
{
	/// <summary>
	/// Keeps ripples on built water inside the water - the game's ripples are flat particles, up to 12 m across for a
	/// splash, that would spread past the water's edge, so each is made no larger than the water around the point it
	/// starts from. That covers the ripples around a swimmer, which follow them, and those of every effect made on the
	/// water, like the splash of landing in it or of wading through it
	/// </summary>
	internal static class WaterRipples
	{
		/// <summary>
		/// How far the game's largest ripple reaches from its middle, in meters
		/// </summary>
		private const float MostReach = 2.5f;

		/// <summary>
		/// How far the game's largest splash ripple reaches from its middle, in meters
		/// </summary>
		private const float SplashReach = 6f;

		/// <summary>
		/// How far apart the rings are that find how far the water reaches, in meters, and how many points each has
		/// </summary>
		private const float ReachStep = 0.25f;
		private const int ReachAngles = 16;

		/// <summary>
		/// How far under the ripples, which float just above the water, the water is looked for, in meters
		/// </summary>
		private const float Below = 0.15f;

		/// <summary>
		/// Fits the ripples of a character's water effect into the built water they're in, or lets them grow as the game
		/// makes them when they're in other water
		/// </summary>
		/// <param name="character">The character, once the game has placed their water effect</param>
		public static void Fit(Character character)
		{
			GameObject[] instances = character.m_waterEffects_instances;
			if (instances == null || instances.Length == 0)
			{
				return;
			}
			float reach = float.MaxValue;
			GameObject first = null;
			foreach (GameObject instance in instances)
			{
				if (instance != null)
				{
					first = instance;
					break;
				}
			}
			if (first == null)
			{
				return;
			}
			reach = ReachAt(first.transform.position, MostReach);
			foreach (GameObject instance in instances)
			{
				if (instance == null)
				{
					continue;
				}
				RippleSizes sizes = instance.GetComponent<RippleSizes>();
				if (sizes == null)
				{
					if (reach == float.MaxValue)
					{
						continue;
					}
					sizes = instance.AddComponent<RippleSizes>();
				}
				sizes.Fit(reach);
			}
		}

		/// <summary>
		/// Makes the flat ripples of an effect just made on built water no larger than the water around where it was
		/// made, before they first show
		/// </summary>
		/// <param name="instance">The effect</param>
		/// <param name="point">Where it was made, in world space</param>
		public static void FitNew(GameObject instance, Vector3 point)
		{
			if (instance == null)
			{
				return;
			}
			float reach = ReachAt(point, SplashReach);
			if (reach == float.MaxValue)
			{
				return;
			}
			float most = reach * 2f;
			foreach (ParticleSystem system in instance.GetComponentsInChildren<ParticleSystem>(true))
			{
				ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
				if (renderer == null || renderer.renderMode != ParticleSystemRenderMode.HorizontalBillboard)
				{
					continue;
				}
				ParticleSystem.MainModule main = system.main;
				ParticleSystem.MinMaxCurve size = main.startSize;
				if (size.mode == ParticleSystemCurveMode.Constant)
				{
					main.startSizeMultiplier = Mathf.Min(main.startSizeMultiplier, most);
				}
				else if (size.mode == ParticleSystemCurveMode.TwoConstants)
				{
					main.startSize = new ParticleSystem.MinMaxCurve(Mathf.Min(size.constantMin, most), Mathf.Min(size.constantMax, most));
				}
			}
		}

		/// <summary>
		/// Finds how far built water reaches all around a point on its surface
		/// </summary>
		/// <param name="point">The point, in world space, at the water's surface or just above it</param>
		/// <param name="most">The farthest worth looking</param>
		/// <returns>How far, or float.MaxValue when the point isn't on built water</returns>
		private static float ReachAt(Vector3 point, float most)
		{
			float y = point.y - Below;
			if (WaterBlock.FindAt(new Vector3(point.x, y, point.z), null) == null)
			{
				return(float.MaxValue);
			}
			return(Reach((Vector2 flat) => WaterBlock.FindAt(new Vector3(flat.x, y, flat.y), null) != null, new Vector2(point.x, point.z), most));
		}

		/// <summary>
		/// Finds how far water reaches all around a point - the largest circle around it with water everywhere on it and
		/// inside it, looked at on rings ReachStep apart
		/// </summary>
		/// <param name="inWater">Whether a point on the ground plane is in water</param>
		/// <param name="middle">The point</param>
		/// <param name="most">The farthest worth looking</param>
		/// <returns>The circle's radius, at most the farthest worth looking, and 0 when the point isn't in water</returns>
		internal static float Reach(Func<Vector2, bool> inWater, Vector2 middle, float most)
		{
			if (!inWater(middle))
			{
				return(0f);
			}
			for (float radius = ReachStep; radius <= most + 0.0001f; radius += ReachStep)
			{
				for (int i = 0; i < ReachAngles; i++)
				{
					float angle = (i * Mathf.PI * 2f) / ReachAngles;
					if (!inWater(middle + (new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius)))
					{
						return(radius - ReachStep);
					}
				}
			}
			return(most);
		}
	}

	/// <summary>
	/// The sizes a water effect's particles start with, kept on the effect so its ripples can be made smaller in built
	/// water and grow as the game made them again in other water
	/// </summary>
	internal class RippleSizes : MonoBehaviour
	{
		/// <summary>
		/// The effect's particle systems and the sizes the game starts their particles at, found the first time
		/// </summary>
		private ParticleSystem[] systems;
		private float[] sizes;

		/// <summary>
		/// Makes the ripples each particle system starts from here on reach no farther than a distance from their middle
		/// </summary>
		/// <param name="reach">How far they may reach, in meters, or float.MaxValue for as far as the game made them</param>
		public void Fit(float reach)
		{
			if (systems == null)
			{
				systems = GetComponentsInChildren<ParticleSystem>(true);
				sizes = new float[systems.Length];
				for (int i = 0; i < systems.Length; i++)
				{
					sizes[i] = systems[i].main.startSizeMultiplier;
				}
			}
			for (int i = 0; i < systems.Length; i++)
			{
				if (systems[i] == null)
				{
					continue;
				}
				ParticleSystem.MainModule main = systems[i].main;
				float size = ((reach == float.MaxValue) ? sizes[i] : Mathf.Min(sizes[i], reach * 2f));
				if (main.startSizeMultiplier != size)
				{
					main.startSizeMultiplier = size;
				}
			}
		}
	}
}
