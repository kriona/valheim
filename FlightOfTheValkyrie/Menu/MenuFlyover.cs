using System.Collections.Generic;
using SoftReferenceableAssets;
using UnityEngine;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// A valkyrie flying across the main menu's scene once it has shown for Delay seconds, and again each time Interval
	/// seconds after the last one has flown out of view - the model of the valkyrie that brings players to the world, which a valkyrie wears (see
	/// ValkyriePrefab), in one of her colors at random (see ValkyrieColors), flapping as she flies past in front of the
	/// menu's camera, first from right to left, then back the other way each time (see LeftToRight). The world's prefabs
	/// a valkyrie is built from aren't loaded on the main menu, so she's the model alone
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
		/// The child of the intro valkyrie with her animator, armature and body
		/// </summary>
		private const string ModelName = "valkyrie2";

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
		/// The valkyrie flying across, where she flies from and to, and when she set out
		/// </summary>
		private static GameObject flier;
		private static Vector3 from;
		private static Vector3 to;
		private static float startedAt;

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
			Launch(menu, LeftToRight(flights));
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
		/// Takes her away, whether she's flying or not
		/// </summary>
		public static void Stop()
		{
			if (flier != null)
			{
				Object.Destroy(flier);
			}
			flier = null;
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
		private static void Launch(FejdStartup menu, bool leftToRight)
		{
			Transform marker = menu.m_cameraMarkerMain;
			Camera camera = ((menu.m_mainCamera != null) ? menu.m_mainCamera.GetComponentInChildren<Camera>() : null);
			Player player = ((menu.m_playerPrefab != null) ? menu.m_playerPrefab.GetComponent<Player>() : null);
			if (marker == null || camera == null || player == null)
			{
				return;
			}
			Stop();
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
				Stop();
				return;
			}
			Path(marker.position, marker.forward, marker.right, marker.up, camera.fieldOfView, camera.aspect, leftToRight, out from, out to);
			flier = new GameObject("MenuValkyrie");
			flier.transform.localScale = intro.Asset.transform.localScale;
			Object.Instantiate(model.gameObject, flier.transform, false);
			ValkyrieColors.Apply(flier.transform, originals, Random.Range(0, ValkyrieColors.Names.Length));
			startedAt = Time.time;
			Fly();
		}

		/// <summary>
		/// Moves her along her way, facing it and bobbing as she flies, and takes her away once she's past the view or
		/// her model was destroyed with the main menu's scene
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
			float length = Vector3.Distance(from, to);
			float along = (Time.time - startedAt) * Speed;
			if (along >= length)
			{
				Stop();
				return;
			}
			Vector3 way = (to - from) / length;
			flier.transform.position = Vector3.Lerp(from, to, along / length) + Vector3.up * Bob(Time.time - startedAt);
			flier.transform.rotation = Quaternion.LookRotation(way);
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
			float halfHeight = Distance * Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
			float halfWidth = halfHeight * aspect + Margin;
			Vector3 middle = camera + forward * Distance + up * (halfHeight * Height);
			Vector3 across = right * (leftToRight ? halfWidth : -halfWidth);
			Vector3 climb = up * (halfHeight * Climb * 0.5f);
			start = middle - across - climb;
			end = middle + across + climb;
		}
	}
}
