using System.Collections.Generic;
using System.IO;
using BepInEx;
using Kriona.Shared;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Networking;
using UnityEngine.Rendering;

namespace VikingVillages
{
	/// <summary>
	/// The music a city's buildings play, from the spots their designs mark with a sign naming a kind of music (see
	/// CityPlan.MusicSign) - each kind's tracks carried in the DLL in a folder of Cities\Music named for it, like
	/// Tavern's "Lively Tavern" by Alexander Nakarada. It plays the way Haldor's camp plays its music, through the game's
	/// MusicLocation, on the same mixer group, which the game's own music ducks under during a raid
	/// </summary>
	internal static class CityMusic
	{
		/// <summary>
		/// The music's prefab, which a city builds at each spot its designs mark
		/// </summary>
		public const string PrefabName = "vv_city_music";
		private static readonly int PrefabHash = PrefabName.GetStableHashCode();

		/// <summary>
		/// The ZDO key of the kind of music a music object plays, from its sign
		/// </summary>
		internal static readonly int KindKey = "kriona.VikingVillages.cityMusic".GetStableHashCode();

		/// <summary>
		/// Where the tracks sit in the DLL, a folder for each kind (see VikingVillages.csproj), and their extension
		/// </summary>
		internal const string ResourcePrefix = "Cities/Music/";
		private const string ResourceExtension = ".ogg";

		/// <summary>
		/// How loud the music plays, as loud as Haldor's camp music
		/// </summary>
		private const float Volume = 0.5f;

		/// <summary>
		/// How far the music reaches - at full volume within half of it, fading out to nothing at it, in meters
		/// </summary>
		private const float Radius = 30f;

		/// <summary>
		/// The mixer group Haldor's camp music plays on, under the game's music mixer
		/// </summary>
		private const string MixerGroup = "Music_ontop";

		/// <summary>
		/// The music's prefab, kept across worlds under an inactive object so its network view never wakes
		/// </summary>
		private static GameObject prefab;
		private static GameObject prefabHolder;

		/// <summary>
		/// Each kind's tracks, by their names in the DLL, once listed
		/// </summary>
		private static readonly Dictionary<string, List<string>> tracks = new Dictionary<string, List<string>>(System.StringComparer.OrdinalIgnoreCase);

		/// <summary>
		/// The tracks read from the DLL, by their names there, and those being read
		/// </summary>
		private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
		private static readonly HashSet<string> loading = new HashSet<string>();

		/// <summary>
		/// The mixer group the music plays on, once found
		/// </summary>
		private static AudioMixerGroup mixer;

		/// <summary>
		/// Adds the music's prefab to a world's prefabs, building it the first time, with its objects kept out of the
		/// world while the mod is turned off (see HiddenPrefabs)
		/// </summary>
		/// <param name="scene">The world's ZNetScene, as it wakes</param>
		public static void Register(ZNetScene scene)
		{
			if (scene.m_namedPrefabs.ContainsKey(PrefabHash))
			{
				return;
			}
			prefab = (prefab ?? Build());
			scene.m_prefabs.Add(prefab);
			scene.m_namedPrefabs.Add(PrefabHash, prefab);
			HiddenPrefabs.Hide(Plugin.PluginGuid, PrefabName);
		}

		/// <summary>
		/// Checks whether the game runs without graphics or sound, as a dedicated server does
		/// </summary>
		/// <returns>True when it does</returns>
		internal static bool Headless()
		{
			return(SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null);
		}

		/// <summary>
		/// Builds the music's prefab - an object kept with the world, with the game's MusicLocation set up the way
		/// Haldor's camp has it, but heard from its spot rather than all around, waiting for its track to be read (see
		/// CityMusicSource) and muffled through walls (see CityMusicMuffle)
		/// </summary>
		/// <returns>The prefab</returns>
		private static GameObject Build()
		{
			if (prefabHolder == null)
			{
				prefabHolder = new GameObject("VikingVillages city music");
				prefabHolder.SetActive(false);
				Object.DontDestroyOnLoad(prefabHolder);
			}
			GameObject built = new GameObject(PrefabName);
			built.transform.SetParent(prefabHolder.transform, false);
			ZNetView view = built.AddComponent<ZNetView>();
			view.m_persistent = true;
			view.m_type = ZDO.ObjectType.Default;
			AudioSource source = built.AddComponent<AudioSource>();
			source.playOnAwake = false;
			source.loop = true;
			source.volume = Volume;
			source.priority = 0;
			source.dopplerLevel = 0f;
			source.spatialBlend = 1f;
			source.rolloffMode = AudioRolloffMode.Linear;
			source.minDistance = 0f;
			source.maxDistance = 999f;
			MusicLocation location = built.AddComponent<MusicLocation>();
			location.m_addRadiusFromLocation = false;
			location.m_radius = Radius;
			location.m_oneTime = false;
			location.m_notIfEnemies = false;
			location.enabled = false;
			built.AddComponent<AudioLowPassFilter>().cutoffFrequency = CityMusicMuffle.Cutoffs[0];
			built.AddComponent<CityMusicSource>();
			built.AddComponent<CityMusicMuffle>();
			return(built);
		}

