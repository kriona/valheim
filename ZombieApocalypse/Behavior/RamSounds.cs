using System.Collections.Generic;
using UnityEngine;

namespace ZombieApocalypse
{
	/// <summary>
	/// The sound a zombie animal (e.g., a deer or hare) makes as it rams - the boar's attack, since living ones never
	/// attack
	/// </summary>
	/// <remarks>
	/// Each kind of animal has its own copy of the boar's sound, whose closed caption names the animal rather than a boar.
	/// The sounds are networked like the boar's, so the client that owns the animal plays it for everyone
	/// </remarks>
	internal static class RamSounds
	{
		private const string SourcePrefab = "sfx_boar_attack";

		/// <summary>
		/// What goes before and after the animal's prefab in its sound's name
		/// </summary>
		private const string NameStart = "sfx_zombie_";
		private const string NameEnd = "_attack";

		/// <summary>
		/// The sounds' prefabs, by the prefab of the animal that makes them, kept across worlds
		/// </summary>
		private static readonly Dictionary<string, GameObject> sounds = new Dictionary<string, GameObject>();

		private static GameObject prefabHolder;

		/// <summary>
		/// Adds a sound to a world's prefabs for every animal in them, building it the first time
		/// </summary>
		/// <param name="scene">The world's ZNetScene, as it wakes</param>
		public static void Register(ZNetScene scene)
		{
			GameObject source = scene.GetPrefab(SourcePrefab);
			if (source == null || source.GetComponent<ZSFX>() == null)
			{
				Plugin.Log.LogWarning("Couldn't build the zombie animals' attack sounds - the " + SourcePrefab + " prefab is missing");
				return;
			}
			foreach (GameObject animal in scene.m_prefabs.ToArray())
			{
				if (animal == null || animal.GetComponent<AnimalAI>() == null || !animal.TryGetComponent(out Character character))
				{
					continue;
				}
				if (!sounds.TryGetValue(animal.name, out GameObject sound))
				{
					sound = Build(source, animal.name, character.m_name);
					sounds[animal.name] = sound;
				}
				int hash = sound.name.GetStableHashCode();
				if (!scene.m_namedPrefabs.ContainsKey(hash))
				{
					scene.m_prefabs.Add(sound);
					scene.m_namedPrefabs.Add(hash, sound);
				}
			}
		}

		/// <summary>
		/// Builds an animal's sound from the boar's, under an inactive object so it doesn't play
		/// </summary>
		/// <param name="source">The boar's sound</param>
		/// <param name="animal">The animal's prefab</param>
		/// <param name="caption">Who the closed caption says made the sound - the animal's name</param>
		/// <returns>The prefab</returns>
		private static GameObject Build(GameObject source, string animal, string caption)
		{
			if (prefabHolder == null)
			{
				prefabHolder = new GameObject("ZombieApocalypse ram sounds");
				prefabHolder.SetActive(false);
				Object.DontDestroyOnLoad(prefabHolder);
			}
			GameObject sound = Object.Instantiate(source, prefabHolder.transform, false);
			sound.name = NameStart + animal + NameEnd;
			ZSFX sfx = sound.GetComponent<ZSFX>();
			sfx.m_closedCaptionToken = caption;
			sfx.m_captionType = ClosedCaptions.CaptionType.Enemy;
			return(sound);
		}

		/// <summary>
		/// Lists the names of the sounds' prefabs, once a world has loaded
		/// </summary>
		/// <returns>The names</returns>
		public static IEnumerable<string> PrefabNames()
		{
			foreach (GameObject sound in sounds.Values)
			{
				yield return(sound.name);
			}
		}

		/// <summary>
		/// Plays an animal's sound for everyone near, if it has one
		/// </summary>
		/// <param name="character">The animal ramming</param>
		public static void Play(Character character)
		{
			if (sounds.TryGetValue(Utils.GetPrefabName(character.gameObject), out GameObject sound))
			{
				Object.Instantiate(sound, character.GetCenterPoint(), Quaternion.identity);
			}
		}
	}
}
