using System.Collections.Generic;
using Kriona.Vikings;
using SoftReferenceableAssets;
using UnityEngine;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// A valkyrie flying across the main menu's scene once it has shown for Delay seconds, and again each time Interval
	/// seconds after the last one has flown out of view - the model of the valkyrie that brings players to the world,
	/// which a valkyrie wears (see ValkyriePrefab), in one of her colors, picked at random the first time and kept until
	/// the player starts a game (see ValkyrieColors), flapping as she flies past in front of the menu's camera, first
	/// from right to left, then back the other way each time (see LeftToRight). With Viking Villages installed, the
	/// fourth time she swoops down on the Viking it seats by the fire instead, grabs them in her talon and carries them
	/// off, and carries them on every pass after (see VillageLink.MenuViking). The world's prefabs a valkyrie is built
	/// from aren't loaded on the main menu, so she's the model alone
	/// </summary>
	internal static class MenuFlyover
	{
		/// <summary>
		/// How long the main menu shows before she first flies across, and how long after she's flown out of view she
		/// sets out again, in seconds
		/// </summary>
		internal const float Delay = 6f;
		internal const float Interval = 15f;

		/// <summary>
		/// How far in front of the camera she flies, how fast, how far past each side of the view she starts and ends,
		/// so none of her shows, how high in the view she flies, as a share of its half height, and how much higher she
		/// ends than she starts, as a share too - in meters and meters a second
		/// </summary>
		internal const float Distance = 45f;
		internal const float Speed = 14f;
		internal const float Margin = 10f;
		internal const float Height = 0.35f;
		internal const float Climb = 0.25f;

		/// <summary>
		/// How far she rises and falls as she flies, in meters, and how many times a second
		/// </summary>
		internal const float BobHeight = 0.8f;
		internal const float BobRate = 0.4f;

		/// <summary>
		/// The child of the intro valkyrie with her animator, armature and body, and the bone under her right foot her
		/// talon holds what she grabs by (see ValkyrieGrab)
		/// </summary>
		private const string ModelName = "valkyrie2";
		private const string TalonName = "Attach";

		/// <summary>
		/// Which time she sets out, from 0, that she swoops down on the Viking sitting by the fire with Viking Villages
		/// installed - the fourth
		/// </summary>
		internal const int SwoopFlight = 3;

		/// <summary>
		/// How far above where the Viking sits her talon reaches for them, about at their head, how much higher than she
		/// started she climbs away with them, as a share of how far she flies across, and how many stretches each half of
		/// her swoop is made of
		/// </summary>
		internal const float GrabHeight = 1.4f;
		internal const float SwoopRise = 0.25f;
		internal const int SwoopSamples = 24;

		/// <summary>
		/// How far below her talon what she carries hangs when it has no capsule to measure, in meters
		/// </summary>
		private const float DefaultHang = 1.8f;

		/// <summary>
		/// When she next sets out across the main menu, or -1 while it doesn't show, and how many times she's set out
		/// since it started showing
		/// </summary>
		private static float nextAt = -1f;
		private static int flights;

		/// <summary>
		/// The intro valkyrie, held loaded while she flies
		/// </summary>
		private static SoftReference<GameObject> intro;
		private static bool loaded;

		/// <summary>
		/// The valkyrie flying across, the points she flies along, and when she set out
		/// </summary>
		private static GameObject flier;
		private static List<Vector3> route = new List<Vector3>();
		private static float startedAt;

		/// <summary>
		/// Her talon, how far along her way she grabs the main menu's Viking, or -1 when she doesn't, the Viking she
		/// carries, and how far below her talon they hang, in meters
		/// </summary>
		private static Transform talon;
		private static float grabAt = -1f;
		private static GameObject carried;
		private static float hang;

		/// <summary>
		/// Her color's index in ValkyrieColors, or -1 until she first flies and while the player is in a world
		/// </summary>
		private static int color = -1;

		/// <summary>
		/// Her renderers' own materials, for coloring her
		/// </summary>
		private static readonly Dictionary<Renderer, Material[]> originals = new Dictionary<Renderer, Material[]>();

		/// <summary>
		/// Sends her across once the main menu has shown for Delay seconds, and again Interval seconds after each time
		/// she's flown out of view, and moves her along while she flies - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			Fly();
			FejdStartup menu = FejdStartup.instance;
			if (menu == null)
			{
				color = -1;
			}
			if (menu == null || menu.m_mainMenu == null || !menu.m_mainMenu.activeInHierarchy)
			{
				nextAt = -1f;
				flights = 0;
				return;
			}
			if (nextAt < 0f)
			{
				nextAt = Time.time + Delay;
			}
			// The wait for the next starts again every frame she's flying, so it runs from when she's out of view
			if (loaded)
			{
				nextAt = Time.time + Interval;
				return;
			}
			if (Time.time < nextAt)
			{
				return;
			}
			nextAt = Time.time + Interval;
			Launch(menu, LeftToRight(flights), flights == SwoopFlight);
			flights++;
		}

		/// <summary>
		/// Checks which way she flies across the main menu - from right to left the first time, then back the other way
		/// each time after
		/// </summary>
		/// <param name="flight">Which time she sets out, from 0</param>
		/// <returns>True when she flies from left to right</returns>
		internal static bool LeftToRight(int flight)
		{
			return(flight % 2 == 1);
		}

		/// <summary>
		/// Takes her away, whether she's flying or not, along with the Viking she carries
		/// </summary>
		public static void Stop()
		{
			Land();
			if (carried != null)
			{
				Object.Destroy(carried);
			}
			carried = null;
		}

		/// <summary>
		/// Takes her away once she's out of view, keeping the Viking she carries hidden for her next pass
		/// </summary>
		private static void Land()
		{
			if (flier != null)
			{
				Object.Destroy(flier);
			}
			if (carried != null)
			{
				carried.SetActive(false);
			}
			flier = null;
			talon = null;
			grabAt = -1f;
			originals.Clear();
			if (loaded)
			{
				intro.Release();
				loaded = false;
			}
		}

		/// <summary>
		/// Sets her flying across the main menu's camera view - loading the intro valkyrie through the menu's player
		/// prefab, making a copy of her model and coloring it
		/// </summary>
		/// <param name="menu">The main menu</param>
		/// <param name="leftToRight">True to fly from the left of the view to its right</param>
		/// <param name="swoop">True to swoop down on the Viking sitting by the fire, when Viking Villages has one there</param>
		private static void Launch(FejdStartup menu, bool leftToRight, bool swoop)
		{
			Transform marker = menu.m_cameraMarkerMain;
			Camera camera = ((menu.m_mainCamera != null) ? menu.m_mainCamera.GetComponentInChildren<Camera>() : null);
			Player player = ((menu.m_playerPrefab != null) ? menu.m_playerPrefab.GetComponent<Player>() : null);
			if (marker == null || camera == null || player == null)
			{
				return;
			}
			Land();
			intro = player.m_valkyrie;
			if (intro.Load() != LoadResult.Succeeded || intro.Asset == null)
			{
				Plugin.Log.LogWarning("The intro valkyrie's asset didn't load for the main menu");
				return;
			}
			loaded = true;
			Transform model = intro.Asset.transform.Find(ModelName);
			if (model == null)
			{
				Land();
				return;
			}
			flier = new GameObject("MenuValkyrie");
			flier.transform.localScale = intro.Asset.transform.localScale;
			Object.Instantiate(model.gameObject, flier.transform, false);
			if (color < 0)
			{
				color = Random.Range(0, ValkyrieColors.Names.Length);
			}
			ValkyrieColors.Apply(flier.transform, originals, color);
			Transform found = Utils.FindChild(flier.transform, TalonName);
			talon = ((found != null) ? found : flier.transform);
			GameObject viking = (swoop ? VillageLink.MenuViking() : null);
			if (viking != null)
			{
				// Her middle comes down as far above the Viking's head as her talon hangs below it, so her talon reaches them
				Vector3 grab = viking.transform.position + Vector3.up * (GrabHeight + Mathf.Max(0f, flier.transform.position.y - talon.position.y));
				float depth = Vector3.Dot(grab - marker.position, marker.forward);
				Path(marker.position, marker.forward, marker.right, marker.up, camera.fieldOfView, camera.aspect, leftToRight, depth, out Vector3 start, out Vector3 end);
				route = Swoop(start, grab, end + marker.up * (end - start).magnitude * SwoopRise, SwoopSamples);
				grabAt = Length(route, SwoopSamples);
			}
			else
			{
				Path(marker.position, marker.forward, marker.right, marker.up, camera.fieldOfView, camera.aspect, leftToRight, out Vector3 start, out Vector3 end);
				route = new List<Vector3> { start, end };
				grabAt = -1f;
			}
			// Once she's carried the Viking off, she carries them on every pass after
			if (carried != null)
			{
				carried.SetActive(true);
			}
			startedAt = Time.time;
			Fly();
		}

		/// <summary>
		/// Moves her along her way, facing it - bobbing as she flies across, or swooping down on the main menu's Viking,
		/// grabbing them as she reaches them and carrying them hanging from her talon - and takes her away once she's
		/// past the view, keeping the Viking for her next pass, or everything once her model was destroyed with the main
		/// menu's scene
		/// </summary>
		private static void Fly()
		{
			if (!loaded)
			{
				return;
			}
			if (flier == null)
			{
				Stop();
				return;
			}
			float time = Time.time - startedAt;
			float along = time * Speed;
			if (along >= Length(route, route.Count - 1))
			{
				Land();
				return;
			}
			Vector3 at = Along(route, along, out Vector3 way);
			flier.transform.position = at + Vector3.up * ((grabAt < 0f) ? Bob(time) : 0f);
			flier.transform.rotation = Quaternion.LookRotation(way);
			if (grabAt >= 0f && along >= grabAt && carried == null)
			{
				Grab();
			}
			Carry(way);
		}

		/// <summary>
		/// Takes the main menu's Viking from Viking Villages as her talon reaches them, noting how far they hang below it
		/// - from their head, as a creature she grabs hangs (see ValkyrieCarried)
		/// </summary>
		private static void Grab()
		{
			grabAt = -1f;
			carried = VillageLink.TakeMenuViking();
			if (carried == null)
			{
				return;
			}
			CapsuleCollider capsule = carried.GetComponent<CapsuleCollider>();
			hang = ((capsule != null) ? capsule.height * carried.transform.lossyScale.y : DefaultHang);
		}

		/// <summary>
		/// Hangs the Viking she's carrying from her talon, facing the way she flies
		/// </summary>
		/// <param name="way">The way she flies</param>
		private static void Carry(Vector3 way)
		{
			if (carried == null)
			{
				return;
			}
			Vector3 level = new Vector3(way.x, 0f, way.z);
			carried.transform.position = talon.position + Vector3.down * hang;
			if (level.sqrMagnitude > 0.0001f)
			{
				carried.transform.rotation = Quaternion.LookRotation(level);
			}
		}

		/// <summary>
		/// Works out a swoop down on a point and back up - a smooth curve from where she starts diving down to the point,
		/// level as she passes it, then climbing away to where she ends - as points along it, the point itself at index
		/// samples
		/// </summary>
		/// <param name="start">Where she starts</param>
		/// <param name="grab">The point she swoops down on</param>
		/// <param name="end">Where she ends</param>
		/// <param name="samples">How many stretches each half of the curve is made of</param>
		/// <returns>The points, 2 x samples + 1 of them</returns>
		internal static List<Vector3> Swoop(Vector3 start, Vector3 grab, Vector3 end, int samples)
		{
			Vector3 level = end - start;
			level.y = 0f;
			level = ((level.sqrMagnitude > 0.0001f) ? level.normalized : Vector3.forward);
			Vector3 down = grab - start;
			Vector3 up = end - grab;
			List<Vector3> points = new List<Vector3>();
			for (int i = 0; i <= samples; i++)
			{
				points.Add(Hermite(start, down, grab, level * down.magnitude, i / (float)samples));
			}
			for (int i = 1; i <= samples; i++)
			{
				points.Add(Hermite(grab, level * up.magnitude, end, up, i / (float)samples));
			}
			return(points);
		}

		/// <summary>
		/// Gets a point along a cubic Hermite curve
		/// </summary>
		/// <param name="from">Where it starts</param>
		/// <param name="fromWay">Its way and speed as it starts</param>
		/// <param name="to">Where it ends</param>
		/// <param name="toWay">Its way and speed as it ends</param>
		/// <param name="t">How far along it, from 0 to 1</param>
		/// <returns>The point</returns>
		internal static Vector3 Hermite(Vector3 from, Vector3 fromWay, Vector3 to, Vector3 toWay, float t)
		{
			float t2 = t * t;
			float t3 = t2 * t;
			return(from * (2f * t3 - 3f * t2 + 1f) + fromWay * (t3 - 2f * t2 + t) + to * (-2f * t3 + 3f * t2) + toWay * (t3 - t2));
		}

		/// <summary>
		/// Gets how far it is along a run of points to one of them
		/// </summary>
		/// <param name="points">The points</param>
		/// <param name="index">The point's index</param>
		/// <returns>The distance, in meters</returns>
		internal static float Length(List<Vector3> points, int index)
		{
			float length = 0f;
			for (int i = 1; i <= index && i < points.Count; i++)
			{
				length += Vector3.Distance(points[i - 1], points[i]);
			}
			return(length);
		}

		/// <summary>
		/// Gets the point a distance along a run of points, and the way the run goes there
		/// </summary>
		/// <param name="points">The points, at least 2</param>
		/// <param name="distance">How far along, in meters</param>
		/// <param name="way">Set to the way the run goes there, its length 1</param>
		/// <returns>The point, the last one when the distance reaches past it</returns>
		internal static Vector3 Along(List<Vector3> points, float distance, out Vector3 way)
		{
			way = Vector3.forward;
			for (int i = 1; i < points.Count; i++)
			{
				Vector3 stretch = points[i] - points[i - 1];
				float length = stretch.magnitude;
				if (length < 0.0001f)
				{
					continue;
				}
				way = stretch / length;
				if (distance <= length || i == points.Count - 1)
				{
					return(points[i - 1] + way * Mathf.Min(distance, length));
				}
				distance -= length;
			}
			return(points[points.Count - 1]);
		}

		/// <summary>
		/// Works out how far she's risen or fallen from her way as she flies
		/// </summary>
		/// <param name="time">How long she's been flying, in seconds</param>
		/// <returns>How far up, in meters</returns>
		internal static float Bob(float time)
		{
			return(Mathf.Sin(time * BobRate * 2f * Mathf.PI) * BobHeight);
		}

		/// <summary>
		/// Works out where she flies from and to - Distance in front of the camera, Height of the way up its view, from
		/// Margin past one side of the view to Margin past the other, climbing Climb of its half height as she goes
		/// </summary>
		/// <param name="camera">Where the camera stands</param>
		/// <param name="forward">The way it faces</param>
		/// <param name="right">Its right</param>
		/// <param name="up">Its up</param>
		/// <param name="fieldOfView">Its view's height, in degrees</param>
		/// <param name="aspect">Its view's width over its height</param>
		/// <param name="leftToRight">True to fly from the left of the view to its right</param>
		/// <param name="start">Set to where she starts</param>
		/// <param name="end">Set to where she ends</param>
		internal static void Path(Vector3 camera, Vector3 forward, Vector3 right, Vector3 up, float fieldOfView, float aspect, bool leftToRight, out Vector3 start, out Vector3 end)
		{
			Path(camera, forward, right, up, fieldOfView, aspect, leftToRight, Distance, out start, out end);
		}

		/// <summary>
		/// Works out where she flies from and to at a distance in front of the camera - Height of the way up its view,
		/// from Margin past one side of the view to Margin past the other, climbing Climb of its half height as she goes
		/// </summary>
		/// <param name="camera">Where the camera stands</param>
		/// <param name="forward">The way it faces</param>
		/// <param name="right">Its right</param>
		/// <param name="up">Its up</param>
		/// <param name="fieldOfView">Its view's height, in degrees</param>
		/// <param name="aspect">Its view's width over its height</param>
		/// <param name="leftToRight">True to fly from the left of the view to its right</param>
		/// <param name="distance">How far in front of the camera, in meters</param>
		/// <param name="start">Set to where she starts</param>
		/// <param name="end">Set to where she ends</param>
		internal static void Path(Vector3 camera, Vector3 forward, Vector3 right, Vector3 up, float fieldOfView, float aspect, bool leftToRight, float distance, out Vector3 start, out Vector3 end)
		{
			float halfHeight = distance * Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
			float halfWidth = halfHeight * aspect + Margin;
			Vector3 middle = camera + forward * distance + up * (halfHeight * Height);
			Vector3 across = right * (leftToRight ? halfWidth : -halfWidth);
			Vector3 climb = up * (halfHeight * Climb * 0.5f);
			start = middle - across - climb;
			end = middle + across + climb;
		}
	}
}
