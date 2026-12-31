using System.Collections.Generic;
using Kriona.Shared;
using TMPro;
using UnityEngine;

namespace Subtitles
{
	/// <summary>
	/// The subtitles on the HUD or the main screen, the newest at the bottom
	/// </summary>
	/// <remarks>
	/// In a world the panel lives under the HUD root, so it hides along with the rest of the HUD. It draws in
	/// its own canvas, sorted above other mods' markers
	/// </remarks>
	internal class SubtitlePanel
	{
		private const float Gap = 2f;

		/// <summary>
		/// Above CreatureMarker's markers (450) and Viking Villages' speech (460), and below the hammer's build menu when
		/// CreatureMarker raises it (470), the top left messages (500), the inventory and every other screen opened over
		/// the game
		/// </summary>
		private const int SortingOrder = 465;

		/// <summary>
		/// Just below the game's HUD (400), whose canvas holds the big map and the black loading screen, so they cover the
		/// subtitles
		/// </summary>
		private const int CoveredOrder = 399;

		/// <summary>
		/// Just above the game menu (1700), whose dark background would cover the subtitles, and below the questions it
		/// asks (1900)
		/// </summary>
		private const int MenuOrder = 1705;

		private readonly Settings settings;
		private readonly SubtitleList list;
		private readonly List<SubtitleRow> rows = new List<SubtitleRow>();
		private GameObject root;
		private Canvas canvas;
		private Sprite arrow;

		/// <summary>
		/// Creates the panel, which is put on the HUD or the main screen once there is one
		/// </summary>
		/// <param name="settings">The mod's settings</param>
		/// <param name="list">The subtitles to show</param>
		public SubtitlePanel(Settings settings, SubtitleList list)
		{
			this.settings = settings;
			this.list = list;
		}

		/// <summary>
		/// Shows the subtitles as they are now
		/// </summary>
		public void Update()
		{
			Hud hud = Hud.instance;
			Player player = Player.m_localPlayer;
			Camera camera = Utils.GetMainCamera();
			FejdStartup mainScreen = FejdStartup.instance;
			bool inWorld = hud != null && player != null && camera != null;
			bool onMainScreen = !inWorld && mainScreen != null && !mainScreen.m_loading.activeSelf;
			if (!inWorld && !onMainScreen)
			{
				list.Clear();
				HideFrom(0);
				return;
			}
			float duration = settings.Duration.Value;
			list.RemoveOld(Time.unscaledTime, duration);
			if (root == null)
			{
				if (list.Lines.Count == 0)
				{
					return;
				}
				Create(inWorld ? hud.m_rootObject.transform : mainScreen.m_mainMenu.GetComponentInParent<Canvas>(true).rootCanvas.transform);
			}
			Sort(inWorld ? OrderOver(hud) : SortingOrder);
			Vector2 corner = Position(inWorld ? hud : null);
			float fontSize = settings.FontSize.Value;
			// Two texts in the same font, so the subtitles look the same in a world and on the main screen
			TMP_Text sample = (inWorld ? hud.m_healthText : mainScreen.m_connectionFailedError);
			// In a world every row leaves room for an arrow, so their texts line up. The main screen has no arrows
			float width = 0f;
			for (int i = 0; i < list.Lines.Count; i++)
			{
				if (i == rows.Count)
				{
					rows.Add(new SubtitleRow(root.transform, sample, arrow));
				}
				width = Mathf.Max(width, rows[i].SetLine(list.Lines[i], fontSize, settings.ColorOf(list.Lines[i].Kind), inWorld));
			}
			for (int i = 0; i < list.Lines.Count; i++)
			{
				Subtitle line = list.Lines[i];
				Vector2? direction = null;
				float arrowSize = 1f;
				if (inWorld && line.HasDirection)
				{
					direction = Bearing.OnScreen(player.GetHeadPoint(), line.Position, camera.transform.right);
					arrowSize = Bearing.Size(player.GetHeadPoint(), line.Position);
				}
				float offset = Placement.LineOffset(corner, i, list.Lines.Count, SubtitleRow.Height(fontSize) + Gap);
				rows[i].Place(corner, width, fontSize, offset,SubtitleList.Alpha(line, Time.unscaledTime, duration), settings.BackgroundOpacity.Value, direction, arrowSize, inWorld);
			}
			HideFrom(list.Lines.Count);
		}

