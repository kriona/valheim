using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ZombieApocalypse
{
	/// <summary>
	/// A faint ring of dots on the minimap and the large map along the safe circle's edge
	/// </summary>
	/// <remarks>
	/// The dots live under each map's pin root, so they move with the map and hide along with it when it's closed. Dots
	/// rather than a drawn ring keep the line the same width at every zoom
	/// </remarks>
	internal static class SafeCircleMap
	{
		/// <summary>
		/// How far apart the dots are on the map, in pixels, and the fewest and most that go around the ring - the
		/// number follows the ring's size on the map, so the dots stay apart when it's zoomed out
		/// </summary>
		private const float DotSpacing = 7f;
		private const int MinDots = 12;
		private const int MaxDots = 120;

		/// <summary>
		/// How wide each dot is on the minimap and on the large map, in pixels
		/// </summary>
		private const float SmallDotSize = 2.5f;
		private const float LargeDotSize = 3f;

		/// <summary>
		/// The dots' color, a faint white
		/// </summary>
		private static readonly Color DotColor = new Color(1f, 1f, 1f, 0.55f);

		/// <summary>
		/// The dots on one of the two maps
		/// </summary>
		private class DotLayer
		{
			public readonly List<Image> dots = new List<Image>();
			public readonly float size;
			public RectTransform root;

			/// <summary>
			/// Creates an empty layer
			/// </summary>
			/// <param name="size">Width and height of the layer's dots</param>
			public DotLayer(float size)
			{
				this.size = size;
			}
		}

		private static readonly DotLayer small = new DotLayer(SmallDotSize);
		private static readonly DotLayer large = new DotLayer(LargeDotSize);
		private static Sprite sprite;

		/// <summary>
		/// Places the dots around the circle on whichever map is open, hiding those out of its view, and none while the
		/// player is in a dungeon
		/// </summary>
		/// <param name="center">The circle's center</param>
		/// <param name="radius">The circle's radius</param>
		public static void Update(Vector3 center, float radius)
		{
			Minimap minimap = Minimap.instance;
			if (minimap == null)
			{
				return;
			}
			// Dungeons sit high above their entrances, so the map shows nothing of the surface there
			bool show = (Player.m_localPlayer != null && !Player.m_localPlayer.InInterior());
			UpdateLayer(small, minimap.m_pinRootSmall, minimap.m_mapImageSmall, (show && minimap.m_mode == Minimap.MapMode.Small), minimap, center, radius);
			UpdateLayer(large, minimap.m_pinRootLarge, minimap.m_mapImageLarge, (show && minimap.m_mode == Minimap.MapMode.Large), minimap, center, radius);
		}

		/// <summary>
		/// Removes the dots from both maps
		/// </summary>
		public static void Remove()
		{
			DestroyLayer(small);
			DestroyLayer(large);
		}

		/// <summary>
		/// Places one map's dots around the circle, or hides them all when the map isn't shown
		/// </summary>
		/// <param name="layer">The map's dots</param>
		/// <param name="root">The map's pin root</param>
		/// <param name="map">The map's image, for its view and size</param>
		/// <param name="show">Whether the map is open</param>
		/// <param name="minimap">The minimap, for turning world positions into map positions</param>
		/// <param name="center">The circle's center</param>
		/// <param name="radius">The circle's radius</param>
		private static void UpdateLayer(DotLayer layer, RectTransform root, RawImage map, bool show, Minimap minimap, Vector3 center, float radius)
		{
			if (root == null)
			{
				return;
			}
			if (layer.root != root)
			{
				// The dots went with the previous minimap
				layer.root = root;
				layer.dots.Clear();
			}
			int used = 0;
			if (show)
			{
				int count = DotsAround(minimap, map, center, radius);
				for (int i = 0; i < count; i++)
				{
					Vector3 point = CircleMath.EdgePoint(center, radius, i, count);
					if (!minimap.IsPointVisible(point, map))
					{
						continue;
					}
					Image dot = GetDot(layer, used);
					used++;
					minimap.WorldToMapPoint(point, out float mx, out float my);
					dot.rectTransform.anchoredPosition = minimap.MapPointToLocalGuiPos(mx, my, map);
				}
			}
			for (int i = used; i < layer.dots.Count; i++)
			{
				if (layer.dots[i].gameObject.activeSelf)
				{
					layer.dots[i].gameObject.SetActive(false);
				}
			}
		}

		/// <summary>
		/// How many dots go around the ring on a map, so they're DotSpacing apart at its zoom
		/// </summary>
		/// <param name="minimap">The minimap, for turning world positions into map positions</param>
		/// <param name="map">The map's image</param>
		/// <param name="center">The circle's center</param>
		/// <param name="radius">The circle's radius</param>
		/// <returns>The number of dots</returns>
		private static int DotsAround(Minimap minimap, RawImage map, Vector3 center, float radius)
		{
			minimap.WorldToMapPoint(center, out float cx, out float cy);
			minimap.WorldToMapPoint(CircleMath.EdgePoint(center, radius, 0, 1), out float ex, out float ey);
			float mapRadius = Vector2.Distance(minimap.MapPointToLocalGuiPos(cx, cy, map), minimap.MapPointToLocalGuiPos(ex, ey, map));
			return(CircleMath.Segments(mapRadius, DotSpacing, MinDots, MaxDots));
		}

		/// <summary>
		/// Destroys a layer's dots
		/// </summary>
		/// <param name="layer">The map's dots</param>
		private static void DestroyLayer(DotLayer layer)
		{
			foreach (Image dot in layer.dots)
			{
				if (dot != null)
				{
					Object.Destroy(dot.gameObject);
				}
			}
			layer.dots.Clear();
		}

		/// <summary>
		/// Returns the layer's dot at an index, creating it if needed, active and drawn above the map's pins
		/// </summary>
		/// <param name="layer">The map's dots</param>
		/// <param name="index">Which dot</param>
		/// <returns>The dot</returns>
		private static Image GetDot(DotLayer layer, int index)
		{
			if (index >= layer.dots.Count)
			{
				layer.dots.Add(CreateDot(layer));
			}
			Image dot = layer.dots[index];
			if (!dot.gameObject.activeSelf)
			{
				dot.gameObject.SetActive(true);
			}
			return(dot);
		}

		/// <summary>
		/// Creates a dot under the layer's pin root, anchored to the bottom left like the game's pins
		/// </summary>
		/// <param name="layer">The map's dots</param>
		/// <returns>The dot's image</returns>
		private static Image CreateDot(DotLayer layer)
		{
			GameObject go = new GameObject("ZombieApocalypse_SafeCircleDot", typeof(RectTransform));
			go.transform.SetParent(layer.root, false);
			// Under the pins, so the ring never hides one
			go.transform.SetAsFirstSibling();
			Image image = go.AddComponent<Image>();
			image.sprite = GetSprite();
			image.color = DotColor;
			image.raycastTarget = false;
			RectTransform rect = image.rectTransform;
			rect.anchorMin = Vector2.zero;
			rect.anchorMax = Vector2.zero;
			rect.pivot = new Vector2(0.5f, 0.5f);
			rect.sizeDelta = new Vector2(layer.size, layer.size);
			return(image);
		}

		/// <summary>
		/// Draws a soft white dot into a texture the first time it's needed
		/// </summary>
		/// <returns>The dot sprite</returns>
		private static Sprite GetSprite()
		{
			if (sprite != null)
			{
				return(sprite);
			}
			const int size = 16;
			float radius = size * 0.5f;
			Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
			texture.wrapMode = TextureWrapMode.Clamp;
			texture.filterMode = FilterMode.Bilinear;
			Color[] pixels = new Color[size * size];
			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius));
					float alpha = Mathf.Clamp01(radius - distance);
					pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
				}
			}
			texture.SetPixels(pixels);
			texture.Apply();
			sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
			return(sprite);
		}
	}
}
