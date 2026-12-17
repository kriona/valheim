using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

namespace RecentLogins.Menu
{
	/// <summary>
	/// The game's server icon from its Join menu's list - a stack of server racks - as a sprite asset a card's text
	/// shows inline beside a server's name (see LoginText.ServerIconTag)
	/// </summary>
	internal static class ServerIcon
	{
		/// <summary>
		/// Name of the game's sprite, the icon its server list shows for a server it reached - the plain one of its four
		/// connection icons, which go unknown, trying, success and failed (see ConnectIcons)
		/// </summary>
		private const string SpriteName = "server_connect_2";

		/// <summary>
		/// Shader of a TextMeshPro sprite asset, used when no sprite asset of the game's is loaded to take it from
		/// </summary>
		private const string SpriteShader = "TextMeshPro/Sprite";

		/// <summary>
		/// The version TextMeshPro's sprite assets are at, set so it doesn't rebuild the asset's tables from its list of
		/// old-style sprites, which is empty
		/// </summary>
		private const string AssetVersion = "1.1.0";

		/// <summary>
		/// Private unicode the icon is filed under, as TextMeshPro files a sprite found by name
		/// </summary>
		private const uint SpriteUnicode = 0xFFFE;

		private static TMP_SpriteAsset asset;

		/// <summary>
		/// Gets the sprite asset holding the game's server icon, made the first time it's asked for, sized and placed to
		/// stand centered on the capitals of the cards' font (see IconFit)
		/// </summary>
		/// <param name="font">The cards' font</param>
		/// <returns>The asset, or null when the game's sprite or the shader to draw it with isn't loaded</returns>
		public static TMP_SpriteAsset Get(TMP_FontAsset font)
		{
			if (asset != null)
			{
				return(asset);
			}
			Sprite sprite = FindSprite();
			Shader shader = FindShader();
			if (sprite == null || shader == null)
			{
				return(null);
			}
			Material material = new Material(shader);
			material.SetTexture(ShaderUtilities.ID_MainTex, sprite.texture);
			material.hideFlags = HideFlags.HideAndDontSave;
			TMP_SpriteAsset made = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
			made.name = "RecentLogins ServerIcon";
			made.hideFlags = HideFlags.HideAndDontSave;
			AccessTools.Field(typeof(TMP_Asset), "m_Version").SetValue(made, AssetVersion);
			made.spriteSheet = sprite.texture;
			made.material = material;
			Rect rect = sprite.textureRect;
			GlyphMetrics metrics = new GlyphMetrics(rect.width, rect.height, 0f, IconFit.BearingY(rect.height), rect.width);
			GlyphRect glyphRect = new GlyphRect(Mathf.RoundToInt(rect.x), Mathf.RoundToInt(rect.y), Mathf.RoundToInt(rect.width), Mathf.RoundToInt(rect.height));
			TMP_SpriteGlyph glyph = new TMP_SpriteGlyph(0, metrics, glyphRect, 1f, 0, sprite);
			made.spriteGlyphTable.Add(glyph);
			TMP_SpriteCharacter character = new TMP_SpriteCharacter(SpriteUnicode, made, glyph);
			character.name = LoginText.ServerIconName;
			character.scale = ((font != null) ? IconFit.CharacterScale(font.faceInfo.capLine, font.faceInfo.ascentLine) : 1f);
			made.spriteCharacterTable.Add(character);
			made.UpdateLookupTables();
			asset = made;
			return(asset);
		}

		/// <summary>
		/// Finds the game's server icon among the loaded sprites, which the main menu's server list loads
		/// </summary>
		/// <returns>The sprite, or null when it isn't loaded</returns>
		private static Sprite FindSprite()
		{
			foreach (Sprite sprite in Resources.FindObjectsOfTypeAll<Sprite>())
			{
				if (sprite.name == SpriteName)
				{
					return(sprite);
				}
			}
			return(null);
		}

		/// <summary>
		/// Finds the shader TextMeshPro draws sprites with - the one a loaded sprite asset of the game's uses, like its
		/// gamepad buttons', or else by its name
		/// </summary>
		/// <returns>The shader, or null when it isn't loaded</returns>
		private static Shader FindShader()
		{
			foreach (TMP_SpriteAsset loaded in Resources.FindObjectsOfTypeAll<TMP_SpriteAsset>())
			{
				if (loaded != asset && loaded.material != null && loaded.material.shader != null)
				{
					return(loaded.material.shader);
				}
			}
			return(Shader.Find(SpriteShader));
		}
	}
}
