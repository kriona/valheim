using System.Collections.Generic;
using Kriona.Talk;
using Kriona.Vikings;
using UnityEngine;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// Sends the local player's emotes to the tamed valkyries that see them, from the player's own client - a wave or a
	/// call to come here to the one they're facing (see EmoteAim.Faced), and a point at an enemy to every one near them -
	/// each valkyrie's owner answering it (see ValkyrieTalk.ReactToEmote)
	/// </summary>
	/// <remarks>
	/// With Viking Villages, its vikings count among those a wave can be aimed at, so a valkyrie beside a viking doesn't
	/// answer a wave meant for them - and Viking Villages counts valkyries the same way for its vikings
	/// </remarks>
	internal static class ValkyrieEmoteSender
	{
		/// <summary>
		/// The RPC a tamed valkyrie is sent an emote with, with the player's ZDO, the emote and what it's about
		/// </summary>
		public const string EmoteRpc = Plugin.PluginGuid + ".PlayerEmote";

		/// <summary>
		/// How near the player a valkyrie has to be to go after an enemy they point out, in meters
		/// </summary>
		private const float HelpRange = 30f;

		/// <summary>
		/// The emotes a valkyrie answers when she's the one aimed at
		/// </summary>
		private static readonly HashSet<string> FacedEmotes = new HashSet<string> { "wave", "comehere" };

		/// <summary>
		/// Sends an emote the local player just started to the valkyries that see it - none while they're in ghost mode
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="emote">The emote, as the game names it, like "wave"</param>
		public static void OnEmote(Player player, string emote)
		{
			if (player == null || player.IsDead() || player.InGhostMode() || string.IsNullOrEmpty(emote) || !ServerCheck.Active)
			{
				return;
			}
			if (emote == "point")
			{
				SendPoint(player);
				return;
			}
			if (!FacedEmotes.Contains(emote))
			{
				return;
			}
			List<Character> faceable = Listeners(player, true);
			List<Vector3> spots = faceable.ConvertAll((Character listener) => listener.transform.position);
			int index = EmoteAim.Faced(player.transform.position, player.GetLookDir(), spots, EmoteAim.FaceRange, EmoteAim.FaceCone);
			if (index >= 0 && faceable[index].GetComponent<ValkyrieTalk>() != null)
			{
				Send(faceable[index], player, emote, ZDOID.None);
			}
		}

		/// <summary>
		/// Sends a point at an enemy to the tamed valkyries near the player, who go after it
		/// </summary>
		/// <param name="player">The local player</param>
		private static void SendPoint(Player player)
		{
			List<Character> near = new List<Character>();
			Character.GetCharactersInRange(player.transform.position, EmoteAim.PointRange, near);
			near.RemoveAll((Character other) => other == null || other == player || other.IsDead() || other.IsPlayer());
			List<Vector3> centers = near.ConvertAll((Character other) => other.GetCenterPoint());
			int index = EmoteAim.Pointed(player.GetEyePoint(), player.GetLookDir(), centers, EmoteAim.PointRange, EmoteAim.PointWidth, EmoteAim.PointWidthGrowth);
			Character pointed = ((index >= 0) ? near[index] : null);
			if (pointed == null || pointed.IsTamed() || !BaseAI.IsEnemy(player, pointed))
			{
				return;
			}
			foreach (Character valkyrie in Listeners(player, false))
			{
				if (Utils.DistanceXZ(valkyrie.transform.position, player.transform.position) <= HelpRange)
				{
					Send(valkyrie, player, "point", pointed.GetZDOID());
				}
			}
		}

		/// <summary>
		/// Sends an emote to a valkyrie, for her owner to answer
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <param name="player">The local player</param>
		/// <param name="emote">The emote</param>
		/// <param name="target">What it's about, or ZDOID.None</param>
		private static void Send(Character valkyrie, Player player, string emote, ZDOID target)
		{
			if (valkyrie.m_nview != null && valkyrie.m_nview.IsValid())
			{
				valkyrie.m_nview.InvokeRPC(EmoteRpc, player.GetZDOID(), emote, target);
			}
		}

		/// <summary>
		/// Lists the tamed valkyries loaded near a player that aren't against them, and with vikings, Viking Villages'
		/// vikings too, which a wave can be aimed at instead
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="vikings">Whether Viking Villages' vikings are listed</param>
		/// <returns>Those listed</returns>
		private static List<Character> Listeners(Player player, bool vikings)
		{
			List<Character> found = new List<Character>();
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character.IsDead() || character.m_nview == null || !character.m_nview.IsValid() || BaseAI.IsEnemy(character, player))
				{
					continue;
				}
				if (Utils.DistanceXZ(character.transform.position, player.transform.position) > EmoteAim.PointRange)
				{
					continue;
				}
				if ((character.IsTamed() && character.GetComponent<ValkyrieTalk>() != null) || (vikings && VillageLink.IsViking(character)))
				{
					found.Add(character);
				}
			}
			return(found);
		}
	}
}
