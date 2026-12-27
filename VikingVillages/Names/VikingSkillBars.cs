using System.Collections.Generic;
using BepInEx.Configuration;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;
using UnityEngine.UI;

namespace VikingVillages
{
	/// <summary>
	/// With Skill Progress installed, shows a bar for each skill a viking the local player knows is training, under its
	/// health bar - and under its adrenaline bar while that shows (see VikingAdrenalineBar) - with the skill's icon to
	/// its left and no name or percent, so it doesn't crowd the viking. A skill's bar stays for ShowSeconds after the
	/// viking last trained it, then fades out, the way Skill Progress shows the player's own
	/// </summary>
	/// <remarks>
	/// The viking's owner notes the skill it last trained, its level and when in its ZDO (see Note), so every client
	/// sees it, and each client keeps the skills it saw trained in the order they started showing
	/// </remarks>
	internal static class VikingSkillBars
	{
		/// <summary>
		/// Skill Progress's plugin GUID, and the setting that turns the bars off
		/// </summary>
		public const string SkillProgressGuid = "kriona.SkillProgress";
		public const string SettingName = "ShowVikingSkillBars";
		public static ConfigEntry<bool> Enabled;

		/// <summary>
		/// On a viking, the skill it last trained, its own level in it then, with how far it had come toward the next, and
		/// when in ZNet time ticks
		/// </summary>
		private static readonly int SkillKey = "kriona.VikingVillages.vikingTrainedSkill".GetStableHashCode();
		private static readonly int LevelKey = "kriona.VikingVillages.vikingTrainedLevel".GetStableHashCode();
		private static readonly int AtKey = "kriona.VikingVillages.vikingTrainedAt".GetStableHashCode();

		/// <summary>
		/// How long a skill's bar shows after it was last trained, and how long it then takes to fade out, in seconds -
		/// the same as Skill Progress's - and the highest level a skill reaches, whose bar no longer shows
		/// </summary>
		internal const float ShowSeconds = 3f;
		internal const float FadeSeconds = 0.5f;
		internal const float MaxLevel = 100f;

		/// <summary>
		/// How tall each bar's row is, how thick the bar is, how big its icon and how far left of the bar, and the gap
		/// over the first row, in the health bar's units
		/// </summary>
		private const float RowHeight = 12f;
		private const float BarHeight = 3f;
		private const float IconSize = 11f;
		private const float IconGap = 3f;
		private const float Gap = 3f;

		/// <summary>
		/// The colors of a bar's background and fill, the same as Skill Progress's
		/// </summary>
		private static readonly Color BackgroundColor = new Color(0f, 0f, 0f, 0.6f);
		private static readonly Color FillColor = new Color(0.45f, 0.75f, 1f, 1f);

		/// <summary>
		/// Whether Skill Progress is installed, once looked up
		/// </summary>
		private static bool? installed;

		/// <summary>
		/// Skill Progress's Enabled setting, once looked up - null when it's not installed or is a version without one
		/// </summary>
		private static ConfigEntry<bool> skillProgressEnabled;

		/// <summary>
		/// The skills a viking was seen training, in the order their bars started showing, and when the last one the
		/// viking's ZDO noted was trained, in ZNet time ticks
		/// </summary>
		internal class Trail
		{
			/// <summary>
			/// A skill whose bar shows - the skill, its level as last seen, and when it was last trained, in Time.time
			/// </summary>
			internal class Entry
			{
				public int Skill;
				public float Level;
				public float At;
			}

			public readonly List<Entry> Shown = new List<Entry>();
			public long LastAt;

			/// <summary>
			/// Notes a skill trained, keeping its place when its bar already shows, or adding it after the others
			/// </summary>
			/// <param name="skill">The skill</param>
			/// <param name="level">Its level now</param>
			/// <param name="at">When it was trained, in Time.time</param>
			public void Note(int skill, float level, float at)
			{
				Entry entry = Shown.Find((Entry each) => each.Skill == skill);
				if (entry == null)
				{
					entry = new Entry { Skill = skill };
					Shown.Add(entry);
				}
				entry.Level = level;
				entry.At = Mathf.Max(entry.At, at);
			}

