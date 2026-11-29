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
		/// Gets the tag a ZDO carries for links to point at it by, giving it one when it has none
		/// </summary>
		/// <param name="target">The ZDO</param>
		/// <returns>Its tag</returns>
		public static long TagOf(ZDO target)
		{
			long tag = target.GetLong(TagKey, 0L);
			if (tag == 0L)
			{
				tag = ZdoLinkRules.NewTag(tagRandom);
				target.Set(TagKey, tag);
			}
			return(tag);
		}

		/// <summary>
		/// Points the link on a ZDO at another
		/// </summary>
		/// <param name="from">The ZDO the link is noted on</param>
		/// <param name="target">The ZDO it points at</param>
		public void Set(ZDO from, ZDO target)
		{
			from.Set(tagKey, TagOf(target));
			from.Set(idKey, target.m_uid);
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
