using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The village's cart work - building the cart when the village has none, fetching it back when it stands outside
	/// the village, and taking down an old cart of the village's that turned up again after it built another (see
	/// VillageCarts) - and pulling a cart, which every job that takes one along does the same way (see CartPull)
	/// </summary>
	internal partial class VillageLife : ICartPuller
	{
		/// <summary>
		/// Gets the viking's body, as it pulls a cart (see CartPull)
		/// </summary>
		/// <returns>The body</returns>
		Humanoid ICartPuller.PullerBody()
		{
			return(humanoid);
		}

		/// <summary>
		/// Walks the viking toward a spot as it pulls a cart (see Go)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The spot</param>
		/// <param name="reach">How near it has to get</param>
		/// <param name="failed">Set to whether it can't get there</param>
		/// <returns>True once it's there</returns>
		bool ICartPuller.PullerGo(float dt, Vector3 target, float reach, out bool failed)
		{
			bool there = Go(dt, target, reach, false);
			failed = moveFailed;
			return(there);
		}

		/// <summary>
		/// Forgets that the viking couldn't get somewhere
		/// </summary>
		void ICartPuller.PullerClearFailed()
		{
			moveFailed = false;
		}

		/// <summary>
		/// Checks whether the viking's last step toward a spot had it stand still on purpose, like for its turn at a door,
		/// rather than walk (see GoStraight)
		/// </summary>
		/// <returns>True when it did</returns>
		bool ICartPuller.PullerWaiting()
		{
			return(!walkedThisUpdate || VikingDoors.IsWaiting(humanoid));
		}

		/// <summary>
		/// Stops the viking and has it reach out, as it hooks a cart up
		/// </summary>
		void ICartPuller.PullerReach()
		{
			ai.StopMoving();
			VikingPoses.Interact(humanoid);
		}

		/// <summary>
		/// Seconds between a viking's looks for cart work
		/// </summary>
		private const float CartCheckInterval = 10f;

		/// <summary>
		/// How near a viking gets to a cart's handle to hook it up, how near the spot it's parked at it pulls it, how far
		/// a cart can stand from that spot and still be straightened into it, and how long a cart can be tipped over or
		/// loose before it's set down behind the viking again, in meters and seconds
		/// </summary>
		private const float HitchReach = 1.2f;
		private const float ParkReach = 1f;
		private const float ParkSnap = 5f;
		private const float LooseTime = 3f;

		/// <summary>
		/// How far apart the points along a viking's way that a cart is set down on are, and how many are kept, in
		/// meters
		/// </summary>
		private const float TrailStep = 0.5f;
		private const int TrailMax = 12;

		/// <summary>
		/// When the viking next looks for cart work, in Time.time seconds
		/// </summary>
		private float nextCartCheck;

		/// <summary>
		/// On a PC viking, the link to the village's cart it came home from a quest pulling (see ZdoLink), which it pulls
		/// into the village before anything else, even at night
		/// </summary>
		private static readonly ZdoLink QuestCartLink = new ZdoLink("kriona.VikingVillages.vikingQuestCart");

		/// <summary>
		/// The village's cart the viking is pulling out of the village on a quest, which goes along with it as it leaves
		/// (see LeaveOnQuest)
		/// </summary>
		private Vagon questCart;

		/// <summary>
		/// Finds the job pulling the village's cart into the village, for a viking that came home from a quest or the road
		/// pulling it - until the cart is home (see VillageCarts.IsHome) or gone, or a player took it
		/// </summary>
		/// <returns>The job, or null when it brought no cart home, the cart is home, the viking is leaving it alone for a
		/// while after it couldn't pull it, or it let go of it where its profession keeps it from going back</returns>
		private Job FindQuestCartWork()
		{
			ZDO zdo = nview.GetZDO();
			// One that came off the road straight into the village has the cart it took along put back behind it
			if (zdo.GetBool(RoadCarts.KeptKey) && village != null)
			{
				Vagon kept = RoadCarts.PutBack(humanoid, village);
				RoadCarts.Forget(zdo);
				if (kept != null)
				{
					VillageCarts.Adopt(village, kept);
					QuestCartLink.Set(zdo, kept.m_nview.GetZDO());
					NoteChestCheck(village);
				}
			}
			if (!QuestCartLink.IsSet(zdo))
			{
				return(null);
			}
			ZDO cartZdo = QuestCartLink.Find(zdo, VillageCarts.LoadedCarts());
			ZNetView view = ((cartZdo != null && ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(cartZdo) : null);
			Vagon cart = ((view != null) ? view.GetComponent<Vagon>() : null);
			bool home = (cart != null && village != null && VillageCarts.IsHome(village, cart.transform.position) && !CartHitch.IsHitched(cart, humanoid));
			if (cart == null || village == null || home || !VillageCarts.IsVikingCart(cart))
			{
				QuestCartLink.Clear(zdo);
				return(null);
			}
			bool reaches = (CartHitch.IsHitched(cart, humanoid) || CityReaches(cart.transform.position));
			return((reaches && !Avoided(cartZdo.m_uid) && ClaimWork(cartZdo.m_uid)) ? new CartFetchJob(this, cart, true) : null);
		}

		/// <summary>
		/// Checks whether a living viking loaded here is still bringing a cart along, home from a quest or on the road
		/// </summary>
		/// <param name="cart">The cart's ZDO</param>
		/// <returns>True when one is</returns>
		internal static bool BroughtAlong(ZDO cart)
		{
			return(Bringer(cart) != null);
		}

		/// <summary>
		/// Finds the living viking loaded here that's still bringing a cart along, home from a quest or on the road
		/// </summary>
		/// <param name="cart">The cart's ZDO</param>
		/// <returns>The viking, or null when none is</returns>
		internal static Character Bringer(ZDO cart)
		{
			foreach (Character character in Character.GetAllCharacters())
			{
				ZDO zdo = ((character != null && !character.IsDead() && character.m_nview != null && character.m_nview.IsValid()) ? character.m_nview.GetZDO() : null);
				if (zdo != null && (QuestCartLink.Points(zdo, cart) || RoadCarts.CartLink.Points(zdo, cart)))
				{
					return(character);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether the viking may go to empty or take down one of the village's carts where it stands - never past
		/// where a city viking's profession keeps it, and out of the village only by day, while the viking may leave it
		/// (see MayLeave), with no danger near the cart and no ward over it
		/// </summary>
		/// <param name="cart">The cart</param>
		/// <returns>True when it may</returns>
		private bool MayTendCart(Vagon cart)
		{
			Vector3 at = cart.transform.position;
			if (!CityReaches(at))
			{
				return(false);
			}
			if (VillageCarts.Inside(village, at))
			{
				return(true);
			}
			return(!IsNight() && !IsDusk() && (KeptToCity() || MayLeave()) && !Warded(at) && !DangerNear(at));
		}

		/// <summary>
		/// Checks whether a cart the viking set out to empty or take down is no longer there for it to - gone, pulled away,
		/// or no longer the village's, as once a player took it
		/// </summary>
		/// <param name="cart">The cart</param>
		/// <returns>True when it isn't</returns>
		private bool CartGone(Vagon cart)
		{
			return(cart == null || cart.m_nview == null || !cart.m_nview.IsValid() || cart.IsAttached() || !VillageCarts.IsVillageCart(cart.m_nview.GetZDO(), village));
		}

		/// <summary>
		/// Checks whether a cart the viking set out to empty or take down stands outside the village
		/// </summary>
		/// <param name="cart">The cart</param>
		/// <returns>True when it does</returns>
		private bool CartOutside(Vagon cart)
		{
			return(cart != null && !VillageCarts.Inside(village, cart.transform.position));
		}

		/// <summary>
		/// Has the viking give up on a cart outside the village for the day at dusk, or run home once it's out there with
		/// danger near it
		/// </summary>
		/// <param name="cart">The cart</param>
		/// <returns>True when it leaves the cart</returns>
		private bool LeavesCart(Vagon cart)
		{
			if (!CartOutside(cart))
			{
				return(false);
			}
			if (IsNight() || IsDusk())
			{
				return(true);
			}
			if (!village.Contains(transform.position) && DangerNear(transform.position))
			{
				Flee(FleeReason.Forage);
				return(true);
			}
			return(false);
		}

		/// <summary>
		/// Finds cart work for the viking, every CartCheckInterval seconds - putting away what a cart brought to the
		/// village holds, an old one's wherever it stands, taking down an old cart of the village's, fetching the
		/// village's cart back from outside it, or building one when the village has none - taking down and building only
		/// with a hammer that works (see HasHammer) - each claimed so only one viking does it
		/// </summary>
		/// <returns>The job, or null when there's none</returns>
		private Job FindCartWork()
		{
			if (Time.time < nextCartCheck)
			{
				return(null);
			}
			nextCartCheck = Time.time + CartCheckInterval;
			VillageCarts.Status status = VillageCarts.Of(village);
			foreach (Vagon full in status.Unload)
			{
				ZNetView view = ((full != null) ? full.m_nview : null);
				if (view != null && view.IsValid() && !Avoided(view.GetZDO().m_uid) && !OpenByOther(full.m_container) && IsFree(view) && MayTendCart(full) && ClaimWork(view.GetZDO().m_uid))
				{
					return(new CartUnloadJob(this, full));
				}
			}
			// Taking a cart down or building one takes a hammer, while fetching one back doesn't
			bool hammer = HasHammer();
			foreach (Vagon extra in (hammer ? status.Extras : new List<Vagon>()))
			{
				ZNetView view = ((extra != null) ? extra.m_nview : null);
				if (view != null && view.IsValid() && !Warded(extra.transform.position) && !HammerAvoided(view.GetZDO().m_uid) && MayTendCart(extra) && ClaimWork(view.GetZDO().m_uid))
				{
					return(new CartTakeDownJob(this, extra));
				}
			}
			if (status.State == CartRules.CartState.Astray && status.Cart != null && CityReaches(status.Cart.transform.position) && !Warded(status.Cart.transform.position) && !HammerAvoided(status.Id) && ClaimWork(status.Id))
			{
				return(new CartFetchJob(this, status.Cart));
			}
			if (hammer && status.State == CartRules.CartState.Missing && VillageCarts.MayBuild(village) && ClaimWork(CartBuildKey(village)))
			{
				return(new CartBuildJob(this));
			}
			return(null);
		}

		/// <summary>
		/// The claim on building a village's cart, so one viking builds it
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The claim's key</returns>
		private static string CartBuildKey(Village village)
		{
			return("cart " + village.Zdo.m_uid);
		}

		/// <summary>
		/// Pulling a cart - walking to its handle and hooking it up the way a player does, then walking somewhere with it
		/// in tow. When it snags on something and holds the viking in place (see CartProgress), the viking walks on a few
		/// meters without it, and it's set down on the viking's way behind it, past what it snagged on, and hooked up
		/// again. One tipped over or loose for LooseTime seconds is set down behind the viking right where it is
		/// </summary>
		internal class CartPull
		{
			private readonly ICartPuller life;
			private readonly Vagon cart;
			private readonly List<Vector3> trail = new List<Vector3>();
			private bool wasHitched;
			private float troubleSince = -1f;

			/// <summary>
			/// Whether the viking gets anywhere with the cart hooked up, whether it's walking on without it after it snagged,
			/// where the viking stood then, and when the pull was last ticked, in Time.time seconds
			/// </summary>
			private readonly CartProgress progress = new CartProgress();
			private bool walkingOn;
			private Vector3 snaggedAt;
			private float tickedAt = -1f;

			/// <summary>
			/// How far the viking has walked with the cart hooked up and for how long, in meters and seconds, and where it
			/// was last noted, for the test log's note of how fast vikings pull carts by their load (see LogSpeed)
			/// </summary>
			private float pulledMeters;
			private float pulledSeconds;
			private Vector3 lastAt;
			private bool hasLastAt;

			/// <summary>
			/// Whether the viking couldn't get to the cart, couldn't walk on without it once it snagged, or the cart is gone
			/// </summary>
			public bool Failed { get; private set; }

			/// <summary>
			/// Starts pulling a cart
			/// </summary>
			/// <param name="owner">The puller</param>
			/// <param name="pulled">The cart</param>
			public CartPull(ICartPuller owner, Vagon pulled)
			{
				life = owner;
				cart = pulled;
			}

			/// <summary>
			/// Checks whether this is the pull of a cart
			/// </summary>
			/// <param name="other">The cart</param>
			/// <returns>True when it is</returns>
			public bool Pulls(Vagon other)
			{
				return(cart == other);
			}

			/// <summary>
			/// Checks whether the cart is hooked up to the viking
			/// </summary>
			/// <returns>True when it is</returns>
			public bool Hitched()
			{
				return(CartHitch.IsHitched(cart, life.PullerBody()));
			}

			/// <summary>
			/// Hooks the cart up, then walks with it toward a spot
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="target">The spot</param>
			/// <param name="reach">How near it has to get</param>
			/// <returns>True once it's there with the cart, or it failed (see Failed)</returns>
			public bool Tick(float dt, Vector3 target, float reach)
			{
				if (cart == null || cart.m_nview == null || !cart.m_nview.IsValid())
				{
					return(Fail("the cart is gone"));
				}
				// One that stopped pulling for a while, as for a fight, goes back for the cart it was walking on without
				walkingOn = (walkingOn && Time.time - tickedAt <= CartProgress.Gap);
				tickedAt = Time.time;
				if (!Hitched())
				{
					return(walkingOn ? WalkOn(dt, target, reach) : Hitch(dt));
				}
				walkingOn = false;
				wasHitched = true;
				NoteTrail();
				Transform body = life.PullerBody().transform;
				Vector3 at = body.position;
				if (hasLastAt)
				{
					pulledMeters += Utils.DistanceXZ(at, lastAt);
					pulledSeconds += dt;
				}
				lastAt = at;
				hasLastAt = true;
				bool there = life.PullerGo(dt, target, reach, out bool failed);
				if (failed)
				{
					StartWalkingOn("its walk gave up");
					return(false);
				}
				bool snagged = progress.Snagged(body.position, Time.time, life.PullerWaiting());
				if (cart.transform.up.y < 0.5f)
				{
					if (troubleSince < 0f)
					{
						troubleSince = Time.time;
					}
					else if (Time.time - troubleSince >= LooseTime)
					{
						SetDownBehind();
					}
				}
				else
				{
					troubleSince = -1f;
					if (snagged && !there)
					{
						StartWalkingOn("held up for " + CartProgress.SnagTime.ToString("F0") + "s");
						return(false);
					}
				}
				return(there);
			}

			/// <summary>
			/// Unhooks a snagged cart, so the viking walks on without it (see WalkOn)
			/// </summary>
			/// <param name="why">How it showed that the cart snagged, for the log</param>
			private void StartWalkingOn(string why)
			{
				TestLog.Count("Carts", "snagged");
				if (TestLog.On || Player.m_debugMode)
				{
					float gap = Vector3.Distance(life.PullerBody().transform.position + cart.m_attachOffset, cart.m_attachPoint.position);
					Plugin.Log.LogInfo("Cart snag: " + TestLog.Name(life.PullerBody(), "F1") + " walks on without the cart at " + Coords.Of(cart.transform.position, "F1") + ", " + why + " - its handle " + gap.ToString("F2") + "m from the viking's hands, the cart " + Vector3.Angle(cart.transform.up, Vector3.up).ToString("F0") + " degrees off upright, touching " + CartTouchingNote(cart, life.PullerBody()));
				}
				CartHitch.Unhitch(cart);
				life.PullerClearFailed();
				walkingOn = true;
				snaggedAt = life.PullerBody().transform.position;
				troubleSince = -1f;
				// The way it covers without the cart isn't noted in how fast it pulls
				hasLastAt = false;
			}

			/// <summary>
			/// Walks on without the snagged cart until it can be set down past what it snagged on (see
			/// CartProgress.WalkedOn), then sets it down behind the viking and hooks it up again
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="target">The spot it's pulling the cart to</param>
			/// <param name="reach">How near it has to get</param>
			/// <returns>True when the viking can't walk on either</returns>
			private bool WalkOn(float dt, Vector3 target, float reach)
			{
				NoteTrail();
				bool there = life.PullerGo(dt, target, reach, out bool failed);
				if (failed)
				{
					life.PullerClearFailed();
					return(Fail("it couldn't walk on without the snagged cart either"));
				}
				if (!CartProgress.WalkedOn(snaggedAt, life.PullerBody().transform.position, there))
				{
					return(false);
				}
				walkingOn = false;
				SetDownBehind();
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Cart snag: " + TestLog.Name(life.PullerBody(), "F1") + (Hitched() ? " pulls the cart on" : " couldn't hook the cart up again") + ", set down at " + Coords.Of(cart.transform.position, "F1") + " past where it snagged");
				}
				return(false);
			}

			/// <summary>
			/// Gives up the pull (see Failed), noting why
			/// </summary>
			/// <param name="why">Why, for the log</param>
			/// <returns>True, as the pull is over</returns>
			private bool Fail(string why)
			{
				Failed = true;
				TestLog.Count("Carts", "pull given up - " + why);
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Cart pull: " + TestLog.Name(life.PullerBody(), "F1") + " gives up pulling the cart" + ((cart != null) ? " at " + Coords.Of(cart.transform.position, "F1") : "") + " - " + why);
				}
				return(true);
			}

			/// <summary>
			/// Walks to the cart's handle and hooks it up - or, for a cart that came loose on the way and hasn't been hooked
			/// up again within LooseTime seconds, sets it down behind the viking and hooks it up there
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True when the viking can't get to the cart</returns>
			private bool Hitch(float dt)
			{
				if (wasHitched)
				{
					if (troubleSince < 0f)
					{
						troubleSince = Time.time;
					}
					else if (Time.time - troubleSince >= LooseTime)
					{
						SetDownBehind();
						return(false);
					}
				}
				Vector3 handle = cart.m_attachPoint.position;
				Humanoid puller = life.PullerBody();
				if (Utils.DistanceXZ(handle, puller.transform.position) > HitchReach)
				{
					life.PullerGo(dt, handle, HitchReach * 0.8f, out bool failed);
					if (failed)
					{
						life.PullerClearFailed();
						return(Fail("it couldn't get to the cart's handle"));
					}
					return(false);
				}
				life.PullerReach();
				Vector3 behind = cart.transform.position - puller.transform.position;
				if (!CartHitch.Hitch(cart, puller, behind))
				{
					return(Fail("it couldn't hook the cart up"));
				}
				troubleSince = -1f;
				progress.Reset();
				trail.Clear();
				return(false);
			}

			/// <summary>
			/// Notes the viking's way as it walks, a point every TrailStep meters, for the cart to be set down on
			/// </summary>
			private void NoteTrail()
			{
				Vector3 at = life.PullerBody().transform.position;
				if (trail.Count == 0 || Utils.DistanceXZ(trail[trail.Count - 1], at) >= TrailStep)
				{
					trail.Add(at);
					if (trail.Count > TrailMax)
					{
						trail.RemoveAt(0);
					}
				}
			}

			/// <summary>
			/// Sets the cart down behind the viking, along the way it came, and hooks it up again
			/// </summary>
			private void SetDownBehind()
			{
				Humanoid puller = life.PullerBody();
				Vector3 behind = CartProgress.Behind(trail, puller.transform.position, -puller.transform.forward);
				CartHitch.Unhitch(cart);
				if (!cart.m_nview.IsOwner())
				{
					cart.m_nview.ClaimOwnership();
				}
				CartHitch.SetDown(cart, puller, behind);
				CartHitch.Hitch(cart, puller, behind);
				troubleSince = -1f;
				progress.Reset();
				TestLog.Count("Carts", "set down again behind the viking");
			}

			/// <summary>
			/// Unhooks the cart, if the viking has it hooked up, and notes how fast it pulled it
			/// </summary>
			public void Release()
			{
				LogSpeed();
				if (Hitched())
				{
					CartHitch.Unhitch(cart);
				}
			}

			/// <summary>
			/// How far a viking has to have pulled a cart for its speed to be noted, in meters
			/// </summary>
			private const float SpeedNoteMeters = 15f;

			/// <summary>
			/// Notes in the log how fast the viking pulled the cart and the weight it held, in a test run or debug mode, once
			/// it has pulled it far enough to tell - for putting CartRules.FullWeight and FullSlowdown right
			/// </summary>
			private void LogSpeed()
			{
				if ((!TestLog.On && !Player.m_debugMode) || pulledMeters < SpeedNoteMeters || pulledSeconds <= 0f || cart == null)
				{
					return;
				}
				float load = ((cart.m_container != null && cart.m_container.GetInventory() != null) ? cart.m_container.GetInventory().GetTotalWeight() : 0f);
				Plugin.Log.LogInfo("Cart pull: " + TestLog.Name(life.PullerBody(), "F0") + " pulled a cart holding " + load.ToString("F0") + " weight " + pulledMeters.ToString("F0") + "m in " + pulledSeconds.ToString("F0") + "s, " + (pulledMeters / pulledSeconds).ToString("F2") + " m/s");
				pulledMeters = 0f;
				pulledSeconds = 0f;
			}
		}

		/// <summary>
		/// Names what's touching a snagged cart, for the log - building pieces, rocks, trees and creatures within TouchSlack
		/// of the box around each of its colliders, up to TouchNamed of them, not the ground, the cart itself or its puller
		/// </summary>
		/// <param name="cart">The cart</param>
		/// <param name="puller">Who pulls it</param>
		/// <returns>The words, like "the woodwall at (...)", or "nothing but the ground"</returns>
		private static string CartTouchingNote(Vagon cart, Character puller)
		{
			int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "vehicle", "character", "character_net", "character_noenv");
			List<string> names = new List<string>();
			foreach (Collider part in cart.GetComponentsInChildren<Collider>())
			{
				if (part.isTrigger || !part.enabled)
				{
					continue;
				}
				Bounds box = part.bounds;
				foreach (Collider collider in Physics.OverlapBox(box.center, box.extents + Vector3.one * TouchSlack, Quaternion.identity, mask, QueryTriggerInteraction.Ignore))
				{
					if (names.Count >= TouchNamed || collider.transform.IsChildOf(cart.transform) || collider.transform.IsChildOf(puller.transform))
					{
						continue;
					}
					Character character = collider.GetComponentInParent<Character>();
					string name = ((character != null) ? TestLog.Name(character, "F1") : "the " + ColliderName(collider) + " at " + Coords.Of(collider.ClosestPointOnBounds(box.center), "F1"));
					if (!names.Contains(name))
					{
						names.Add(name);
					}
				}
			}
			return((names.Count > 0) ? string.Join(", ", names) : "nothing but the ground");
		}

		/// <summary>
		/// Building the village's cart once it has none - from nothing, like the vikings' boats, with one swing of a
		/// hammer where it's parked, beside a house or else on open ground (see VillageCarts.FindSpot)
		/// </summary>
		private class CartBuildJob : Job
		{
			private readonly HammerWork work;
			private bool hasSpot;
			private Vector3 spot;
			private Quaternion rotation;

			/// <summary>
			/// Makes the job, with the building already claimed
			/// </summary>
			/// <param name="owner">The viking's life</param>
			public CartBuildJob(VillageLife owner) : base(owner)
			{
				work = new HammerWork(owner, RebuildSwings);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name</returns>
			public override string Describe()
			{
				return("Building the village's cart");
			}

			/// <summary>
			/// Walks to where the cart goes and builds it
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's built, the village has one again, there's no room for it, it can't get there or it's
			/// dusk</returns>
			public override bool Tick(float dt)
			{
				if (IsNight() || IsDusk() || VillageCarts.Of(life.village).State != CartRules.CartState.Missing)
				{
					return(true);
				}
				if (!hasSpot && !PickSpot())
				{
					return(true);
				}
				if (!work.Tick(dt, spot))
				{
					return(life.moveFailed);
				}
				VillageCarts.Spawn(life.village, spot, rotation);
				TestLog.Count("Work done", "carts built");
				return(true);
			}

			/// <summary>
			/// Picks where the cart goes (see VillageCarts.FindSpot), noting when there's no room, so the
			/// village doesn't try again for a while
			/// </summary>
			/// <returns>False when there's no room</returns>
			private bool PickSpot()
			{
				if (!VillageCarts.FindSpot(life.village, life.transform.position, null, out spot, out rotation))
				{
					Plugin.Log.LogWarning("Cart: " + TestLog.Name(life.humanoid, "F0") + " found no room to build the village's cart anywhere in the village");
					VillageCarts.NoteNoRoom(life.village);
					return(false);
				}
				hasSpot = true;
				return(true);
			}

			/// <summary>
			/// Lets go of the building
			/// </summary>
			public override void End()
			{
				Release(CartBuildKey(life.village));
			}
		}

		/// <summary>
		/// Fetching the village's cart back from outside it, or bringing it home from a quest - walking to it, hooking it
		/// up, pulling it home and parking it beside a house or else on open ground (see VillageCarts.FindSpot), nearest
		/// where it stood
		/// </summary>
		private class CartFetchJob : Job
		{
			private readonly Vagon cart;
			private readonly ZDOID id;
			private readonly CartPull pull;
			private readonly bool anyHour;
			private bool hasSpot;
			private Vector3 spot;
			private Quaternion rotation;
			private Vector3 stand;

			/// <summary>
			/// Makes the job, with the cart already claimed
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="astray">The cart</param>
			/// <param name="homecoming">True when it's bringing the cart home from a quest, which it does at any hour,
			/// rather than fetching it by day</param>
			public CartFetchJob(VillageLife owner, Vagon astray, bool homecoming = false) : base(owner)
			{
				cart = astray;
				id = astray.m_nview.GetZDO().m_uid;
				pull = new CartPull(owner, astray);
				anyHour = homecoming;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name</returns>
			public override string Describe()
			{
				return("Fetching the village's cart");
			}

			/// <summary>
			/// Checks whether the cart lies outside the village
			/// </summary>
			/// <returns>True while the viking heads out for it</returns>
			public override bool Outing()
			{
				return(!pull.Hitched());
			}

			/// <summary>
			/// Pulls the cart to where it's parked, then lets go of it there
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's parked, gone or out of reach, or for one fetched by day, it's
			/// dusk</returns>
			public override bool Tick(float dt)
			{
				if ((!anyHour && (IsNight() || IsDusk())) || cart == null || cart.m_nview == null || !cart.m_nview.IsValid())
				{
					return(true);
				}
				if (!hasSpot)
				{
					if (!VillageCarts.FindSpot(life.village, cart.transform.position, cart, out spot, out rotation))
					{
						Plugin.Log.LogWarning("Cart: " + TestLog.Name(life.humanoid, "F0") + " found no room to park the village's cart anywhere in the village");
						// Left alone for a while, so the search isn't made again at once
						life.Avoid(cart.m_nview);
						return(true);
					}
					// The viking stands where the handle is once the cart is parked, so the cart comes to rest about there
					Vector3 local = cart.transform.InverseTransformPoint(cart.m_attachPoint.position);
					stand = spot + rotation * new Vector3(local.x, 0f, local.z);
					hasSpot = true;
				}
				if (!pull.Tick(dt, stand, ParkReach))
				{
					return(false);
				}
				if (pull.Failed)
				{
					life.Avoid(cart.m_nview);
					return(true);
				}
				pull.Release();
				if (Vector3.Distance(cart.transform.position, spot) <= ParkSnap && cart.m_nview.IsOwner())
				{
					CartHitch.Move(cart, spot + Vector3.up * 0.1f, rotation);
				}
				TestLog.Count("Work done", "carts fetched back");
				return(true);
			}

			/// <summary>
			/// Unhooks the cart and lets go of it
			/// </summary>
			public override void End()
			{
				pull.Release();
				Release(id);
			}
		}

		/// <summary>
		/// Putting away what a cart brought to the village, or an old one wherever it stands - walking to it the way the
		/// viking walks to a chest (see GoToChest), reaching in the way a player opens it and taking out as much as the
		/// viking can carry, which it puts away in the chests like any loot it carries, coming back for the rest
		/// </summary>
		private class CartUnloadJob : Job
		{
			private readonly Vagon cart;
			private readonly ZDOID id;
			private float actAt = -1f;

			/// <summary>
			/// Makes the job, with the cart already claimed
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="full">The cart</param>
			public CartUnloadJob(VillageLife owner, Vagon full) : base(owner)
			{
				cart = full;
				id = full.m_nview.GetZDO().m_uid;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name</returns>
			public override string Describe()
			{
				return("Unloading the village's cart");
			}

			/// <summary>
			/// Claims the cart for the viking on every client, and notes when it heads out of the village for it
			/// </summary>
			public override void Begin()
			{
				life.ClaimObject(cart.m_nview);
				life.UpdateOuting(Outing());
			}

			/// <summary>
			/// Checks whether the cart stands outside the village
			/// </summary>
			/// <returns>True when it does</returns>
			public override bool Outing()
			{
				return(life.CartOutside(cart));
			}

			/// <summary>
			/// Walks to the cart and takes out what it can carry
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has taken what it can, or the cart is gone, pulled, open, another viking's to empty or
			/// out of reach, or for one outside the village, it's dusk or there's danger near</returns>
			public override bool Tick(float dt)
			{
				if (life.CartGone(cart) || life.OpenByOther(cart.m_container) || !life.IsFree(cart.m_nview) || life.LeavesCart(cart))
				{
					return(true);
				}
				// The box stands in the middle of the cart, whose own body keeps the vikings a way off it, so they use it
				// from where they'd stand to use a chest
				Container box = cart.m_container;
				if (!life.AtChest(box))
				{
					life.GoToChest(dt, box);
					if (life.moveFailed)
					{
						life.Avoid(cart.m_nview);
						return(true);
					}
					actAt = -1f;
					return(false);
				}
				if (actAt < 0f)
				{
					life.Face(box.transform.position);
					VikingPoses.Interact(life.humanoid);
					actAt = Time.time + ReachTime;
					return(false);
				}
				if (Time.time < actAt)
				{
					return(false);
				}
				if (!cart.m_nview.IsOwner())
				{
					cart.m_nview.ClaimOwnership();
				}
				cart.m_container.Load();
				Inventory store = cart.m_container.GetInventory();
				int took = 0;
				foreach (ItemDrop.ItemData item in new List<ItemDrop.ItemData>(store.GetAllItems()))
				{
					int carried = life.Carry(item, item.m_stack, CarryLoot);
					if (carried > 0)
					{
						store.RemoveItem(item, carried);
						took += carried;
					}
					if (carried < item.m_stack)
					{
						break;
					}
				}
				if (store.NrOfItems() == 0)
				{
					cart.m_nview.GetZDO().Set(VillageCarts.UnloadKey, false);
				}
				else if (took == 0)
				{
					// With no room to carry anything, it leaves the cart for a while
					life.Avoid(cart.m_nview);
				}
				// What it takes out may fill the chests
				NoteChestCheck(life.village);
				TestLog.Count("Work done", "items taken out of carts", took);
				return(true);
			}

			/// <summary>
			/// Lets go of the cart - leaving its claim to run out while a player has it open, since letting go of that takes
			/// the cart over from the player's game
			/// </summary>
			public override void End()
			{
				Release(id);
				if (!life.CartGone(cart) && !life.OpenByOther(cart.m_container))
				{
					life.ReleaseObject(cart.m_nview);
				}
			}
		}

		/// <summary>
		/// Taking down an old, empty cart of the village's that turned up again after it built another (see
		/// VillageCarts.Status.Extras) - walking to it and swinging a hammer at it, which drops nothing it's made of
		/// </summary>
		private class CartTakeDownJob : Job
		{
			private readonly Vagon cart;
			private readonly ZDOID id;
			private readonly HammerWork work;

			/// <summary>
			/// Makes the job, with the cart already claimed
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="old">The cart</param>
			public CartTakeDownJob(VillageLife owner, Vagon old) : base(owner)
			{
				cart = old;
				id = old.m_nview.GetZDO().m_uid;
				work = new HammerWork(owner, RebuildSwings);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name</returns>
			public override string Describe()
			{
				return("Taking down an old cart");
			}

			/// <summary>
			/// Notes when the viking heads out of the village for the cart
			/// </summary>
			public override void Begin()
			{
				life.UpdateOuting(Outing());
			}

			/// <summary>
			/// Checks whether the cart stands outside the village
			/// </summary>
			/// <returns>True when it does</returns>
			public override bool Outing()
			{
				return(life.CartOutside(cart));
			}

			/// <summary>
			/// Walks to the cart, swings at it and takes it down - leaving it alone for a while when it can't get to it
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's down, gone, pulled, holds something or is out of reach, it's dusk, or there's danger
			/// near one outside the village</returns>
			public override bool Tick(float dt)
			{
				if (IsNight() || IsDusk() || life.CartGone(cart) || VillageCarts.HoldsAnything(cart) || life.LeavesCart(cart))
				{
					return(true);
				}
				if (!work.Tick(dt, cart.transform.position, cart.gameObject))
				{
					if (life.moveFailed)
					{
						life.AvoidHammerWork(cart.m_nview, true);
					}
					return(life.moveFailed);
				}
				WearNTear wear = cart.GetComponent<WearNTear>();
				if (wear != null)
				{
					if (!cart.m_nview.IsOwner())
					{
						cart.m_nview.ClaimOwnership();
					}
					wear.Remove();
					TestLog.Count("Work done", "old carts taken down");
				}
				VillageCarts.Refresh(life.village);
				return(true);
			}

			/// <summary>
			/// Lets go of the cart
			/// </summary>
			public override void End()
			{
				Release(id);
			}
		}
	}
}
