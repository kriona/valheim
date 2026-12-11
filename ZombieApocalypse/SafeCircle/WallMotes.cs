using UnityEngine;
using UnityEngine.Rendering;

namespace ZombieApocalypse
{
	/// <summary>
	/// Small white motes drifting up from the foot of the safe circle's wall, along the stretch of it nearest the local
	/// player
	/// </summary>
	/// <remarks>
	/// Filling the whole edge with motes would take far too many, so they're placed here rather than by the particle
	/// system's own emitter - SpreadLength of the wall to each side of the point nearest the player, on the ground there,
	/// and only while the player is within Reach of the edge. They live in the world, so they stay where they rose as
	/// the player moves on
	/// </remarks>
	internal class WallMotes : MonoBehaviour
	{
		/// <summary>
		/// How near the edge the player has to be for motes to rise, and how much of the wall to each side of the point
		/// nearest them they rise along, in meters
		/// </summary>
		private const float Reach = 150f;
		private const float SpreadLength = 60f;

		/// <summary>
		/// How many motes rise each second, and the most there can be at once
		/// </summary>
		private const float MotesPerSecond = 30f;
		private const int MaxMotes = 1000;

		/// <summary>
		/// How high above the ground a mote starts, at most
		/// </summary>
		private const float StartHeight = 2f;

		/// <summary>
		/// How fast a mote rises and drifts to the side, in meters a second, how many seconds it lasts and how big it is,
		/// each picked between the two
		/// </summary>
		private const float RiseMin = 0.4f;
		private const float RiseMax = 1f;
		private const float DriftMax = 0.15f;
		private const float LifeMin = 4f;
		private const float LifeMax = 7f;
		private const float SizeMin = 0.08f;
		private const float SizeMax = 0.16f;

		/// <summary>
		/// A mote's color at its brightest
		/// </summary>
		private static readonly Color MoteColor = new Color(1f, 1f, 1f, 0.8f);

		private ParticleSystem motes;
		private Vector3 center;
		private float radius;

		/// <summary>
		/// The motes owed since the last one rose, so the rate holds at any frame rate
		/// </summary>
		private float owed;

		/// <summary>
		/// Makes the motes for a circle
		/// </summary>
		/// <param name="parent">What the motes go under</param>
		/// <param name="center">The circle's center</param>
		/// <param name="radius">The circle's radius</param>
		/// <returns>The motes, or null when their material can't be made</returns>
		public static WallMotes Create(Transform parent, Vector3 center, float radius)
		{
			Material material = CircleGlow.Mote();
			if (material == null)
			{
				return(null);
			}
			// Set up before it wakes, so it never plays as a new particle system does
			GameObject go = new GameObject("Motes");
			go.SetActive(false);
			go.transform.SetParent(parent, false);
			ParticleSystem system = go.AddComponent<ParticleSystem>();
			ParticleSystem.MainModule main = system.main;
			main.playOnAwake = false;
			main.loop = true;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.maxParticles = MaxMotes;
			main.startSpeed = 0f;
			main.gravityModifier = 0f;
			ParticleSystem.EmissionModule emission = system.emission;
			emission.enabled = false;
			ParticleSystem.ShapeModule shape = system.shape;
			shape.enabled = false;
			ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
			fade.enabled = true;
			fade.color = new ParticleSystem.MinMaxGradient(FadeInAndOut());
			ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
			renderer.sharedMaterial = material;
			renderer.renderMode = ParticleSystemRenderMode.Billboard;
			renderer.shadowCastingMode = ShadowCastingMode.Off;
			renderer.receiveShadows = false;
			WallMotes wallMotes = go.AddComponent<WallMotes>();
			wallMotes.motes = system;
			wallMotes.center = center;
			wallMotes.radius = radius;
			go.SetActive(true);
			system.Play();
			return(wallMotes);
		}

		/// <summary>
		/// A white that fades in as a mote rises and out before it's gone
		/// </summary>
		/// <returns>The gradient</returns>
		private static Gradient FadeInAndOut()
		{
			Gradient gradient = new Gradient();
			gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
			return(gradient);
		}

		/// <summary>
		/// Raises the motes owed along the wall near the local player, while they're near the edge and not in a dungeon
		/// </summary>
		private void Update()
		{
			Player player = Player.m_localPlayer;
			if (player == null || player.InInterior() || CircleMath.DistanceToEdge(center, radius, player.transform.position) > Reach)
			{
				owed = 0f;
				return;
			}
			owed += MotesPerSecond * Time.deltaTime;
			float nearest = CircleMath.AngleOf(center, player.transform.position);
			float spread = Mathf.Min(SpreadLength / radius, Mathf.PI);
			while (owed >= 1f)
			{
				owed -= 1f;
				Rise(nearest + Random.Range(-spread, spread));
			}
		}

		/// <summary>
		/// Raises a mote from the foot of the wall at an angle around the circle, on the terrain as it is now where it's
		/// loaded
		/// </summary>
		/// <param name="angle">The angle, clockwise from due north seen from above</param>
		private void Rise(float angle)
		{
			Vector3 point = CircleMath.EdgePointAt(center, radius, angle);
			if (!SafeCircleWall.TerrainHeight(point.x, point.z, out float ground))
			{
				ground = SafeCircleWall.GroundHeight(point.x, point.z, center.y);
			}
			point.y = ground + Random.Range(0f, StartHeight);
			Vector2 drift = Random.insideUnitCircle * DriftMax;
			ParticleSystem.EmitParams mote = new ParticleSystem.EmitParams();
			mote.position = point;
			mote.velocity = new Vector3(drift.x, Random.Range(RiseMin, RiseMax), drift.y);
			mote.startLifetime = Random.Range(LifeMin, LifeMax);
			mote.startSize = Random.Range(SizeMin, SizeMax);
			mote.startColor = MoteColor;
			motes.Emit(mote, 1);
		}
	}
}
