using UnityEngine;

namespace LightColor
{
	/// <summary>
	/// Added to every built piece with lights and every sign, keeping their color in step with the color text stored
	/// on the piece and letting the player type a new one, like the text on a sign
	/// </summary>
	/// <remarks>
	/// The color is stored in the piece's ZDO, which the server saves with the world and sends to other players
	/// without needing the mod itself. Players without the mod ignore it and see the light's own color
	/// </remarks>
	public class LightTint : MonoBehaviour, TextReceiver
	{
		/// <summary>
		/// ZDO key holding the settings text as typed, like "blue 150% 20m", blank for the piece's own settings
		/// </summary>
		internal static readonly int ColorHash = "kriona.LightColor".GetStableHashCode();

		private const int CharacterLimit = 32;

		/// <summary>
		/// Seconds between checks for colors changed by other players
		/// </summary>
		private const float RefreshInterval = 0.25f;

		private ZNetView nview;

		/// <summary>
		/// When Update next checks the ZDO, started at a random point in the first interval so the pieces loaded
		/// together don't all check on the same frame
		/// </summary>
		private float nextRefresh;
		private Tintable tintable;

		/// <summary>
		/// The ZDO data revision last checked, so the color is only read again when the ZDO changes
		/// </summary>
		private uint revision;
		private bool checkedRevision;

		/// <summary>
		/// The settings text currently shown on the lights, or null when the lights haven't been set since they were scanned
		/// </summary>
		private string applied = "";

		/// <summary>
		/// The stored settings the piece is showing
		/// </summary>
		public LightSettings Settings { get; private set; } = LightSettings.Default;

		/// <summary>
		/// Whether the piece has anything left to color - a light, a particle system or a recolorable material
		/// </summary>
		public bool HasEffects
		{
			get
			{
				return(tintable.HasEffects);
			}
		}

		/// <summary>
		/// The settings stored on an object that may not be loaded, like the portal at the far end of a teleport
		/// </summary>
		/// <param name="zdo">The object's ZDO</param>
		/// <returns>The stored settings, or the default settings when there are none or they can't be read</returns>
		public static LightSettings GetStoredSettings(ZDO zdo)
		{
			LightSettings.TryParse(zdo.GetString(ColorHash), out LightSettings settings, out string _);
			return(settings);
		}

		/// <summary>
		/// Records the piece's lights, particle systems and recolorable renderers with their own colors and applies the stored color
		/// </summary>
		/// <param name="view">The piece's network view</param>
		public void Init(ZNetView view)
		{
			nview = view;
			tintable = new Tintable(gameObject);
			nextRefresh = Time.time + Random.value * RefreshInterval;
			Refresh();
		}

		/// <summary>
		/// Puts back the colors of everything recorded, then records the piece's children again and applies the
		/// stored color to them, for when an item stand swaps the item it shows
		/// </summary>
		public void Rescan()
		{
			tintable.Apply(LightSettings.Default);
			tintable = new Tintable(gameObject);
			applied = null;
			checkedRevision = false;
			Refresh();
		}

		/// <summary>
		/// Puts back the colors of everything recorded and removes the tint, for when the mod is turned off, leaving
		/// the stored settings in the ZDO
		/// </summary>
		public void Remove()
		{
			tintable?.Apply(LightSettings.Default);
			Settings = LightSettings.Default;
			Destroy(this);
		}

		/// <summary>
		/// Picks up colors changed by other players every RefreshInterval seconds, and every frame until the ZDO has
		/// been read once
		/// </summary>
		private void Update()
		{
			if (checkedRevision && Time.time < nextRefresh)
			{
				return;
			}
			nextRefresh = Time.time + RefreshInterval;
			Refresh();
		}

		/// <summary>
		/// Whether the piece is a sign, whose text glows rather than giving off light
		/// </summary>
		public bool IsSign
		{
			get
			{
				return(tintable.HasSigns && !tintable.HasLights);
			}
		}

		/// <summary>
		/// Opens the text input for typing the light's color, brightness and range, or the sign's color, brightness
		/// and text styles
		/// </summary>
		public void RequestColor()
		{
			if (nview == null || !nview.IsValid() || TextInput.instance == null)
			{
				return;
			}
			string prompt = (IsSign ? "Text glow - a color, brightness % and halo, lit or outline, e.g. blue 150% lit" : "Light - a color, brightness % and range m, e.g. blue 150% 20m");
			TextInput.instance.RequestText(this, prompt, CharacterLimit);
		}

		/// <summary>
		/// The stored settings text, shown in the text input when it opens
		/// </summary>
		/// <returns>The settings text, blank for the piece's own settings</returns>
		public string GetText()
		{
			if (nview == null || !nview.IsValid())
			{
				return("");
			}
			return(nview.GetZDO().GetString(ColorHash));
		}

		/// <summary>
		/// Stores the typed settings, or clears them when they change nothing, like blank or "default", leaving them
		/// unchanged and showing why when the text can't be read
		/// </summary>
		/// <param name="text">The text from the text input</param>
		public void SetText(string text)
		{
			if (nview == null || !nview.IsValid() || !PrivateArea.CheckAccess(transform.position))
			{
				return;
			}
			// The server can turn AdminOnly on while the player is still typing
			if (!AdminSync.CanChangeColors)
			{
				Player.m_localPlayer?.Message(MessageHud.MessageType.Center, AdminSync.DeniedMessage);
				return;
			}
			text = text.Trim();
			if (!LightSettings.TryParse(text, out LightSettings settings, out string error))
			{
				Player.m_localPlayer?.Message(MessageHud.MessageType.Center, error);
				return;
			}
			if (settings.Styles != TextStyle.None && !tintable.HasSigns)
			{
				Player.m_localPlayer?.Message(MessageHud.MessageType.Center, "Halo, lit and outline only work on signs");
				return;
			}
			if (settings.Range > 0f && IsSign)
			{
				Player.m_localPlayer?.Message(MessageHud.MessageType.Center, "Signs don't have a range");
				return;
			}
			if (settings.IsDefault())
			{
				text = "";
			}
			nview.ClaimOwnership();
			ZDO zdo = nview.GetZDO();
			zdo.Set(ColorHash, text);
			// Portals are saved in a file of their own, which the game only writes again when it's marked as changed
			if (Game.instance.PortalPrefabHash.Contains(zdo.GetPrefab()))
			{
				ZDOMan.instance.SetDirtyPortals();
			}
			Refresh();
		}

		/// <summary>
		/// Applies the stored settings when the ZDO has changed since the last check
		/// </summary>
		private void Refresh()
		{
			if (nview == null || !nview.IsValid())
			{
				return;
			}
			ZDO zdo = nview.GetZDO();
			if (checkedRevision && zdo.DataRevision == revision)
			{
				return;
			}
			checkedRevision = true;
			revision = zdo.DataRevision;
			string text = zdo.GetString(ColorHash);
			if (text == applied)
			{
				return;
			}
			applied = text;
			// Text that can't be read, which only another version of the mod could have stored, leaves the piece as it is
			LightSettings.TryParse(text, out LightSettings settings, out string _);
			Settings = settings;
			tintable.Apply(settings);
		}
	}
}
