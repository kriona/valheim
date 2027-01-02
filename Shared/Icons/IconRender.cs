using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kriona.Icons
{
	/// <summary>
	/// Makes a piece's icon by drawing its model, for a piece the game has no icon of its own to reskin, like a curved
	/// wall - lit by a light of its own and seen from far off through a narrow camera, so it looks drawn flat
	/// </summary>
	/// <remarks>
	/// Only what the piece draws is copied into the shot, so none of its components wake. The copy is drawn on a layer
	/// nothing in the game uses, which only the shot's camera and light see
	/// </remarks>
	internal static class IconRender
	{
		/// <summary>
		/// The layer the shot is drawn on, which the game leaves unused
		/// </summary>
		private const int ShotLayer = 31;

		/// <summary>
		/// The camera's field of view in degrees, small enough that the piece looks drawn flat
		/// </summary>
		private const float FieldOfView = 0.5f;

		/// <summary>
		/// How much room is left around the piece, as a share of its size
		/// </summary>
		private const float Margin = 1.08f;

		/// <summary>
		/// How many times larger than the icon the shot is drawn, before it's shrunk down to smooth its edges
		/// </summary>
		private const int Oversample = 2;

		/// <summary>
		/// The ambient light the shot is lit by besides its own light, a plain gray so the wood keeps its own color
		/// </summary>
		private static readonly Color ShotAmbient = new Color(0.45f, 0.45f, 0.45f, 1f);

		/// <summary>
		/// Makes an icon of a piece, the size of the icon it replaces
		/// </summary>
		/// <param name="piece">The piece, which may be inactive</param>
		/// <param name="like">The icon it replaces, for its size and pixels per unit</param>
		/// <param name="turn">How the piece is turned in the shot, which looks at it from the front</param>
		/// <param name="least">How many meters the icon shows at least, so a piece smaller than that is drawn smaller, or
		/// 0 to fill the icon with any piece</param>
		/// <returns>The icon, or null without a screen to draw on, like on a dedicated server, or when it couldn't be
		/// made</returns>
		public static Sprite Make(GameObject piece, Sprite like, Quaternion turn, float least = 0f)
		{
			if (piece == null || like == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
			{
				return(null);
			}
			GameObject stand = null;
			GameObject camera = null;
			GameObject light = null;
			try
			{
				stand = StandIn(piece, turn);
				if (stand == null)
				{
					return(null);
				}
				camera = new GameObject("Kriona icon camera");
				light = new GameObject("Kriona icon light");
				return(Shoot(stand, camera, light, like, least));
			}
			catch (Exception e)
			{
				Debug.LogWarning("Couldn't draw the icon of " + piece.name + " - " + e.Message);
				return(null);
			}
			finally
			{
				DestroyNow(stand);
				DestroyNow(camera);
				DestroyNow(light);
			}
		}

		/// <summary>
		/// Copies what a piece draws, as it's drawn new, into an object of meshes alone on the shot's layer, turned and
		/// centered on its middle
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <param name="turn">How it's turned</param>
		/// <returns>The copy, active, or null when the piece draws nothing</returns>
		private static GameObject StandIn(GameObject piece, Quaternion turn)
		{
			Transform root = piece.transform;
			HashSet<Renderer> distant = DistantRenderers(piece);
			GameObject stand = new GameObject("Kriona icon " + piece.name);
			stand.SetActive(false);
			stand.layer = ShotLayer;
			int parts = 0;
			foreach (MeshRenderer renderer in piece.GetComponentsInChildren<MeshRenderer>(true))
			{
				MeshFilter filter = renderer.GetComponent<MeshFilter>();
				if (!renderer.enabled || distant.Contains(renderer) || filter == null || filter.sharedMesh == null || !IsActiveUnder(renderer.transform, root))
				{
					continue;
				}
				GameObject part = new GameObject(renderer.name);
				part.layer = ShotLayer;
				part.transform.SetParent(stand.transform, false);
				part.transform.localPosition = turn * root.InverseTransformPoint(renderer.transform.position);
				part.transform.localRotation = turn * (Quaternion.Inverse(root.rotation) * renderer.transform.rotation);
				part.transform.localScale = DivideBy(renderer.transform.lossyScale, root.lossyScale);
				part.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
				MeshRenderer drawn = part.AddComponent<MeshRenderer>();
				drawn.sharedMaterials = renderer.sharedMaterials;
				drawn.shadowCastingMode = ShadowCastingMode.Off;
				drawn.receiveShadows = false;
				parts++;
			}
			if (parts == 0)
			{
				DestroyNow(stand);
				return(null);
			}
			stand.SetActive(true);
			Bounds bounds = Bounds(stand);
			foreach (Transform part in stand.transform)
			{
				part.localPosition -= bounds.center;
			}
			return(stand);
		}

		/// <summary>
		/// Checks whether a part of a piece and its parents up to the piece are active, which works for a piece kept under
		/// an inactive object, where activeInHierarchy doesn't
		/// </summary>
		/// <param name="part">The part</param>
		/// <param name="root">The piece, which isn't checked</param>
		/// <returns>True when nothing between them is inactive</returns>
		private static bool IsActiveUnder(Transform part, Transform root)
		{
			for (Transform current = part; current != null && current != root; current = current.parent)
			{
				if (!current.gameObject.activeSelf)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Draws the copy of a piece from in front, fitted to the icon, and reads it into a sprite
		/// </summary>
		/// <param name="stand">The copy, centered at the world's origin</param>
		/// <param name="cameraObject">An empty object to hold the camera</param>
		/// <param name="lightObject">An empty object to hold the light</param>
		/// <param name="like">The icon it replaces</param>
		/// <param name="least">How many meters the icon shows at least</param>
		/// <returns>The icon</returns>
		private static Sprite Shoot(GameObject stand, GameObject cameraObject, GameObject lightObject, Sprite like, float least)
		{
			int width = Mathf.RoundToInt(like.rect.width);
			int height = Mathf.RoundToInt(like.rect.height);
			Bounds bounds = Bounds(stand);
			float aspect = (float)width / height;
			float across = Mathf.Max(bounds.size.y, bounds.size.x / aspect, least) * Margin;
			float distance = (across * 0.5f) / Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad) + bounds.extents.z;

			Camera camera = cameraObject.AddComponent<Camera>();
			camera.enabled = false;
			camera.clearFlags = CameraClearFlags.SolidColor;
			camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
			camera.cullingMask = 1 << ShotLayer;
			camera.fieldOfView = FieldOfView;
			camera.nearClipPlane = Mathf.Max(0.3f, distance - bounds.size.z * 2f);
			camera.farClipPlane = distance + bounds.size.z * 2f;
			camera.allowHDR = false;
			camera.allowMSAA = false;
			cameraObject.transform.position = new Vector3(0f, 0f, distance);
			cameraObject.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

			Light light = lightObject.AddComponent<Light>();
			light.type = LightType.Directional;
			light.cullingMask = 1 << ShotLayer;
			light.shadows = LightShadows.None;
			lightObject.transform.rotation = Quaternion.Euler(5f, 180f, 5f);

			RenderTexture previous = RenderTexture.active;
			RenderTexture shot = RenderTexture.GetTemporary(width * Oversample, height * Oversample, 24, RenderTextureFormat.ARGB32);
			RenderTexture small = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
			// The camera is far enough off that the scene's fog would tint the whole piece its color, and the scene's
			// ambient light is the weather's and time of day's
			bool fog = RenderSettings.fog;
			AmbientMode ambientMode = RenderSettings.ambientMode;
			Color ambientLight = RenderSettings.ambientLight;
			try
			{
				RenderSettings.fog = false;
				RenderSettings.ambientMode = AmbientMode.Flat;
				RenderSettings.ambientLight = ShotAmbient;
				camera.targetTexture = shot;
				camera.Render();
				camera.targetTexture = null;
				Graphics.Blit(shot, small);
				RenderTexture.active = small;
				Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
				texture.name = stand.name;
				texture.wrapMode = TextureWrapMode.Clamp;
				texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
				texture.Apply(false, true);
				Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), like.pixelsPerUnit);
				sprite.name = stand.name;
				return(sprite);
			}
			finally
			{
				RenderSettings.fog = fog;
				RenderSettings.ambientMode = ambientMode;
				RenderSettings.ambientLight = ambientLight;
				RenderTexture.active = previous;
				RenderTexture.ReleaseTemporary(shot);
				RenderTexture.ReleaseTemporary(small);
			}
		}

		/// <summary>
		/// Finds the renderers a piece draws only from far off - those of its LOD group's levels after the first
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <returns>The renderers</returns>
		private static HashSet<Renderer> DistantRenderers(GameObject piece)
		{
			HashSet<Renderer> distant = new HashSet<Renderer>();
			foreach (LODGroup group in piece.GetComponentsInChildren<LODGroup>(true))
			{
				LOD[] lods = group.GetLODs();
				for (int i = 1; i < lods.Length; i++)
				{
					foreach (Renderer renderer in lods[i].renderers)
					{
						if (renderer != null)
						{
							distant.Add(renderer);
						}
					}
				}
			}
			return(distant);
		}

		/// <summary>
		/// The bounds of everything an object draws, in world space
		/// </summary>
		/// <param name="gameObject">The object, active</param>
		/// <returns>The bounds</returns>
		private static Bounds Bounds(GameObject gameObject)
		{
			Renderer[] renderers = gameObject.GetComponentsInChildren<Renderer>();
			Bounds bounds = renderers[0].bounds;
			for (int i = 1; i < renderers.Length; i++)
			{
				bounds.Encapsulate(renderers[i].bounds);
			}
			return(bounds);
		}

		/// <summary>
		/// Divides one scale by another, axis by axis
		/// </summary>
		/// <param name="scale">The scale</param>
		/// <param name="by">The scale to divide it by</param>
		/// <returns>The scale divided</returns>
		private static Vector3 DivideBy(Vector3 scale, Vector3 by)
		{
			return(new Vector3(scale.x / by.x, scale.y / by.y, scale.z / by.z));
		}

		/// <summary>
		/// Destroys an object at once, so nothing draws it in the frame it was made in
		/// </summary>
		/// <param name="gameObject">The object, or null</param>
		private static void DestroyNow(GameObject gameObject)
		{
			if (gameObject != null)
			{
				UnityEngine.Object.DestroyImmediate(gameObject);
			}
		}
	}
}
