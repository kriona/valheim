using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Gives a built prop the constant sound of another - the large demister hums like the regular one, where the game's
	/// prop crackles like a torch (see PropSkin)
	/// </summary>
	internal class PropSound
	{
		/// <summary>
		/// The hum's subtitle, whose words the Subtitles mod has
		/// </summary>
		private const string HumCaption = "$caption_demister";

		/// <summary>
		/// The prop's sound, and what the game gave it
		/// </summary>
		private readonly ZSFX sound;
		private readonly AudioClip[] oldClips;
		private readonly float oldMinVolume;
		private readonly float oldMaxVolume;
		private readonly float oldMinPitch;
		private readonly float oldMaxPitch;
		private readonly string oldCaption;

		/// <summary>
		/// Notes what the game gave a prop's sound
		/// </summary>
		/// <param name="sound">The prop's sound</param>
		private PropSound(ZSFX sound)
		{
			this.sound = sound;
			oldClips = sound.m_audioClips;
			oldMinVolume = sound.m_minVol;
			oldMaxVolume = sound.m_maxVol;
			oldMinPitch = sound.m_minPitch;
			oldMaxPitch = sound.m_maxPitch;
			oldCaption = sound.m_closedCaptionToken;
		}

		/// <summary>
		/// Gives a prop another's sound, at the other's pitch, heard as far off as the prop's own
		/// </summary>
		/// <param name="prop">The built prop</param>
		/// <param name="from">The prefab name of the game prop with the sound</param>
		/// <param name="volume">How loud it is, from 0 to 1</param>
		/// <returns>The changed sound, or null when either prop has none</returns>
		public static PropSound Change(GameObject prop, string from, float volume)
		{
			GameObject other = ZNetScene.instance.GetPrefab(from);
			ZSFX like = ((other != null) ? other.GetComponentInChildren<ZSFX>(true) : null);
			ZSFX sound = prop.GetComponentInChildren<ZSFX>(true);
			if (like == null || sound == null)
			{
				Plugin.Log.LogWarning(prop.name + " takes the sound of " + from + ", which is missing - it keeps its own");
				return(null);
			}
			PropSound changed = new PropSound(sound);
			sound.m_audioClips = like.m_audioClips;
			sound.m_minVol = volume;
			sound.m_maxVol = volume;
			sound.m_minPitch = like.m_minPitch;
			sound.m_maxPitch = like.m_maxPitch;
			sound.m_closedCaptionToken = HumCaption;
			Replay(sound);
			return(changed);
		}

		/// <summary>
		/// Puts back the sound the game gave the prop
		/// </summary>
		public void PutBack()
		{
			if (sound == null)
			{
				return;
			}
			sound.m_audioClips = oldClips;
			sound.m_minVol = oldMinVolume;
			sound.m_maxVol = oldMaxVolume;
			sound.m_minPitch = oldMinPitch;
			sound.m_maxPitch = oldMaxPitch;
			sound.m_closedCaptionToken = oldCaption;
			Replay(sound);
		}

		/// <summary>
		/// Starts a sound over when it's already playing, since it picks its clip, volume and pitch as it starts
		/// </summary>
		/// <param name="sound">The sound</param>
		private static void Replay(ZSFX sound)
		{
			if (sound.IsPlaying())
			{
				// Playing adds it to the game's looping sounds, which would count it twice
				AudioMan.instance.m_loopingSfx.Remove(sound);
				sound.Play();
			}
		}
	}
}