		/// <summary>
		/// Removes the panel and its subtitles, so the next update creates it again
		/// </summary>
		public void Destroy()
		{
			list.Clear();
			rows.Clear();
			if (root != null)
			{
				Object.Destroy(root);
			}
			root = null;
			DestroyArrow();
		}

		/// <summary>
		/// Creates the panel on the HUD or the main screen
		/// </summary>
		/// <param name="parent">The HUD root or the main screen's canvas</param>
		private void Create(Transform parent)
		{
			// The rows of a HUD or main screen that's gone went with it
			rows.Clear();
			DestroyArrow();
			arrow = ArrowSprite.Create();
			root = new GameObject("Subtitles", typeof(RectTransform));
			root.transform.SetParent(parent, false);
			((RectTransform)root.transform).sizeDelta = Vector2.zero;
			canvas = root.AddComponent<Canvas>();
		}

		/// <summary>
		/// Moves the panel to the location in the settings, or to the bottom right corner on the main screen, which has
		/// none of the HUD the other locations go by
		/// </summary>
		/// <param name="hud">The player HUD, or null on the main screen</param>
		/// <returns>The corner of the screen the subtitles line up on, as an anchor</returns>
		private Vector2 Position(Hud hud)
		{
			SubtitleLocation location = SubtitleLocation.BottomRight;
			bool sailing = false;
			int effectRows = 0;
			float effectSpacing = 0f;
			if (hud != null)
			{
				location = settings.Location.Value;
				sailing = hud.m_shipHudRoot.activeSelf;
				effectRows = Mathf.CeilToInt(hud.m_statusEffects.Count / (float)Mathf.Max(1, hud.m_effectsPerRow));
				effectSpacing = hud.m_statusEffectSpacing;
			}
			Vector2 corner = Placement.Corner(location);
			Vector2 inset = Placement.Inset(location, sailing, effectRows, effectSpacing) + new Vector2(settings.OffsetX.Value, settings.OffsetY.Value);
			RectTransform rect = (RectTransform)root.transform;
			rect.anchorMin = corner;
			rect.anchorMax = corner;
			rect.pivot = corner;
			rect.anchoredPosition = Placement.FromCorner(corner, inset);
			return(corner);
		}

		/// <summary>
		/// Works out where the subtitles sort in a world - behind the loading screen and the big map, and above the game
		/// menu and other mods' markers
		/// </summary>
		/// <param name="hud">The player HUD</param>
		/// <returns>The sorting order</returns>
		private static int OrderOver(Hud hud)
		{
			// The HUD only turns the loading screen on after the game has started logging out
			bool leaving = Game.instance != null && Game.instance.IsShuttingDown();
			bool loading = hud.m_loadingScreen != null && hud.m_loadingScreen.gameObject.activeSelf;
			if (leaving || loading)
			{
				return(CoveredOrder);
			}
			if (Menu.IsVisible())
			{
				return(MenuOrder);
			}
			return(Minimap.IsOpen() ? CoveredOrder : SortingOrder);
		}

		/// <summary>
		/// Sorts the subtitles
		/// </summary>
		/// <remarks>
		/// Unity drops the sorting a nested canvas is given while the HUD is hidden, so it's checked every frame
		/// </remarks>
		/// <param name="order">The sorting order</param>
		private void Sort(int order)
		{
			if (!canvas.overrideSorting)
			{
				canvas.overrideSorting = true;
			}
			if (canvas.sortingOrder != order)
			{
				canvas.sortingOrder = order;
			}
		}

		/// <summary>
		/// Destroys the arrow's sprite and texture
		/// </summary>
		private void DestroyArrow()
		{
			if (arrow != null)
			{
				Object.Destroy(arrow.texture);
				Object.Destroy(arrow);
			}
			arrow = null;
		}

		/// <summary>
		/// Hides the rows with no line to show
		/// </summary>
		/// <param name="index">The first of them</param>
		private void HideFrom(int index)
		{
			if (root == null)
			{
				return;
			}
			for (int i = index; i < rows.Count; i++)
			{
				rows[i].Hide();
			}
		}
	}
}
