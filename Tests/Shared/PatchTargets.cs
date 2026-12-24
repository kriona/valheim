using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace Kriona.Tests
{
	/// <summary>
	/// Finds the Harmony patch classes in a mod whose target Harmony can't find - a method that isn't there, or one
	/// that has overloads without the patch naming its parameters - which throws when the mod applies its patches,
	/// leaving every patch after it unapplied
	/// </summary>
	/// <remarks>
	/// It looks the way Harmony does (PatchTools.GetOriginalMethod, through AccessTools.DeclaredMethod and the like),
	/// with plain reflection, since AccessTools can't start up outside the game
	/// </remarks>
	internal static class PatchTargets
	{
		/// <summary>
		/// The members Harmony looks through - every one the class itself declares
		/// </summary>
		private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

		/// <summary>
		/// Lists the patch classes in an assembly whose target can't be found - leaving out those that pick their own
		/// (TargetMethod or TargetMethods)
		/// </summary>
		/// <param name="assembly">The mod's assembly</param>
		/// <returns>A line for each, naming the class and what went wrong</returns>
		public static List<string> Unresolved(Assembly assembly)
		{
			List<string> problems = new List<string>();
			foreach (Type type in TypesOf(assembly))
			{
				HarmonyMethod patch = Merged(type);
				if (patch == null || patch.declaringType == null || PicksOwnTarget(type))
				{
					continue;
				}
				try
				{
					if (Resolve(patch) == null)
					{
						problems.Add(type.FullName + ": no " + Describe(patch));
					}
				}
				catch (Exception exception)
				{
					problems.Add(type.FullName + ": " + Describe(patch) + " - " + exception.GetType().Name + ": " + exception.Message);
				}
			}
			return(problems);
		}

		/// <summary>
		/// Gets every type in an assembly that loads
		/// </summary>
		/// <param name="assembly">The assembly</param>
		/// <returns>The types</returns>
		private static IEnumerable<Type> TypesOf(Assembly assembly)
		{
			try
			{
				return(assembly.GetTypes());
			}
			catch (ReflectionTypeLoadException exception)
			{
				return(exception.Types.Where((Type type) => type != null));
			}
		}

		/// <summary>
		/// Merges a class's HarmonyPatch attributes, each filling in what the ones before it left out, as Harmony does
		/// </summary>
		/// <param name="type">The class</param>
		/// <returns>What they say together, or null when it has none</returns>
		private static HarmonyMethod Merged(Type type)
		{
			HarmonyMethod merged = null;
			foreach (HarmonyPatch attribute in type.GetCustomAttributes<HarmonyPatch>(false))
			{
				HarmonyMethod info = attribute.info;
				if (merged == null)
				{
					merged = new HarmonyMethod();
				}
				merged.declaringType = (info.declaringType ?? merged.declaringType);
				merged.methodName = (info.methodName ?? merged.methodName);
				merged.methodType = (info.methodType ?? merged.methodType);
				merged.argumentTypes = (info.argumentTypes ?? merged.argumentTypes);
			}
			return(merged);
		}

		/// <summary>
		/// Checks whether a patch class picks its own target through a TargetMethod or TargetMethods method
		/// </summary>
		/// <param name="type">The patch class</param>
		/// <returns>True when it does</returns>
		private static bool PicksOwnTarget(Type type)
		{
			return(type.GetMethods(Declared).Any((MethodInfo method) => method.Name == "TargetMethod" || method.Name == "TargetMethods"));
		}

		/// <summary>
		/// Finds a patch's target the way Harmony does for each kind of method - by name alone when the patch names no
		/// parameters, which throws when there's more than one
		/// </summary>
		/// <param name="patch">The patch's merged attributes</param>
		/// <returns>The target, or null when there's none</returns>
		private static MethodBase Resolve(HarmonyMethod patch)
		{
			Type type = patch.declaringType;
			switch (patch.methodType ?? MethodType.Normal)
			{
				case MethodType.Getter:
				{
					return(type.GetProperty(patch.methodName, Declared)?.GetGetMethod(true));
				}
				case MethodType.Setter:
				{
					return(type.GetProperty(patch.methodName, Declared)?.GetSetMethod(true));
				}
				case MethodType.Constructor:
				{
					return(type.GetConstructor(Declared & ~BindingFlags.Static, null, patch.argumentTypes ?? Type.EmptyTypes, null));
				}
				case MethodType.StaticConstructor:
				{
					return(type.TypeInitializer);
				}
				default:
				{
					if (patch.argumentTypes == null)
					{
						return(type.GetMethod(patch.methodName, Declared));
					}
					return(type.GetMethod(patch.methodName, Declared, null, patch.argumentTypes, null));
				}
			}
		}

		/// <summary>
		/// Describes a patch's target for a problem's line
		/// </summary>
		/// <param name="patch">The patch's merged attributes</param>
		/// <returns>The class and method, with the parameters it names</returns>
		private static string Describe(HarmonyMethod patch)
		{
			string parameters = ((patch.argumentTypes == null) ? "" : "(" + string.Join(", ", patch.argumentTypes.Select((Type type) => type.Name)) + ")");
			return(patch.declaringType.Name + "." + (patch.methodName ?? patch.methodType.ToString()) + parameters);
		}
	}
}
