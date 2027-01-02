using System;
using BepInEx.Configuration;
using UnityEngine;

namespace KrionaDevTools
{
	/// <summary>
	/// Makes the smoke that hides a piece as it's built or repaired easier to see through
	/// </summary>
	internal static class BuildSmoke
	{
		/// <summary>
		/// What the names of the game's effects for placing a piece start with, like vfx_Place_wood_wall
		/// </summary>
		private const string EffectPrefix = "vfx_Place_";

		/// <summary>
		/// What the name of the smoke's material starts with, which tells it from the pebbles and rocks some of the effects
		/// also throw up
		/// </summary>
		private const string SmokeMaterial = "build_fog";

		/// <summary>
		/// How see-through the smoke is, from 0 for the game's own to 100 for none
		/// </summary>
		internal static ConfigEntry<int> Transparency;

		/// <summary>
		/// Binds the setting
		/// </summary>
		/// <param name="config">The plugin's config file</param>
		internal static void Bind(ConfigFile config)
		{
			Transparency = config.Bind("Building", "BuildSmokeTransparency", 90, new ConfigDescription("How transparent the smoke that appears when you build or repair a piece is, as a percentage - 0 is the game's normal smoke and 100 hides it", new AcceptableValueRange<int>(0, 100)));
		}

		/// <summary>
		/// Fades the smoke of an effect that has just been created, before it gives off any, when it's one for placing a
		/// piece
		/// </summary>
		/// <param name="effect">The effect</param>
		internal static void Fade(GameObject effect)
		{
			int transparency = Transparency.Value;
			if (transparency <= 0 || !IsPlaceEffect(effect.name))
			{
				return;
			}
			foreach (ParticleSystemRenderer renderer in effect.GetComponentsInChildren<ParticleSystemRenderer>(true))
			{
				Material material = renderer.sharedMaterial;
				if (material == null || !material.name.StartsWith(SmokeMaterial, StringComparison.Ordinal))
				{
					continue;
				}
				ParticleSystem.MainModule main = renderer.GetComponent<ParticleSystem>().main;
				ParticleSystem.MinMaxGradient color = main.startColor;
				// The game's smoke picks between two colors, and only these modes use the fixed colors
				if (color.mode == ParticleSystemGradientMode.Color || color.mode == ParticleSystemGradientMode.TwoColors)
				{
					color.colorMin = Faded(color.colorMin, transparency);
					color.colorMax = Faded(color.colorMax, transparency);
					main.startColor = color;
				}
			}
		}

		/// <summary>
		/// Whether an object is one of the game's effects for placing a piece
		/// </summary>
		/// <param name="name">The object's name</param>
		/// <returns>True when it is</returns>
		internal static bool IsPlaceEffect(string name)
		{
			return(name.StartsWith(EffectPrefix, StringComparison.Ordinal));
		}

		/// <summary>
		/// Makes a color more transparent
		/// </summary>
		/// <param name="color">The color</param>
		/// <param name="transparency">How much of its opacity to take away, from 0 to 100</param>
		/// <returns>The color with its alpha lowered</returns>
		internal static Color Faded(Color color, int transparency)
		{
			color.a *= 1f - Mathf.Clamp(transparency, 0, 100) / 100f;
			return(color);
		}
	}
}
