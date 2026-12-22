using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Runs a city's music object (see CityMusic) - plays it on Haldor's camp music's mixer group, picks one of the tracks
	/// of the kind of music its sign named and starts reading it from the DLL, then turns the game's MusicLocation on
	/// while the music should play (see CityMusicCrowd), fading it out when it stops. A dedicated server never plays it
	/// </summary>
	internal class CityMusicSource : MonoBehaviour
	{
		/// <summary>
		/// How often it counts the Vikings in its building, in seconds
		/// </summary>
		private const float CheckEvery = 1f;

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
		/// The track it plays, by its name in the DLL, null until picked, and how many Vikings in its building its kind
		/// of music needs (see CityMusicCrowd.Needed)
		/// </summary>
		private string track;
		private int needed;

		/// <summary>
		/// The building it stands in, once found
		/// </summary>
		private VillagePaths.House house;
		private bool houseFound;

		/// <summary>
		/// Whether the music should play as last checked, when it next checks, and since when the crowd has been too
		/// small, or -1 while it's big enough
		/// </summary>
		private bool wanted;
		private float nextCheck;
		private float shortSince = -1f;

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
			source.outputAudioMixerGroup = CityMusic.Mixer();
			enabled = !CityMusic.Headless();
		}

		/// <summary>
		/// Picks a track once the object's kind of music is saved on it and waits for it to be read, then turns the
		/// MusicLocation on while the music should play and fades it out when it shouldn't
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
			needed = CityMusicCrowd.Needed(kind);
			return(true);
		}

		/// <summary>
		/// Checks whether the music should play now, counting the Vikings in its building when its kind needs a crowd
		/// </summary>
		/// <returns>True when it should</returns>
		private bool Wanted()
		{
			if (needed == 0)
			{
				return(true);
			}
			int crowd = Crowd();
			if (crowd >= needed)
			{
				shortSince = -1f;
			}
			else if (shortSince < 0f)
			{
				shortSince = Time.time;
			}
			return(CityMusicCrowd.ShouldPlay(location.enabled, crowd, needed, ((shortSince < 0f) ? 0f : Time.time - shortSince)));
		}

		/// <summary>
		/// Counts the living Vikings on the first floor of the building the object stands in, finding the building the
		/// first time its city is loaded
		/// </summary>
		/// <returns>How many, or 0 before the building is found</returns>
		private int Crowd()
		{
			if (!houseFound && !FindHouse())
			{
				return(0);
			}
			int crowd = 0;
			foreach (Character character in Character.GetAllCharacters())
			{
				if (!character.IsDead() && VikingCore.IsLivingViking(character) && CityMusicCrowd.OnFirstFloor(house, character.transform.position))
				{
					crowd++;
				}
			}
			return(crowd);
		}

		/// <summary>
		/// Finds the building of its city the object stands in
		/// </summary>
		/// <returns>True once found</returns>
		private bool FindHouse()
		{
			Village village = Village.Find(transform.position);
			if (village == null)
			{
				return(false);
			}
			foreach (VillagePaths.House candidate in village.Houses)
			{
				if (Village.InHouse(candidate, transform.position, 0f))
				{
					house = candidate;
					houseFound = true;
					return(true);
				}
			}
			return(false);
		}
	}
}
