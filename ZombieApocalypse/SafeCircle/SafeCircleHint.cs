using Kriona.Vikings;
using UnityEngine;

namespace ZombieApocalypse
{
	/// <summary>
	/// Has Hugin greet a player and tell them about the dead the first time they leave the safe circle
	/// </summary>
	/// <remarks>
	/// The tip is one of Hugin's tutorials, so a player sees it once and it's saved with their character. Only a player
	/// seen inside the circle and then outside it gets it, so a character already out in the world when the mod is
	/// installed gets it the first time they cross out of the circle. Going into a dungeon doesn't count as leaving
	/// </remarks>
	internal static class SafeCircleHint
	{
		/// <summary>
		/// The tutorial's name, saved with the character once they've read it
		/// </summary>
		public const string TutorialName = "kriona.ZombieApocalypse.safeCircle";

		/// <summary>
		/// Seconds between checks of where the player is
		/// </summary>
		private const float CheckInterval = 0.5f;

		private const string Topic = "The Dead";
		private const string Text = "Hail, Viking! Mind your step from here on: in this land the dead do not stay dead. A creature you slay gets back up a few moments later and comes for you. Burn it or strike it with silver and it stays down. The light behind you keeps the dead away from the stones, but out here they will find you.";

		private static float nextCheck;

		/// <summary>
		/// The player last checked, and whether they were inside the circle then
		/// </summary>
		private static Player tracked;
		private static bool wasInside;

		/// <summary>
		/// Adds the tip to Hugin's tutorials, once
		/// </summary>
		/// <param name="tutorial">The game's tutorials</param>
		private static void Register(Tutorial tutorial)
		{
			if (tutorial.m_texts.Exists((Tutorial.TutorialText text) => text.m_name == TutorialName))
			{
				return;
			}
			Tutorial.TutorialText tip = new Tutorial.TutorialText();
			tip.m_name = TutorialName;
			tip.m_topic = Topic;
			tip.m_label = Topic;
			tip.m_text = Text;
			tutorial.m_texts.Add(tip);
		}

		/// <summary>
		/// Takes the tip out of Hugin's tutorials and what he has yet to say, as the mod is turned off - a player who has
		/// read it keeps it as read
		/// </summary>
		public static void Remove()
		{
			tracked = null;
			if (Tutorial.instance != null)
			{
				Tutorial.instance.m_texts.RemoveAll((Tutorial.TutorialText text) => text.m_name == TutorialName);
			}
			Raven.m_tempTexts.RemoveAll((Raven.RavenText text) => text.m_key == TutorialName);
			Raven raven = Raven.m_instance;
			if (raven != null && raven.m_currentText != null && raven.m_currentText.m_key == TutorialName)
			{
				raven.m_currentText = null;
			}
		}

		/// <summary>
		/// Shows the tip when the local player steps out of the circle they were inside, checking every CheckInterval
		/// seconds
		/// </summary>
		/// <param name="player">The player updating</param>
		public static void Update(Player player)
		{
			if (player != Player.m_localPlayer || Time.time < nextCheck)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			if (!ServerCheck.Active || Tutorial.instance == null || player.HaveSeenTutorial(TutorialName) || !SafeCircle.Active())
			{
				tracked = null;
				return;
			}
			if (player.InInterior())
			{
				return;
			}
			bool inside = SafeCircle.Contains(player.transform.position);
			if (tracked == player && wasInside && !inside)
			{
				Register(Tutorial.instance);
				player.ShowTutorial(TutorialName);
			}
			tracked = player;
			wasInside = inside;
		}
	}
}
