using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Kriona.Shared
{
	/// <summary>
	/// Drops other mods' patches that ask for the result of a method that returns nothing, like FarmGrid 0.5.0's of
	/// Player.PlacePiece
	/// </summary>
	/// <remarks>
	/// Harmony notes a patch as registered before it builds the patched method, and leaves it registered when that fails.
	/// It builds the method from every registered patch each time one is added or removed, so a single broken one makes
	/// patching and unpatching the method fail for every mod, and takes away the patches that worked. A patch like this
	/// can never run, so nothing is lost by dropping it, and the method is built again with all the others
	/// </remarks>
	internal static class BrokenPatches
	{
		/// <summary>
		/// The parameter a patch asks for its method's result with
		/// </summary>
		private const string ResultParameter = "__result";

		/// <summary>
		/// Drops every such patch registered so far, naming the mod it came from in the log
		/// </summary>
		public static void Drop()
		{
			foreach (MethodBase original in Harmony.GetAllPatchedMethods().ToList())
			{
				Patches patches = Harmony.GetPatchInfo(original);
				if (patches == null || !ReturnsNothing(original))
				{
					continue;
				}
				foreach (Patch patch in patches.Prefixes.Concat(patches.Postfixes).Concat(patches.Finalizers))
				{
					DropIfBroken(original, patch);
				}
			}
		}

		/// <summary>
		/// Drops a patch when it asks for a result its method doesn't have
		/// </summary>
		/// <param name="original">The method patched</param>
		/// <param name="patch">The patch</param>
		private static void DropIfBroken(MethodBase original, Patch patch)
		{
			try
			{
				if (!AsksForMissingResult(original, patch.PatchMethod))
				{
					return;
				}
				Debug.LogWarning("Dropped a broken patch of " + original.DeclaringType + "." + original.Name + " by " + patch.owner + ", which kept other mods from patching it - it asks for a result the method doesn't return, so it could never run");
				new Harmony(patch.owner).Unpatch(original, patch.PatchMethod);
			}
			catch (Exception e)
			{
				// The patch is off Harmony's list even when building the method again fails, as it does until the last
				// broken patch of the method is dropped
				Debug.LogWarning("Couldn't build " + original.DeclaringType + "." + original.Name + " again while dropping a patch by " + patch.owner + " - " + e.GetBaseException().Message);
			}
		}

		/// <summary>
		/// Checks whether a patch asks for the result of a method that returns nothing, which Harmony can't build
		/// </summary>
		/// <param name="original">The method patched</param>
		/// <param name="patch">The patch's method</param>
		/// <returns>True when it does</returns>
		internal static bool AsksForMissingResult(MethodBase original, MethodInfo patch)
		{
			return(ReturnsNothing(original) && patch.GetParameters().Any(parameter => parameter.Name == ResultParameter));
		}

		/// <summary>
		/// Checks whether a method returns nothing, as constructors do too
		/// </summary>
		/// <param name="method">The method</param>
		/// <returns>True when it returns nothing</returns>
		private static bool ReturnsNothing(MethodBase method)
		{
			return(AccessTools.GetReturnedType(method) == typeof(void));
		}
	}
}
