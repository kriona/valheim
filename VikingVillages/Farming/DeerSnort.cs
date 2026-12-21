using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The snort a village's deer makes in place of every sound of its own - idle, alerted, hit and dying - and as it's
	/// petted, where it would otherwise borrow the boar's grunt. It's "Deer Snort" by Dragon Studio via Pixabay, carried
	/// in the DLL, and plays from a copy of the deer's own idle sound, registered with the world's prefabs so every
	/// client hears it
	/// </summary>
	internal static class DeerSnort
	{
		/// <summary>
		/// The deer's prefab, and its idle sound the snort's prefab is copied from
		/// </summary>
		private const string DeerPrefab = "Deer";
		private const string SourcePrefab = "sfx_deer_idle";

		/// <summary>
		/// The snort's prefab
		/// </summary>
		public const string PrefabName = "vv_sfx_deer_snort";
		private static readonly int PrefabHash = PrefabName.GetStableHashCode();

		/// <summary>
		/// The snort's name in the DLL (see VikingVillages.csproj)
		/// </summary>
		private const string SoundName = "Farming/Sounds/deer_pet.wav";

		/// <summary>
		/// The range the snort's pitch is picked from each time it plays, and its volume
		/// </summary>
		private const float MinPitch = 0.95f;
		private const float MaxPitch = 1.05f;
		private const float Volume = 0.7f;

		/// <summary>
		/// How long a petted deer's hearts and snort are kept before they're removed, in seconds, since they aren't
		/// networked
		/// </summary>
		private const float PetLifetime = 5f;

		/// <summary>
		/// The snort's prefab, kept across worlds under an inactive object so its network view never wakes
		/// </summary>
		private static GameObject prefab;
		private static GameObject prefabHolder;

		/// <summary>
		/// Checks whether an animal is a deer
		/// </summary>
		/// <param name="animal">The animal</param>
		/// <returns>True for a deer</returns>
		internal static bool IsDeer(GameObject animal)
		{
			return(animal != null && Utils.GetPrefabName(animal) == DeerPrefab);
		}

		/// <summary>
		/// Adds the snort's prefab to a world's prefabs, building it the first time, with its sounds kept out of the
		/// world while the mod is turned off (see HiddenPrefabs)
		/// </summary>
		/// <param name="scene">The world's ZNetScene, as it wakes</param>
		public static void Register(ZNetScene scene)
		{
			if (scene.m_namedPrefabs.ContainsKey(PrefabHash))
			{
				return;
			}
			if (prefab == null)
			{
				prefab = Build(scene);
				if (prefab == null)
				{
					return;
				}
			}
			scene.m_prefabs.Add(prefab);
			scene.m_namedPrefabs.Add(PrefabHash, prefab);			HiddenPrefabs.Hide(Plugin.PluginGuid, PrefabName);
		}

		/// <summary>
		/// Builds the snort's prefab from the deer's idle sound, playing the snort in place of its grunts
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <returns>The prefab, or null when the idle sound or the snort is missing</returns>
		private static GameObject Build(ZNetScene scene)
		{
			GameObject source = scene.GetPrefab(SourcePrefab);
			AudioClip clip = Clip();
			if (source == null || source.GetComponent<ZSFX>() == null || clip == null)
			{
				Plugin.Log.LogWarning("Village deer keep their own sounds - " + ((clip == null) ? "the snort" : SourcePrefab) + " is missing");
				return(null);
			}
			if (prefabHolder == null)
			{
				prefabHolder = new GameObject("VikingVillages deer snort");
				prefabHolder.SetActive(false);
				Object.DontDestroyOnLoad(prefabHolder);
			}
			GameObject built = Object.Instantiate(source, prefabHolder.transform, false);
			built.name = PrefabName;
			ZSFX sound = built.GetComponent<ZSFX>();
			sound.m_audioClips = new AudioClip[] { clip };
			sound.m_minPitch = MinPitch;
			sound.m_maxPitch = MaxPitch;
			sound.m_minVol = Volume;
			sound.m_maxVol = Volume;
			sound.m_secondaryCaptionToken = "";
			return(built);
		}

		/// <summary>
		/// Reads the snort from the DLL, kept from being unloaded with the world's unused assets
		/// </summary>
		/// <returns>The snort, or null when it's missing or can't be read</returns>
		private static AudioClip Clip()
		{
			WavData wav;
			using (System.IO.Stream stream = typeof(Plugin).Assembly.GetManifestResourceStream(SoundName))
			{
				if (stream == null)
				{
					return(null);
				}
				using (System.IO.MemoryStream memory = new System.IO.MemoryStream())
				{
					stream.CopyTo(memory);
					wav = WavData.Read(memory.ToArray());
				}
			}
			if (wav == null)
			{
				Plugin.Log.LogWarning("Can't read the sound " + SoundName + " in the DLL");
				return(null);
			}
			AudioClip clip = AudioClip.Create(SoundName, wav.Samples.Length / wav.Channels, wav.Channels, wav.Rate, false);
			clip.SetData(wav.Samples, 0);
			clip.hideFlags = HideFlags.DontUnloadUnusedAsset;
			return(clip);
		}

		/// <summary>
		/// Gives a village's deer the snort in place of each of its own sounds, keeping the rest of its effects, like
		/// its blood as it's hit
		/// </summary>
		/// <param name="deer">The deer</param>
		public static void Use(Character deer)
		{
			BaseAI ai = deer.GetBaseAI();
			if (prefab == null || ai == null || Uses(ai.m_idleSound))
			{
				return;
			}
			Swap(ai.m_idleSound);
			Swap(ai.m_alertedEffects);
			Swap(deer.m_hitEffects);
			Swap(deer.m_deathEffects);
		}

		/// <summary>
		/// Gives a deer its own sounds back, as its prefab has them, for when the mod is turned off
		/// </summary>
		/// <param name="deer">The deer</param>
		public static void PutBack(Character deer)
		{
			GameObject source = ZNetScene.instance.GetPrefab(DeerPrefab);
			Character original = ((source != null) ? source.GetComponent<Character>() : null);
			BaseAI ai = deer.GetBaseAI();
			BaseAI originalAI = ((source != null) ? source.GetComponent<BaseAI>() : null);
			if (original == null || ai == null || originalAI == null)
			{
				return;
			}
			ai.m_idleSound.m_effectPrefabs = originalAI.m_idleSound.m_effectPrefabs;
			ai.m_alertedEffects.m_effectPrefabs = originalAI.m_alertedEffects.m_effectPrefabs;
			deer.m_hitEffects.m_effectPrefabs = original.m_hitEffects.m_effectPrefabs;
			deer.m_deathEffects.m_effectPrefabs = original.m_deathEffects.m_effectPrefabs;
		}

		/// <summary>
		/// Checks whether an effect list already plays the snort
		/// </summary>
		/// <param name="effects">The effect list</param>
		/// <returns>True when one of its effects is the snort</returns>
		private static bool Uses(EffectList effects)
		{
			foreach (EffectList.EffectData effect in effects.m_effectPrefabs)
			{
				if (effect.m_prefab == prefab)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Puts the snort in place of each sound in an effect list, in a new array of new effects, since a deer given its
		/// sounds back (see PutBack) shares its prefab's
		/// </summary>
		/// <param name="effects">The effect list</param>
		private static void Swap(EffectList effects)
		{
			EffectList.EffectData[] swapped = new EffectList.EffectData[effects.m_effectPrefabs.Length];
			for (int i = 0; i < swapped.Length; i++)
			{
				EffectList.EffectData effect = effects.m_effectPrefabs[i];
				if (effect.m_prefab != null && effect.m_prefab.GetComponent<ZSFX>() != null)
				{
					effect = new EffectList.EffectData
					{
						m_prefab = prefab,
						m_enabled = effect.m_enabled,
						m_variant = effect.m_variant,
						m_attach = effect.m_attach,
						m_follow = effect.m_follow,
						m_inheritParentRotation = effect.m_inheritParentRotation,
						m_inheritParentScale = effect.m_inheritParentScale,
						m_multiplyParentVisualScale = effect.m_multiplyParentVisualScale,
						m_randomRotation = effect.m_randomRotation,
						m_scale = effect.m_scale,
						m_childTransform = effect.m_childTransform
					};
				}
				swapped[i] = effect;
			}
			effects.m_effectPrefabs = swapped;
		}

		/// <summary>
		/// Shows a deer being petted on this client only, since every client is sent the pet - the hearts of the boar's
		/// pet effect with the snort, or its grunt when the snort is missing
		/// </summary>
		/// <param name="deer">The deer</param>
		public static void ShowPet(GameObject deer)
		{
			Tameable like = LivestockPetting.Borrowed();
			if (like == null)
			{
				return;
			}
			Vector3 position = deer.transform.position;
			Quaternion rotation = deer.transform.rotation;
			foreach (EffectList.EffectData effect in like.m_petEffect.m_effectPrefabs)
			{
				if (!effect.m_enabled || effect.m_prefab == null)
				{
					continue;
				}
				GameObject shown = GamePrefabs.SpawnLocal(effect.m_prefab, position, rotation);
				Object.Destroy(shown, PetLifetime);
				if (prefab == null)
				{
					continue;
				}
				// The boar's pet effect holds its hearts and its grunt as children of one object, so the grunt is
				// turned off before it plays and the snort spawned beside the hearts
				foreach (ZSFX grunt in shown.GetComponentsInChildren<ZSFX>())
				{
					grunt.gameObject.SetActive(false);
					Object.Destroy(GamePrefabs.SpawnLocal(prefab, grunt.transform.position, rotation), PetLifetime);
				}
			}
		}
	}
}
