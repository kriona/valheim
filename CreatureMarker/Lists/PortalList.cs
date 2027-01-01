using System.Collections.Generic;
using UnityEngine;

namespace CreatureMarker
{
	/// <summary>
	/// A portal in the world, with its height measured the first time it is marked
	/// </summary>
	internal class WorldPortal
	{
		/// <summary>
		/// What the tag of a portal that is never marked starts with
		/// </summary>
		internal const string HiddenPrefix = "__";

		/// <summary>
		/// The portal
		/// </summary>
		public TeleportWorld source;

		/// <summary>
		/// The name token of the kind of portal, like "$piece_portal", shown when the portal has no tag
		/// </summary>
		public string pieceNameToken;

		/// <summary>
		/// How far the top of the portal's frame sits above its position, or -1 until it has been measured
		/// </summary>
		private float height = -1f;

		/// <summary>
		/// How often a marked portal is checked for a sign touching it, in seconds
		/// </summary>
		private const float SignInterval = 2f;

		/// <summary>
		/// The name from the sign touching the portal, or null when there's none, and when it's next looked for, as a
		/// Time.time value
		/// </summary>
		private string signName;
		private float nextSignCheck;

		/// <summary>
		/// How far the top of the portal's frame sits above its position, measured the first time it is needed
		/// </summary>
		/// <returns>The height in meters</returns>
		public float GetHeight()
		{
			if (height < 0f)
			{
				height = NPC.MeasureHeight(source);
			}
			return(height);
		}

		/// <summary>
		/// Where the sign touching the portal says it leads, or with no sign, the portal's tag, which pairs it with the
		/// portal it leads to, or the kind of portal when it has no tag either
		/// </summary>
		/// <returns>The name from the sign, like "To: Home", the tag without rich text, or the piece's name token</returns>
		public string GetNameToken()
		{
			if (Time.time >= nextSignCheck)
			{
				nextSignCheck = Time.time + SignInterval;
				signName = PortalSigns.GetName(source);
			}
			if (signName != null)
			{
				return(signName);
			}
			string tag = source.GetText();
			if (string.IsNullOrEmpty(tag))
			{
				return(pieceNameToken);
			}
			return(tag.RemoveRichTextTags());
		}

		/// <summary>
		/// Checks whether the portal's tag keeps it from being marked
		/// </summary>
		/// <returns>True when it does</returns>
		public bool IsHidden()
		{
			return(IsHiddenTag(source.m_nview.GetZDO().GetString(ZDOVars.s_tag)));
		}

		/// <summary>
		/// Checks whether a tag starts with HiddenPrefix
		/// </summary>
		/// <param name="tag">The tag</param>
		/// <returns>True when it does</returns>
		internal static bool IsHiddenTag(string tag)
		{
			return(tag != null && tag.StartsWith(HiddenPrefix, System.StringComparison.Ordinal));
		}
	}

	/// <summary>
	/// The portals in the world, gathered as they are created since the game keeps no list of them
	/// </summary>
	internal static class PortalList
	{
		private static readonly List<WorldPortal> portals = new List<WorldPortal>();

		/// <summary>
		/// The portals that still exist
		/// </summary>
		/// <returns>The list, with destroyed portals removed</returns>
		public static List<WorldPortal> Get()
		{
			portals.RemoveAll((WorldPortal portal) => (portal.source == null));
			return(portals);
		}

		/// <summary>
		/// Empties the list, for when the mod is turned off
		/// </summary>
		public static void Clear()
		{
			portals.Clear();
		}

		/// <summary>
		/// Adds a portal, removing the destroyed ones so the list stays as long as the portals loaded even while
		/// portals aren't marked
		/// </summary>
		/// <param name="source">The portal that was just created</param>
		public static void Add(TeleportWorld source)
		{
			portals.RemoveAll((WorldPortal entry) => (entry.source == null));
			foreach (WorldPortal existing in portals)
			{
				if (existing.source == source)
				{
					return;
				}
			}
			Piece piece = source.GetComponent<Piece>();
			WorldPortal portal = new WorldPortal();
			portal.source = source;
			portal.pieceNameToken = ((piece != null && !string.IsNullOrEmpty(piece.m_name)) ? piece.m_name : "$piece_portal");
			portals.Add(portal);
		}
	}
}
