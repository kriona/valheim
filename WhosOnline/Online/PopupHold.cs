using System.Collections.Generic;
using Kriona.Shared;
using TMPro;
using UnityEngine;

namespace WhosOnline
{
	/// <summary>
	/// Works out how the popup's slide animation is played to keep it on screen for the time set
	/// </summary>
	internal static class PopupTiming
	{
		/// <summary>
		/// Gets the speed the animation plays at - faster when the popup is to go sooner than the animation ends, and
		/// its own speed otherwise, with the rest of the time spent paused (see Hold)
		/// </summary>
		/// <param name="length">The animation's length in seconds</param>
		/// <param name="seconds">How long the popup is to stay on screen</param>
		/// <returns>The speed, 1 for the animation's own</returns>
		public static float Speed(float length, float seconds)
		{
			if (length <= 0f || seconds <= 0f || seconds >= length)
			{
				return(1f);
			}
			return(length / seconds);
		}

		/// <summary>
		/// Gets how long the animation is paused halfway through, while the popup is fully on screen
		/// </summary>
		/// <param name="length">The animation's length in seconds</param>
		/// <param name="seconds">How long the popup is to stay on screen</param>
		/// <returns>The pause in seconds, 0 for none</returns>
		public static float Hold(float length, float seconds)
		{
			if (length <= 0f)
			{
				return(0f);
			}
			return(Mathf.Max(0f, seconds - length));
		}
	}

	/// <summary>
	/// Keeps the Who's Online popup on screen for PopupSeconds, by pausing its slide animation halfway through - when
	/// the popup has slid in and is fully shown - or playing it faster for a shorter time
	/// </summary>
	internal class PopupHold : MonoBehaviour
	{
		/// <summary>
		/// The popup's title, which finds it among the game's popups
		/// </summary>
		private const string TitlePath = "UnlockMessage/UnlockTitle";

		private Animator animator;

		/// <summary>
		/// Seconds of the pause left, below 0 before it starts
		/// </summary>
		private float holdLeft = -1f;

		/// <summary>
		/// Whether the speed and pause have been worked out from the animation's length
		/// </summary>
		private bool started;

		/// <summary>
		/// Adds the hold to the game's popup with a title, unless it has one already
		/// </summary>
		/// <param name="messages">The game's popups, empty slots null</param>
		/// <param name="topic">The popup's title</param>
		/// <returns>True when the popup was found</returns>
		public static bool Attach(List<GameObject> messages, string topic)
		{
			foreach (GameObject message in messages)
			{
				if (message == null || message.GetComponent<PopupHold>() != null)
				{
					continue;
				}
				Transform title = message.transform.Find(TitlePath);
				TMP_Text text = ((title != null) ? title.GetComponent<TMP_Text>() : null);
				if (text != null && text.text == topic)
				{
					message.AddComponent<PopupHold>();
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds the animator the game watches to know when the popup is done
		/// </summary>
		private void Awake()
		{
			animator = GetComponentInChildren<Animator>();
		}

		/// <summary>
		/// Sets the animation's speed once its length is known, then pauses it halfway through for the rest of the time
		/// set - and lets it play out as the game's own as soon as the mod is turned off
		/// </summary>
		private void Update()
		{
			if (animator == null)
			{
				Destroy(this);
				return;
			}
			if (!ModSwitch.IsOn)
			{
				animator.speed = 1f;
				Destroy(this);
				return;
			}
			AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
			if (!started)
			{
				if (state.length <= 0f)
				{
					return;
				}
				started = true;
				float seconds = Plugin.PopupSeconds.Value;
				animator.speed = PopupTiming.Speed(state.length, seconds);
				holdLeft = PopupTiming.Hold(state.length, seconds);
				if (holdLeft <= 0f)
				{
					Destroy(this);
				}
				return;
			}
			if (animator.speed > 0f)
			{
				if (state.normalizedTime >= 0.5f)
				{
					animator.speed = 0f;
				}
				return;
			}
			holdLeft -= Time.deltaTime;
			if (holdLeft <= 0f)
			{
				animator.speed = 1f;
				Destroy(this);
			}
		}
	}
}
