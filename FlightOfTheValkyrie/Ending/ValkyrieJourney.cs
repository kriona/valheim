using Kriona.Shared;
using UnityEngine;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// Ends the game with JourneyKey while looking at the valkyrie from its end (see ValkyrieEnding), wherever she is -
	/// playing the game's outro and credits, as the use key does at the game's own
	/// </summary>
	internal static class ValkyrieJourney
	{
		/// <summary>
		/// The key that starts the journey to Valhalla
		/// </summary>
		public const KeyCode JourneyKey = KeyCode.V;

		/// <summary>
		/// A copy of the game's credits, made the first time they're played in a world, since the game's own are only
		/// loaded near the start temple
		/// </summary>
		private static EndCredits credits;

		/// <summary>
		/// Starts the journey when the key is pressed looking at her - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (KeyTaken())
			{
				Begin();
			}
		}

		/// <summary>
		/// Checks whether the key starts the journey this frame, so the game leaves the press alone (see KeyClaims)
		/// </summary>
		/// <returns>True when it does</returns>
		public static bool KeyTaken()
		{
			Player player = Player.m_localPlayer;
			if (player == null || !KeyClaims.Down(JourneyKey) || !player.TakeInput() || InventoryGui.IsVisible())
			{
				return(false);
			}
			return(MayGo(ValkyriePackWindow.LookedAt(player), player));
		}

		/// <summary>
		/// The prompt to journey to Valhalla, shown on its own line, in the game's words
		/// </summary>
		/// <param name="target">The valkyrie looked at</param>
		/// <param name="player">The player</param>
		/// <returns>The prompt, or "" when she doesn't take them there</returns>
		public static string Prompt(Character target, Player player)
		{
			if (!MayGo(target, player))
			{
				return("");
			}
			return("\n[<color=yellow><b>" + JourneyKey + "</b></color>] " + Localization.instance.Localize("$npc_valkyrie_end_interact"));
		}

		/// <summary>
		/// Checks whether a creature takes a player to Valhalla - she's the valkyrie from the end of the game, and
		/// friendly with them
		/// </summary>
		/// <param name="target">The creature</param>
		/// <param name="player">The player</param>
		/// <returns>True when she does</returns>
		private static bool MayGo(Character target, Player player)
		{
			return(ValkyrieEnding.Is(target) && ValkyrieSeat.CanMount(target, player));
		}

		/// <summary>
		/// Plays the outro and then the credits, after which the game logs out, the way it does at its own valkyrie
		/// </summary>
		private static void Begin()
		{
			if (credits == null)
			{
				credits = MakeCredits(ValkyriePrefab.Ending);
			}
			if (credits == null)
			{
				Plugin.Log.LogWarning("Couldn't start the journey to Valhalla - the game's credits are missing");
				return;
			}
			credits.StartEndCredits();
		}

		/// <summary>
		/// Copies the game's credits
		/// </summary>
		/// <param name="source">The game's credits, on its valkyrie's prefab</param>
		/// <returns>The copy, or null when there are none</returns>
		private static EndCredits MakeCredits(EndCredits source)
		{
			if (source == null || source.m_creditsPanel == null || source.m_creditsList == null)
			{
				return(null);
			}
			// It's put together asleep, since the credits hide their panel as they wake
			GameObject holder = new GameObject("ValkyrieCredits");
			holder.SetActive(false);
			GameObject panel = Object.Instantiate(source.m_creditsPanel, holder.transform, false);
			EndCredits copy = holder.AddComponent<EndCredits>();
			copy.m_creditsPanel = panel;
			// The list that scrolls sits right under the panel
			copy.m_creditsList = panel.transform.GetChild(source.m_creditsList.GetSiblingIndex()) as RectTransform;
			copy.m_creditsSpeed = source.m_creditsSpeed;
			holder.SetActive(true);
			return(copy);
		}
	}
}
