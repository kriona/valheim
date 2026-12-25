using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Has PlanBuild save a Dvergr piece in a blueprint under its own prefab name rather than that of the game's piece
	/// it's drawn over, so the blueprint places the Dvergr piece (see BlueprintPlacing)
	/// </summary>
	/// <remarks>
	/// PlanBuild names each piece after the prefab its ZDO has, looked up in its Blueprint.Capture, and that lookup is
	/// what's replaced. A curved wall's two halves are placed together, so only the first is saved. PlanBuild isn't
	/// referenced - it's reached by reflection, and without it this does nothing
	/// </remarks>
	internal static class BlueprintCopy
	{
		/// <summary>
		/// PlanBuild's GUID, and the name a curved wall's second half is saved under until it's taken out
		/// </summary>
		internal const string PlanBuildGuid = "marcopogo.PlanBuild";
		private const string SecondHalfName = "DvergrBuildPieces second half";

		/// <summary>
		/// PlanBuild's method that saves the selected pieces, its blueprint's pieces and a piece's name, or null until found
		/// </summary>
		private static MethodInfo capture;
		private static FieldInfo entriesField;
		private static FieldInfo nameField;

		/// <summary>
		/// The object whose name marks a curved wall's second half
		/// </summary>
		private static GameObject secondHalf;

		/// <summary>
		/// Finds PlanBuild's method that saves the selected pieces
		/// </summary>
		/// <returns>The method, or null without a PlanBuild that has all this uses</returns>
		internal static MethodInfo Find()
		{
			if (capture != null)
			{
				return(capture);
			}
			if (!Chainloader.PluginInfos.TryGetValue(PlanBuildGuid, out PluginInfo info) || info.Instance == null)
			{
				return(null);
			}
			Assembly planBuild = info.Instance.GetType().Assembly;
			Type blueprint = planBuild.GetType("PlanBuild.Blueprints.Blueprint");
			Type entry = planBuild.GetType("PlanBuild.Blueprints.PieceEntry");
			MethodInfo found = ((blueprint != null) ? AccessTools.Method(blueprint, "Capture") : null);
			entriesField = ((blueprint != null) ? AccessTools.Field(blueprint, "PieceEntries") : null);
			nameField = ((entry != null) ? AccessTools.Field(entry, "name") : null);
			if (found == null || entriesField == null || nameField == null)
			{
				Plugin.Log.LogWarning("This version of PlanBuild saves blueprints another way - it copies Dvergr pieces as the game's wood pieces");
				return(null);
			}
			capture = found;
			return(capture);
		}

		/// <summary>
		/// Replaces the lookup of a piece's prefab by its ZDO's prefab hash with PrefabOf
		/// </summary>
		/// <param name="instructions">The method's instructions</param>
		/// <param name="replaced">Set to how many lookups were replaced</param>
		/// <returns>The instructions to run instead</returns>
		internal static List<CodeInstruction> Rename(IEnumerable<CodeInstruction> instructions, out int replaced)
		{
			replaced = 0;
			// Plain reflection, since Harmony's AccessTools doesn't run in the tests
			MethodInfo prefabOf = typeof(BlueprintCopy).GetMethod(nameof(PrefabOf), BindingFlags.Static | BindingFlags.NonPublic);
			List<CodeInstruction> code = new List<CodeInstruction>(instructions);
			for (int i = 1; i < code.Count; i++)
			{
				if (IsLookupByHash(code[i].operand as MethodInfo) && IsPrefabHash(code[i - 1].operand as FieldInfo))
				{
					// The ZDO stays on the stack in place of its hash, for PrefabOf to take
					code[i - 1].opcode = OpCodes.Nop;
					code[i - 1].operand = null;
					code[i].opcode = OpCodes.Call;
					code[i].operand = prefabOf;
					replaced++;
				}
			}
			return(code);
		}

		/// <summary>
		/// Checks whether a method is the game's lookup of a prefab by its hash
		/// </summary>
		/// <param name="method">The method, or null</param>
		/// <returns>True when it is</returns>
		private static bool IsLookupByHash(MethodInfo method)
		{
			if (method == null || method.DeclaringType != typeof(ZNetScene) || method.Name != nameof(ZNetScene.GetPrefab))
			{
				return(false);
			}
			return(method.GetParameters()[0].ParameterType == typeof(int));
		}

		/// <summary>
		/// Checks whether a field is a ZDO's prefab hash
		/// </summary>
		/// <param name="field">The field, or null</param>
		/// <returns>True when it is</returns>
		private static bool IsPrefabHash(FieldInfo field)
		{
			return(field != null && field.DeclaringType == typeof(ZDO) && field.Name == nameof(ZDO.m_prefab));
		}

		/// <summary>
		/// Finds the prefab a piece is saved in a blueprint as - a Dvergr piece's copy on the hammer, or the game's piece
		/// for any other
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="zdo">The piece's ZDO</param>
		/// <returns>The prefab, or an object marking a curved wall's second half</returns>
		internal static GameObject PrefabOf(ZNetScene scene, ZDO zdo)
		{
			GameObject dvergr = DvergrPieces.CopyOf(zdo, out int mirror);
			if (dvergr == null)
			{
				return(scene.GetPrefab(zdo.GetPrefab()));
			}
			if (mirror > 0)
			{
				return(dvergr);
			}
			if (secondHalf == null)
			{
				secondHalf = new GameObject(SecondHalfName);
				UnityEngine.Object.DontDestroyOnLoad(secondHalf);
			}
			return(secondHalf);
		}

		/// <summary>
		/// Takes the curved walls' second halves out of a blueprint just saved
		/// </summary>
		/// <param name="blueprint">PlanBuild's blueprint</param>
		internal static void DropSecondHalves(object blueprint)
		{
			Array entries = entriesField.GetValue(blueprint) as Array;
			if (entries != null)
			{
				entriesField.SetValue(blueprint, Without(entries, entry => entry != null && (string)nameField.GetValue(entry) == SecondHalfName));
			}
		}

		/// <summary>
		/// Leaves items out of an array whose type is only known as the game runs
		/// </summary>
		/// <param name="items">The array</param>
		/// <param name="dropped">Checks whether an item is left out</param>
		/// <returns>An array of the same type with the rest, in the same order</returns>
		internal static Array Without(Array items, Predicate<object> dropped)
		{
			List<object> kept = new List<object>();
			foreach (object item in items)
			{
				if (!dropped(item))
				{
					kept.Add(item);
				}
			}
			Array made = Array.CreateInstance(items.GetType().GetElementType(), kept.Count);
			for (int i = 0; i < kept.Count; i++)
			{
				made.SetValue(kept[i], i);
			}
			return(made);
		}
	}
}
