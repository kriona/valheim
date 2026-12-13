using RecentLogins.Logins;
using UnityEngine;

namespace RecentLogins.Menu
{
	/// <summary>
	/// Starts a recent login from the main menu - picking its character, then starting its world or joining its
	/// server the way the game's own Start and Join buttons do
	/// </summary>
	internal static class LoginStarter
	{
		/// <summary>
		/// Name of the main menu's method that loads the game once a world is starting or a server is found, which it
		/// calls through Invoke
		/// </summary>
		private const string LoadMethod = "LoadMainSceneIfBackendSelected";

		/// <summary>
		/// Whether the main menu is already on its way into a game, so another login can't be started
		/// </summary>
		/// <param name="menu">The main menu</param>
		/// <returns>True while a world is starting or a server is being joined</returns>
		public static bool IsStarting(FejdStartup menu)
		{
			return(menu.m_startingWorld || menu.IsInvoking(LoadMethod));
		}

		/// <summary>
		/// Picks the login's character, then starts its world or joins its server, taking it off the list with a
		/// message when its character or world has been deleted
		/// </summary>
		/// <param name="menu">The main menu</param>
		/// <param name="login">The login</param>
		public static void Start(FejdStartup menu, Login login)
		{
			if (IsStarting(menu) || !SelectCharacter(menu, login))
			{
				return;
			}
			if (login.IsLocal)
			{
				StartWorld(menu, login);
			}
			else
			{
				JoinServer(menu, login);
			}
		}

		/// <summary>
		/// Picks the login's character as the character screen's Start button does
		/// </summary>
		/// <param name="menu">The main menu</param>
		/// <param name="login">The login</param>
		/// <returns>False when the character no longer exists</returns>
		private static bool SelectCharacter(FejdStartup menu, Login login)
		{
			if (menu.m_profiles == null)
			{
				menu.m_profiles = SaveSystem.GetAllPlayerProfiles();
			}
			PlayerProfile profile = menu.m_profiles.Find(p => Login.SameName(p.GetFilename(), login.CharacterFile));
			if (profile == null)
			{
				Gone(SaveDataType.Character, login.CharacterFile, "The character " + login.CharacterName + " has been deleted and is no longer listed.");
				return(false);
			}
			menu.SetSelectedProfile(profile.GetFilename());
			menu.SelectCharacter(profile.GetFilename(), profile.m_fileSource);
			return(true);
		}

		/// <summary>
		/// Opens the world screen with the login's world picked and presses Start, hiding the screen once the world is
		/// loading, and leaving it showing when the world can't start as the screen stands - a world from a newer
		/// version, or an open server without a valid password - and under any message the game shows about the
		/// world's save
		/// </summary>
		/// <param name="menu">The main menu</param>
		/// <param name="login">The login</param>
		private static void StartWorld(FejdStartup menu, Login login)
		{
			World world = SaveSystem.GetWorldList().Find(w => Login.SameName(w.m_worldName, login.WorldFile));
			if (world == null)
			{
				string name = (string.IsNullOrEmpty(login.WorldName) ? login.WorldFile : login.WorldName);
				Gone(SaveDataType.World, login.WorldFile, "The world " + name + " has been deleted and is no longer listed.");
				return;
			}
			menu.m_world = world;
			menu.ShowStartGame();
			// The world screen finds its picked world again by the name it shows, which two worlds can share
			menu.m_world = menu.m_worlds.Find(w => Login.SameName(w.m_worldName, login.WorldFile)) ?? menu.m_world;
			menu.UpdateWorldList(true);
			if (menu.CanStartServer())
			{
				menu.OnWorldStart();
			}
			if (menu.m_startingWorld)
			{
				HidePanel(menu.m_startGamePanel);
			}
		}

		/// <summary>
		/// Makes the world screen invisible while the world loads, leaving it open so the camera still moves to it as
		/// it does for the world screen's Start button
		/// </summary>
		/// <param name="panel">The world screen's panel</param>
		private static void HidePanel(GameObject panel)
		{
			CanvasGroup group = panel.GetComponent<CanvasGroup>();
			if (group == null)
			{
				group = panel.AddComponent<CanvasGroup>();
			}
			group.alpha = 0f;
			group.interactable = false;
			group.blocksRaycasts = false;
		}

		/// <summary>
		/// Joins the login's server as the server list's Join button does, so the game asks for its password as usual
		/// </summary>
		/// <param name="menu">The main menu</param>
		/// <param name="login">The login</param>
		private static void JoinServer(FejdStartup menu, Login login)
		{
			if (!ServerKey.TryParse(login.ServerKey, out ServerJoinData server))
			{
				Show("The server " + login.ServerName + " can't be joined from here - join it from the server list.");
				return;
			}
			menu.m_joinServer = server;
			menu.JoinServer();
		}

		/// <summary>
		/// Takes a deleted character's or world's logins off the list and says so
		/// </summary>
		/// <param name="dataType">Whether a character or a world is gone</param>
		/// <param name="name">Its save file name</param>
		/// <param name="message">What to tell the player</param>
		private static void Gone(SaveDataType dataType, string name, string message)
		{
			LoginStore.Forget(dataType, name);
			Show(message);
		}

		/// <summary>
		/// Shows a message in the game's popup
		/// </summary>
		/// <param name="message">The message</param>
		private static void Show(string message)
		{
			UnifiedPopup.Push(new WarningPopup(LoginText.Title, message, () =>
			{
				UnifiedPopup.Pop();
			}, false));
		}
	}
}
