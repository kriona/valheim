using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Makes a Dvergr piece's icon from its game piece's - the same outline and shading, with the Dvergr floor's plank
	/// laid over it, its grain running the way the game icon's boards run
	/// </summary>
	/// <remarks>
	/// For a piece of one board, like a beam, the board's length is the way its lit, solid pixels spread farthest, and
	/// the plank runs along it end to end (see Retexture). For a piece of several, like a wall, each spot's grain runs
	/// the way the game icon's own grain and edges run around it, with the plank repeated along and across it (see
	/// RetextureBoards). Each pixel takes the plank's color there, made as bright as the icon is at that spot once its
	/// own grain is blurred away, so its lit and shaded faces stay as they were
	/// </remarks>
	internal static class IconReskin
	{
		/// <summary>
		/// How solid a pixel has to be to count as part of the piece, and how bright, as a share of the icon's brightest,
		/// so its shadow isn't taken for part of it
		/// </summary>
		private const byte SolidAlpha = 128;
		private const float LitShare = 0.25f;

		/// <summary>
		/// How many times the icon's brightness is blurred over the pixels around each, to take out its own grain
		/// </summary>
		private const int BlurPasses = 2;

		/// <summary>
		/// How many times farther below the plank's middle brightness its darker grain is drawn, so the grain still shows
		/// at an icon's size
		/// </summary>
		private const float GrainDarken = 1.8f;

		/// <summary>
		/// For an icon of several boards - how wide the plank is drawn, as a share of the icon's width, how many times the
		/// way the brightness changes is averaged over the pixels around each to find the grain's way, how many ways the
		/// grain can run, and how far a pixel's brightness has to be from its blurred brightness to be a seam or edge
		/// that's kept, from 0 to 1
		/// </summary>
		private const float BoardAcross = 0.28f;
		private const int GrainSmoothing = 4;
		private const int GrainDirections = 12;
		private const float KeepDetail = 0.03f;

		/// <summary>
		/// For an icon of planks in a metal frame - how strong a pixel's color can be, and how bright it has to be, to be
		/// wood rather than the dark, strongly colored metal, from 0 to 1
		/// </summary>
		private const float WoodSaturation = 0.55f;
		private const float WoodLuma = 0.2f;

		/// <summary>
		/// How bright a pixel has to be, as a share of the icon's brightest, to count toward the icon's average color (see
		/// MatchShade), leaving out its grain and shadows
		/// </summary>
		private const float ShadeShare = 0.4f;

		/// <summary>
		/// Makes a Dvergr icon from a game icon
		/// </summary>
		/// <param name="icon">The game piece's icon</param>
		/// <param name="plank">The plank's pixels, a row at a time with its grain along the rows</param>
		/// <param name="plankWidth">How many pixels long each of the plank's rows is</param>
		/// <param name="oneBoard">True for a piece of a single board, like a beam, false for one of several</param>
		/// <param name="shade">The average color its wood is given (see MatchShade), or null to keep it as bright as the
		/// game icon's</param>
		/// <returns>The Dvergr icon, or null without a screen to draw on, like on a dedicated server, or when it couldn't
		/// be made</returns>
		public static Sprite Make(Sprite icon, Color32[] plank, int plankWidth, bool oneBoard, Color? shade)
		{
			if (icon == null || plank == null || plankWidth <= 0 || plank.Length < plankWidth * 2 || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
			{
				return(null);
			}
			try
			{
				return(Reskin(icon, (pixels, width, height) =>
				{
					Color32[] made = (oneBoard ? Retexture(pixels, width, height, plank, plankWidth) : RetextureBoards(pixels, width, height, plank, plankWidth));
					return((shade != null) ? MatchShade(made, pixels, shade.Value) : made);
				}));
			}
			catch (Exception e)
			{
				Plugin.Log.LogWarning("Couldn't lay the plank over the icon " + icon.name + " - " + e.Message);
				return(null);
			}
		}

		/// <summary>
		/// Scales the color of an icon's wood so its lit pixels average a shade, since the game's icons differ in how
		/// bright they are. Metal is left as it is
		/// </summary>
		/// <param name="made">The painted icon's pixels</param>
		/// <param name="icon">The game icon's pixels, which tell its metal apart</param>
		/// <param name="shade">The shade</param>
		/// <returns>The new pixels</returns>
		internal static Color32[] MatchShade(Color32[] made, Color32[] icon, Color shade)
		{
			float brightest = 0f;
			for (int i = 0; i < made.Length; i++)
			{
				if (icon[i].a >= SolidAlpha && !IsMetal(icon[i]))
				{
					brightest = Mathf.Max(brightest, Luma(made[i]));
				}
			}
			float red = 0f;
			float green = 0f;
			float blue = 0f;
			int count = 0;
			for (int i = 0; i < made.Length; i++)
			{
				if (icon[i].a >= SolidAlpha && !IsMetal(icon[i]) && Luma(made[i]) >= brightest * ShadeShare)
				{
					red += made[i].r / 255f;
					green += made[i].g / 255f;
					blue += made[i].b / 255f;
					count++;
				}
			}
			if (red <= 0f || green <= 0f || blue <= 0f)
			{
				return(made);
			}
			Color scale = new Color(shade.r * count / red, shade.g * count / green, shade.b * count / blue);
			Color32[] matched = (Color32[])made.Clone();
			for (int i = 0; i < made.Length; i++)
			{
				if (!IsMetal(icon[i]))
				{
					matched[i] = new Color32(ToByte(made[i].r / 255f * scale.r), ToByte(made[i].g / 255f * scale.g), ToByte(made[i].b / 255f * scale.b), made[i].a);
				}
			}
			return(matched);
		}

		/// <summary>
		/// Makes a Dvergr icon from the game's icon of planks in a metal frame, changing the planks' color alone
		/// </summary>
		/// <param name="icon">The game piece's icon</param>
		/// <param name="scale">What each of the wood's channels is multiplied by</param>
		/// <returns>The Dvergr icon, or null without a screen to draw on, like on a dedicated server, or when it couldn't
		/// be made</returns>
		public static Sprite MakeTinted(Sprite icon, Color scale)
		{
			if (icon == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
			{
				return(null);
			}
			try
			{
				return(Reskin(icon, (pixels, width, height) => TintWood(pixels, scale)));
			}
			catch (Exception e)
			{
				Plugin.Log.LogWarning("Couldn't change the wood's color in the icon " + icon.name + " - " + e.Message);
				return(null);
			}
		}

		/// <summary>
		/// Gives an icon drawn from a piece's model the average color of its look's icons (see MatchShade), in place of
		/// the drawn one
		/// </summary>
		/// <param name="drawn">The drawn icon, which is destroyed once it's replaced</param>
		/// <param name="shade">The shade, or null to keep the icon as it was drawn</param>
		/// <returns>The icon in the shade, or the drawn icon when it keeps its own or couldn't be changed</returns>
		public static Sprite Shaded(Sprite drawn, Color? shade)
		{
			if (drawn == null || shade == null)
			{
				return(drawn);
			}
			try
			{
				Sprite made = Reskin(drawn, (pixels, width, height) => MatchShade(pixels, pixels, shade.Value));
				UnityEngine.Object.Destroy(drawn.texture);
				UnityEngine.Object.Destroy(drawn);
				return(made);
			}
			catch (Exception e)
			{
				Plugin.Log.LogWarning("Couldn't change the shade of the icon " + drawn.name + " - " + e.Message);
				return(drawn);
			}
		}

		/// <summary>
		/// Makes a shorter piece's icon from some of the rows of a game icon (see KeepRows)
		/// </summary>
		/// <param name="icon">The game piece's icon</param>
		/// <param name="kept">The rows kept</param>
		/// <returns>The icon, or null without a screen to draw on, like on a dedicated server, or when it couldn't be
		/// made</returns>
		public static Sprite MakeShortened(Sprite icon, Vector2Int[] kept)
		{
			if (icon == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
			{
				return(null);
			}
			try
			{
				return(Reskin(icon, (pixels, width, height) => KeepRows(pixels, width, height, kept)));
			}
			catch (Exception e)
			{
				Plugin.Log.LogWarning("Couldn't shorten the icon " + icon.name + " - " + e.Message);
				return(null);
			}
		}

		/// <summary>
		/// Keeps some of an icon's rows, moved down together onto the last of them, and clears the rest
		/// </summary>
		/// <param name="icon">The icon's pixels, bottom row first</param>
		/// <param name="width">The icon's width</param>
		/// <param name="height">The icon's height</param>
		/// <param name="kept">The stretches of rows kept, counted from the top, in order - each its first row and the one
		/// after its last</param>
		/// <returns>The new pixels</returns>
		internal static Color32[] KeepRows(Color32[] icon, int width, int height, Vector2Int[] kept)
		{
			Color32[] made = new Color32[icon.Length];
			int to = kept[kept.Length - 1].y - 1;
			for (int i = kept.Length - 1; i >= 0; i--)
			{
				for (int from = kept[i].y - 1; from >= kept[i].x; from--)
				{
					Array.Copy(icon, (height - 1 - from) * width, made, (height - 1 - to) * width, width);
					to--;
				}
			}
			return(made);
		}

		/// <summary>
		/// Changes the color of an icon's wood, leaving its metal as it is
		/// </summary>
		/// <param name="icon">The icon's pixels</param>
		/// <param name="scale">What each of the wood's channels is multiplied by</param>
		/// <returns>The new pixels</returns>
		internal static Color32[] TintWood(Color32[] icon, Color scale)
		{
			Color32[] made = (Color32[])icon.Clone();
			for (int i = 0; i < made.Length; i++)
			{
				Color32 pixel = made[i];
				int strongest = Mathf.Max(pixel.r, Mathf.Max(pixel.g, pixel.b));
				int weakest = Mathf.Min(pixel.r, Mathf.Min(pixel.g, pixel.b));
				if (Luma(pixel) > WoodLuma && strongest - weakest < strongest * WoodSaturation)
				{
					made[i] = new Color32(ToByte(pixel.r / 255f * scale.r), ToByte(pixel.g / 255f * scale.g), ToByte(pixel.b / 255f * scale.b), pixel.a);
				}
			}
			return(made);
		}

		/// <summary>
		/// Reads an icon's pixels, redraws them and makes a sprite of them, centered and sized as the icon
		/// </summary>
		/// <param name="icon">The game piece's icon</param>
		/// <param name="redraw">Makes the new pixels from the icon's, its width and its height</param>
		/// <returns>The Dvergr icon</returns>
		private static Sprite Reskin(Sprite icon, Func<Color32[], int, int, Color32[]> redraw)
		{
			Texture source = icon.texture;
			Rect rect = icon.textureRect;
			int width = Mathf.RoundToInt(rect.width);
			int height = Mathf.RoundToInt(rect.height);
			Color32[] pixels = ReadRegion(source, rect, width, height);
			Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false, false);
			texture.name = icon.name + "_dvergr";
			texture.wrapMode = TextureWrapMode.Clamp;
			texture.filterMode = source.filterMode;
			texture.SetPixels32(redraw(pixels, width, height));
			texture.Apply(false, true);
			// The icon's pivot is from its whole rect, and a packed icon may be cut down to what it draws
			Vector2 pivot = icon.pivot - icon.textureRectOffset;
			Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(pivot.x / width, pivot.y / height), icon.pixelsPerUnit);
			sprite.name = icon.name + "_dvergr";
			return(sprite);
		}

		/// <summary>
		/// Reads part of a texture through a render texture, since the game's textures can't be read directly
		/// </summary>
		/// <param name="source">The texture</param>
		/// <param name="rect">The part to read, in pixels</param>
		/// <param name="width">The part's width</param>
		/// <param name="height">The part's height</param>
		/// <returns>The part's pixels, bottom row first</returns>
		private static Color32[] ReadRegion(Texture source, Rect rect, int width, int height)
		{
			RenderTexture target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
			RenderTexture previous = RenderTexture.active;
			Vector2 scale = new Vector2(rect.width / source.width, rect.height / source.height);
			Vector2 offset = new Vector2(rect.x / source.width, rect.y / source.height);
			Graphics.Blit(source, target, scale, offset);
			RenderTexture.active = target;
			Texture2D copy = new Texture2D(width, height, TextureFormat.RGBA32, false, false);
			copy.ReadPixels(new Rect(0, 0, width, height), 0, 0);
			RenderTexture.active = previous;
			RenderTexture.ReleaseTemporary(target);
			Color32[] pixels = copy.GetPixels32();
			UnityEngine.Object.Destroy(copy);
			return(pixels);
		}

		/// <summary>
		/// Lays a plank over an icon - each drawn pixel taking the plank's color where it falls along and across the
		/// piece, as bright as the icon's shading there, and keeping its see-through
		/// </summary>
		/// <param name="icon">The icon's pixels, a row at a time</param>
		/// <param name="width">The icon's width</param>
		/// <param name="height">The icon's height</param>
		/// <param name="plank">The plank's pixels, a row at a time with its grain along the rows</param>
		/// <param name="plankWidth">How long each of the plank's rows is</param>
		/// <returns>The new pixels</returns>
		internal static Color32[] Retexture(Color32[] icon, int width, int height, Color32[] plank, int plankWidth)
		{
			int plankHeight = plank.Length / plankWidth;
			float[] luma = new float[icon.Length];
			float brightest = 0f;
			for (int i = 0; i < icon.Length; i++)
			{
				luma[i] = Luma(icon[i]);
				if (icon[i].a >= SolidAlpha)
				{
					brightest = Mathf.Max(brightest, luma[i]);
				}
			}
			float[] shade = Blur(luma, icon, width, height);
			// The piece's own pixels - solid and lit, leaving out its shadow
			bool[] piece = new bool[icon.Length];
			float count = 0f;
			float meanX = 0f;
			float meanY = 0f;
			for (int i = 0; i < icon.Length; i++)
			{
				piece[i] = icon[i].a >= SolidAlpha && luma[i] >= brightest * LitShare;
				if (piece[i])
				{
					count++;
					meanX += i % width;
					meanY += i / width;
				}
			}
			if (count == 0f)
			{
				return((Color32[])icon.Clone());
			}
			meanX /= count;
			meanY /= count;
			Vector2 along = LongAxis(piece, width, meanX, meanY);
			Vector2 across = new Vector2(-along.y, along.x);
			float minAlong = float.MaxValue;
			float maxAlong = float.MinValue;
			float minAcross = float.MaxValue;
			float maxAcross = float.MinValue;
			for (int i = 0; i < icon.Length; i++)
			{
				if (!piece[i])
				{
					continue;
				}
				Vector2 offset = new Vector2(i % width - meanX, i / width - meanY);
				minAlong = Mathf.Min(minAlong, Vector2.Dot(offset, along));
				maxAlong = Mathf.Max(maxAlong, Vector2.Dot(offset, along));
				minAcross = Mathf.Min(minAcross, Vector2.Dot(offset, across));
				maxAcross = Mathf.Max(maxAcross, Vector2.Dot(offset, across));
			}
			float plankMean = 0f;
			foreach (Color32 pixel in plank)
			{
				plankMean += Luma(pixel);
			}
			plankMean = Mathf.Max(plankMean / plank.Length, 0.001f);
			Color32[] made = new Color32[icon.Length];
			for (int i = 0; i < icon.Length; i++)
			{
				if (icon[i].a == 0)
				{
					made[i] = icon[i];
					continue;
				}
				Vector2 offset = new Vector2(i % width - meanX, i / width - meanY);
				float u = Mathf.InverseLerp(minAlong, maxAlong, Vector2.Dot(offset, along)) * (plankWidth - 1);
				float v = Mathf.InverseLerp(minAcross, maxAcross, Vector2.Dot(offset, across)) * (plankHeight - 1);
				Color color = Sample(plank, plankWidth, plankHeight, u, v);
				float scale = shade[i] / plankMean * GrainScale(LumaOf(color), plankMean);
				made[i] = new Color32(ToByte(color.r * scale), ToByte(color.g * scale), ToByte(color.b * scale), icon[i].a);
			}
			return(made);
		}

		/// <summary>
		/// Lays a plank over an icon of several boards - each drawn pixel taking the plank's color with its grain running
		/// the way the icon's grain and edges run around it, repeated along and across, as bright as the icon's shading
		/// there with its seams and edges kept, and keeping its see-through. Metal, which is bluer than wood, is left as
		/// it is
		/// </summary>
		/// <remarks>
		/// Each pixel's place in the plank is its position measured along and across its grain. Within a board the grain
		/// runs one way, so the plank lies flat across the board, and where the way changes at a board's edge the plank
		/// starts afresh, as the next board does
		/// </remarks>
		/// <param name="icon">The icon's pixels, a row at a time</param>
		/// <param name="width">The icon's width</param>
		/// <param name="height">The icon's height</param>
		/// <param name="plank">The plank's pixels, a row at a time with its grain along the rows</param>
		/// <param name="plankWidth">How long each of the plank's rows is</param>
		/// <returns>The new pixels</returns>
		internal static Color32[] RetextureBoards(Color32[] icon, int width, int height, Color32[] plank, int plankWidth)
		{
			int plankHeight = plank.Length / plankWidth;
			float[] luma = new float[icon.Length];
			bool[] solid = new bool[icon.Length];
			for (int i = 0; i < icon.Length; i++)
			{
				luma[i] = Luma(icon[i]);
				solid[i] = icon[i].a >= SolidAlpha;
			}
			float[] shade = Blur(luma, icon, width, height);
			// How the brightness changes around each pixel, which runs across the grain and the boards' edges
			float[] xx = new float[icon.Length];
			float[] xy = new float[icon.Length];
			float[] yy = new float[icon.Length];
			for (int y = 0; y < height; y++)
			{
				for (int x = 0; x < width; x++)
				{
					int at = y * width + x;
					if (!solid[at])
					{
						continue;
					}
					float gx = (LumaNear(luma, solid, width, height, x + 1, y, at) - LumaNear(luma, solid, width, height, x - 1, y, at)) / 2f;
					float gy = (LumaNear(luma, solid, width, height, x, y + 1, at) - LumaNear(luma, solid, width, height, x, y - 1, at)) / 2f;
					xx[at] = gx * gx;
					xy[at] = gx * gy;
					yy[at] = gy * gy;
				}
			}
			xx = Smooth(xx, solid, width, height, GrainSmoothing);
			xy = Smooth(xy, solid, width, height, GrainSmoothing);
			yy = Smooth(yy, solid, width, height, GrainSmoothing);
			float plankMean = 0f;
			foreach (Color32 pixel in plank)
			{
				plankMean += Luma(pixel);
			}
			plankMean = Mathf.Max(plankMean / plank.Length, 0.001f);
			float scale = (plankHeight - 1) / Mathf.Max(BoardAcross * width, 1f);
			Color32[] made = new Color32[icon.Length];
			for (int i = 0; i < icon.Length; i++)
			{
				if (icon[i].a == 0 || IsMetal(icon[i]))
				{
					made[i] = icon[i];
					continue;
				}
				float angle = GrainAngle(xx[i], xy[i], yy[i]);
				Vector2 along = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
				int x = i % width;
				int y = i / width;
				float u = (x * along.x + y * along.y) * scale;
				float v = (y * along.x - x * along.y) * scale;
				Color color = Sample(plank, plankWidth, plankHeight, PlankMapping.Mirror(u, plankWidth - 1), PlankMapping.Mirror(v, plankHeight - 1));
				float detail = luma[i] - shade[i];
				float light = shade[i] + ((Mathf.Abs(detail) > KeepDetail) ? detail : 0f);
				float lighting = Mathf.Max(0f, light) / plankMean * GrainScale(LumaOf(color), plankMean);
				made[i] = new Color32(ToByte(color.r * lighting), ToByte(color.g * lighting), ToByte(color.b * lighting), icon[i].a);
			}
			return(made);
		}

		/// <summary>
		/// The way the grain runs at a pixel, square to the way its brightness changes most, rounded to one of
		/// GrainDirections ways
		/// </summary>
		/// <param name="xx">How much the brightness changes across, squared, around the pixel</param>
		/// <param name="xy">How much it changes across times how much up</param>
		/// <param name="yy">How much it changes up, squared</param>
		/// <returns>The grain's angle from across, in radians</returns>
		internal static float GrainAngle(float xx, float xy, float yy)
		{
			float angle = 0.5f * Mathf.Atan2(2f * xy, xx - yy) + Mathf.PI / 2f;
			float step = Mathf.PI / GrainDirections;
			return(Mathf.Round(angle / step) * step);
		}

		/// <summary>
		/// Whether an icon's pixel is metal, like a door's handle, rather than wood - bluer than it is red
		/// </summary>
		/// <param name="pixel">The pixel</param>
		/// <returns>True for metal</returns>
		internal static bool IsMetal(Color32 pixel)
		{
			return(pixel.b > pixel.r);
		}

		/// <summary>
		/// A pixel's brightness, or the brightness of the pixel it's next to when it's off the icon or see-through, so the
		/// icon's outline isn't taken for an edge
		/// </summary>
		/// <param name="luma">Each pixel's brightness</param>
		/// <param name="solid">Which pixels are solid</param>
		/// <param name="width">The icon's width</param>
		/// <param name="height">The icon's height</param>
		/// <param name="x">The pixel across</param>
		/// <param name="y">The pixel up</param>
		/// <param name="from">The pixel it's next to</param>
		/// <returns>The brightness</returns>
		private static float LumaNear(float[] luma, bool[] solid, int width, int height, int x, int y, int from)
		{
			if (x < 0 || y < 0 || x >= width || y >= height || !solid[y * width + x])
			{
				return(luma[from]);
			}
			return(luma[y * width + x]);
		}

		/// <summary>
		/// Averages values over the solid pixels around each, a pixel each way at a time
		/// </summary>
		/// <param name="values">Each pixel's value</param>
		/// <param name="solid">Which pixels are solid</param>
		/// <param name="width">The icon's width</param>
		/// <param name="height">The icon's height</param>
		/// <param name="passes">How many times to average them</param>
		/// <returns>The averaged values</returns>
		private static float[] Smooth(float[] values, bool[] solid, int width, int height, int passes)
		{
			float[] current = values;
			for (int pass = 0; pass < passes; pass++)
			{
				float[] next = new float[current.Length];
				for (int y = 0; y < height; y++)
				{
					for (int x = 0; x < width; x++)
					{
						int at = y * width + x;
						if (!solid[at])
						{
							continue;
						}
						float sum = 0f;
						float count = 0f;
						for (int dy = -1; dy <= 1; dy++)
						{
							for (int dx = -1; dx <= 1; dx++)
							{
								int nx = x + dx;
								int ny = y + dy;
								if (nx < 0 || ny < 0 || nx >= width || ny >= height || !solid[ny * width + nx])
								{
									continue;
								}
								sum += current[ny * width + nx];
								count++;
							}
						}
						next[at] = sum / count;
					}
				}
				current = next;
			}
			return(current);
		}

		/// <summary>
		/// Finds the way a piece's pixels spread farthest
		/// </summary>
		/// <param name="piece">Which pixels are the piece's, a row at a time</param>
		/// <param name="width">The icon's width</param>
		/// <param name="meanX">The middle of the piece's pixels across</param>
		/// <param name="meanY">The middle of the piece's pixels up</param>
		/// <returns>The way, of length one</returns>
		internal static Vector2 LongAxis(bool[] piece, int width, float meanX, float meanY)
		{
			float xx = 0f;
			float xy = 0f;
			float yy = 0f;
			for (int i = 0; i < piece.Length; i++)
			{
				if (!piece[i])
				{
					continue;
				}
				float dx = i % width - meanX;
				float dy = i / width - meanY;
				xx += dx * dx;
				xy += dx * dy;
				yy += dy * dy;
			}
			float angle = 0.5f * Mathf.Atan2(2f * xy, xx - yy);
			return(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
		}

		/// <summary>
		/// Blurs the brightness of an icon's drawn pixels over the drawn pixels around each, leaving out the background
		/// </summary>
		/// <param name="luma">Each pixel's brightness</param>
		/// <param name="icon">The icon's pixels</param>
		/// <param name="width">The icon's width</param>
		/// <param name="height">The icon's height</param>
		/// <returns>The blurred brightness</returns>
		private static float[] Blur(float[] luma, Color32[] icon, int width, int height)
		{
			float[] current = (float[])luma.Clone();
			for (int pass = 0; pass < BlurPasses; pass++)
			{
				float[] next = new float[current.Length];
				for (int y = 0; y < height; y++)
				{
					for (int x = 0; x < width; x++)
					{
						int at = y * width + x;
						if (icon[at].a == 0)
						{
							continue;
						}
						float sum = 0f;
						float count = 0f;
						for (int dy = -1; dy <= 1; dy++)
						{
							for (int dx = -1; dx <= 1; dx++)
							{
								int nx = x + dx;
								int ny = y + dy;
								if (nx < 0 || ny < 0 || nx >= width || ny >= height || icon[ny * width + nx].a == 0)
								{
									continue;
								}
								sum += current[ny * width + nx];
								count++;
							}
						}
						next[at] = sum / count;
					}
				}
				current = next;
			}
			return(current);
		}

		/// <summary>
		/// Reads the plank's color between its pixels, blending the four around the spot
		/// </summary>
		/// <param name="plank">The plank's pixels</param>
		/// <param name="width">How long each row is</param>
		/// <param name="height">How many rows there are</param>
		/// <param name="u">How far along, in pixels</param>
		/// <param name="v">How far across, in pixels</param>
		/// <returns>The color</returns>
		private static Color Sample(Color32[] plank, int width, int height, float u, float v)
		{
			int x0 = Mathf.Clamp(Mathf.FloorToInt(u), 0, width - 1);
			int y0 = Mathf.Clamp(Mathf.FloorToInt(v), 0, height - 1);
			int x1 = Mathf.Min(x0 + 1, width - 1);
			int y1 = Mathf.Min(y0 + 1, height - 1);
			float fx = Mathf.Clamp01(u - x0);
			float fy = Mathf.Clamp01(v - y0);
			Color bottom = Color.Lerp(plank[y0 * width + x0], plank[y0 * width + x1], fx);
			Color top = Color.Lerp(plank[y1 * width + x0], plank[y1 * width + x1], fx);
			return(Color.Lerp(bottom, top, fy));
		}

		/// <summary>
		/// Works out how much to scale a plank color by to draw its darker grain farther below the plank's middle
		/// brightness (see GrainDarken), leaving its lighter wood as it is
		/// </summary>
		/// <param name="luma">The plank color's brightness, from 0 to 1</param>
		/// <param name="plankMean">The plank's middle brightness, from 0 to 1</param>
		/// <returns>The scale, 1 for wood at or above the middle</returns>
		internal static float GrainScale(float luma, float plankMean)
		{
			if (luma >= plankMean || luma <= 0.001f)
			{
				return(1f);
			}
			float darkened = Mathf.Max(0f, plankMean - (plankMean - luma) * GrainDarken);
			return(darkened / luma);
		}

		/// <summary>
		/// A color's brightness, as the eye sees it
		/// </summary>
		/// <param name="color">The color</param>
		/// <returns>Its brightness, from 0 to 1</returns>
		private static float LumaOf(Color color)
		{
			return(0.299f * color.r + 0.587f * color.g + 0.114f * color.b);
		}

		/// <summary>
		/// A pixel's brightness, as the eye sees it
		/// </summary>
		/// <param name="pixel">The pixel</param>
		/// <returns>Its brightness, from 0 to 1</returns>
		internal static float Luma(Color32 pixel)
		{
			return((0.299f * pixel.r + 0.587f * pixel.g + 0.114f * pixel.b) / 255f);
		}

		/// <summary>
		/// Turns a channel from 0 to 1 into a byte, clamped
		/// </summary>
		/// <param name="value">The channel</param>
		/// <returns>The byte</returns>
		private static byte ToByte(float value)
		{
			return((byte)Mathf.Clamp(Mathf.RoundToInt(value * 255f), 0, 255));
		}
	}
}
