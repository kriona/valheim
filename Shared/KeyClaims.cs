using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Kriona.Shared
{
	/// <summary>
	/// Keeps a key press the mod acts on from the game, so pressing one of its keys at what it acts on doesn't also do
	/// what the game does with that key - toggling auto-pickup on V, opening the emote wheel on T, or with debug mode
	/// and cheats on, killing the enemies around on K and removing the drops on L
	/// </summary>
	/// <remarks>
	/// The mod claims each of its keys in Awake, before ModSwitch.Start, with a check of whether it acts on the key this
	/// frame, and reads its keys through Down and Pressed. While a claim's check says it acts, every other read of the
	/// key and of any game button bound to it finds it not pressed (see KeyClaimsPatches). Whether the mod acts is
	/// worked out the first time the key is read in a frame and kept for the rest of it, so the game misses the press
	/// whether it reads the key before the mod acts on it or after. A game button bound to the key is kept for the frame
	/// after too (see HoldsPress), since the game works out a button's press once a frame, in Game.Update, while the
	/// key's own press can end before that - when the input is read again in a FixedUpdate first - so the button can still
	/// be pressed a frame after the key isn't. Each mod keeps its own claims, and another mod's read of a claimed key
	/// only finds it not pressed when both act on the same press
	/// </remarks>
	internal static class KeyClaims
	{
		/// <summary>
		/// A key the mod acts on, and the check of whether it acts on it this frame
		/// </summary>
		private sealed class Claim
		{
			public Func<KeyCode> Key;
			public Func<bool> Acts;
		}

		private static readonly List<Claim> claims = new List<Claim>();

		/// <summary>
		/// Whether the mod acts on each key read this frame
		/// </summary>
		private static readonly Dictionary<KeyCode, bool> answers = new Dictionary<KeyCode, bool>();

		/// <summary>
		/// The frame the answers are for
		/// </summary>
		private static int answersFrame = -1;

		/// <summary>
		/// The last frame the mod acted on each key
		/// </summary>
		private static readonly Dictionary<KeyCode, int> actedFrames = new Dictionary<KeyCode, int>();

		/// <summary>
		/// Above 0 while the mod reads one of its keys, which it always finds as it is
		/// </summary>
		private static int ownReads;

		/// <summary>
		/// Set while the claims' checks run, whose reads of the keys are left alone
		/// </summary>
		private static bool checking;

		/// <summary>
		/// Turns a KeyCode into the path of the key it's on, the way the game binds its buttons (ZInput.KeyCodeToPath)
		/// </summary>
		private static Func<KeyCode, bool, string> keyPath;

		/// <summary>
		/// Whether the mod claimed any key, without which its patches aren't applied
		/// </summary>
		public static bool Any => (claims.Count > 0);

		/// <summary>
		/// Claims a key
		/// </summary>
		/// <param name="key">The key</param>
		/// <param name="acts">Whether the mod acts on the key this frame - it was just pressed, with any modifiers held,
		/// at something the mod does something with</param>
		public static void Add(KeyCode key, Func<bool> acts)
		{
			Add(() => key, acts);
		}

		/// <summary>
		/// Claims a key set in the config, which may change
		/// </summary>
		/// <param name="key">Gets the key, KeyCode.None when it's turned off</param>
		/// <param name="acts">Whether the mod acts on the key this frame - it was just pressed, with any modifiers held,
		/// at something the mod does something with</param>
		public static void Add(Func<KeyCode> key, Func<bool> acts)
		{
			claims.Add(new Claim { Key = key, Acts = acts });
		}

		/// <summary>
		/// Checks whether one of the mod's keys was just pressed, which its claim leaves pressed for the mod
		/// </summary>
		/// <param name="key">The key</param>
		/// <returns>True when it was</returns>
		public static bool Down(KeyCode key)
		{
			if (key == KeyCode.None)
			{
				return(false);
			}
			ownReads++;
			try
			{
				return(ZInput.GetKeyDown(key, false));
			}
			finally
			{
				ownReads--;
			}
		}

		/// <summary>
		/// Checks whether one of the mod's shortcuts was just pressed, with all of its modifiers held
		/// </summary>
		/// <param name="shortcut">The shortcut</param>
		/// <returns>True when it was</returns>
		public static bool Pressed(KeyboardShortcut shortcut)
		{
			return(Pressed(shortcut.MainKey, shortcut.Modifiers));
		}

		/// <summary>
		/// Checks whether one of the mod's keys was just pressed with all of the modifiers given held
		/// </summary>
		/// <param name="key">The key</param>
		/// <param name="modifiers">The modifiers</param>
		/// <returns>True when it was</returns>
		public static bool Pressed(KeyCode key, IEnumerable<KeyCode> modifiers)
		{
			if (!Down(key))
			{
				return(false);
			}
			foreach (KeyCode modifier in modifiers)
			{
				if (!ZInput.GetKey(modifier, false))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a read of a key that was just pressed finds it not pressed - one that isn't the mod's own, of a
		/// key the mod acts on this frame
		/// </summary>
		/// <param name="key">The key</param>
		/// <returns>True when it does</returns>
		public static bool KeepsKey(KeyCode key)
		{
			if (checking)
			{
				return(false);
			}
			bool acts = Acts(key);
			return(acts && ownReads == 0);
		}

		/// <summary>
		/// Checks whether a read of a game button that was just pressed finds it not pressed - one bound to a key the mod
		/// acts on this frame, or acted on the frame before (see HoldsPress)
		/// </summary>
		/// <param name="name">The button's name</param>
		/// <returns>True when it does</returns>
		public static bool KeepsButton(string name)
		{
			if (checking || ownReads > 0 || ZInput.instance == null)
			{
				return(false);
			}
			ZInput.ButtonDef button = ZInput.instance.GetButtonDef(name);
			string path = ((button != null) ? button.GetActionPath() : null);
			if (string.IsNullOrEmpty(path))
			{
				return(false);
			}
			foreach (Claim claim in claims)
			{
				KeyCode key = claim.Key();
				if (key != KeyCode.None && string.Equals(PathOf(key), path, StringComparison.OrdinalIgnoreCase) && (Acts(key) || (actedFrames.TryGetValue(key, out int acted) && HoldsPress(acted, Time.frameCount))))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a game button's press still belongs to the key press the mod acted on - in the frame it acted
		/// or the one after, the most a button's press lags behind its key's (see the remarks). A new press of the key
		/// can't come that soon, since it has to be let go first
		/// </summary>
		/// <param name="acted">The frame the mod acted on the key</param>
		/// <param name="frame">The frame now</param>
		/// <returns>True when it does</returns>
		internal static bool HoldsPress(int acted, int frame)
		{
			return(frame >= acted && frame - acted <= 1);
		}

		/// <summary>
		/// Works out whether the mod acts on a key this frame, once a frame
		/// </summary>
		/// <param name="key">The key</param>
		/// <returns>True when it does</returns>
		private static bool Acts(KeyCode key)
		{
			if (answersFrame != Time.frameCount)
			{
				answers.Clear();
				answersFrame = Time.frameCount;
			}
			if (answers.TryGetValue(key, out bool known))
			{
				return(known);
			}
			bool acts = false;
			checking = true;
			try
			{
				foreach (Claim claim in claims)
				{
					if (claim.Key() == key && claim.Acts())
					{
						acts = true;
						break;
					}
				}
			}
			finally
			{
				checking = false;
			}
			answers[key] = acts;
			if (acts)
			{
				actedFrames[key] = Time.frameCount;
			}
			return(acts);
		}

		/// <summary>
		/// Gets the path of the key a KeyCode is on, which a game button bound to the key has as its binding
		/// </summary>
		/// <param name="key">The key</param>
		/// <returns>The path</returns>
		private static string PathOf(KeyCode key)
		{
			if (keyPath == null)
			{
				keyPath = AccessTools.MethodDelegate<Func<KeyCode, bool, string>>(AccessTools.Method(typeof(ZInput), "KeyCodeToPath", new[] { typeof(KeyCode), typeof(bool) }));
			}
			return(keyPath(key, false));
		}
	}
}
