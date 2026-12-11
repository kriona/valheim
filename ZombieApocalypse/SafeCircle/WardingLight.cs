using UnityEngine;

namespace ZombieApocalypse
{
	/// <summary>
	/// The pulsing white light floating over the spawn stones, which tells a player about the safe circle when they
	/// read it
	/// </summary>
	/// <remarks>
	/// The light is a copy of a wisp light's ball, turned the white of spirit (see SpiritWhite) and stripped of what
	/// makes it a wisp - its network object, its sounds and what clears the mist - with a bright light of its own. It's
	/// placed on the ground under the circle's center once that ground is loaded, and it isn't saved in the world: each
	/// game makes its own
	/// </remarks>
	internal class WardingLight : MonoBehaviour, Hoverable, Interactable
	{
		public const string Name = "Warding Light";

		/// <summary>
		/// What reading the light says, with the circle's radius in meters
		/// </summary>
		private const string TextFormat = "A pale light burns over the stones, and the dead cannot bear it. No zombie or draugr rises, walks or hunts within {0} meters of this place. Beyond that, every creature you slay may rise again.";

		/// <summary>
		/// The wisp light's ball the light copies
		/// </summary>
		private const string BallPrefab = "demister_ball";

		/// <summary>
		/// How high over the ground the light floats, above a player's head but within their reach
		/// </summary>
		private const float FloatHeight = 3.5f;

		/// <summary>
		/// How big the ball is compared to a wisp light's at the least and the most of its pulse
		/// </summary>
		private const float ScaleMin = 2f;
		private const float ScaleMax = 2.4f;

		/// <summary>
		/// How brightly the light shines at the least and the most of its pulse, how far it reaches, and how many
		/// seconds a pulse takes
		/// </summary>
		private const float IntensityMin = 1.2f;
		private const float IntensityMax = 1.6f;
		private const float LightRange = 20f;
		private const float PulsePeriod = 3f;

		/// <summary>
		/// How much brighter the ball's glow is made as it's turned white
		/// </summary>
		private const float GlowBoost = 1.5f;

		/// <summary>
		/// How far the player's look reaches the light, around the ball
		/// </summary>
		private const float ReachRadius = 0.6f;

		private Transform ball;
		private Light glow;
		private Vector3 center;

		/// <summary>
		/// Whether the light has been placed on the ground under the center
		/// </summary>
		private bool grounded;

		/// <summary>
		/// Makes the light over a circle's center
		/// </summary>
		/// <param name="parent">What the light goes under</param>
		/// <param name="center">The circle's center</param>
		/// <returns>The light</returns>
		public static WardingLight Create(Transform parent, Vector3 center)
		{
			GameObject go = new GameObject("WardingLight");
			go.layer = LayerMask.NameToLayer("piece_nonsolid");
			go.transform.SetParent(parent, false);
			go.transform.position = center + Vector3.up * FloatHeight;
			SphereCollider reach = go.AddComponent<SphereCollider>();
			reach.radius = ReachRadius;
			WardingLight light = go.AddComponent<WardingLight>();
			light.center = center;
			light.ball = BuildBall(go.transform);
			light.glow = go.AddComponent<Light>();
			light.glow.type = LightType.Point;
			light.glow.color = Color.white;
			light.glow.range = LightRange;
			light.glow.intensity = IntensityMin;
			light.glow.shadows = LightShadows.None;
			return(light);
		}

		/// <summary>
		/// Copies the wisp light's ball under the light, white and without its wisp parts
		/// </summary>
		/// <param name="parent">The light</param>
		/// <returns>The ball, or null when the game has no wisp light</returns>
		private static Transform BuildBall(Transform parent)
		{
			GameObject prefab = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(BallPrefab) : null);
			if (prefab == null)
			{
				Plugin.Log.LogWarning("Couldn't find the wisp light's ball, so the warding light is only a light");
				return(null);
			}
			// Made under an inactive holder so none of its parts wake before they're taken off
			GameObject holder = new GameObject("WardingLightHolder");
			holder.SetActive(false);
			GameObject copy = Instantiate(prefab, holder.transform, false);
			copy.name = "Ball";
			Strip<ZSyncTransform>(copy);
			Strip<ZNetView>(copy);
			Strip<Demister>(copy);
			Strip<ParticleSystemForceField>(copy);
			Strip<AudioSource>(copy);
			Strip<LightFlicker>(copy);
			Strip<LightLod>(copy);
			Strip<Light>(copy);
			Kriona.Vikings.SpiritWhite.Whiten(copy, GlowBoost);
			copy.transform.SetParent(parent, false);
			copy.transform.localPosition = Vector3.zero;
			copy.transform.localScale = Vector3.one * ScaleMin;
			Destroy(holder);
			return(copy.transform);
		}

		/// <summary>
		/// Takes every component of a kind off an object and its children
		/// </summary>
		/// <typeparam name="T">The kind of component</typeparam>
		/// <param name="go">The object</param>
		private static void Strip<T>(GameObject go) where T : Component
		{
			foreach (T component in go.GetComponentsInChildren<T>(true))
			{
				DestroyImmediate(component);
			}
		}

		/// <summary>
		/// Places the light on the ground once it's loaded, and pulses its glow and ball
		/// </summary>
		private void Update()
		{
			if (!grounded && ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(center, out float ground))
			{
				grounded = true;
				transform.position = new Vector3(center.x, ground + FloatHeight, center.z);
			}
			float time = Time.time;
			glow.intensity = CircleMath.Pulse(time, PulsePeriod, IntensityMin, IntensityMax);
			if (ball != null)
			{
				ball.localScale = Vector3.one * CircleMath.Pulse(time, PulsePeriod, ScaleMin, ScaleMax);
			}
		}

		/// <summary>
		/// What the light reading tells a player, with the circle's radius
		/// </summary>
		/// <returns>The text</returns>
		internal static string Text()
		{
			return(string.Format(TextFormat, Mathf.RoundToInt(SafeCircle.Radius)));
		}

		/// <summary>
		/// The light's name and the key to read it
		/// </summary>
		/// <returns>The hover text</returns>
		public string GetHoverText()
		{
			return(Localization.instance.Localize(Name + "\n[<color=yellow><b>$KEY_Use</b></color>] $piece_rune_read"));
		}

		/// <summary>
		/// The light's name
		/// </summary>
		/// <returns>The name</returns>
		public string GetHoverName()
		{
			return(Name);
		}

		/// <summary>
		/// How much farther than usual the light can be read from, none
		/// </summary>
		/// <returns>0</returns>
		public float GetHoverOffset()
		{
			return(0f);
		}

		/// <summary>
		/// Shows what the light tells the local player, in a runestone's text box
		/// </summary>
		/// <param name="user">Who's reading it</param>
		/// <param name="hold">Whether the key is held</param>
		/// <param name="alt">Whether the alternate key is down</param>
		/// <returns>False, as a runestone returns</returns>
		public bool Interact(Humanoid user, bool hold, bool alt)
		{
			if (hold || user != Player.m_localPlayer || TextViewer.instance == null)
			{
				return(false);
			}
			TextViewer.instance.ShowText(TextViewer.Style.Rune, Name, Text(), true);
			return(false);
		}

		/// <summary>
		/// Takes no items
		/// </summary>
		/// <param name="user">Who's using the item</param>
		/// <param name="item">The item</param>
		/// <returns>False</returns>
		public bool UseItem(Humanoid user, ItemDrop.ItemData item)
		{
			return(false);
		}
	}
}
