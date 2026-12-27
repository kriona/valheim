using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;

namespace KrionaDevTools
{
	/// <summary>
	/// With PlanBuild installed, lets its Blueprint Rune select the Deep North's petrified gammeltrolls and gold veins,
	/// so they can be saved in a blueprint
	/// </summary>
	/// <remarks>
	/// PlanBuild selects and saves only objects with a Piece, which these rocks don't have, so each one loaded is given
	/// one. It goes on the objects rather than their prefabs, since a location's trolls are first made from the
	/// location's own copies. PlanBuild's preview copies have no ZDO, so they're left alone, and placing one needs
	/// nothing from here - PlanBuild builds whatever prefab a blueprint names.
	///
	/// PlanBuild colors what's selected through WearNTear, which the rocks don't have either, so they're colored here
	///
	/// PlanBuild's circle takes in a piece when its middle is inside, but a troll's feet and arms reach far from its
	/// middle, so the circle takes in these rocks when it touches any part of them
	/// </remarks>
	internal static class PetrifiedPieces
	{
		/// <summary>
		/// The prefabs of the petrified gammeltrolls and of a gold vein - TrollFrost_Dead is what a gammeltroll turns to
		/// when it dies, which splits into TrollFrost_Frac once it's mined, as goldvein does into goldvein_frac, and the
		/// legs and arm are the world's own
		/// </summary>
		internal static readonly string[] Prefabs = { "TrollFrost_Dead", "TrollFrost_Frac", "TrollFrost_Frac_legs", "TrollFrost_Frac_arm", "goldvein", "goldvein_frac" };

		/// <summary>
		/// The prefabs' hashes, as their ZDOs hold them
		/// </summary>
		private static readonly HashSet<int> hashes = HashesOf(Prefabs);

		/// <summary>
		/// How much of the selection's color a rock glows with, as the game's own highlight does (see
		/// WearNTear.Highlight)
		/// </summary>
		private const float GlowShare = 0.4f;

		/// <summary>
		/// The rocks colored as selected
		/// </summary>
		private static readonly HashSet<GameObject> colored = new HashSet<GameObject>();

		/// <summary>
		/// How far above and below the middle of PlanBuild's circle rocks are looked for, in meters
		/// </summary>
		private const float CircleHeight = 100f;

		/// <summary>
		/// How often the rocks in PlanBuild's circle are looked for while it shows what it would capture, in seconds
		/// </summary>
		private const float PreviewInterval = 0.5f;

		/// <summary>
		/// How long a rock stays colored after it was last found in the circle, in seconds - longer than PreviewInterval,
		/// so it doesn't blink
		/// </summary>
		private const float PreviewTime = 0.6f;

		/// <summary>
		/// The rocks colored as what PlanBuild's circle would capture, leaving out those selected
		/// </summary>
		private static readonly HashSet<GameObject> previewed = new HashSet<GameObject>();

		/// <summary>
		/// When the rocks in the circle were last looked for
		/// </summary>
		private static float previewedAt = float.MinValue;

		/// <summary>
		/// Works out the hashes of prefabs' names
		/// </summary>
		/// <param name="names">The names</param>
		/// <returns>The hashes</returns>
		private static HashSet<int> HashesOf(string[] names)
		{
			HashSet<int> found = new HashSet<int>();
			foreach (string name in names)
			{
				found.Add(name.GetStableHashCode());
			}
			return(found);
		}

		/// <summary>
		/// Checks whether a prefab is a petrified gammeltroll's or a gold vein's
		/// </summary>
		/// <param name="hash">The hash of the prefab's name</param>
		/// <returns>True when it is</returns>
		internal static bool IsPetrified(int hash)
		{
			return(hashes.Contains(hash));
		}

		/// <summary>
		/// Checks whether an object in the world is a petrified gammeltroll or a gold vein
		/// </summary>
		/// <param name="target">The object, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsPetrified(GameObject target)
		{
			return(target != null && target.TryGetComponent(out ZNetView view) && view.IsValid() && IsPetrified(view.GetZDO().GetPrefab()));
		}

