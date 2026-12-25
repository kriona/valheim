using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Makes the game's piece, marked as a Dvergr piece, out of a Dvergr piece's copy that another mod placed itself, as
	/// PlanBuild does with a blueprint's pieces and with a planned piece once it's finished
	/// </summary>
	/// <remarks>
	/// The hammer's copies aren't among the game's prefabs, so an object left as one would be gone the next time it's
	/// loaded. Its ZDO is given the game's piece's prefab and the Dvergr piece's skin as soon as it's made, before any
	/// other player hears of it, and the object is made again from that ZDO on the next update, once the mod placing it
	/// is done with it. The ZDO stays the same one, so PlanBuild can still undo it
	/// </remarks>
	internal static class BlueprintPlacing
	{
		/// <summary>
		/// The copies placed since the last update, with the piece each is
		/// </summary>
		private static readonly List<KeyValuePair<ZNetView, DvergrPieces.Kind>> placed = new List<KeyValuePair<ZNetView, DvergrPieces.Kind>>();

		/// <summary>
		/// Marks a new object's ZDO as the game's piece when it's a Dvergr piece's copy
		/// </summary>
		/// <param name="view">The object's ZNetView, as it wakes</param>
		public static void Made(ZNetView view)
		{
			ZDO zdo = view.GetZDO();
			if (zdo == null || view.m_ghost)
			{
				return;
			}
			DvergrPieces.Kind kind = DvergrPieces.ByCopy(zdo.GetPrefab());
			if (kind == null)
			{
				return;
			}
			zdo.SetPrefab(kind.SourceHash);
			zdo.Set(DvergrPieces.SkinKey, kind.Skin);
			placed.Add(new KeyValuePair<ZNetView, DvergrPieces.Kind>(view, kind));
		}

		/// <summary>
		/// Makes the copies placed since the last update again as the game's pieces, with a curved wall's second half
		/// beside it
		/// </summary>
		public static void Update()
		{
			if (placed.Count == 0)
			{
				return;
			}
			List<KeyValuePair<ZNetView, DvergrPieces.Kind>> copies = new List<KeyValuePair<ZNetView, DvergrPieces.Kind>>(placed);
			placed.Clear();
			foreach (KeyValuePair<ZNetView, DvergrPieces.Kind> copy in copies)
			{
				ZNetView view = copy.Key;
				if (ZNetScene.instance == null || view == null || !view.IsValid())
				{
					continue;
				}
				Piece piece = view.GetComponent<Piece>();
				if (copy.Value.CurveSide != 0 && piece != null)
				{
					DvergrPieces.PlaceSecondHalf(piece, copy.Value);
				}
				// The way ZNetScene.RemoveObjects unloads an object and keeps its ZDO
				ZDO zdo = view.GetZDO();
				view.ResetZDO();
				ZNetScene.instance.m_instances.Remove(zdo);
				// It's destroyed only at the end of the frame, and nothing may rest on it until then
				view.gameObject.SetActive(false);
				Object.Destroy(view.gameObject);
				GameObject made = ZNetScene.instance.CreateObject(zdo);
				WearNTear wear = ((made != null) ? made.GetComponent<WearNTear>() : null);
				if (wear != null)
				{
					wear.OnPlaced();
				}
			}
		}
	}
}
