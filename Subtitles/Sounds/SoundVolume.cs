using UnityEngine;

namespace Subtitles
{
	/// <summary>
	/// Works out how loud a sound is where the player hears it
	/// </summary>
	internal static class SoundVolume
	{
		/// <summary>
		/// Works out how much of a sound's volume is left at a distance, the way Unity fades sounds but with
		/// nothing left past its range
		/// </summary>
		/// <remarks>
		/// ZSFX.GetVolumeModifierByDistance is the game's own estimate, which has sounds with a logarithmic falloff far
		/// louder than they're played. Unity itself never lets those go silent - past their max distance they keep the volume
		/// they have there, which for many is 10% or more however far away they are
		/// </remarks>
		/// <param name="mode">How the sound fades</param>
		/// <param name="min">The distance it starts to fade at</param>
		/// <param name="max">The end of its range</param>
		/// <param name="curve">Its fade by distance / max, for the Custom mode</param>
		/// <param name="distance">How far away it is</param>
		/// <returns>The volume left, from 0 to 1</returns>
		public static float AtDistance(AudioRolloffMode mode, float min, float max, AnimationCurve curve, float distance)
		{
			switch (mode)
			{
				case AudioRolloffMode.Logarithmic:
				{
					if (distance <= min)
					{
						return(1f);
					}
					return((distance > max) ? 0f : Mathf.Clamp01(min / distance));
				}
				case AudioRolloffMode.Custom:
				{
					return((max <= 0f || curve == null) ? 0f : Mathf.Clamp01(curve.Evaluate(Mathf.Clamp01(distance / max))));
				}
				default:
				{
					return(Mathf.InverseLerp(max, min, distance));
				}
			}
		}

		/// <summary>
		/// Works out how loud a sound about to play is at a point, leaving out the player's volume settings, so the
		/// subtitles are the same with the sound turned down
		/// </summary>
		/// <param name="sfx">The sound</param>
		/// <param name="listener">The point</param>
		/// <returns>The volume, from 0 to 1</returns>
		public static float At(ZSFX sfx, Vector3 listener)
		{
			AudioSource source = sfx.m_audioSource;
			float distance = Vector3.Distance(sfx.transform.position, listener);
			if (source.spatialBlend > 0f && distance > source.maxDistance)
			{
				return(0f);
			}
			float volume = (sfx.m_minVol + sfx.m_maxVol) * 0.5f;
			AnimationCurve curve = ((source.rolloffMode == AudioRolloffMode.Custom) ? source.GetCustomCurve(AudioSourceCurveType.CustomRolloff) : null);
			float left = AtDistance(source.rolloffMode, source.minDistance, source.maxDistance, curve, distance);
			// A sound that's only partly placed in the world is heard at full volume for the rest, up to its range
			return(Mathf.Clamp01(volume * Mathf.Lerp(1f, left, source.spatialBlend)));
		}
	}
}
