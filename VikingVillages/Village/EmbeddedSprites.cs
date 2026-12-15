using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Makes sprites of the images carried in the DLL (see VikingVillages.csproj) - the emote wheel's icons and the
	/// cities' map icon - kept from one world to the next
	/// </summary>
	internal static class EmbeddedSprites
	{
		/// <summary>
		/// The sprites made, by the image's name in the DLL
		/// </summary>
		private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

		/// <summary>
		/// Gets the sprite of an image carried in the DLL, making it the first time - with mipmaps, so it stays smooth
		/// drawn small, and kept from being unloaded with the world's unused assets
		/// </summary>
		/// <param name="name">The image's name in the DLL</param>
		/// <returns>The sprite, or null when the image is missing or can't be read</returns>
		internal static Sprite Get(string name)
		{
			if (sprites.TryGetValue(name, out Sprite known) && known != null)
			{
				return(known);
			}
			byte[] data;
			using (System.IO.Stream stream = typeof(Plugin).Assembly.GetManifestResourceStream(name))
			{
				if (stream == null)
				{
					Plugin.Log.LogWarning("No image " + name + " in the DLL");
					return(null);
				}
				using (System.IO.MemoryStream memory = new System.IO.MemoryStream())
				{
					stream.CopyTo(memory);
					data = memory.ToArray();
				}
			}
			Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, true);
			if (!texture.LoadImage(data))
			{
				Object.Destroy(texture);
				Plugin.Log.LogWarning("Can't read the image " + name + " in the DLL");
				return(null);
			}
			texture.name = name;
			texture.wrapMode = TextureWrapMode.Clamp;
			texture.hideFlags = HideFlags.DontUnloadUnusedAsset;
			Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
			sprite.name = name;
			sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
			sprites[name] = sprite;
			return(sprite);
		}
	}
}
