using System.Collections.Generic;
using Kriona.Vikings;
using Splatform;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps players from taking the vikings' carts and boats while a viking is near enough to see - a player can take
	/// things out of a vikings' cart any time it isn't shut (see IsShut), though never put any in, but only pulls it or
	/// takes a vikings' boat's helm with no PC or NPC viking within GuardReach, and in or near a village only once it
	/// welcomes them (see VillageFavor), and then it's theirs, the vikings' no longer (see VillageCarts.Claim and
	/// VikingBoat.Claim). A vikings' drakkar is never theirs, so none sails to the Ashlands before they can build one
	/// </summary>
	/// <remarks>
	/// A vikings' boat is one sailing with its crew (see VikingBoat), or any ship no player built, like a village's
	/// own moored one (see VillageShoreBoat) - a player's ship always notes who built it
	/// </remarks>
	internal static class VikingVehicles
	{
		/// <summary>
		/// On a ship, that a player took it from the vikings, who built it from nothing
		/// </summary>
		private static readonly int TakenKey = "kriona.VikingVillages.boatTaken".GetStableHashCode();

		/// <summary>
		/// How near a PC or NPC viking keeps a player from taking a vikings' cart or boat, in meters
		/// </summary>
		internal const float GuardReach = 100f;

		/// <summary>
		/// How long whether a viking is near a cart or boat is kept before it's looked at again, in seconds, since its
		/// hover text asks every frame
		/// </summary>
		private const float LookInterval = 1f;

		/// <summary>
		/// What's shown to a player turned away
		/// </summary>
		internal const string CartRefusal = "The Vikings would see you take their cart";
		internal const string BoatRefusal = "The Vikings would see you take their boat";
		internal const string DrakkarRefusal = "The Vikings let nobody take their drakkar";

		/// <summary>
		/// What's shown to a player who tries to put something in a vikings' cart
		/// </summary>
		internal const string LoadRefusal = "The Vikings keep this cart for their own loads";

		/// <summary>
		/// Whether a viking was near each cart or boat as last looked at, and until when that's kept, in Time.time
		/// seconds, by its ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<float, bool>> looks = new Dictionary<ZDOID, KeyValuePair<float, bool>>();

		/// <summary>
		/// Checks whether a PC or NPC viking stands within GuardReach of a cart or boat, looking again at most every
		/// LookInterval seconds
		/// </summary>
		/// <param name="view">The cart's or boat's view</param>
		/// <returns>True when one does</returns>
		public static bool Guarded(ZNetView view)
		{
			if (view == null || !view.IsValid())
			{
				return(false);
			}
			ZDOID id = view.GetZDO().m_uid;
			if (looks.TryGetValue(id, out KeyValuePair<float, bool> look) && Time.time < look.Key)
			{
				return(look.Value);
			}
			if (looks.Count > 64)
			{
				looks.Clear();
			}
			bool near = VikingNear(view.transform.position);
			looks[id] = new KeyValuePair<float, bool>(Time.time + LookInterval, near);
			return(near);
		}

		/// <summary>
		/// Says why the local player can't take a vikings' cart or boat - a viking near enough to see, or the village it
		/// stands in or near doesn't welcome them (see VillageFavor)
		/// </summary>
		/// <param name="view">The cart's or boat's view</param>
		/// <param name="seen">What's said when a viking is near, CartRefusal or BoatRefusal</param>
		/// <returns>Why, or null when they can take it</returns>
		public static string Refusal(ZNetView view, string seen)
		{
			if (Guarded(view))
			{
				return(seen);
			}
			if (view == null || !view.IsValid())
			{
				return(null);
			}
			return(VillageFavor.WhyNotLocal(Village.Find(view.transform.position)));
		}

		/// <summary>
		/// Says why the local player can't pull a vikings' cart - what Refusal says, or that it's shut (see IsShut), since
		/// pulling it would make it and its load theirs
		/// </summary>
		/// <param name="cart">The vikings' cart</param>
		/// <returns>Why, or null when they can</returns>
		public static string PullRefusal(Vagon cart)
		{
			return(Refusal(cart.m_nview, CartRefusal) ?? (IsShut(cart) ? ShutRefusal(cart) : null));
		}

		/// <summary>
		/// Says why the local player can't open a trader's cart, or open or pull a vikings' cart that's shut (see IsShut),
		/// naming the trader, one of the guards once the trader is dead, or the viking bringing the cart along
		/// </summary>
		/// <param name="cart">The cart</param>
		/// <returns>Why</returns>
		public static string ShutRefusal(Vagon cart)
		{
			ZDO zdo = cart.m_nview.GetZDO();
			Character owner = (MerchantParty.HasParty(zdo) ? MerchantParty.CartOwner(zdo) : VillageLife.Bringer(zdo));
			return(CartRules.ShutRefusal((owner != null) ? LivingVikingBody.NameOf(owner) : null));
		}

		/// <summary>
		/// Checks whether a vikings' cart is shut to players - one holding things that may come from a harder biome than
		/// the one it stands in, or than the village it stands in or near when that's harder - but in debug mode
		/// </summary>
		/// <param name="cart">The cart, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsShut(Vagon cart)
		{
			if (Player.m_debugMode || WorldGenerator.instance == null || !VillageCarts.IsVikingCart(cart) || cart.m_container == null)
			{
				return(false);
			}
			// A cart just loaded reads empty until its container has read what it holds
			cart.m_container.Load();
			if (!VillageCarts.HoldsAnything(cart))
			{
				return(false);
			}
			Vector3 spot = cart.transform.position;
			int load = VillageCarts.BiomeOf(cart.m_nview.GetZDO());
			int ground = VikingGear.IndexOf(WorldGenerator.instance.GetBiome(spot));
			if (!CartRules.Shut(load, -1, ground))
			{
				return(false);
			}
			Village village = Village.Find(spot);
			return(village == null || CartRules.Shut(load, VillageCooking.VillageBiome(village), ground));
		}

		/// <summary>
		/// Says why the local player can't take the helm of a vikings' ship - it's on its way to the Ashlands (see
		/// VikingBoat.IsOffLimits), a viking is near enough to see, the village it's by doesn't welcome them, or it's a
		/// drakkar. One with build costs off can take a drakkar no vikings sail, since a ship spawned from the console has
		/// no builder either and passes for a village's
		/// </summary>
		/// <param name="ship">The vikings' ship</param>
		/// <param name="player">The local player</param>
		/// <returns>Why, or null when they can take it</returns>
		public static string HelmRefusal(Ship ship, Player player)
		{
			if (VikingBoat.IsOffLimits(ship))
			{
				return(VikingBoat.AshlandsRefusal);
			}
			string why = Refusal(ship.m_nview, BoatRefusal);
			if (why != null)
			{
				return(why);
			}
			bool free = (player.NoCostCheat() && VikingBoat.Of(ship) == null);
			return((ship.m_ashlandsReady && !free) ? DrakkarRefusal : null);
		}

		/// <summary>
		/// Checks whether a container is the box of a vikings' cart, which players only take things out of
		/// </summary>
		/// <param name="box">The container, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsCartBox(Container box)
		{
			return(box != null && VillageCarts.IsVikingCart(box.GetComponentInParent<Vagon>()));
		}

		/// <summary>
		/// Tells the local player they can't put anything in a vikings' cart
		/// </summary>
		public static void RefuseLoad()
		{
			Player player = Player.m_localPlayer;
			if (player != null)
			{
				player.Message(MessageHud.MessageType.Center, LoadRefusal);
			}
		}

		/// <summary>
		/// Checks whether a PC or NPC viking stands within GuardReach of a point, among the vikings this client knows of
		/// </summary>
		/// <param name="position">The point</param>
		/// <returns>True when one does</returns>
		private static bool VikingNear(Vector3 position)
		{
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(position, GuardReach, zdos);
			foreach (ZDO zdo in zdos)
			{
				if (zdo != null && VikingCore.IsPlayerLikePrefab(zdo.GetPrefab()) && Vector3.Distance(zdo.GetPosition(), position) <= GuardReach)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Forgets whether a viking is near a cart or boat once it's taken, so its hover text shows it as the player's
		/// at once
		/// </summary>
		/// <param name="view">The cart's or boat's view</param>
		public static void Forget(ZNetView view)
		{
			if (view != null && view.IsValid())
			{
				looks.Remove(view.GetZDO().m_uid);
			}
		}

		/// <summary>
		/// Checks whether a ship is the vikings' - one sailing with its crew, or one no player built
		/// </summary>
		/// <param name="ship">The ship</param>
		/// <returns>True when it is</returns>
		public static bool IsVikingShip(Ship ship)
		{
			ZNetView view = ((ship != null) ? ship.m_nview : null);
			if (view == null || !view.IsValid())
			{
				return(false);
			}
			ZDO zdo = view.GetZDO();
			return(zdo.GetString(VikingBoat.GroupKey, "").Length > 0 || zdo.GetLong(ZDOVars.s_creator, 0L) == 0L);
		}

		/// <summary>
		/// Checks whether the vikings built a ship - one still theirs, or one a player took from them
		/// </summary>
		/// <param name="ship">The ship, or null</param>
		/// <returns>True when they did</returns>
		public static bool BuiltByVikings(Ship ship)
		{
			return(IsVikingShip(ship) || (ship != null && ship.m_nview != null && ship.m_nview.IsValid() && ship.m_nview.GetZDO().GetBool(TakenKey)));
		}

		/// <summary>
		/// Notes on a vikings' ship that a player takes it, so it still drops nothing when it breaks
		/// </summary>
		/// <param name="ship">The ship, owned by this client</param>
		public static void NoteTaken(Ship ship)
		{
			ship.m_nview.GetZDO().Set(TakenKey, true);
		}

		/// <summary>
		/// Notes a player as who built a cart or boat they took, the way the game notes who places a piece (see
		/// Player.PlacePiece) - so a cart drops what it's built of when it breaks, and no village counts either as its own
		/// </summary>
		/// <param name="piece">The cart's or boat's piece, owned by this client</param>
		/// <param name="player">The player</param>
		public static void SetCreator(Piece piece, Player player)
		{
			if (piece != null && player != null)
			{
				piece.SetCreator(player.GetPlayerID(), PlatformManager.DistributionPlatform.LocalUser.PlatformUserID);
			}
		}
	}
}
