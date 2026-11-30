using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Has a viking walking past a portal in its village say something about where it leads (see PortalSpeech) - at
	/// most once every Cooldown seconds for each portal, kept on the portal's ZDO so every client sees the same. Run by
	/// the client that owns the portal, which is the only one that writes the time, and which says the line for every
	/// client nearby
	/// </summary>
	/// <remarks>
	/// Only a portal that leads somewhere is talked about - one joined to another whose ZDO this client has, asking for
	/// it when it doesn't
	/// </remarks>
	internal class PortalRemarks : MonoBehaviour
	{
		/// <summary>
		/// On a portal, when a viking last talked about it, in network ticks (see NetTime)
		/// </summary>
		internal static readonly int RemarkedKey = "kriona.VikingVillages.portalRemarked".GetStableHashCode();

		/// <summary>
		/// The RPC a client sends a portal's owner as a viking talks about it, so the owner notes the time
		/// </summary>
		private const string RemarkedRpc = "kriona.VikingVillages.PortalRemarked";

		/// <summary>
		/// The least time between two vikings talking about the same portal as they walk past, in seconds
		/// </summary>
		internal const float Cooldown = 60f;

		/// <summary>
		/// Seconds between looks for vikings walking past
		/// </summary>
		private const float CheckInterval = 1f;

		/// <summary>
		/// How near the portal a viking has to walk to talk about it, and how far it has to have moved since the last
		/// look to count as walking, in meters
		/// </summary>
		internal const float WalkReach = 6f;
		internal const float WalkStep = 0.4f;

		/// <summary>
		/// How far outside a village's area a portal can stand and still be in it, in meters, for a portal that isn't
		/// the village's own
		/// </summary>
		private const float VillageMargin = 5f;

		/// <summary>
		/// The portals loaded on this client
		/// </summary>
		private static readonly List<PortalRemarks> loaded = new List<PortalRemarks>();

		private ZNetView nview;
		private float nextCheck;

		/// <summary>
		/// Where each viking near the portal stood at the last look, by its ZDO, to tell which are walking
		/// </summary>
		private Dictionary<ZDOID, Vector3> lastSeen = new Dictionary<ZDOID, Vector3>();

		/// <summary>
		/// Finds the portal's view and registers the RPC on it
		/// </summary>
		private void Awake()
		{
			nview = GetComponent<ZNetView>();
			if (nview != null && nview.IsValid())
			{
				nview.Register(RemarkedRpc, RPC_Remarked);
				SwitchRpcs.Note(RemarkedRpc);
			}
			nextCheck = Time.time + Random.Range(0f, CheckInterval);
			loaded.Add(this);
		}

		/// <summary>
		/// Forgets the portal as it unloads
		/// </summary>
		private void OnDestroy()
		{
			loaded.Remove(this);
		}

		/// <summary>
		/// Stops looking at every portal loaded, for when the mod is turned off - kept rather than taken away, since the
		/// RPC each registers on its portal can't be registered again
		/// </summary>
		public static void TurnOffAll()
		{
			foreach (PortalRemarks remarks in loaded)
			{
				if (remarks != null)
				{
					remarks.enabled = false;
				}
			}
		}

		/// <summary>
		/// Looks at every portal loaded again, for when the mod is turned on, adding this to those that loaded while it
		/// was off
		/// </summary>
		public static void AddToLoaded()
		{
			foreach (TeleportWorld portal in Object.FindObjectsByType<TeleportWorld>(FindObjectsSortMode.None))
			{
				PortalRemarks remarks = portal.GetComponent<PortalRemarks>();
				if (remarks != null)
				{
					remarks.enabled = true;
					continue;
				}
				ZNetView view = portal.GetComponent<ZNetView>();
				if (view != null && view.IsValid())
				{
					portal.gameObject.AddComponent<PortalRemarks>();
				}
			}
		}

		/// <summary>
		/// Checks whether a portal can be talked about again - Cooldown seconds after it last was
		/// </summary>
		/// <param name="remarkedAt">When it last was, in network ticks, or 0 when it never was</param>
		/// <param name="now">The time now, in network ticks</param>
		/// <returns>True when it can</returns>
		internal static bool Cooled(long remarkedAt, long now)
		{
			return(now - remarkedAt >= NetTime.Ticks(Cooldown));
		}

		/// <summary>
		/// Checks whether a viking would say something about a portal - a PC or NPC viking, alive, awake, not fighting,
		/// and not on the road, where it may be stepping into the portal itself
		/// </summary>
		/// <param name="viking">The character</param>
		/// <returns>True when it would</returns>
		internal static bool CanRemark(Character viking)
		{
			if (viking == null || viking.IsDead() || !VikingCore.IsPlayerLikeViking(viking) || VikingSpeech.Asleep(viking))
			{
				return(false);
			}
			BaseAI ai = viking.GetBaseAI();
			ZNetView view = viking.GetComponent<ZNetView>();
			ZDO zdo = ((view != null && view.IsValid()) ? view.GetZDO() : null);
			return(zdo != null && (ai == null || ai.GetTargetCreature() == null) && !VillageTravel.OnRoad(zdo) && !zdo.GetBool(VillageTravel.PortalKey));
		}

		/// <summary>
		/// Notes that a viking talked about the portal nearest a point, on the client that owns it, so none talks about it
		/// again for Cooldown seconds
		/// </summary>
		/// <param name="point">The point, at the portal</param>
		/// <param name="reach">How far from the point the portal can be, in meters</param>
		public static void Remarked(Vector3 point, float reach)
		{
			PortalRemarks nearest = null;
			float nearestDistance = reach;
			foreach (PortalRemarks portal in loaded)
			{
				float distance = Vector3.Distance(portal.transform.position, point);
				if (distance <= nearestDistance && portal.nview != null && portal.nview.IsValid())
				{
					nearest = portal;
					nearestDistance = distance;
				}
			}
			if (nearest != null)
			{
				nearest.nview.InvokeRPC(RemarkedRpc);
			}
		}

		/// <summary>
		/// Notes the time a viking talked about the portal, on its owner
		/// </summary>
		/// <param name="sender">The client where the viking talked</param>
		private void RPC_Remarked(long sender)
		{
			if (nview.IsOwner())
			{
				nview.GetZDO().Set(RemarkedKey, NetTime.Now());
			}
		}

		/// <summary>
		/// Now and then, on the portal's owner, has a viking of its village walking past say something about it, once
		/// it's been Cooldown seconds since one last did
		/// </summary>
		private void Update()
		{
			if (Time.time < nextCheck)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			if (nview == null || !nview.IsValid() || !nview.IsOwner() || !ServerCheck.Active)
			{
				lastSeen.Clear();
				return;
			}
			ZDO zdo = nview.GetZDO();
			Village village = VillageOf(zdo);
			Character walker = ((village != null) ? Walker(village) : null);
			if (walker == null || !Cooled(zdo.GetLong(RemarkedKey, 0L), NetTime.Now()) || !Destination(zdo, out Heightmap.Biome biome))
			{
				return;
			}
			string linked = "";
			if (OwnPortal(zdo, village) && VillagePortals.Linked(village, out string name, out Heightmap.Biome _))
			{
				linked = name;
			}
			Heightmap.Biome here = ((WorldGenerator.instance != null) ? WorldGenerator.instance.GetBiome(transform.position) : biome);
			zdo.Set(RemarkedKey, NetTime.Now());
			// The line is picked for the viking saying it, so it doesn't say the same as last time (see LineMemory)
			Character before = VikingSpeech.Speaker;
			VikingSpeech.Speaker = walker;
			try
			{
				VikingSpeech.Say(walker, PortalSpeech.WalkBy(biome, here, linked, Random.value, Random.value), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
			}
			finally
			{
				VikingSpeech.Speaker = before;
			}
		}

		/// <summary>
		/// Finds the village a portal is in - the one it was put up for, or else the loaded village it stands in or just
		/// outside
		/// </summary>
		/// <param name="zdo">The portal's ZDO</param>
		/// <returns>The village, or null when it's in none</returns>
		private Village VillageOf(ZDO zdo)
		{
			Vector3 farm = zdo.GetVec3(VillagePortals.VillageKey, VillagePortals.Nowhere);
			Village own = ((farm != VillagePortals.Nowhere) ? Village.ForFarm(farm) : null);
			if (own != null)
			{
				return(own);
			}
			Village found = Village.Find(transform.position);
			return(((found != null && found.DistanceOutside(transform.position) <= VillageMargin) ? found : null));
		}

		/// <summary>
		/// Checks whether a portal is the one put up for a village, joining it to the village on its other side (see
		/// VillagePortals)
		/// </summary>
		/// <param name="zdo">The portal's ZDO</param>
		/// <param name="village">The village</param>
		/// <returns>True when it is</returns>
		private static bool OwnPortal(ZDO zdo, Village village)
		{
			Vector3 farm = zdo.GetVec3(VillagePortals.VillageKey, VillagePortals.Nowhere);
			return(zdo.GetVec3(VillagePortals.OtherKey, VillagePortals.Nowhere) != VillagePortals.Nowhere && Utils.DistanceXZ(farm, village.Farm) <= VillagePortals.FarmMatch);
		}

		/// <summary>
		/// Finds a viking of the village walking past the portal - one that would talk about it (see CanRemark) and
		/// has moved at least WalkStep since the last look - noting where each near it stands for the next
		/// </summary>
		/// <param name="village">The portal's village</param>
		/// <returns>The viking, or null when none is</returns>
		private Character Walker(Village village)
		{
			List<Character> near = new List<Character>();
			Character.GetCharactersInRange(transform.position, WalkReach, near);
			Dictionary<ZDOID, Vector3> seen = new Dictionary<ZDOID, Vector3>();
			Character walker = null;
			foreach (Character viking in near)
			{
				if (!CanRemark(viking))
				{
					continue;
				}
				ZDO zdo = viking.GetComponent<ZNetView>().GetZDO();
				if (Village.Of(zdo) != village)
				{
					continue;
				}
				ZDOID id = viking.GetZDOID();
				Vector3 at = viking.transform.position;
				seen[id] = at;
				if (walker == null && lastSeen.TryGetValue(id, out Vector3 was) && Utils.DistanceXZ(was, at) >= WalkStep)
				{
					walker = viking;
				}
			}
			lastSeen = seen;
			return(walker);
		}

		/// <summary>
		/// Finds the biome a portal leads to - where the portal it's joined to stands, asking for that portal's ZDO
		/// when this client doesn't have it, the way the game does before letting a player through
		/// </summary>
		/// <param name="zdo">The portal's ZDO</param>
		/// <param name="biome">The biome it leads to</param>
		/// <returns>False when it's joined to no portal, or this client doesn't have that one's ZDO yet</returns>
		internal static bool Destination(ZDO zdo, out Heightmap.Biome biome)
		{
			biome = Heightmap.Biome.None;
			ZDOID target = zdo.GetConnectionZDOID(ZDOExtraData.ConnectionType.Portal);
			if (target == ZDOID.None || WorldGenerator.instance == null)
			{
				return(false);
			}
			ZDO other = ZDOMan.instance.GetZDO(target);
			if (other == null)
			{
				ZDOMan.instance.RequestZDO(target);
				return(false);
			}
			biome = WorldGenerator.instance.GetBiome(other.GetPosition());
			return(true);
		}
	}
}