			/// <summary>
			/// Drops the skills whose bars have faded out, and those at MaxLevel
			/// </summary>
			/// <param name="now">The time now, in Time.time</param>
			public void Expire(float now)
			{
				Shown.RemoveAll((Entry entry) => Alpha(now - entry.At) <= 0f || entry.Level >= MaxLevel);
			}
		}

		/// <summary>
		/// A skill bar's row - its object, its fill and icon, and the skill it shows
		/// </summary>
		private class Row
		{
			public GameObject Root;
			public CanvasGroup Group;
			public RectTransform Fill;
			public Image Icon;
			public int Skill = -1;
		}

		/// <summary>
		/// A health bar's skill bars - the skills shown, the object holding the rows, once made, and the rows
		/// </summary>
		private class Bars
		{
			public readonly Trail Trail = new Trail();
			public RectTransform Root;
			public readonly List<Row> Rows = new List<Row>();
		}

		/// <summary>
		/// The skill bars of the vikings' health bars the game has shown, by the health bar's object
		/// </summary>
		private static readonly Dictionary<GameObject, Bars> shown = new Dictionary<GameObject, Bars>();

		/// <summary>
		/// Notes the skill a viking trained, its level now and when, in its ZDO, on the client that owns it
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="skill">The skill</param>
		/// <param name="level">Its own level now, with how far it has come toward the next</param>
		public static void Note(ZDO zdo, Skills.SkillType skill, float level)
		{
			if (zdo == null)
			{
				return;
			}
			zdo.Set(SkillKey, (int)skill);
			zdo.Set(LevelKey, level);
			zdo.Set(AtKey, NetTime.Now());
		}

		/// <summary>
		/// Works out how much of a bar shows - fully for ShowSeconds after its skill was last trained, then fading out
		/// over FadeSeconds
		/// </summary>
		/// <param name="elapsed">Seconds since the skill was last trained</param>
		/// <returns>The bar's opacity, from 0 to 1</returns>
		internal static float Alpha(float elapsed)
		{
			if (elapsed < ShowSeconds)
			{
				return(1f);
			}
			return(Mathf.Clamp01(1f - (elapsed - ShowSeconds) / FadeSeconds));
		}

		/// <summary>
		/// Works out how far a skill has come toward its next level
		/// </summary>
		/// <param name="level">Its level, with how far it has come toward the next</param>
		/// <returns>The share, from 0 to 1, and 1 at MaxLevel</returns>
		internal static float Progress(float level)
		{
			if (level >= MaxLevel)
			{
				return(1f);
			}
			return(Mathf.Clamp01(level - Mathf.Floor(level)));
		}

		/// <summary>
		/// Checks whether the bars show at all - Skill Progress is installed and turned on, and the setting is on
		/// </summary>
		/// <returns>True when they do</returns>
		private static bool On()
		{
			if (Enabled != null && !Enabled.Value)
			{
				return(false);
			}
			if (!installed.HasValue)
			{
				installed = BepInEx.Bootstrap.Chainloader.PluginInfos.TryGetValue(SkillProgressGuid, out BepInEx.PluginInfo info);
				skillProgressEnabled = FindEnabled(info);
			}
			if (skillProgressEnabled != null && !skillProgressEnabled.Value)
			{
				return(false);
			}
			return(installed.Value && Player.m_localPlayer != null);
		}

		/// <summary>
		/// Finds Skill Progress's Enabled setting in its config, without using any of its types
		/// </summary>
		/// <param name="info">Its plugin's info, or null when it's not installed</param>
		/// <returns>The setting, or null when it's not installed or is a version without one, which counts as on</returns>
		private static ConfigEntry<bool> FindEnabled(BepInEx.PluginInfo info)
		{
			if (info == null || info.Instance == null)
			{
				return(null);
			}
			ConfigDefinition definition = new ConfigDefinition(ModSwitch.Section, ModSwitch.Key);
			return(info.Instance.Config.TryGetEntry(definition, out ConfigEntry<bool> entry) ? entry : null);
		}

