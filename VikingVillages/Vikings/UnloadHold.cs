using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Holds a viking still where it stands when the building piece it stands on unloads before it does, until it
	/// unloads too, rather than letting it drop onto the ground under the piece - where it would be saved, and load
	/// next time down inside a floor that loads around it
	/// </summary>
	/// <remarks>
	/// The game unloads everything that leaves its area in one frame, but a mod like SteadyFrame unloads a few hundred
	/// objects a frame, a zone at a time, in the order they loaded - so a city's floors, built before its vikings came,
	/// go a few frames before the vikings standing on them. A piece unloaded is told from one taken down or broken by
	/// its ZDO, which is still in the world with nothing made from it. Only a piece standing still counts, not a boat or
	/// cart with a body of its own, and the hold ends as soon as the viking is seated, ridden or moved more than Slip by
	/// anything else, like the mod putting it somewhere (see LetGoReason)
	/// </remarks>
	internal class UnloadHold
	{
		/// <summary>
		/// How long a viking is held at most, in seconds - long enough for a city of thousands of pieces to unload, after
		/// which one whose own zone stays loaded, beside an unloaded piece at the area's edge, goes on as it would have
		/// </summary>
		public const float HoldMax = 15f;

		/// <summary>
		/// How far the viking has to be moved from where it's held for the hold to end, in meters - a move by something
		/// else, since the hold puts it back every physics update
		/// </summary>
		public const float Slip = 0.5f;

		/// <summary>
		/// Why a hold ends, for the log
		/// </summary>
		public const string LetGoTime = "held as long as it's held";
		public const string LetGoBack = "the piece loaded again";
		public const string LetGoGone = "the piece is gone from the world";
		public const string LetGoMoved = "moved, seated or ridden from where it was held";

		/// <summary>
		/// The viking held
		/// </summary>
		private readonly Character body;

		/// <summary>
		/// The ground collider the viking stood on at the last look, the ZDO of the piece it belongs to or None when it
		/// stood on anything else, and the piece's name for the log
		/// </summary>
		private Collider ground;
		private ZDOID standingOn = ZDOID.None;
		private string standingOnName = "";

		/// <summary>
		/// Whether the viking is held, where, and since when, by Time.time
		/// </summary>
		private bool held;
		private Vector3 heldAt;
		private float heldSince;

		/// <summary>
		/// Makes the hold for a viking
		/// </summary>
		/// <param name="body">The viking</param>
		public UnloadHold(Character body)
		{
			this.body = body;
		}

		/// <summary>
		/// Holds the viking where it was when the piece it stood on has just unloaded, keeps it there while it's held,
		/// and lets it go once it's moved, seated or ridden, the piece is back or gone, or HoldMax has passed - after the
		/// game's own physics update for it, on the client that owns it
		/// </summary>
		public void Update()
		{
			if (held)
			{
				string reason = LetGoReason(Time.time - heldSince, Vector3.Distance(body.transform.position, heldAt), body.IsAttached(), PieceState(out bool gone), gone);
				if (reason != null)
				{
					LetGo(reason);
					return;
				}
				Pin();
				return;
			}
			NoteGround();
			if (standingOn == ZDOID.None || ground != null || body.IsAttached() || !PieceState(out bool _))
			{
				return;
			}
			held = true;
			heldAt = body.transform.position;
			heldSince = Time.time;
			Pin();
			TestLog.Count("Unload holds", "held");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Hold: " + TestLog.Name(body, "F1") + " stood on the " + standingOnName + ", which unloaded before it, so it holds still there until it unloads too");
			}
		}

		/// <summary>
		/// Forgets the hold and the piece the viking stood on, while another client owns it
		/// </summary>
		public void Forget()
		{
			held = false;
			ground = null;
			standingOn = ZDOID.None;
		}

		/// <summary>
		/// Works out why a held viking is let go, if it is - once it's held HoldMax, it's seated or ridden, it's moved
		/// more than Slip from where it's held, or the piece it stood on is back or gone
		/// </summary>
		/// <param name="heldFor">How long it has been held, in seconds</param>
		/// <param name="moved">How far it stands from where it's held, in meters</param>
		/// <param name="attached">Whether it's seated or ridden</param>
		/// <param name="unloaded">Whether the piece is still unloaded, its ZDO in the world with nothing made from it</param>
		/// <param name="gone">Whether the piece's ZDO is gone from the world</param>
		/// <returns>Why it's let go, or null while it stays held</returns>
		internal static string LetGoReason(float heldFor, float moved, bool attached, bool unloaded, bool gone)
		{
			if (attached || moved > Slip)
			{
				return(LetGoMoved);
			}
			if (gone)
			{
				return(LetGoGone);
			}
			if (!unloaded)
			{
				return(LetGoBack);
			}
			if (heldFor >= HoldMax)
			{
				return(LetGoTime);
			}
			return(null);
		}

		/// <summary>
		/// Notes the piece the viking stands on, from the ground collider the game last found under it - looked up only
		/// when that changes. A collider destroyed since reads as null and leaves the piece noted, and so does none,
		/// which the game gives when it stands on another creature
		/// </summary>
		private void NoteGround()
		{
			Collider now = body.m_lastGroundCollider;
			if (now == null || now == ground)
			{
				ground = now;
				return;
			}
			ground = now;
			standingOn = ZDOID.None;
			if (now.attachedRigidbody != null || now.GetComponentInParent<Piece>() == null)
			{
				return;
			}
			ZNetView view = now.GetComponentInParent<ZNetView>();
			if (view == null || !view.IsValid())
			{
				return;
			}
			standingOn = view.GetZDO().m_uid;
			standingOnName = Utils.GetPrefabName(view.gameObject) + " at " + Coords.Of(view.transform.position, "F1");
		}

		/// <summary>
		/// Checks whether the piece the viking stood on is unloaded - its ZDO still in the world with nothing made from it
		/// in this game
		/// </summary>
		/// <param name="gone">Set to whether its ZDO is gone from the world, as it is once it's taken down or broken</param>
		/// <returns>True when it's unloaded</returns>
		private bool PieceState(out bool gone)
		{
			gone = false;
			if (ZDOMan.instance == null || ZNetScene.instance == null)
			{
				return(false);
			}
			ZDO zdo = ZDOMan.instance.GetZDO(standingOn);
			if (zdo == null)
			{
				gone = true;
				return(false);
			}
			return(ZNetScene.instance.FindInstance(zdo) == null);
		}

		/// <summary>
		/// Puts the held viking back where it's held, still, measuring any fall from there
		/// </summary>
		private void Pin()
		{
			body.transform.position = heldAt;
			body.m_body.position = heldAt;
			body.m_body.linearVelocity = Vector3.zero;
			body.m_maxAirAltitude = heldAt.y;
		}

		/// <summary>
		/// Lets the held viking go, writing why when it's for anything but unloading
		/// </summary>
		/// <param name="reason">Why (see LetGoReason)</param>
		private void LetGo(string reason)
		{
			held = false;
			standingOn = ZDOID.None;
			ground = null;
			TestLog.Count("Unload holds", "let go: " + reason);
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Hold: " + TestLog.Name(body, "F1") + " lets go after " + (Time.time - heldSince).ToString("F1") + "s held at " + Coords.Of(heldAt, "F1") + " - " + reason);
			}
		}
	}
}