		/// <summary>
		/// Checks whether PlanBuild is installed
		/// </summary>
		/// <returns>True when it is</returns>
		public static bool HasPlanBuild()
		{
			return(Chainloader.PluginInfos.ContainsKey(PlanBuildReload.Guid));
		}

		/// <summary>
		/// Finds a method of PlanBuild's selection
		/// </summary>
		/// <param name="name">The method's name</param>
		/// <returns>The method, or null without a PlanBuild that has it</returns>
		public static MethodBase SelectionMethod(string name)
		{
			return(PlanBuildMethod("PlanBuild.Blueprints.Selection", name));
		}

		/// <summary>
		/// Finds a method of PlanBuild's
		/// </summary>
		/// <param name="typeName">The full name of the class it's in</param>
		/// <param name="name">The method's name</param>
		/// <returns>The method, or null without a PlanBuild that has it</returns>
		public static MethodBase PlanBuildMethod(string typeName, string name)
		{
			if (!Chainloader.PluginInfos.TryGetValue(PlanBuildReload.Guid, out BepInEx.PluginInfo info) || info.Instance == null)
			{
				return(null);
			}
			Type type = info.Instance.GetType().Assembly.GetType(typeName);
			return((type != null) ? AccessTools.Method(type, name) : null);
		}

		/// <summary>
		/// Finds the rocks with any part inside a circle on the ground
		/// </summary>
		/// <param name="center">The circle's middle</param>
		/// <param name="radius">Its radius, in meters</param>
		/// <returns>The rocks' pieces</returns>
		private static HashSet<Piece> InCircle(Vector3 center, float radius)
		{
			HashSet<Piece> found = new HashSet<Piece>();
			// The capsule's round ends lie beyond CircleHeight, so between them it's as wide as the circle
			Vector3 reach = Vector3.up * CircleHeight;
			foreach (Collider collider in Physics.OverlapCapsule(center - reach, center + reach, radius, LayerMask.GetMask("Default", "static_solid"), QueryTriggerInteraction.Ignore))
			{
				Piece piece = collider.GetComponentInParent<Piece>();
				if (piece != null && IsPetrified(piece.gameObject))
				{
					found.Add(piece);
				}
			}
			return(found);
		}

		/// <summary>
		/// Has PlanBuild's selection add or remove each rock with any part inside its circle
		/// </summary>
		/// <param name="selection">PlanBuild's selection</param>
		/// <param name="methodName">The selection's method to call with each rock's piece</param>
		/// <param name="center">The circle's middle</param>
		/// <param name="radius">Its radius, in meters</param>
		public static void SelectInCircle(object selection, string methodName, Vector3 center, float radius)
		{
			MethodBase method = SelectionMethod(methodName);
			if (method == null)
			{
				return;
			}
			foreach (Piece piece in InCircle(center, radius))
			{
				method.Invoke(selection, new object[] { piece });
			}
		}

		/// <summary>
		/// Colors the rocks PlanBuild's circle would capture for a moment, as PlanBuild does the building pieces in it
		/// </summary>
		/// <param name="center">The circle's middle</param>
		/// <param name="radius">Its radius, in meters</param>
		/// <param name="color">The color</param>
		public static void Preview(Vector3 center, float radius, Color color)
		{
			if (Time.time < previewedAt + PreviewInterval || MaterialMan.instance == null)
			{
				return;
			}
			ClearPreview();
			previewedAt = Time.time;
			foreach (Piece piece in InCircle(center, radius))
			{
				if (!colored.Contains(piece.gameObject))
				{
					previewed.Add(piece.gameObject);
					SetColor(piece.gameObject, color);
				}
			}
		}

		/// <summary>
		/// Takes the preview's colors away once PlanBuild stops showing what its circle would capture
		/// </summary>
		public static void Update()
		{
			if (previewed.Count > 0 && Time.time > previewedAt + PreviewTime)
			{
				ClearPreview();
			}
		}

		/// <summary>
		/// Takes the preview's colors away
		/// </summary>
		private static void ClearPreview()
		{
			foreach (GameObject target in previewed)
			{
				if (target != null)
				{
					ResetColor(target);
				}
			}
			previewed.Clear();
		}

