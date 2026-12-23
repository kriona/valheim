using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A link noted on one ZDO to another that holds when the world loads again, though the game gives every ZDO a new
	/// ID each time it does - the ZDO linked to carries a tag of its own (see TagOf), which the link notes, along with
	/// the ID it was last found by, trusted only while the ZDO with that ID still carries the tag
	/// </summary>
	internal class ZdoLink
	{
		/// <summary>
		/// On a ZDO a link points at, its tag, or 0 until a link first points at it
		/// </summary>
		private static readonly int TagKey = "kriona.VikingVillages.linkTag".GetStableHashCode();

		/// <summary>
		/// Makes the tags (see ZdoLinkRules.NewTag)
		/// </summary>
		private static readonly System.Random tagRandom = new System.Random(System.Guid.NewGuid().GetHashCode());

		/// <summary>
		/// The RPC the client that owns a ZDO is asked by to give it a tag, with the ZDO and the tag
		/// </summary>
		private const string TagRpc = Plugin.PluginGuid + ".LinkTag";

		/// <summary>
		/// On the ZDO the link is noted on, the ID of the ZDO it points at as last found, and that ZDO's tag
		/// </summary>
		private readonly KeyValuePair<int, int> idKey;
		private readonly int tagKey;

		/// <summary>
		/// Makes a link, its keys named after it
		/// </summary>
		/// <param name="name">The link's name, which the ID's key takes, and the tag's with "Tag" after it</param>
		public ZdoLink(string name)
		{
			idKey = ZDO.GetHashZDOID(name);
			tagKey = (name + "Tag").GetStableHashCode();
		}

		/// <summary>
		/// The keys of the ID the link was last found by, on the ZDO it's noted on
		/// </summary>
		public KeyValuePair<int, int> IdKey
		{
			get
			{
				return(idKey);
			}
		}

		/// <summary>
		/// The key of the tag the link notes, on the ZDO it's noted on
		/// </summary>
		public int TagKeyOnLink
		{
			get
			{
				return(tagKey);
			}
		}

		/// <summary>
		/// Registers the RPC with a world's routed RPC
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance.Register<ZDOID, long>(TagRpc, OnTag);
		}

		/// <summary>
		/// Gets the tag a ZDO carries for links to point at it by, giving it one when it has none. A ZDO another client
		/// owns is given it here at once, and the owner is asked to give it the same, since the owner's next change
		/// to the ZDO would otherwise write over it with the ZDO as the owner has it
		/// </summary>
		/// <param name="target">The ZDO</param>
		/// <returns>Its tag</returns>
		public static long TagOf(ZDO target)
		{
			long tag = target.GetLong(TagKey, 0L);
			if (tag != 0L)
			{
				return(tag);
			}
			tag = ZdoLinkRules.NewTag(tagRandom);
			target.Set(TagKey, tag);
			long owner = target.GetOwner();
			if (owner != 0L && !target.IsOwner() && ZRoutedRpc.instance != null)
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(owner, TagRpc, target.m_uid, tag);
			}
			return(tag);
		}

		/// <summary>
		/// Gives a ZDO this client owns the tag another client gave it, unless it already has one
		/// </summary>
		/// <param name="sender">Who sent it</param>
		/// <param name="id">The ZDO</param>
		/// <param name="tag">The tag</param>
		private static void OnTag(long sender, ZDOID id, long tag)
		{
			ZDO zdo = ((ZDOMan.instance != null) ? ZDOMan.instance.GetZDO(id) : null);
			if (zdo != null && zdo.IsOwner() && zdo.GetLong(TagKey, 0L) == 0L)
			{
				zdo.Set(TagKey, tag);
			}
		}

		/// <summary>
		/// Lists the ZDOs of the characters loaded here, for links to characters to look through (see Find)
		/// </summary>
		/// <returns>The ZDOs</returns>
		public static IEnumerable<ZDO> LoadedCharacters()
		{
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character != null && character.m_nview != null && character.m_nview.IsValid())
				{
					yield return(character.m_nview.GetZDO());
				}
			}
		}

		/// <summary>
		/// Points the link on a ZDO at another
		/// </summary>
		/// <param name="from">The ZDO the link is noted on</param>
		/// <param name="target">The ZDO it points at</param>
		public void Set(ZDO from, ZDO target)
		{
			Set(from, TagOf(target), target.m_uid);
		}

		/// <summary>
		/// Points the link on a ZDO at the one with a tag and ID
		/// </summary>
		/// <param name="from">The ZDO the link is noted on</param>
		/// <param name="tag">The tag of the ZDO it points at, or 0 for nothing</param>
		/// <param name="id">That ZDO's ID</param>
		public void Set(ZDO from, long tag, ZDOID id)
		{
			from.Set(tagKey, tag);
			from.Set(idKey, id);
		}

		/// <summary>
		/// Points the link on a ZDO at nothing
		/// </summary>
		/// <param name="from">The ZDO the link is noted on</param>
		public void Clear(ZDO from)
		{
			from.Set(tagKey, 0L);
			from.Set(idKey, ZDOID.None);
		}

		/// <summary>
		/// Checks whether the link on a ZDO points at anything
		/// </summary>
		/// <param name="from">The ZDO the link is noted on</param>
		/// <returns>True when it does</returns>
		public bool IsSet(ZDO from)
		{
			return(from.GetLong(tagKey, 0L) != 0L);
		}

		/// <summary>
		/// Reads the tag a ZDO carries for links to point at it by, giving it none when it has none
		/// </summary>
		/// <param name="target">The ZDO</param>
		/// <returns>Its tag, or 0 for none</returns>
		public static long CarriedTag(ZDO target)
		{
			return(target.GetLong(TagKey, 0L));
		}

		/// <summary>
		/// Reads the tag a viking kept out of the world carries (see VillageDeparted.SnapshotOf)
		/// </summary>
		/// <param name="values">The viking's values</param>
		/// <returns>Its tag, or 0 for none</returns>
		internal static long CarriedTag(VillageDeparted.VikingValues values)
		{
			return(LongIn(values, TagKey));
		}

		/// <summary>
		/// Reads the tag the link on a ZDO notes
		/// </summary>
		/// <param name="from">The ZDO the link is noted on</param>
		/// <returns>The tag of the ZDO it points at, or 0 for nothing</returns>
		public long TagOn(ZDO from)
		{
			return(from.GetLong(tagKey, 0L));
		}

		/// <summary>
		/// Reads the tag the link on a viking kept out of the world notes (see VillageDeparted.SnapshotOf)
		/// </summary>
		/// <param name="values">The viking's values</param>
		/// <returns>The tag of the ZDO it points at, or 0 for nothing</returns>
		internal long TagOn(VillageDeparted.VikingValues values)
		{
			return(LongIn(values, tagKey));
		}

		/// <summary>
		/// Reads a long from the values a viking is kept as
		/// </summary>
		/// <param name="values">The values</param>
		/// <param name="key">The long's hash</param>
		/// <returns>The long, or 0 when it isn't among them</returns>
		private static long LongIn(VillageDeparted.VikingValues values, int key)
		{
			return(values.Longs.Find((KeyValuePair<int, long> entry) => entry.Key == key).Value);
		}

		/// <summary>
		/// Checks whether the link on a ZDO points at the ZDO that carries a tag, in the world or not
		/// </summary>
		/// <param name="from">The ZDO the link is noted on</param>
		/// <param name="tag">The tag, or 0 for none</param>
		/// <returns>True when it does</returns>
		public bool PointsAt(ZDO from, long tag)
		{
			return(ZdoLinkRules.Matches(from.GetLong(tagKey, 0L), tag));
		}

		/// <summary>
		/// Checks whether the link on a ZDO points at another
		/// </summary>
		/// <param name="from">The ZDO the link is noted on</param>
		/// <param name="target">The other ZDO</param>
		/// <returns>True when it does</returns>
		public bool Points(ZDO from, ZDO target)
		{
			return(target != null && ZdoLinkRules.Matches(from.GetLong(tagKey, 0L), target.GetLong(TagKey, 0L)));
		}

		/// <summary>
		/// Checks whether the link on a ZDO points at the same ZDO as another link, without finding it
		/// </summary>
		/// <param name="from">The ZDO the link is noted on</param>
		/// <param name="other">The other link</param>
		/// <param name="otherFrom">The ZDO the other link is noted on</param>
		/// <returns>True when both point at the same ZDO</returns>
		public bool PointsLike(ZDO from, ZdoLink other, ZDO otherFrom)
		{
			return(otherFrom != null && ZdoLinkRules.Matches(from.GetLong(tagKey, 0L), otherFrom.GetLong(other.tagKey, 0L)));
		}

		/// <summary>
		/// Finds the ZDO the link on a ZDO points at - the one it was last found by while it still carries the tag, or
		/// else the first of the ZDOs given that carries it, as after the world loads, which the client that owns the
		/// ZDO the link is noted on notes as the one last found
		/// </summary>
		/// <param name="from">The ZDO the link is noted on</param>
		/// <param name="candidates">The ZDOs it may point at, looked through when the one last found isn't it, or null to
		/// trust only the one last found</param>
		/// <returns>The ZDO, or null when it points at nothing or at no ZDO found</returns>
		public ZDO Find(ZDO from, IEnumerable<ZDO> candidates)
		{
			long tag = from.GetLong(tagKey, 0L);
			if (tag == 0L || ZDOMan.instance == null)
			{
				return(null);
			}
			ZDOID id = from.GetZDOID(idKey);
			ZDO last = ((!id.IsNone()) ? ZDOMan.instance.GetZDO(id) : null);
			if (last != null && ZdoLinkRules.Matches(tag, last.GetLong(TagKey, 0L)))
			{
				return(last);
			}
			if (candidates == null)
			{
				return(null);
			}
			foreach (ZDO candidate in candidates)
			{
				if (candidate != null && ZdoLinkRules.Matches(tag, candidate.GetLong(TagKey, 0L)))
				{
					if (from.IsOwner())
					{
						from.Set(idKey, candidate.m_uid);
					}
					return(candidate);
				}
			}
			return(null);
		}

		/// <summary>
		/// Finds the ZDO the link on a ZDO points at (see Find), looking through every ZDO this client has within a
		/// distance of a point, loaded or not, when the one last found isn't it - which takes a while, so it's for
		/// when the one last found is likely out of date, as after the world loads
		/// </summary>
		/// <param name="from">The ZDO the link is noted on</param>
		/// <param name="near">The point</param>
		/// <param name="reach">How far from it to look, in meters</param>
		/// <returns>The ZDO, or null when it points at nothing or at no ZDO found</returns>
		public ZDO FindNear(ZDO from, Vector3 near, float reach)
		{
			ZDO last = Find(from, null);
			if (last != null || !IsSet(from))
			{
				return(last);
			}
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(near, reach, zdos);
			zdos.RemoveAll((ZDO zdo) => Utils.DistanceXZ(zdo.GetPosition(), near) > reach);
			return(Find(from, zdos));
		}
	}
}
