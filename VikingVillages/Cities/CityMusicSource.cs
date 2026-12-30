using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Runs a city's music object (see CityMusic) - plays it on Haldor's camp music's mixer group, picks one of the tracks
	/// of the kind of music its sign named and starts reading it from the DLL, then turns the game's MusicLocation on
	/// while the music should play, fading it out when it stops. A tavern's plays while its Tavernkeeper does, heard from
	/// where they stand (see VillageLife.PlayMusicJob). A dedicated server never plays it
	/// </summary>
	internal class CityMusicSource : MonoBehaviour
	{
		/// <summary>
		/// How often it looks for the viking playing it, in seconds
		/// </summary>
		private const float CheckEvery = 0.5f;

		/// <summary>
		/// How long the music takes to fade out when it stops, in seconds
		/// </summary>
		private const float FadeOut = 2f;

		/// <summary>
		/// The object's network view, audio source and the game's MusicLocation playing it
		/// </summary>
		private ZNetView view;
		private AudioSource source;
		private MusicLocation location;

		/// <summary>
		/// The track it plays, by its name in the DLL, null until picked, and whether it plays only while a viking plays it
		/// (see CityMusicCrowd.Needed)
		/// </summary>
		private string track;
		private bool played;

		/// <summary>
		/// The spot its sign marks, where a viking stands to play it, and the viking playing it, or null
		/// </summary>
		private Vector3 spot;
		private Character musician;

		/// <summary>
		/// Whether the music should play as last checked, and when it next checks
		/// </summary>
		private bool wanted;
		private float nextCheck;

		/// <summary>
		/// While it's fading out, how far, from 1 down to 0, and the volume it fades from
		/// </summary>
		private bool fading;
		private float fade;
		private float fadeFrom;

		/// <summary>
		/// Finds the object's parts and puts its audio source on the music's mixer group, standing by on a dedicated
		/// server
		/// </summary>
		private void Awake()
		{
			view = GetComponent<ZNetView>();
			source = GetComponent<AudioSource>();
			location = GetComponent<MusicLocation>();
			spot = transform.position;
			source.outputAudioMixerGroup = CityMusic.Mixer();
			enabled = !CityMusic.Headless();
		}

		/// <summary>
		/// Picks a track once the object's kind of music is saved on it and waits for it to be read, then turns the
		/// MusicLocation on while the music should play, keeping it at the viking playing it, and fades it out when it
		/// shouldn't
		/// </summary>
		private void Update()
		{
			if (track == null && !PickTrack())
			{
				return;
			}
			AudioClip clip = CityMusic.Clip(track);
			if (clip == null)
			{
				return;
			}
			source.clip = clip;
			if (Time.time >= nextCheck)
			{
				nextCheck = Time.time + CheckEvery;
				wanted = Wanted();
			}
			if (wanted)
			{
				if (musician != null)
				{
					// Only this client's copy moves - the ZDO keeps the spot
					transform.position = musician.transform.position;
				}
				location.enabled = true;
				fading = false;
				return;
			}
			if (location.enabled)
			{
				location.enabled = false;
				fading = source.isPlaying;
				fade = 1f;
				fadeFrom = location.volume * location.m_baseVolume * MusicMan.m_masterMusicVolume;
			}
			if (fading)
			{
				fade = Mathf.MoveTowards(fade, 0f, Time.deltaTime / FadeOut);
				source.volume = fadeFrom * fade;
				if (fade <= 0f)
				{
					source.Stop();
					fading = false;
				}
			}
		}

		/// <summary>
		/// Picks one of the tracks of the object's kind of music at random, once the kind is saved on it - leaving it
		/// silent for a kind with no tracks
		/// </summary>
		/// <returns>True once a track is picked</returns>
		private bool PickTrack()
		{
			ZDO zdo = ((view != null) ? view.GetZDO() : null);
			string kind = ((zdo != null) ? zdo.GetString(CityMusic.KindKey) : "");
			if (kind.Length == 0)
			{
				return(false);
			}
			List<string> tracks = CityMusic.Tracks(kind);
			if (tracks.Count == 0)
			{
				enabled = false;
				return(false);
			}
			track = tracks[Random.Range(0, tracks.Count)];
			played = (CityMusicCrowd.Needed(kind) > 0);
			return(true);
		}

		/// <summary>
		/// Checks whether the music should play now, finding the viking playing it when its kind needs one
		/// </summary>
		/// <returns>True when it should</returns>
		private bool Wanted()
		{
			if (!played)
			{
				return(true);
			}
			if (!VillageLife.PlaysMusicAt(musician, spot))
			{
				musician = Character.GetAllCharacters().Find((Character character) => VillageLife.PlaysMusicAt(character, spot));
			}
			return(musician != null);
		}
	}
}