		/// <summary>
		/// Shows the skill bars under each health bar of a viking the local player knows while it trains a skill - call
		/// it after the game updates its health bars and the adrenaline bars are shown
		/// </summary>
		/// <param name="hud">The game's health bars</param>
		public static void AfterUpdate(EnemyHud hud)
		{
			bool on = On();
			foreach (KeyValuePair<Character, EnemyHud.HudData> entry in hud.m_huds)
			{
				EnemyHud.HudData data = entry.Value;
				if (!(entry.Key is LivingVikingBody viking) || data.m_gui == null || viking.m_nview == null || !viking.m_nview.IsValid())
				{
					continue;
				}
				if (!shown.TryGetValue(data.m_gui, out Bars bars))
				{
					if (!on)
					{
						continue;
					}
					bars = new Bars();
					shown[data.m_gui] = bars;
				}
				Refresh(bars.Trail, viking.m_nview.GetZDO());
				bool visible = (on && data.m_gui.activeSelf && !viking.Stranger() && bars.Trail.Shown.Count > 0);
				Show(data.m_gui, bars, visible);
			}
			CleanUp();
		}

		/// <summary>
		/// Notes the skill the viking's ZDO last noted being trained when it's new, and drops the skills whose bars are
		/// done
		/// </summary>
		/// <param name="trail">The skills seen trained</param>
		/// <param name="zdo">The viking's ZDO</param>
		private static void Refresh(Trail trail, ZDO zdo)
		{
			long at = zdo.GetLong(AtKey, 0L);
			if (at != 0L && at != trail.LastAt)
			{
				trail.LastAt = at;
				float ago = Mathf.Max(0f, (NetTime.Now() - at) / (float)System.TimeSpan.TicksPerSecond);
				trail.Note(zdo.GetInt(SkillKey), zdo.GetFloat(LevelKey), Time.time - ago);
			}
			trail.Expire(Time.time);
		}

		/// <summary>
		/// Shows or hides a health bar's skill bars, making them the first time they show
		/// </summary>
		/// <param name="gui">The health bar's object</param>
		/// <param name="bars">Its skill bars</param>
		/// <param name="visible">True to show them</param>
		private static void Show(GameObject gui, Bars bars, bool visible)
		{
			if (!visible)
			{
				if (bars.Root != null && bars.Root.gameObject.activeSelf)
				{
					bars.Root.gameObject.SetActive(false);
				}
				return;
			}
			RectTransform health = gui.transform.Find("Health") as RectTransform;
			if (health == null)
			{
				return;
			}
			if (bars.Root == null)
			{
				bars.Root = MakeRoot(health);
			}
			if (!bars.Root.gameObject.activeSelf)
			{
				bars.Root.gameObject.SetActive(true);
			}
			Place(bars.Root, health);
			Skills skills = Player.m_localPlayer.GetSkills();
			for (int i = 0; i < bars.Trail.Shown.Count; i++)
			{
				if (i >= bars.Rows.Count)
				{
					bars.Rows.Add(MakeRow(bars.Root));
				}
				Trail.Entry skill = bars.Trail.Shown[i];
				Row row = bars.Rows[i];
				if (!row.Root.activeSelf)
				{
					row.Root.SetActive(true);
				}
				((RectTransform)row.Root.transform).anchoredPosition = new Vector2(0f, -i * RowHeight);
				row.Group.alpha = Alpha(Time.time - skill.At);
				row.Fill.anchorMax = new Vector2(Progress(skill.Level), 1f);
				if (row.Skill != skill.Skill)
				{
					row.Skill = skill.Skill;
					Skills.SkillDef def = ((skills != null) ? skills.GetSkillDef((Skills.SkillType)skill.Skill) : null);
					row.Icon.sprite = ((def != null) ? def.m_icon : null);
					row.Icon.enabled = (row.Icon.sprite != null);
				}
			}
			for (int i = bars.Trail.Shown.Count; i < bars.Rows.Count; i++)
			{
				if (bars.Rows[i].Root.activeSelf)
				{
					bars.Rows[i].Root.SetActive(false);
				}
			}
		}

		/// <summary>
		/// Makes the object holding a health bar's skill bars, beside its health bar, anchored the same way
		/// </summary>
		/// <param name="health">The health bar</param>
		/// <returns>The object, its pivot at its top middle</returns>
		private static RectTransform MakeRoot(RectTransform health)
		{
			GameObject root = new GameObject("kriona_skillbars", typeof(RectTransform));
			root.transform.SetParent(health.parent, false);
			RectTransform rect = (RectTransform)root.transform;
			rect.anchorMin = health.anchorMin;
			rect.anchorMax = health.anchorMax;
			rect.pivot = new Vector2(0.5f, 1f);
			return(rect);
		}