		/// <summary>
		/// Finds the mixer group the music plays on - the one Haldor's camp music plays on, or the game's music mixer
		/// when it's missing
		/// </summary>
		/// <returns>The mixer group, or null before the game's music has started up</returns>
		internal static AudioMixerGroup Mixer()
		{
			if (mixer != null || MusicMan.instance == null || MusicMan.instance.m_musicMixer == null)
			{
				return(mixer);
			}
			mixer = MusicMan.instance.m_musicMixer;
			foreach (AudioMixerGroup group in mixer.audioMixer.FindMatchingGroups(MixerGroup))
			{
				if (group.name == MixerGroup)
				{
					mixer = group;
					break;
				}
			}
			return(mixer);
		}

		/// <summary>
		/// Lists a kind of music's tracks, warning once when it has none
		/// </summary>
		/// <param name="kind">The kind, as a sign names it</param>
		/// <returns>The tracks' names in the DLL, none for a kind it doesn't have</returns>
		internal static List<string> Tracks(string kind)
		{
			if (tracks.TryGetValue(kind, out List<string> found))
			{
				return(found);
			}
			found = TracksIn(typeof(Plugin).Assembly.GetManifestResourceNames(), kind);
			if (found.Count == 0)
			{
				Plugin.Log.LogWarning("A city's sign names the music \"" + kind + "\", which has no tracks in the DLL");
			}
			tracks[kind] = found;
			return(found);
		}

		/// <summary>
		/// Picks a kind of music's tracks out of the DLL's resources - the Ogg Vorbis files directly in the kind's folder
		/// under Cities\Music, whatever its case
		/// </summary>
		/// <param name="names">The names of the DLL's resources</param>
		/// <param name="kind">The kind</param>
		/// <returns>The tracks' names, in order</returns>
		internal static List<string> TracksIn(IEnumerable<string> names, string kind)
		{
			List<string> found = new List<string>();
			string folder = ResourcePrefix + kind + "/";
			foreach (string name in names)
			{
				// A build's folder separator ends up in the name, so a build on Windows gives Cities/Music/Tavern\lively_tavern.ogg
				string path = name.Replace('\\', '/');
				if (path.StartsWith(folder, System.StringComparison.OrdinalIgnoreCase) && path.EndsWith(ResourceExtension, System.StringComparison.OrdinalIgnoreCase) && path.IndexOf('/', folder.Length) < 0)
				{
					found.Add(name);
				}
			}
			found.Sort(System.StringComparer.Ordinal);
			return(found);
		}

		/// <summary>
		/// Gets a track, starting to read it from the DLL the first time it's asked for - as the first music object
		/// playing it loads with its city, so a player who never comes near one never holds it in memory
		/// </summary>
		/// <param name="track">The track's name in the DLL</param>
		/// <returns>The track, or null while it's being read or when it couldn't be</returns>
		internal static AudioClip Clip(string track)
		{
			if (clips.TryGetValue(track, out AudioClip clip))
			{
				return(clip);
			}
			Load(track);
			return(null);
		}

		/// <summary>
		/// Starts reading a track from the DLL, once. Unity only decodes Ogg Vorbis from a file, so it's written to
		/// BepInEx's cache folder, read from there and deleted. It's kept compressed, decoded as it plays
		/// </summary>
		/// <param name="track">The track's name in the DLL</param>
		private static void Load(string track)
		{
			if (!loading.Add(track))
			{
				return;
			}
			string path = Path.Combine(Paths.CachePath, Plugin.PluginGuid, track.Replace('\\', '/').Substring(ResourcePrefix.Length).Replace('/', '_'));
			try
			{
				using (Stream stream = typeof(Plugin).Assembly.GetManifestResourceStream(track))
				{
					Directory.CreateDirectory(Path.GetDirectoryName(path));
					using (FileStream file = File.Create(path))
					{
						stream.CopyTo(file);
					}
				}
			}
			catch (System.Exception e)
			{
				Plugin.Log.LogWarning("Couldn't write the city music " + track + " to " + path + ": " + e.Message);
				clips[track] = null;
				return;
			}
			UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(new System.Uri(path).AbsoluteUri, AudioType.OGGVORBIS);
			((DownloadHandlerAudioClip)request.downloadHandler).compressed = true;
			request.SendWebRequest().completed += (AsyncOperation _) => Loaded(request, track, path);
		}

		/// <summary>
		/// Keeps a track once it's read, kept from being unloaded with the world's unused assets, and deletes the file it
		/// was read from
		/// </summary>
		/// <param name="request">The finished request reading it</param>
		/// <param name="track">The track's name in the DLL</param>
		/// <param name="path">The file it was read from</param>
		private static void Loaded(UnityWebRequest request, string track, string path)
		{
			AudioClip clip = null;
			if (request.result == UnityWebRequest.Result.Success)
			{
				clip = DownloadHandlerAudioClip.GetContent(request);
				clip.name = track;
				clip.hideFlags = HideFlags.DontUnloadUnusedAsset;
			}
			else
			{
				Plugin.Log.LogWarning("Couldn't read the city music " + track + ": " + request.error);
			}
			clips[track] = clip;
			request.Dispose();
			try
			{
				File.Delete(path);
			}
			catch (System.Exception)
			{
				// A file left behind is written over the next time the track is read
			}
		}
	}
}
