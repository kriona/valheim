using System.Collections.Generic;

namespace Loadstone.Wards
{
	/// <summary>
	/// Lets a ward the local player just built in the players of the wards around it, so those players can use it
	/// without its builder turning it off and waiting for each of them to come and add themselves
	/// </summary>
	internal static class WardAccess
	{
		/// <summary>
		/// Adds to a ward the local player just built every player of the players' wards its circle overlaps that the
		/// builder can use themselves - each one's builder and the players added to it - when ShareAccess is on, and
		/// tells the builder how many it let in
		/// </summary>
		/// <param name="ward">The ward, as the game sets it up once it's placed</param>
		public static void Share(PrivateArea ward)
		{
			Player player = Player.m_localPlayer;
			ZNetView view = ward.m_nview;
			if (!Plugin.ShareAccess.Value || player == null || ward.m_ownerFaction != Character.Faction.Players || view == null || !view.IsValid() || ward.m_piece == null || !ward.m_piece.IsCreator())
			{
				return;
			}
			List<KeyValuePair<long, string>> players = new List<KeyValuePair<long, string>>();
			foreach (PrivateArea other in PrivateArea.m_allAreas)
			{
				if (other == ward || other.m_ownerFaction != Character.Faction.Players || other.m_piece == null || other.m_nview == null || !other.m_nview.IsValid())
				{
					continue;
				}
				if (!other.IsInside(ward.transform.position, ward.m_radius) || !other.HaveLocalAccess())
				{
					continue;
				}
				players.Add(new KeyValuePair<long, string>(other.m_piece.GetCreator(), other.m_nview.GetZDO().GetString(ZDOVars.s_creatorName)));
				players.AddRange(other.GetPermittedPlayers());
			}
			List<KeyValuePair<long, string>> permitted = ward.GetPermittedPlayers();
			List<KeyValuePair<long, string>> shared = Merge(player.GetPlayerID(), permitted, players);
			int added = shared.Count - permitted.Count;
			if (added <= 0)
			{
				return;
			}
			ward.SetPermittedPlayers(shared);
			player.Message(MessageHud.MessageType.TopLeft, "The ward lets in " + added + ((added == 1) ? " player" : " players") + " of the wards around it");
		}

		/// <summary>
		/// Works out the players a ward lets in once it takes in the players of the wards around it - those it already
		/// lets in, then the others in the order given that it doesn't, each once, leaving out its builder and any
		/// without an ID
		/// </summary>
		/// <param name="builder">The ID of the player who built the ward</param>
		/// <param name="permitted">The players the ward already lets in, by ID and name</param>
		/// <param name="nearby">The builders of the wards around it and the players added to them, by ID and name</param>
		/// <returns>The players, by ID and name</returns>
		internal static List<KeyValuePair<long, string>> Merge(long builder, List<KeyValuePair<long, string>> permitted, List<KeyValuePair<long, string>> nearby)
		{
			List<KeyValuePair<long, string>> merged = new List<KeyValuePair<long, string>>();
			HashSet<long> seen = new HashSet<long>();
			foreach (KeyValuePair<long, string> entry in permitted)
			{
				if (seen.Add(entry.Key))
				{
					merged.Add(entry);
				}
			}
			seen.Add(0L);
			seen.Add(builder);
			foreach (KeyValuePair<long, string> entry in nearby)
			{
				if (seen.Add(entry.Key))
				{
					merged.Add(entry);
				}
			}
			return(merged);
		}
	}
}