		/// <summary>
		/// Puts a health bar's skill bars under it, as wide as it - and under its adrenaline bar while that shows, or its
		/// stamina bar while only that does
		/// </summary>
		/// <param name="root">The skill bars' object</param>
		/// <param name="health">The health bar</param>
		private static void Place(RectTransform root, RectTransform health)
		{
			RectTransform above = health;
			foreach (string name in new[] { VikingStaminaBar.BarName, VikingAdrenalineBar.BarName })
			{
				RectTransform bar = health.parent.Find(name) as RectTransform;
				if (bar != null && bar.gameObject.activeSelf)
				{
					above = bar;
				}
			}
			float width = health.rect.width * health.localScale.x;
			float middle = health.anchoredPosition.x + (0.5f - health.pivot.x) * width;
			float bottom = above.anchoredPosition.y - above.pivot.y * above.rect.height * above.localScale.y;
			root.sizeDelta = new Vector2(width, RowHeight);
			root.anchoredPosition = new Vector2(middle, bottom - Gap);
		}

		/// <summary>
		/// Makes a skill bar's row - a thin bar as wide as the health bar, its fill, and the skill's icon to its left
		/// </summary>
		/// <param name="parent">The skill bars' object</param>
		/// <returns>The row, hidden until it's given a skill</returns>
		private static Row MakeRow(RectTransform parent)
		{
			Row row = new Row();
			row.Root = new GameObject("kriona_skillbar", typeof(RectTransform));
			row.Root.transform.SetParent(parent, false);
			row.Root.SetActive(false);
			row.Group = row.Root.AddComponent<CanvasGroup>();
			row.Group.blocksRaycasts = false;
			row.Group.interactable = false;
			RectTransform rect = (RectTransform)row.Root.transform;
			rect.anchorMin = new Vector2(0f, 1f);
			rect.anchorMax = new Vector2(1f, 1f);
			rect.pivot = new Vector2(0.5f, 1f);
			rect.sizeDelta = new Vector2(0f, RowHeight);
			Image background = MakeImage("Background", rect);
			background.color = BackgroundColor;
			RectTransform bar = background.rectTransform;
			bar.anchorMin = new Vector2(0f, 0.5f);
			bar.anchorMax = new Vector2(1f, 0.5f);
			bar.pivot = new Vector2(0.5f, 0.5f);
			bar.sizeDelta = new Vector2(0f, BarHeight);
			Image fill = MakeImage("Fill", bar);
			fill.color = FillColor;
			row.Fill = fill.rectTransform;
			row.Fill.anchorMin = Vector2.zero;
			row.Fill.anchorMax = new Vector2(0f, 1f);
			row.Fill.offsetMin = Vector2.zero;
			row.Fill.offsetMax = Vector2.zero;
			row.Icon = MakeImage("Icon", rect);
			row.Icon.preserveAspect = true;
			RectTransform icon = row.Icon.rectTransform;
			icon.anchorMin = new Vector2(0f, 0.5f);
			icon.anchorMax = new Vector2(0f, 0.5f);
			icon.pivot = new Vector2(1f, 0.5f);
			icon.sizeDelta = new Vector2(IconSize, IconSize);
			icon.anchoredPosition = new Vector2(-IconGap, 0f);
			return(row);
		}

		/// <summary>
		/// Makes an image that ignores the mouse
		/// </summary>
		/// <param name="name">Its object's name</param>
		/// <param name="parent">What it goes under</param>
		/// <returns>The image</returns>
		private static Image MakeImage(string name, Transform parent)
		{
			GameObject made = new GameObject(name, typeof(RectTransform));
			made.transform.SetParent(parent, false);
			Image image = made.AddComponent<Image>();
			image.raycastTarget = false;
			return(image);
		}

		/// <summary>
		/// Forgets the skill bars of health bars the game has taken down
		/// </summary>
		private static void CleanUp()
		{
			List<GameObject> gone = null;
			foreach (GameObject gui in shown.Keys)
			{
				if (gui == null)
				{
					gone = (gone ?? new List<GameObject>());
					gone.Add(gui);
				}
			}
			if (gone == null)
			{
				return;
			}
			foreach (GameObject gui in gone)
			{
				shown.Remove(gui);
			}
		}
	}
}