		/// <summary>
		/// Gives an object a Piece when it's a petrified gammeltroll or a gold vein - one the hammer can't take down,
		/// monsters don't go for and vines don't climb
		/// </summary>
		/// <param name="target">The object</param>
		public static void Add(GameObject target)
		{
			if (!IsPetrified(target) || target.GetComponent<Piece>() != null)
			{
				return;
			}
			Piece piece = target.AddComponent<Piece>();
			piece.m_name = NameOf(target);
			piece.m_canBeRemoved = false;
			piece.m_primaryTarget = false;
			piece.m_randomTarget = false;
			piece.m_noVines = true;
		}

		/// <summary>
		/// Gets the name the game shows for a rock
		/// </summary>
		/// <param name="target">The rock</param>
		/// <returns>The name, or its prefab's when it shows none</returns>
		private static string NameOf(GameObject target)
		{
			string name = "";
			if (target.TryGetComponent(out MineRock5 rock))
			{
				name = rock.m_name;
			}
			else if (target.TryGetComponent(out HoverText hover))
			{
				name = hover.m_text;
			}
			return(string.IsNullOrEmpty(name) ? Utils.GetPrefabName(target) : name);
		}

		/// <summary>
		/// Gives every petrified gammeltroll and gold vein loaded a Piece, for those that loaded while the mod was off
		/// </summary>
		public static void AddAll()
		{
			if (!HasPlanBuild())
			{
				return;
			}
			foreach (GameObject target in Loaded())
			{
				Add(target);
			}
		}

		/// <summary>
		/// Takes away the pieces and colors given to the rocks, as the mod is turned off
		/// </summary>
		public static void RemoveAll()
		{
			ClearColors();
			ClearPreview();
			if (!HasPlanBuild())
			{
				return;
			}
			foreach (GameObject target in Loaded())
			{
				if (target.TryGetComponent(out Piece piece))
				{
					UnityEngine.Object.Destroy(piece);
				}
			}
		}

		/// <summary>
		/// Finds the petrified gammeltrolls and gold veins loaded
		/// </summary>
		/// <returns>Them, none outside a world</returns>
		private static List<GameObject> Loaded()
		{
			List<GameObject> found = new List<GameObject>();
			if (ZNetScene.instance == null)
			{
				return(found);
			}
			foreach (ZNetView view in ZNetScene.instance.m_instances.Values)
			{
				if (view != null && IsPetrified(view.gameObject))
				{
					found.Add(view.gameObject);
				}
			}
			return(found);
		}

		/// <summary>
		/// Colors a rock green while it's selected, as PlanBuild colors a building piece
		/// </summary>
		/// <param name="target">What PlanBuild shows as selected</param>
		public static void ColorSelected(GameObject target)
		{
			if (!IsPetrified(target) || MaterialMan.instance == null)
			{
				return;
			}
			previewed.Remove(target);
			colored.Add(target);
			SetColor(target, Color.green);
		}

		/// <summary>
		/// Colors an object and has it glow, as the game's own highlight does
		/// </summary>
		/// <param name="target">The object</param>
		/// <param name="color">The color</param>
		private static void SetColor(GameObject target, Color color)
		{
			MaterialMan.instance.SetValue(target, ShaderProps._EmissionColor, color * GlowShare);
			MaterialMan.instance.SetValue(target, ShaderProps._Color, color);
		}

		/// <summary>
		/// Takes a rock's color away once it isn't selected
		/// </summary>
		/// <param name="target">What was selected, or null when it isn't loaded</param>
		public static void ClearColor(GameObject target)
		{
			if (target != null && colored.Remove(target))
			{
				ResetColor(target);
			}
		}

		/// <summary>
		/// Takes every rock's color away
		/// </summary>
		public static void ClearColors()
		{
			foreach (GameObject target in colored)
			{
				if (target != null)
				{
					ResetColor(target);
				}
			}
			colored.Clear();
		}

		/// <summary>
		/// Puts an object's own colors back
		/// </summary>
		/// <param name="target">The object</param>
		private static void ResetColor(GameObject target)
		{
			if (MaterialMan.instance == null)
			{
				return;
			}
			MaterialMan.instance.ResetValue(target, ShaderProps._Color);
			MaterialMan.instance.ResetValue(target, ShaderProps._EmissionColor);
		}
	}
}
