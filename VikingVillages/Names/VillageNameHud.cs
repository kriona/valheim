using System.Reflection;
using BepInEx.Configuration;
using TMPro;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Shows the name of the village the player is in at the top of the screen, while they're inside its rings and not
	/// high above it (see Look), styled
	/// like the name over its fire (see VillageNameTags) - in the clock's spot when aedenthorn's Clock Mod is installed,
	/// moving the clock down under it, or else where that clock would be - and behind the big map and the loading screen
	/// while either shows (see VillageNameTags.Sort). Inside a city's walls, the time shows under the name to the last
	/// 10 minutes, like "6:10" (see CityTime), unless Clock Mod already shows the hours and minutes (see ClockShowsTime)
	/// </summary>
	/// <remarks>
	/// Clock Mod draws its clock with IMGUI at a window position it keeps in static fields and saves to its config
	/// whenever the window has moved, so the clock is moved down only while its own OnGUI runs and put back after it
	/// (see VillageNameClockPatch), leaving the position it saves alone. IMGUI measures from the top of the screen in
	/// pixels, and the health bars' canvas the name is shown in from the bottom
	/// </remarks>
	internal static class VillageNameHud
	{
		/// <summary>
		/// Clock Mod's plugin GUID
		/// </summary>
		public const string ClockGuid = "aedenthorn.ClockMod";

		/// <summary>
		/// How often the village the player is in is looked for again, in seconds
		/// </summary>
		private const float LookInterval = 0.5f;

		/// <summary>
		/// Where the name's top sits with no clock, as a share of the screen's height - Clock Mod's own default
		/// </summary>
		private const float ScreenTop = 0.03f;

		/// <summary>
		/// How far down the clock is moved while the name shows in its spot, in pixels - 0 while no name shows
		/// </summary>
		public static float ClockShift;

		/// <summary>
		/// The time's size and color under a city's name, and how many minutes it's shown to
		/// </summary>
		private const string TimeSize = "80%";
		private const string TimeColor = "#FFFFFF";
		internal const int TimeStep = 10;

		/// <summary>
		/// The name of the village the player is in, or "" when they're in none or it has no name, and whether they're
		/// inside a city's walls with no clock of Clock Mod's showing the time, so the time shows under the name
		/// </summary>
		private static string name = "";
		private static bool showTime;

		private static float nextLook;

		/// <summary>
		/// Clock Mod's static fields - its window, where it's put, the clock text's place in the window and whether it
		/// has set itself up - or null when it isn't installed or doesn't have them
		/// </summary>
		private static FieldInfo clockWindow;
		private static FieldInfo clockPosition;
		private static FieldInfo clockText;
		private static FieldInfo clockReady;

		/// <summary>
		/// Clock Mod's settings that say whether it shows the hours and minutes all the time (see ClockShowsTime), or
		/// null when it isn't installed or doesn't have them
		/// </summary>
		private static FieldInfo clockEnabled;
		private static FieldInfo clockShowing;
		private static FieldInfo clockOnPress;
		private static FieldInfo clockOnChange;
		private static FieldInfo clockFormat;
		private static FieldInfo clockString;

		/// <summary>
		/// Where the clock's text sits in its window, noted as the clock draws it - IMGUI only lays the text out outside
		/// its Layout event, and holds a placeholder in Clock Mod's field the rest of the time
		/// </summary>
		private static Rect clockLine;
		private static bool clockLineNoted;

		/// <summary>
		/// The name's label, and the name it was last set to
		/// </summary>
		private static TextMeshProUGUI label;
		private static string shownName;

		/// <summary>
		/// Finds the fields of Clock Mod's plugin that the name and the clock's move go by
		/// </summary>
		/// <param name="plugin">Clock Mod's plugin type</param>
		/// <returns>False when it doesn't have them all, so the clock is left where it is</returns>
		public static bool HookClock(System.Type plugin)
		{
			BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
			clockEnabled = plugin.GetField("modEnabled", flags);
			clockShowing = plugin.GetField("showingClock", flags);
			clockOnPress = plugin.GetField("toggleClockKeyOnPress", flags);
			clockOnChange = plugin.GetField("showClockOnChange", flags);
			clockFormat = plugin.GetField("clockFormat", flags);
			clockString = plugin.GetField("clockString", flags);
			clockWindow = plugin.GetField("windowRect", flags);
			clockPosition = plugin.GetField("clockPosition", flags);
			clockText = plugin.GetField("timeRect", flags);
			clockReady = plugin.GetField("configApplied", flags);
			bool found = (clockWindow != null && clockWindow.FieldType == typeof(Rect) && clockPosition != null && clockPosition.FieldType == typeof(Vector2) && clockText != null && clockText.FieldType == typeof(Rect) && clockReady != null && clockReady.FieldType == typeof(bool));
			if (!found)
			{
				clockWindow = null;
				clockPosition = null;
				clockText = null;
				clockReady = null;
				Plugin.Log.LogWarning("Clock Mod doesn't have the fields expected, so the village name shows in its own spot and the clock isn't moved");
			}
			return(found);
		}

		/// <summary>
		/// Checks whether Clock Mod, set up and with the fields it's read by, shows the hours and minutes all the time
		/// (see ClockShowsTime)
		/// </summary>
		/// <returns>True when it does</returns>
		private static bool ClockShowsTimeNow()
		{
			if (clockReady == null || !(bool)clockReady.GetValue(null))
			{
				return(false);
			}
			object enabled = Setting(clockEnabled);
			object showing = Setting(clockShowing);
			object onPress = Setting(clockOnPress);
			object onChange = Setting(clockOnChange);
			if (!(enabled is bool) || !(showing is bool) || !(onPress is bool) || !(onChange is bool))
			{
				return(false);
			}
			return(ClockShowsTime((bool)enabled, (bool)showing, (bool)onPress, (bool)onChange, Setting(clockFormat) as string, Setting(clockString) as string));
		}

		/// <summary>
		/// Reads one of Clock Mod's settings
		/// </summary>
		/// <param name="field">The setting's static field, or null</param>
		/// <returns>Its value, or null when it can't be read</returns>
		private static object Setting(FieldInfo field)
		{
			ConfigEntryBase entry = ((field != null) ? field.GetValue(null) as ConfigEntryBase : null);
			return(entry?.BoxedValue);
		}

		/// <summary>
		/// Works out whether Clock Mod shows the hours and minutes all the time by its settings - turned on and showing,
		/// not only while its key is held or the time changes, with its time format giving the hours and minutes and its
		/// clock string showing that time. Its clock string shows the time in {0}, its fuzzy words, like "Late Morning", in
		/// {1} and the day in {2}, so a string of only {1} shows the fuzzy words whatever the format says, and a format of
		/// "fuzzy" shows the fuzzy words in {0} too
		/// </summary>
		/// <param name="enabled">Its Enabled setting</param>
		/// <param name="showing">Its ShowClock setting, which its key turns on and off</param>
		/// <param name="onPress">Its ShowClockKeyOnPress setting</param>
		/// <param name="onChange">Its ShowClockOnChange setting</param>
		/// <param name="format">Its ClockFormat setting, or null</param>
		/// <param name="text">Its ClockString setting, or null</param>
		/// <returns>True when it does</returns>
		internal static bool ClockShowsTime(bool enabled, bool showing, bool onPress, bool onChange, string format, string text)
		{
			if (!enabled || !showing || onPress || onChange || string.IsNullOrEmpty(format) || string.IsNullOrEmpty(text))
			{
				return(false);
			}
			if (format == "fuzzy" || !text.Contains("{0}"))
			{
				return(false);
			}
			return((format.Contains("H") || format.Contains("h")) && format.Contains("m"));
		}

		/// <summary>
		/// Writes the time of day to the last TimeStep minutes, on a 24-hour clock, like "6:10"
		/// </summary>
		/// <param name="dayFraction">How far through the day it is, from 0 at midnight to 1</param>
		/// <returns>The time</returns>
		internal static string CityTime(float dayFraction)
		{
			int minutes = Mathf.Clamp((int)(Mathf.Repeat(dayFraction, 1f) * 24f * 60f), 0, 24 * 60 - 1);
			minutes -= minutes % TimeStep;
			return((minutes / 60) + ":" + (minutes % 60).ToString("D2"));
		}

		/// <summary>
		/// Moves Clock Mod's clock down or back up, along with the position it compares its window to, so it doesn't
		/// take the move for a drag and save it
		/// </summary>
		/// <param name="shift">How far down to move it, in pixels - negative to move it back up</param>
		public static void MoveClock(float shift)
		{
			if (shift == 0f || clockWindow == null)
			{
				return;
			}
			Rect window = (Rect)clockWindow.GetValue(null);
			window.y += shift;
			clockWindow.SetValue(null, window);
			Vector2 position = (Vector2)clockPosition.GetValue(null);
			position.y += shift;
			clockPosition.SetValue(null, position);
		}

		/// <summary>
		/// Notes where the clock's text sits in its window once the clock has drawn it, outside IMGUI's Layout event
		/// </summary>
		public static void NoteClockLine()
		{
			if (clockText == null || Event.current == null || Event.current.type == EventType.Layout)
			{
				return;
			}
			clockLine = (Rect)clockText.GetValue(null);
			clockLineNoted = true;
		}

		/// <summary>
		/// Looks for the village the local player is inside every LookInterval seconds, and shows its name where the
		/// clock's text starts, or at the top middle of the screen with no clock, while the HUD shows and the game isn't
		/// logging out or quitting (see VillageNameShutdownPatch) - inside a city's walls with the time under it, unless
		/// Clock Mod shows the time already
		/// </summary>
		public static void Update()
		{
			if (Time.time >= nextLook)
			{
				nextLook = Time.time + LookInterval;
				name = Look(out bool inCity);
				showTime = (inCity && !ClockShowsTimeNow());
			}
			EnemyHud hud = EnemyHud.instance;
			bool shuttingDown = (Game.instance != null && Game.instance.IsShuttingDown());
			if (name.Length == 0 || shuttingDown || hud == null || hud.m_hudRoot == null || Hud.instance == null || !Hud.instance.IsVisible())
			{
				Hide();
				return;
			}
			if (label == null || label.transform.parent != hud.m_hudRoot.transform)
			{
				if (label != null)
				{
					Object.Destroy(label.gameObject);
				}
				label = VillageNameTags.MakeLabel(hud, "VillageNameHud");
				label.rectTransform.pivot = new Vector2(0.5f, 1f);
				shownName = null;
			}
			string text = ((showTime && EnvMan.instance != null) ? name + "\n<size=" + TimeSize + "><color=" + TimeColor + ">" + CityTime(EnvMan.instance.GetDayFraction()) + "</color></size>" : name);
			if (shownName != text)
			{
				shownName = text;
				label.text = text;
				label.rectTransform.sizeDelta = label.GetPreferredValues();
			}
			bool clock = (clockReady != null && (bool)clockReady.GetValue(null));
			Vector2 spot = (clock ? ClockSpot() : new Vector2(Screen.width / 2f, Screen.height * ScreenTop));
			label.rectTransform.position = new Vector3(spot.x, Screen.height - spot.y, 0f);
			VillageNameTags.Sort(label);
			if (!label.gameObject.activeSelf)
			{
				label.gameObject.SetActive(true);
			}
			float scale = ((label.canvas != null) ? label.canvas.scaleFactor : 1f);
			ClockShift = (clock ? label.rectTransform.sizeDelta.y * scale : 0f);
		}

		/// <summary>
		/// Finds where the clock's text starts - the middle of its top, in IMGUI's pixels from the top left - before it's
		/// moved down
		/// </summary>
		/// <returns>The spot</returns>
		private static Vector2 ClockSpot()
		{
			Rect window = (Rect)clockWindow.GetValue(null);
			// Until the clock has shown, the top left of its window
			return(clockLineNoted ? new Vector2(window.x + clockLine.center.x, window.y + clockLine.y) : window.position);
		}

		/// <summary>
		/// Hides the name and puts the clock back in its spot - also as the mod is turned off
		/// </summary>
		public static void Hide()
		{
			ClockShift = 0f;
			if (label != null && label.gameObject.activeSelf)
			{
				label.gameObject.SetActive(false);
			}
		}

		/// <summary>
		/// Finds the name of the loaded village the local player is inside - within its rings, and within the sphere
		/// around its middle that reaches as far as its rings do, so flying high over it doesn't count (see InSphere) -
		/// and whether it's a city they're inside the walls of
		/// </summary>
		/// <param name="inCity">Set to whether they're inside the walls of the city they're in</param>
		/// <returns>The name, or "" when they're in none or it has no name</returns>
		private static string Look(out bool inCity)
		{
			inCity = false;
			Player player = Player.m_localPlayer;
			if (player == null || ZNetScene.instance == null)
			{
				return("");
			}
			Vector3 at = player.transform.position;
			foreach (Village village in Village.Loaded())
			{
				if (village.Contains(at) && InSphere(at, village.Middle, village.Radius))
				{
					inCity = (village.IsCity() && CityBounds.Inside(village, at));
					return(VillageNames.Get(village));
				}
			}
			return("");
		}

		/// <summary>
		/// Checks whether a point is within a sphere - a village's rings seen from above reach Radius from its middle, so
		/// the sphere holds the ground they cover and the air just over it, but not high above it
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="middle">The sphere's middle</param>
		/// <param name="radius">Its radius, in meters</param>
		/// <returns>True when the point is within it</returns>
		internal static bool InSphere(Vector3 point, Vector3 middle, float radius)
		{
			return((point - middle).sqrMagnitude <= radius * radius);
		}
	}
}
