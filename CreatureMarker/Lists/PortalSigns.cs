using System;
using System.Collections.Generic;
using UnityEngine;

namespace CreatureMarker
{
	/// <summary>
	/// Finds the sign touching a portal, whose text says where the portal leads
	/// </summary>
	internal static class PortalSigns
	{
		/// <summary>
		/// What the name of a portal with a sign starts with
		/// </summary>
		private const string Prefix = "To: ";

		/// <summary>
		/// How far apart a sign and a portal can be and still count as touching, in meters
		/// </summary>
		private const float TouchGap = 0.05f;

		/// <summary>
		/// The layers build pieces are on
		/// </summary>
		private static int pieceMask;

		/// <summary>
		/// Gets the name a portal has from the sign touching it - the one nearest the portal's position when several
		/// with something written on them do
		/// </summary>
		/// <param name="portal">The portal</param>
		/// <returns>The name, like "To: Home", or null when no written sign touches it</returns>
		public static string GetName(TeleportWorld portal)
		{
			if (!GetBounds(portal, out Bounds bounds))
			{
				return(null);
			}
			if (pieceMask == 0)
			{
				pieceMask = LayerMask.GetMask("piece", "piece_nonsolid");
			}
			string nearest = null;
			float nearestSquared = float.MaxValue;
			HashSet<Sign> seen = new HashSet<Sign>();
			foreach (Collider found in Physics.OverlapBox(bounds.center, bounds.extents + Vector3.one * TouchGap, Quaternion.identity, pieceMask, QueryTriggerInteraction.Ignore))
			{
				Sign sign = found.GetComponentInParent<Sign>();
				if (sign == null || !seen.Add(sign))
				{
					continue;
				}
				float squared = Vector3.SqrMagnitude(sign.transform.position - portal.transform.position);
				if (squared >= nearestSquared)
				{
					continue;
				}
				string name = (IsWritten(sign) ? FormatName(sign.GetText().RemoveRichTextTags()) : null);
				if (name != null && IsTouching(sign, portal))
				{
					nearest = name;
					nearestSquared = squared;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Turns a sign's text into a portal's name, on one line and with a "To" the text already starts with left out
		/// </summary>
		/// <param name="text">The sign's text, without rich text</param>
		/// <returns>The name, or null when the text says nothing</returns>
		internal static string FormatName(string text)
		{
			string name = string.Join(" ", (text ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
			if (name.StartsWith("To:", StringComparison.OrdinalIgnoreCase) || name.StartsWith("To ", StringComparison.OrdinalIgnoreCase))
			{
				name = name.Substring(3).TrimStart(' ', ':');
			}
			return((name.Length > 0) ? (Prefix + name) : null);
		}

		/// <summary>
		/// Checks whether a sign has text a player wrote, which the local player is allowed to see
		/// </summary>
		/// <param name="sign">The sign</param>
		/// <returns>True when it does</returns>
		private static bool IsWritten(Sign sign)
		{
			return(sign.m_isViewable && sign.m_textWidget != null && sign.m_currentText != sign.m_defaultText);
		}

		/// <summary>
		/// Gets the box around a portal's solid parts
		/// </summary>
		/// <param name="portal">The portal</param>
		/// <param name="bounds">The box, in the world</param>
		/// <returns>False when it has no solid parts</returns>
		private static bool GetBounds(TeleportWorld portal, out Bounds bounds)
		{
			bounds = default(Bounds);
			bool any = false;
			foreach (Collider collider in portal.GetComponentsInChildren<Collider>())
			{
				if (!collider.enabled || collider.isTrigger)
				{
					continue;
				}
				if (any)
				{
					bounds.Encapsulate(collider.bounds);
				}
				else
				{
					bounds = collider.bounds;
					any = true;
				}
			}
			return(any);
		}

		/// <summary>
		/// Checks whether a sign touches a portal's solid parts
		/// </summary>
		/// <param name="sign">The sign</param>
		/// <param name="portal">The portal</param>
		/// <returns>True when it does</returns>
		private static bool IsTouching(Sign sign, TeleportWorld portal)
		{
			foreach (Collider collider in sign.GetComponentsInChildren<Collider>())
			{
				if (!collider.enabled || collider.isTrigger)
				{
					continue;
				}
				Vector3 center = collider.bounds.center;
				Vector3 half = collider.bounds.extents;
				Quaternion rotation = Quaternion.identity;
				if (collider is BoxCollider box)
				{
					Vector3 size = Vector3.Scale(box.size, box.transform.lossyScale) * 0.5f;
					half = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
					rotation = box.transform.rotation;
				}
				foreach (Collider touched in Physics.OverlapBox(center, half + Vector3.one * TouchGap, rotation, Physics.AllLayers, QueryTriggerInteraction.Ignore))
				{
					if (touched.GetComponentInParent<TeleportWorld>() == portal)
					{
						return(true);
					}
				}
			}
			return(false);
		}
	}
}
