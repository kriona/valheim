using System;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using UnityEngine;

namespace CreatureMarker
{
	/// <summary>
	/// Asks Viking Villages, when it's installed, whether a creature is one of its living Vikings standing inside one of
	/// its cities, through its Link class's IsViking and InCity - found by reflection, so Creature Marker runs the same
	/// without it or with a version that doesn't have them
	/// </summary>
	internal static class CityVikings
	{
		private const string Guid = "kriona.VikingVillages";
		private const string LinkType = "VikingVillages.Link";

		/// <summary>
		/// Whether Viking Villages has been looked for, and its IsViking and InCity, each null without it
		/// </summary>
		private static bool looked;
		private static Func<Character, bool> isViking;
		private static Func<Vector3, bool> inCity;

		/// <summary>
		/// Checks whether a creature is a Viking Villages Viking inside a city
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>True when it is, false when it isn't or Viking Villages can't say</returns>
		public static bool InCity(Character character)
		{
			Find();
			return(isViking != null && inCity != null && isViking(character) && inCity(character.transform.position));
		}

		/// <summary>
		/// Looks for Viking Villages' IsViking and InCity the first time they're asked for once a world is loaded, when
		/// every plugin has loaded
		/// </summary>
		private static void Find()
		{
			if (looked || ZNet.instance == null)
			{
				return;
			}
			looked = true;
			if (!Chainloader.PluginInfos.TryGetValue(Guid, out PluginInfo info) || info.Instance == null)
			{
				return;
			}
			Type link = info.Instance.GetType().Assembly.GetType(LinkType);
			isViking = Bind<Func<Character, bool>>(link, "IsViking", typeof(Character));
			inCity = Bind<Func<Vector3, bool>>(link, "InCity", typeof(Vector3));
		}

		/// <summary>
		/// Finds one of the Link class's methods that takes one parameter and returns a bool
		/// </summary>
		/// <typeparam name="TDelegate">The delegate to bind it as</typeparam>
		/// <param name="link">The Link class, or null</param>
		/// <param name="name">The method's name</param>
		/// <param name="parameter">Its parameter's type</param>
		/// <returns>The method, or null when there's none</returns>
		private static TDelegate Bind<TDelegate>(Type link, string name, Type parameter) where TDelegate : Delegate
		{
			MethodInfo method = link?.GetMethod(name, BindingFlags.Public | BindingFlags.Static, null, new[] { parameter }, null);
			if (method == null || method.ReturnType != typeof(bool))
			{
				return(null);
			}
			return((TDelegate)Delegate.CreateDelegate(typeof(TDelegate), method, false));
		}
	}
}
