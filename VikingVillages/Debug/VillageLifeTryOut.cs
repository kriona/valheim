using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Something vv_trydvergr has a PC Dvergr do over and over, to see how it looks (see VillageLife.StartTryOut)
	/// </summary>
	internal enum TryOut
	{
		None,
		Walk,
		Run,
		Swim,
		Hammer,
		Cultivate,
		Fish,
		Sit,
		Floor,
		Sleep
	}

	/// <summary>
	/// Doing one thing over and over for vv_trydvergr, in place of everything else the viking would do, until it's told to
	/// stop
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Seconds between swings of a tool, and how near the end of its stretch the viking turns back, in meters, or how
		/// long it goes for at most before it does, in seconds
		/// </summary>
		private const float TryOutSwingInterval = 2.5f;
		private const float TryOutTurnReach = 1f;
		private const float TryOutTurnAfter = 20f;

		/// <summary>
		/// How long the viking draws its fishing rod back for a cast, and holds it out after one, in seconds
		/// </summary>
		private const float TryOutDrawTime = 1.5f;
		private const float TryOutFishTime = 8f;

		/// <summary>
		/// The fishing rod, and the player's animator's bool for drawing it back, which its throw follows
		/// </summary>
		private const string FishingRodPrefab = HarborFishing.Rod;
		private const string RodDrawBool = "fishingrod_charge";

		/// <summary>
		/// On a viking spawned to stand still (see VikingSpawnCommand), that it stands where it is, doing nothing but what
		/// vv_trydvergr has it try out
		/// </summary>
		public static readonly int StillKey = "kriona.VikingVillages.standsStill".GetStableHashCode();

		/// <summary>
		/// What the viking is trying out, the ends of the stretch it goes back and forth on, whether it's on its way back,
		/// whether its rod is drawn, and when it next swings, casts or turns back, in Time.time seconds
		/// </summary>
		private TryOut tryOut = TryOut.None;
		private Vector3 tryOutFrom;
		private Vector3 tryOutTo;
		private bool tryOutBack;
		private bool tryOutDrawn;
		private float tryOutNext;

		/// <summary>
		/// Has the viking drop everything and do one thing over and over, or stops it for its own life to go on - or for it
		/// to stand still, when it was spawned to (see StillKey)
		/// </summary>
		/// <param name="what">What it does, or None to stop</param>
		/// <param name="ahead">Where it walks, runs or swims to and back from</param>
		/// <param name="seat">The seat it sits on or the bed it sleeps in, or null for anything else</param>
		public void StartTryOut(TryOut what, Vector3 ahead, TryOutSeat seat)
		{
			StopTryOut();
			StopFishing();
			if (what == TryOut.None)
			{
				return;
			}
			StopJobFor("trying something out");
			VikingPoses.StopAll(humanoid);
			Detach();
			ai.StopMoving();
			tryOut = what;
			tryOutFrom = transform.position;
			tryOutTo = ahead;
			tryOutBack = false;
			tryOutDrawn = false;
			tryOutNext = Time.time + ((what == TryOut.Walk || what == TryOut.Run || what == TryOut.Swim) ? TryOutTurnAfter : 0f);
			if (what == TryOut.Sit && seat != null)
			{
				Attach(seat.Point, seat.Piece);
				VikingPoses.SetChair(humanoid, true);
			}
			else if (what == TryOut.Sleep && seat != null)
			{
				Attach(seat.Point, seat.Piece);
				VikingPoses.SetLying(humanoid, true);
			}
			else if (what == TryOut.Floor)
			{
				VikingPoses.SetSitting(humanoid, true);
			}
		}

		/// <summary>
		/// Ends what the viking is trying out, putting away what it held and standing it up
		/// </summary>
		private void StopTryOut()
		{
			if (tryOut == TryOut.None)
			{
				return;
			}
			tryOut = TryOut.None;
			humanoid.m_zanim.SetBool(RodDrawBool, false);
			VikingPoses.StopAll(humanoid);
			Detach();
			HoldHammer(false);
			ai.StopMoving();
		}

		/// <summary>
		/// Goes on with what the viking is trying out, or keeps it standing still when it was spawned to (see StillKey), on
		/// its owner
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <returns>True while it's trying something out or stands still, which takes the update over</returns>
		private bool UpdateTryOut(float dt)
		{
			if (nview == null || !nview.IsValid() || !nview.IsOwner() || humanoid.IsDead())
			{
				tryOut = TryOut.None;
				return(false);
			}
			if (tryOut == TryOut.None && nview.GetZDO().GetBool(FishesKey))
			{
				TryFishing(dt);
				return(true);
			}
			if (tryOut == TryOut.None && !nview.GetZDO().GetBool(StillKey))
			{
				return(false);
			}
			switch (tryOut)
			{
				case TryOut.None:
					ai.StopMoving();
					break;
				case TryOut.Walk:
				case TryOut.Run:
				case TryOut.Swim:
					GoBackAndForth(tryOut == TryOut.Run);
					break;
				case TryOut.Hammer:
					HoldHammer(true);
					SwingNow(null);
					break;
				case TryOut.Cultivate:
					HoldProp(CultivatorPrefab);
					SwingNow(humanoid.m_rightItem);
					break;
				case TryOut.Fish:
					HoldProp(FishingRodPrefab);
					CastNow();
					break;
			}
			return(true);
		}

		/// <summary>
		/// Goes to one end of its stretch and back in a line, never tiring
		/// </summary>
		/// <param name="run">Whether it runs</param>
		private void GoBackAndForth(bool run)
		{
			body.AddStamina(body.MaxStamina());
			if (Utils.DistanceXZ(transform.position, (tryOutBack ? tryOutFrom : tryOutTo)) < TryOutTurnReach || Time.time >= tryOutNext)
			{
				tryOutBack = !tryOutBack;
				tryOutNext = Time.time + TryOutTurnAfter;
			}
			Vector3 way = (tryOutBack ? tryOutFrom : tryOutTo) - transform.position;
			way.y = 0f;
			ai.MoveTowards(way, run);
		}

		/// <summary>
		/// Swings what the viking holds, once every TryOutSwingInterval seconds, standing still
		/// </summary>
		/// <param name="tool">The tool, or null for the way a hammer is swung</param>
		private void SwingNow(ItemDrop.ItemData tool)
		{
			ai.StopMoving();
			if (Time.time < tryOutNext)
			{
				return;
			}
			tryOutNext = Time.time + TryOutSwingInterval;
			VikingPoses.Swing(humanoid, tool);
		}

		/// <summary>
		/// Draws the fishing rod back, casts it and holds it out in turn, standing still
		/// </summary>
		private void CastNow()
		{
			ai.StopMoving();
			if (Time.time < tryOutNext)
			{
				return;
			}
			if (!tryOutDrawn)
			{
				tryOutDrawn = true;
				tryOutNext = Time.time + TryOutDrawTime;
				humanoid.m_zanim.SetBool(RodDrawBool, true);
				return;
			}
			tryOutDrawn = false;
			tryOutNext = Time.time + TryOutFishTime;
			humanoid.m_zanim.SetBool(RodDrawBool, false);
			VikingPoses.Swing(humanoid, humanoid.m_rightItem);
		}
	}
}
