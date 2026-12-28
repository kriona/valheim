using BepInEx;
using FlightOfTheValkyrie;
using UnityEngine;

namespace ExampleValkyries
{
	/// <summary>
	/// An example of a mod that adds to Flight of the Valkyrie - a color, lines, a name and a kind of valkyrie, and a
	/// message as you get on one
	/// </summary>
	[BepInPlugin("example.ExampleValkyries", "Example Valkyries", "1.0.0")]
	[BepInDependency("kriona.FlightOfTheValkyrie", "1.0.0")]
	public class Plugin : BaseUnityPlugin
	{
		/// <summary>
		/// Adds everything as the game starts, before any world loads
		/// </summary>
		private void Awake()
		{
			ValkyrieApi.AddColor("example.teal", "teal", new Color32(0, 150, 140, 255));
			ValkyrieApi.AddNames("Alice");
			ValkyrieApi.AddLines(ValkyrieLine.Wave, "Clear skies.", "Well flown.");
			ValkyrieApi.AddLines(ValkyrieLine.WildIntroduction, "They call me {0}.");
			ValkyrieApi.AddKind("Example_StormValkyrie", MakeStormValkyrie);
			ValkyrieApi.Mounted += OnMounted;
		}

		/// <summary>
		/// Stops listening when the plugin unloads
		/// </summary>
		private void OnDestroy()
		{
			ValkyrieApi.Mounted -= OnMounted;
		}

		/// <summary>
		/// Makes a copy of the valkyrie's prefab into the storm valkyrie - larger, hardier, immune to lightning and
		/// glowing blue. In game, "spawn Example_StormValkyrie" spawns one
		/// </summary>
		/// <param name="prefab">The copy</param>
		private static void MakeStormValkyrie(GameObject prefab)
		{
			Humanoid body = prefab.GetComponent<Humanoid>();
			body.m_name = "Storm Valkyrie";
			body.m_health *= 1.5f;
			body.m_damageModifiers.m_lightning = HitData.DamageModifier.Immune;
			prefab.transform.localScale *= 1.2f;
			GameObject glow = new GameObject("StormGlow");
			glow.transform.SetParent(prefab.transform, false);
			glow.transform.localPosition = new Vector3(0f, 2f, 0f);
			Light light = glow.AddComponent<Light>();
			light.color = new Color(0.4f, 0.6f, 1f);
			light.range = 8f;
			light.intensity = 1.5f;
		}

		/// <summary>
		/// Wishes the player well as they get on a valkyrie
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <param name="player">Her rider</param>
		private static void OnMounted(Character valkyrie, Player player)
		{
			player.Message(MessageHud.MessageType.TopLeft, "Fly well");
		}
	}
}
