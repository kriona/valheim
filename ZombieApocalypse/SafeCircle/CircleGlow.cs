using UnityEngine;

namespace ZombieApocalypse
{
	/// <summary>
	/// The white glow materials of the safe circle's wall - the strip of light on the ground along its foot and the
	/// motes rising from it - both drawn with the game's additive particle shader, so they add light rather than cover
	/// what's behind them
	/// </summary>
	/// <remarks>
	/// The shader is the one a wisp light's flames use. It draws both sides of a face and multiplies its texture by
	/// the vertex or particle color, so the strip fades by its vertex colors and the motes by their particles' colors
	/// </remarks>
	internal static class CircleGlow
	{
		/// <summary>
		/// The game's additive particle shader, by name and on the wisp light it's taken from when the name isn't found
		/// </summary>
		private const string ShaderName = "Legacy Shaders/Particles/Additive";
		private const string ShaderSource = "demister_ball";

		/// <summary>
		/// The tint the shader doubles, so this leaves the colors as they are
		/// </summary>
		private static readonly Color NeutralTint = new Color(0.5f, 0.5f, 0.5f, 0.5f);

		private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
		private static readonly int TintColorId = Shader.PropertyToID("_TintColor");

		private static Material strip;
		private static Material mote;
		private static Texture2D moteTexture;

		/// <summary>
		/// Whether the shader couldn't be found, so it's looked for only once
		/// </summary>
		private static bool missing;

		/// <summary>
		/// The strip's material - plain white, faded by the strip's vertex colors
		/// </summary>
		/// <returns>The material, or null when the shader can't be found</returns>
		public static Material Strip()
		{
			if (strip == null)
			{
				strip = Create("ZombieApocalypse_SafeCircleGlow", Texture2D.whiteTexture);
			}
			return(strip);
		}

		/// <summary>
		/// The motes' material - a soft white dot
		/// </summary>
		/// <returns>The material, or null when the shader can't be found</returns>
		public static Material Mote()
		{
			if (mote == null)
			{
				mote = Create("ZombieApocalypse_SafeCircleMote", MoteTexture());
			}
			return(mote);
		}

		/// <summary>
		/// Makes a material with the additive shader, a texture and the neutral tint
		/// </summary>
		/// <param name="name">The material's name</param>
		/// <param name="texture">Its texture</param>
		/// <returns>The material, or null when the shader can't be found</returns>
		private static Material Create(string name, Texture texture)
		{
			Shader shader = FindShader();
			if (shader == null)
			{
				return(null);
			}
			Material material = new Material(shader);
			material.name = name;
			material.SetTexture(MainTexId, texture);
			material.SetColor(TintColorId, NeutralTint);
			return(material);
		}

		/// <summary>
		/// Finds the additive particle shader by its name, or on the wisp light's flames
		/// </summary>
		/// <returns>The shader, or null when it can't be found</returns>
		private static Shader FindShader()
		{
			if (missing)
			{
				return(null);
			}
			Shader shader = Shader.Find(ShaderName);
			if (shader != null)
			{
				return(shader);
			}
			GameObject source = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(ShaderSource) : null);
			if (source != null)
			{
				foreach (Renderer renderer in source.GetComponentsInChildren<Renderer>(true))
				{
					Material material = renderer.sharedMaterial;
					if (material != null && material.shader != null && material.shader.name == ShaderName)
					{
						return(material.shader);
					}
				}
			}
			missing = true;
			Plugin.Log.LogWarning("Couldn't find the additive particle shader, so the safe circle's wall doesn't glow");
			return(null);
		}

		/// <summary>
		/// Draws a soft white dot, brightest in the middle and fading to nothing at its edge, the first time it's
		/// needed
		/// </summary>
		/// <returns>The texture</returns>
		private static Texture2D MoteTexture()
		{
			if (moteTexture != null)
			{
				return(moteTexture);
			}
			const int size = 32;
			float radius = size * 0.5f;
			moteTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
			moteTexture.name = "ZombieApocalypse_SafeCircleMote";
			moteTexture.wrapMode = TextureWrapMode.Clamp;
			moteTexture.filterMode = FilterMode.Bilinear;
			Color[] pixels = new Color[size * size];
			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius)) / radius;
					float fade = Mathf.Clamp01(1f - distance);
					pixels[y * size + x] = new Color(1f, 1f, 1f, fade * fade);
				}
			}
			moteTexture.SetPixels(pixels);
			moteTexture.Apply();
			return(moteTexture);
		}
	}
}
