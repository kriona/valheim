using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The valkyries of the Valkyries Drake Raid Assist in the air (see ValkyrieRaidLaunch) - flown on the client that owns
	/// each to the raid, hovering over its middle with nothing to shoot at and across from the nearest of the raid's
	/// creatures while there's one, always HoverHeight over the ground and never landing, while their riders shoot (see
	/// VillageLife.UpdateRaidRider). Once the raid is over they fly off, out from its middle, and are taken away with their
	/// riders as they're about to leave the ground loaded around every player
	/// </summary>
	/// <remarks>
	/// Each valkyrie's ZDO holds the raid she came to - its name, middle and reach - the way she came in, her place and
	/// what she's doing, so whichever client owns her carries on. ValkyrieFlyover finds them among the loaded characters
	/// (see Note), so they share its links, riders and patches
	/// </remarks>
	internal static class ValkyrieRaidWing
	{
		/// <summary>
		/// What the valkyries are doing - flying in to the raid, fighting over it, or leaving once it's over
		/// </summary>
		internal enum Phase
		{
			Coming = 0,
			Fighting = 1,
			Leaving = 2
		}

		/// <summary>
		/// On a valkyrie and her rider, their place with 1 added, so 0 is none
		/// </summary>
		private static readonly int HelperKey = "kriona.VikingVillages.valkyrieRaidHelper".GetStableHashCode();

		/// <summary>
		/// On a valkyrie, the raid she came to - its name, middle and reach - the way she came in, what she's doing (see
		/// Phase), a number she shares with the other for her rider's lines (see ValkyrieRaidRules.PickLine), and once she
		/// leaves, her way out and when she set off on it, in ZNet time ticks
		/// </summary>
		private static readonly int RaidKey = "kriona.VikingVillages.valkyrieRaidName".GetStableHashCode();
		private static readonly int MiddleKey = "kriona.VikingVillages.valkyrieRaidMiddle".GetStableHashCode();
		private static readonly int ReachKey = "kriona.VikingVillages.valkyrieRaidReach".GetStableHashCode();
		private static readonly int CameInKey = "kriona.VikingVillages.valkyrieRaidCameIn".GetStableHashCode();
		private static readonly int PhaseKey = "kriona.VikingVillages.valkyrieRaidPhase".GetStableHashCode();
		private static readonly int SeedKey = "kriona.VikingVillages.valkyrieRaidSeed".GetStableHashCode();
		private static readonly int LeaveWayKey = "kriona.VikingVillages.valkyrieRaidLeaveWay".GetStableHashCode();
		private static readonly int LeftAtKey = "kriona.VikingVillages.valkyrieRaidLeftAt".GetStableHashCode();

		/// <summary>
		/// On a rider, the last of their lines they've shouted - 0 for none, 1 as they reached the raid and 2 as they left
		/// </summary>
		internal static readonly int SaidKey = "kriona.VikingVillages.valkyrieRaidSaid".GetStableHashCode();

		/// <summary>
		/// How often a valkyrie looks for the nearest of the raid's creatures, in seconds
		/// </summary>
		private const float LookInterval = 1f;

		/// <summary>
		/// The Fallen Valkyrie's fast flying speed, for when the valkyrie doesn't say, in meters a second
		/// </summary>
		private const float FallbackSpeed = 10f;

		/// <summary>
		/// One of the valkyries loaded on this client - her, the raid she came to, the way she came in, her place, the
		/// creature she hovers across from, when she next looks for one, and since when her raid hasn't been seen, or
		/// below 0 while it has
		/// </summary>
		private class Helper
		{
			public Character Valkyrie;
			public string Raid;
			public Vector3 Middle;
			public float Reach;
			public Vector3 CameIn;
			public int Index;
			public Character Target;
			public float NextLook;
			public float GoneSince = -1f;
		}

		/// <summary>
		/// The valkyries loaded on this client, by their character
		/// </summary>
		private static readonly Dictionary<Character, Helper> helpers = new Dictionary<Character, Helper>();

		/// <summary>
		/// Checks whether a valkyrie or rider is one of the Valkyries Drake Raid Assist's, by their ZDO
		/// </summary>
		/// <param name="zdo">Their ZDO</param>
		/// <returns>True when they are</returns>
		public static bool IsHelper(ZDO zdo)
		{
			return(zdo != null && zdo.GetInt(HelperKey) > 0);
		}

		/// <summary>
		/// Finds a valkyrie's or rider's place, by their ZDO
		/// </summary>
		/// <param name="zdo">Their ZDO</param>
		/// <returns>Their place, the first being 0</returns>
		public static int PlaceOf(ZDO zdo)
		{
			return(Mathf.Max(0, zdo.GetInt(HelperKey) - 1));
		}

		/// <summary>
		/// Finds what a valkyrie is doing
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <returns>What she's doing</returns>
		public static Phase PhaseOf(Character valkyrie)
		{
			ZDO zdo = ((valkyrie != null && valkyrie.m_nview != null) ? valkyrie.m_nview.GetZDO() : null);
			return((zdo != null) ? (Phase)zdo.GetInt(PhaseKey) : Phase.Coming);
		}

		/// <summary>
		/// Finds the number a valkyrie shares with the other, which her rider picks their lines by
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <returns>The number</returns>
		public static int SeedOf(Character valkyrie)
		{
			ZDO zdo = ((valkyrie != null && valkyrie.m_nview != null) ? valkyrie.m_nview.GetZDO() : null);
			return((zdo != null) ? zdo.GetInt(SeedKey) : 0);
		}

		/// <summary>
		/// Writes what a valkyrie and her rider came to do to their ZDOs, as they're put in the air
		/// </summary>
		/// <param name="mount">Her ZDO</param>
		/// <param name="rider">Her rider's ZDO, or null</param>
		/// <param name="index">Her place, the first being 0</param>
		/// <param name="raid">The raid's name</param>
		/// <param name="middle">Its middle</param>
		/// <param name="reach">How far it reaches from its middle, in meters</param>
		/// <param name="cameIn">The way she comes in, flat and of length 1</param>
		/// <param name="seed">A number the valkyries share, for their riders' lines</param>
		public static void Write(ZDO mount, ZDO rider, int index, string raid, Vector3 middle, float reach, Vector3 cameIn, int seed)
		{
			mount.Set(HelperKey, index + 1);
			mount.Set(RaidKey, raid);
			mount.Set(MiddleKey, middle);
			mount.Set(ReachKey, reach);
			mount.Set(CameInKey, cameIn);
			mount.Set(PhaseKey, (int)Phase.Coming);
			mount.Set(SeedKey, seed);
			if (rider != null)
			{
				rider.Set(HelperKey, index + 1);
			}
		}

		/// <summary>
		/// Notes a valkyrie loaded on this client, as ValkyrieFlyover finds her
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		public static void Note(Character valkyrie)
		{
			if (helpers.ContainsKey(valkyrie))
			{
				return;
			}
			ZDO zdo = valkyrie.m_nview.GetZDO();
			helpers[valkyrie] = new Helper
			{
				Valkyrie = valkyrie,
				Raid = zdo.GetString(RaidKey, ""),
				Middle = zdo.GetVec3(MiddleKey, valkyrie.transform.position),
				Reach = zdo.GetFloat(ReachKey, 0f),
				CameIn = zdo.GetVec3(CameInKey, Vector3.forward),
				Index = PlaceOf(zdo)
			};
		}

		/// <summary>
		/// Flies each valkyrie this client owns - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (helpers.Count == 0)
			{
				return;
			}
			foreach (Helper helper in new List<Helper>(helpers.Values))
			{
				Character valkyrie = helper.Valkyrie;
				if (valkyrie == null || valkyrie.m_nview == null || !valkyrie.m_nview.IsValid() || valkyrie.IsDead())
				{
					helpers.Remove(valkyrie);
					continue;
				}
				if (valkyrie.m_nview.IsOwner())
				{
					Fly(helper);
				}
			}
		}

		/// <summary>
		/// Flies a valkyrie this client owns - in to the raid, then over it, and off once it's been gone RaidGoneWait, or
		/// takes her away with her rider at once when she finds it over with no player within GoneReach, as when she's
		/// loaded again long after
		/// </summary>
		/// <param name="helper">The valkyrie</param>
		private static void Fly(Helper helper)
		{
			Character valkyrie = helper.Valkyrie;
			ZDO zdo = valkyrie.m_nview.GetZDO();
			Vector3 position = valkyrie.transform.position;
			Phase phase = (Phase)zdo.GetInt(PhaseKey);
			if (RaidOn(helper))
			{
				helper.GoneSince = -1f;
			}
			else if (helper.GoneSince < 0f)
			{
				helper.GoneSince = Time.time;
			}
			if (phase != Phase.Leaving && helper.GoneSince >= 0f && Time.time - helper.GoneSince >= ValkyrieRaidRules.RaidGoneWait)
			{
				if (Player.GetClosestPlayer(position, ValkyrieFlyover.GoneReach) == null)
				{
					TakeAway(helper, "found the raid over with no player near");
					return;
				}
				phase = Phase.Leaving;
				zdo.Set(PhaseKey, (int)phase);
				zdo.Set(LeaveWayKey, ValkyrieRaidRules.LeaveWay(helper.Middle, position, helper.CameIn));
				zdo.Set(LeftAtKey, NetTime.Now());
				Plugin.Log.LogInfo(ValkyrieRaidEvent.Name + ": the raid at " + Coords.Of(helper.Middle) + " is over, and a valkyrie leaves from " + Coords.Of(position));
			}
			float fastest = ((valkyrie.m_flyFastSpeed > 0f) ? valkyrie.m_flyFastSpeed : FallbackSpeed) * ValkyrieRaidRules.SpeedShare;
			Vector3 spot;
			if (phase == Phase.Leaving)
			{
				Vector3 way = zdo.GetVec3(LeaveWayKey, helper.CameIn);
				float seconds = (float)((NetTime.Now() - zdo.GetLong(LeftAtKey, NetTime.Now())) / (double)System.TimeSpan.TicksPerSecond);
				if (!ValkyrieFlyover.InReach(position + way * ValkyrieFlyover.LeaveAhead))
				{
					TakeAway(helper, "flew out of every player's reach");
					return;
				}
				if (seconds > ValkyrieRaidRules.LeaveLongest && Player.GetClosestPlayer(position, ValkyrieFlyover.GoneReach) == null)
				{
					TakeAway(helper, "flew off with no player near");
					return;
				}
				spot = ValkyrieRaidRules.LeaveSpot(position, way, GroundUnder(position + way * ValkyrieRaidRules.LeaveAhead));
			}
			else
			{
				Vector3 side = ValkyrieRaidRules.Side(helper.CameIn, helper.Index);
				Character target = ((phase == Phase.Fighting) ? Target(helper) : null);
				if (target != null)
				{
					Vector3 at = target.transform.position;
					spot = ValkyrieRaidRules.FightSpot(helper.Middle, helper.Reach, at, position, side, GroundUnder(at));
					spot.y = Mathf.Max(spot.y, GroundUnder(spot) + ValkyrieRaidRules.HoverHeight);
				}
				else
				{
					spot = ValkyrieRaidRules.HoverSpot(helper.Middle, side, GroundUnder(helper.Middle + side * ValkyrieRaidRules.SideGap));
				}
				if (phase == Phase.Coming && Utils.DistanceXZ(position, spot) <= ValkyrieRaidRules.ArriveReach)
				{
					zdo.Set(PhaseKey, (int)Phase.Fighting);
					Plugin.Log.LogInfo(ValkyrieRaidEvent.Name + ": a valkyrie reached the raid at " + Coords.Of(helper.Middle));
					TestLog.Count("Events", "Valkyries reaching drake raids");
					if (helper.Index == 0)
					{
						ValkyrieFlyover.Cry(valkyrie);
					}
				}
			}
			ValkyrieLink.FlyAt(valkyrie, ValkyrieRaidRules.Steer(position, spot, fastest));
		}

		/// <summary>
		/// Checks whether the raid a valkyrie came to is still on - the server sends each game the raid it runs every 2
		/// seconds
		/// </summary>
		/// <param name="helper">The valkyrie</param>
		/// <returns>True while it is</returns>
		private static bool RaidOn(Helper helper)
		{
			RandomEvent raid = ((RandEventSystem.instance != null) ? RandEventSystem.instance.GetCurrentRandomEvent() : null);
			return(raid != null && ValkyrieRaidRules.SameRaid(raid.m_name, raid.m_pos, helper.Raid, helper.Middle));
		}

		/// <summary>
		/// Finds the creature a valkyrie hovers across from, every LookInterval seconds - the nearest to her, no farther
		/// than ChaseBeyond past the raid's reach from its middle, that she takes for an enemy
		/// </summary>
		/// <param name="helper">The valkyrie</param>
		/// <returns>The creature, or null for none</returns>
		private static Character Target(Helper helper)
		{
			Character target = helper.Target;
			if (Time.time < helper.NextLook && target != null && target.m_nview != null && target.m_nview.IsValid() && !target.IsDead())
			{
				return(target);
			}
			helper.NextLook = Time.time + LookInterval;
			Character valkyrie = helper.Valkyrie;
			float farthest = helper.Reach + ValkyrieRaidRules.ChaseBeyond;
			float best = float.MaxValue;
			target = null;
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character.IsDead() || ValkyrieFlyover.IsMember(character) || Utils.DistanceXZ(character.transform.position, helper.Middle) > farthest)
				{
					continue;
				}
				float distance = Vector3.Distance(character.transform.position, valkyrie.transform.position);
				if (distance < best && BaseAI.IsEnemy(valkyrie, character))
				{
					best = distance;
					target = character;
				}
			}
			helper.Target = target;
			return(target);
		}

		/// <summary>
		/// Finds the height under a point of what the valkyries keep over - the ground, anything built on it, or the
		/// water
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The height</returns>
		internal static float GroundUnder(Vector3 point)
		{
			float ground = ValkyrieFlightLaunch.Ground(point.x, point.z);
			Vector3 flat = new Vector3(point.x, 0f, point.z);
			if (ZoneSystem.instance.IsZoneLoaded(flat) && ZoneSystem.instance.GetSolidHeight(flat, out float solid))
			{
				ground = Mathf.Max(ground, solid);
			}
			return(Mathf.Max(ground, ZoneSystem.instance.m_waterLevel));
		}

		/// <summary>
		/// Takes a valkyrie away with her rider, on the client that owns her
		/// </summary>
		/// <param name="helper">The valkyrie</param>
		/// <param name="why">Why, for the log</param>
		private static void TakeAway(Helper helper, string why)
		{
			helpers.Remove(helper.Valkyrie);
			ValkyrieFlyover.TakeAway(helper.Valkyrie, ValkyrieRaidEvent.Name, why);
		}

		/// <summary>
		/// Forgets the valkyries, as a world is left or the mod is turned off
		/// </summary>
		public static void Forget()
		{
			helpers.Clear();
		}
	}
}
