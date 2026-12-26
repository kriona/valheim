using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Makes a built Dvergr chair or stool a seat to sit on, which the game's prop isn't - a Chair like the game's own,
	/// with the point its sitter is held at (see PropSkin)
	/// </summary>
	internal static class PropSeat
	{
		/// <summary>
		/// The game chair a seat takes its reach, sitting animation and standing up from, and the name of the point
		/// </summary>
		private const string LikeChair = "piece_chair";
		private const string PointName = "DvergrSeatPoint";

		/// <summary>
		/// How far below the top of a seat its sitter's feet are held in the game's chairs, in meters - the sitting
		/// animation's hips are this high
		/// </summary>
		private const float FeetBelow = 0.5f;

		/// <summary>
		/// Works out where a seat's sitter is held
		/// </summary>
		/// <param name="top">How high the top of the seat is above the prop's origin, in meters</param>
		/// <param name="forward">How far toward the prop's front they sit from its origin, in meters</param>
		/// <returns>The point, from the prop's origin</returns>
		internal static Vector3 Point(float top, float forward)
		{
			return(new Vector3(0f, top - FeetBelow, forward));
		}

		/// <summary>
		/// Makes a prop a seat, unless another mod has made it one
		/// </summary>
		/// <param name="prop">The built prop</param>
		/// <param name="name">The seat's name</param>
		/// <param name="at">Where its sitter is held, from the prop's origin (see Point)</param>
		/// <returns>The seat, or null when it's one already</returns>
		public static Chair AddTo(GameObject prop, string name, Vector3 at)
		{
			if (prop.GetComponentInChildren<Chair>(true) != null)
			{
				return(null);
			}
			Transform point = new GameObject(PointName).transform;
			point.SetParent(prop.transform, false);
			point.localPosition = at;
			Chair chair = prop.AddComponent<Chair>();
			chair.m_name = name;
			chair.m_attachPoint = point;
			GameObject source = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(LikeChair) : null);
			Chair like = ((source != null) ? source.GetComponentInChildren<Chair>(true) : null);
			if (like != null)
			{
				chair.m_useDistance = like.m_useDistance;
				chair.m_detachOffset = like.m_detachOffset;
				chair.m_attachAnimation = like.m_attachAnimation;
				chair.m_hoverOffset = like.m_hoverOffset;
			}
			return(chair);
		}

		/// <summary>
		/// Takes a seat off its prop, which stands up whoever sits on it
		/// </summary>
		/// <param name="chair">The seat</param>
		public static void TakeOff(Chair chair)
		{
			if (chair.m_attachPoint != null)
			{
				Object.Destroy(chair.m_attachPoint.gameObject);
			}
			Object.Destroy(chair);
		}
	}
}
