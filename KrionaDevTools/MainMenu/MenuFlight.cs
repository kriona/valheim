using Kriona.Shared;
using UnityEngine;

namespace KrionaDevTools
{
	/// <summary>
	/// Flies the main menu's camera around the scene behind the menu, with the menu hidden and the fog thinned
	/// </summary>
	/// <remarks>
	/// It has a key rather than a console command, since the game only allows cheats in a loaded world. Hiding the
	/// menu's own object also stops its buttons and keys, as when the game hides it for the settings
	/// </remarks>
	internal static class MenuFlight
	{
		/// <summary>
		/// The fog's density while flying, thin enough to see across the scene's 384 meters of ground
		/// </summary>
		private const float FogDensity = 0.005f;

		/// <summary>
		/// The key that starts and ends the flight
		/// </summary>
		private const KeyCode FlyKey = KeyCode.F7;

		private static bool flying;

		/// <summary>
		/// The menu the flight started from
		/// </summary>
		private static FejdStartup menu;

		/// <summary>
		/// The scene's fog and light, and the fog density to put back
		/// </summary>
		private static MenuScene scene;
		private static float sceneFogDensity;

		/// <summary>
		/// The angles the camera looks at (see MenuFlightRules.LookAngles)
		/// </summary>
		private static Vector2 angles;

		private static float speed = MenuFlightRules.StartSpeed;

		/// <summary>
		/// Claims the flight's key and Escape, which also ends the flight
		/// </summary>
		public static void ClaimKeys()
		{
			KeyClaims.Add(FlyKey, () => KeyClaims.Down(FlyKey) && (flying || CanStart()));
			KeyClaims.Add(KeyCode.Escape, EscapePressed);
		}

		/// <summary>
		/// Starts or ends the flight when its key is pressed, and ends it when the game leaves the menu or shows
		/// something else in it, like a popup or the characters to join a friend with
		/// </summary>
		public static void Update()
		{
			if (!flying)
			{
				if (KeyClaims.Down(FlyKey) && CanStart())
				{
					Start();
				}
				return;
			}
			if (menu == null || IsInterrupted() || KeyClaims.Down(FlyKey) || EscapePressed())
			{
				Stop();
			}
		}

		/// <summary>
		/// Moves the menu's camera for this frame, in place of the game moving it to one of its own spots. While the
		/// console is open the camera stays still and the cursor is free
		/// </summary>
		/// <param name="startup">The menu</param>
		/// <param name="dt">The time since the last frame, in seconds</param>
		/// <returns>True when flying</returns>
		public static bool Move(FejdStartup startup, float dt)
		{
			if (!flying || startup != menu)
			{
				return(false);
			}
			if (Console.IsVisible())
			{
				startup.UpdateCursor();
				return(true);
			}
			ZCursor.LockState = CursorLockMode.Locked;
			ZCursor.Hide();
			angles = MenuFlightRules.Turn(angles, ZInput.GetMouseDelta());
			speed = MenuFlightRules.ChangeSpeed(speed, ZInput.GetMouseScrollWheel());
			Transform camera = startup.m_mainCamera.transform;
			camera.rotation = Quaternion.Euler(angles.y, angles.x, 0f);
			Vector3 direction = Axis("Right", "Left") * camera.right + Axis("Forward", "Backward") * camera.forward + Axis("Jump", "Crouch") * Vector3.up;
			float sprint = (ZInput.GetButton("Run") ? MenuFlightRules.SprintFactor : 1f);
			camera.position += Vector3.ClampMagnitude(direction, 1f) * speed * sprint * dt;
			return(true);
		}

		/// <summary>
		/// Ends the flight, showing the menu again unless the game has moved on to something else, and letting the
		/// camera glide back
		/// </summary>
		public static void Stop()
		{
			if (!flying)
			{
				return;
			}
			flying = false;
			if (scene != null)
			{
				scene.m_fogDensity = sceneFogDensity;
			}
			if (menu != null)
			{
				if (!HasLeftMenu())
				{
					menu.m_mainMenu.SetActive(true);
				}
				menu.camSpeed = Vector3.zero;
				menu.camRotSpeed = Vector3.zero;
				menu.UpdateCursor();
			}
			scene = null;
			menu = null;
		}

		/// <summary>
		/// Starts the flight from where the camera is
		/// </summary>
		private static void Start()
		{
			menu = FejdStartup.instance;
			scene = Object.FindFirstObjectByType<MenuScene>();
			if (scene != null)
			{
				sceneFogDensity = scene.m_fogDensity;
				scene.m_fogDensity = FogDensity;
			}
			angles = MenuFlightRules.LookAngles(menu.m_mainCamera.transform.forward);
			speed = MenuFlightRules.StartSpeed;
			menu.m_mainMenu.SetActive(false);
			flying = true;
		}

		/// <summary>
		/// Checks whether the flight can start - the main menu is shown with nothing open over it
		/// </summary>
		/// <returns>True when it can</returns>
		private static bool CanStart()
		{
			FejdStartup startup = FejdStartup.instance;
			return(startup != null && startup.m_menuList.activeInHierarchy && !startup.m_eulaWindow.IsWindowActive() && !UnifiedPopup.IsVisible() && !Console.IsVisible());
		}

		/// <summary>
		/// Checks whether the game showed something in the menu during the flight
		/// </summary>
		/// <returns>True when it did</returns>
		private static bool IsInterrupted()
		{
			return(menu.m_mainMenu.activeSelf || UnifiedPopup.IsVisible() || HasLeftMenu());
		}

		/// <summary>
		/// Checks whether the game moved on from the main menu, to choosing a character or world or loading one
		/// </summary>
		/// <returns>True when it did</returns>
		private static bool HasLeftMenu()
		{
			return(menu.m_characterSelectScreen.activeSelf || menu.m_startGamePanel.activeSelf || menu.m_loading.activeSelf);
		}

		/// <summary>
		/// Checks whether Escape was just pressed to end the flight, rather than to close the console
		/// </summary>
		/// <returns>True when it was</returns>
		private static bool EscapePressed()
		{
			return(flying && !Console.IsVisible() && KeyClaims.Down(KeyCode.Escape));
		}

		/// <summary>
		/// Reads two opposite game buttons, as the player has them bound
		/// </summary>
		/// <param name="positive">The button for 1</param>
		/// <param name="negative">The button for -1</param>
		/// <returns>1, -1, or 0 when neither or both are held</returns>
		private static float Axis(string positive, string negative)
		{
			return((ZInput.GetButton(positive) ? 1f : 0f) - (ZInput.GetButton(negative) ? 1f : 0f));
		}
	}
}
