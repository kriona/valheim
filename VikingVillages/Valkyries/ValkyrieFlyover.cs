using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The valkyries of a Flight of the Valkyries in the air (see ValkyrieFlightLaunch) - flown in their V along the
	/// flight's straight line on the client that owns each, the lead crying out now and then while the rest keep silent,
	/// and taken away with their riders once they're about to fly out of the ground loaded around every player. They pay
	/// no mind to anything below, nothing takes them for an enemy, and nothing can hurt them or their riders (see
	/// ValkyrieFlyoverPatches)
	/// </summary>
	/// <remarks>
	/// Each valkyrie's ZDO holds the whole flight - its line, the heights it keeps along it, its speed and when it set out
	/// - with her place in the V, so whichever client owns her works out where she should be from the time alone. It also
	/// finds the Valkyries Drake Raid Assist's valkyries and riders, which ValkyrieRaidWing flies, so the same links,
	/// riders and patches serve both - except that those come to fight, so they take the raid's creatures for enemies
	/// </remarks>
	internal static class ValkyrieFlyover
	{
		/// <summary>
		/// On a rider, the link to the valkyrie they ride, and on a valkyrie, the link to her rider (see ZdoLink)
		/// </summary>
		public static readonly ZdoLink MountLink = new ZdoLink("kriona.VikingVillages.valkyrieFlightMount");
		public static readonly ZdoLink RiderLink = new ZdoLink("kriona.VikingVillages.valkyrieFlightRider");

		/// <summary>
		/// On a valkyrie, her place in the V with 1 added, so 0 is none, and the flight's line - where it starts, which
		/// way it goes and how long it is - the heights it keeps along it, how far along it the lead starts, how fast it
		/// flies and when it set out, in ZNet time ticks
		/// </summary>
		private static readonly int SlotKey = "kriona.VikingVillages.valkyrieFlightSlot".GetStableHashCode();
		private static readonly int StartKey = "kriona.VikingVillages.valkyrieFlightStart".GetStableHashCode();
		private static readonly int DirectionKey = "kriona.VikingVillages.valkyrieFlightDirection".GetStableHashCode();
		private static readonly int LengthKey = "kriona.VikingVillages.valkyrieFlightLength".GetStableHashCode();
		private static readonly int HeightsKey = "kriona.VikingVillages.valkyrieFlightHeights".GetStableHashCode();
		private static readonly int LeadStartKey = "kriona.VikingVillages.valkyrieFlightLeadStart".GetStableHashCode();
		private static readonly int SpeedKey = "kriona.VikingVillages.valkyrieFlightSpeed".GetStableHashCode();
		private static readonly int SetOutKey = "kriona.VikingVillages.valkyrieFlightSetOut".GetStableHashCode();

		/// <summary>
		/// How often the loaded characters are looked through for the flight's valkyries and riders, in seconds
		/// </summary>
		private const float ScanInterval = 1f;

		/// <summary>
		/// How far ahead of a valkyrie the ground loaded around a player has to reach for her to fly on, and how far a
		/// valkyrie past the end of her line is from every player once she's taken away, in meters
		/// </summary>
		internal const float LeaveAhead = 10f;
		internal const float GoneReach = 80f;

		/// <summary>
		/// The creature whose cry the lead valkyrie cries, at its full loudness - a valkyrie's own idle calls are quieter
		/// </summary>
		private const string CryPrefab = "FallenValkyrie";

		/// <summary>
		/// A flight, as each of its valkyries' ZDOs holds it
		/// </summary>
		internal class Flight
		{
			public Vector3 Start;
			public Vector3 Direction;
			public float Length;
			public float[] Heights;
			public float LeadStart;
			public float Speed;
			public long SetOut;

			/// <summary>
			/// Writes the flight to one of its valkyries' ZDOs, with her place in the V
			/// </summary>
			/// <param name="zdo">Her ZDO</param>
			/// <param name="index">Her place, the lead being 0</param>
			public void Write(ZDO zdo, int index)
			{
				zdo.Set(SlotKey, index + 1);
				zdo.Set(StartKey, Start);
				zdo.Set(DirectionKey, Direction);
				zdo.Set(LengthKey, Length);
				zdo.Set(LeadStartKey, LeadStart);
				zdo.Set(SpeedKey, Speed);
				zdo.Set(SetOutKey, SetOut);
				ZPackage package = new ZPackage();
				package.Write(Heights.Length);
				foreach (float height in Heights)
				{
					package.Write(height);
				}
				zdo.Set(HeightsKey, package.GetArray());
			}

			/// <summary>
			/// Reads the flight from one of its valkyries' ZDOs
			/// </summary>
			/// <param name="zdo">Her ZDO</param>
			/// <returns>The flight, or null when she isn't one of a flight's</returns>
			public static Flight Read(ZDO zdo)
			{
				byte[] bytes = zdo.GetByteArray(HeightsKey);
				if (zdo.GetInt(SlotKey) <= 0 || bytes == null)
				{
					return(null);
				}
				ZPackage package = new ZPackage(bytes);
				float[] heights = new float[Mathf.Max(0, package.ReadInt())];
				for (int i = 0; i < heights.Length; i++)
				{
					heights[i] = package.ReadSingle();
				}
				return(new Flight
				{
					Start = zdo.GetVec3(StartKey, Vector3.zero),
					Direction = zdo.GetVec3(DirectionKey, Vector3.forward),
					Length = zdo.GetFloat(LengthKey, 0f),
					Heights = heights,
					LeadStart = zdo.GetFloat(LeadStartKey, 0f),
					Speed = zdo.GetFloat(SpeedKey, 1f),
					SetOut = zdo.GetLong(SetOutKey, 0L)
				});
			}
		}

		/// <summary>
		/// One of a flight's valkyries loaded on this client - her, the flight, her place in the V, when she next cries out
		/// when she leads it, and whether she's been checked for a flight that had its time while it wasn't loaded
		/// </summary>
		private class Flyer
		{
			public Character Valkyrie;
			public Flight Flight;
			public int Index;
			public float NextCry;
			public bool Checked;
		}

		/// <summary>
		/// The flights' valkyries loaded on this client, by their character, every valkyrie and rider loaded of a flight
		/// or of the Valkyries Drake Raid Assist (see ValkyrieRaidWing), those of them that come to fight, and when the
		/// loaded characters are next looked through
		/// </summary>
		private static readonly Dictionary<Character, Flyer> flyers = new Dictionary<Character, Flyer>();
		private static readonly HashSet<Character> members = new HashSet<Character>();
		private static readonly HashSet<Character> fighters = new HashSet<Character>();
		private static float nextScan;

		/// <summary>
		/// How long a Dvergr rider whose valkyrie isn't loaded waits for her before it's taken away, in seconds, and since
		/// when each one's valkyrie hasn't been found, in Time.time seconds
		/// </summary>
		private const float DvergrMountWait = 5f;
		private static readonly Dictionary<Character, float> dvergrLostSince = new Dictionary<Character, float>();

		/// <summary>
		/// The lead's cry, once found
		/// </summary>
		private static EffectList cry;

		/// <summary>
		/// Checks whether a creature is one of the valkyries or riders loaded on this client of a flight or of the Valkyries
		/// Drake Raid Assist
		/// </summary>
		/// <param name="character">The creature, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsMember(Character character)
		{
			return(character != null && members.Contains(character));
		}

		/// <summary>
		/// Checks whether a creature is one of the Valkyries Drake Raid Assist's valkyries or riders loaded on this client,
		/// who take the raid's creatures for enemies
		/// </summary>
		/// <param name="character">The creature, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsFighter(Character character)
		{
			return(character != null && fighters.Contains(character));
		}

		/// <summary>
		/// Checks whether a viking is one of a flight's riders, by its ZDO
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True when it is</returns>
		public static bool IsRider(ZDO zdo)
		{
			return(zdo != null && MountLink.IsSet(zdo));
		}

		/// <summary>
		/// Finds the valkyrie a rider rides, when she's loaded
		/// </summary>
		/// <param name="rider">The rider's ZDO</param>
		/// <returns>The valkyrie, or null</returns>
		public static Character MountOf(ZDO rider)
		{
			List<ZDO> loaded = new List<ZDO>();
			foreach (Character member in members)
			{
				if (member != null && member.m_nview != null && member.m_nview.IsValid())
				{
					loaded.Add(member.m_nview.GetZDO());
				}
			}
			ZDO found = MountLink.Find(rider, loaded);
			GameObject instance = ((found != null && ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(found.m_uid) : null);
			return((instance != null) ? instance.GetComponent<Character>() : null);
		}

		/// <summary>
		/// Looks through the loaded characters every ScanInterval seconds for the flights' valkyries and riders, and flies
		/// each valkyrie this client owns in her place - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (Time.time >= nextScan)
			{
				nextScan = Time.time + ScanInterval;
				Scan();
			}
			if (flyers.Count == 0)
			{
				return;
			}
			foreach (Flyer flyer in new List<Flyer>(flyers.Values))
			{
				Character valkyrie = flyer.Valkyrie;
				if (valkyrie == null || valkyrie.m_nview == null || !valkyrie.m_nview.IsValid() || valkyrie.IsDead())
				{
					flyers.Remove(valkyrie);
					continue;
				}
				if (valkyrie.m_nview.IsOwner())
				{
					Fly(flyer);
				}
			}
		}

		/// <summary>
		/// Notes the valkyries and riders of the flights and of the Valkyries Drake Raid Assist among the loaded
		/// characters, forgetting those gone
		/// </summary>
		private static void Scan()
		{
			members.Clear();
			fighters.Clear();
			List<Character> gone = new List<Character>();
			foreach (Character valkyrie in flyers.Keys)
			{
				if (valkyrie == null || valkyrie.m_nview == null || !valkyrie.m_nview.IsValid())
				{
					gone.Add(valkyrie);
				}
			}
			foreach (Character valkyrie in gone)
			{
				flyers.Remove(valkyrie);
			}
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character.m_nview == null || !character.m_nview.IsValid())
				{
					continue;
				}
				ZDO zdo = character.m_nview.GetZDO();
				bool helps = ValkyrieRaidWing.IsHelper(zdo);
				if (helps)
				{
					fighters.Add(character);
				}
				if (IsRider(zdo))
				{
					members.Add(character);
					continue;
				}
				if (helps)
				{
					members.Add(character);
					ValkyrieRaidWing.Note(character);
					continue;
				}
				int slot = zdo.GetInt(SlotKey);
				if (slot <= 0)
				{
					continue;
				}
				members.Add(character);
				if (!flyers.ContainsKey(character))
				{
					Flight flight = Flight.Read(zdo);
					if (flight != null)
					{
						// Her fast flying is the flight's own speed, so she's given more to catch up to her place with
						character.m_flyFastSpeed = Mathf.Max(character.m_flyFastSpeed, flight.Speed * ValkyrieFlightRules.CatchUpShare);
						flyers[character] = new Flyer { Valkyrie = character, Flight = flight, Index = slot - 1, NextCry = Time.time + Random.Range(1f, ValkyrieFlightRules.CryGapMin) };
					}
				}
			}
			KeepDvergrRiders();
		}

		/// <summary>
		/// Takes away each of the flights' Dvergr riders this client owns whose valkyrie hasn't been loaded for
		/// DvergrMountWait, as when she's gone - a Viking rider's life does the same for it (see
		/// VillageLife.UpdateValkyrieRider)
		/// </summary>
		private static void KeepDvergrRiders()
		{
			HashSet<Character> seen = new HashSet<Character>();
			foreach (Character member in new List<Character>(members))
			{
				if (member == null || member.GetComponent<VikingCore>() != null || !member.m_nview.IsOwner() || !IsRider(member.m_nview.GetZDO()))
				{
					continue;
				}
				seen.Add(member);
				Character mount = MountOf(member.m_nview.GetZDO());
				if (mount != null && !mount.IsDead())
				{
					dvergrLostSince.Remove(member);
					continue;
				}
				if (!dvergrLostSince.TryGetValue(member, out float since))
				{
					dvergrLostSince[member] = Time.time;
				}
				else if (Time.time - since > DvergrMountWait)
				{
					Plugin.Log.LogInfo(ValkyrieFlightEvent.Name + ": a Dvergr rider lost their valkyrie at " + Coords.Of(member.transform.position) + ", and was taken away");
					dvergrLostSince.Remove(member);
					members.Remove(member);
					seen.Remove(member);
					member.m_nview.Destroy();
				}
			}
			foreach (Character rider in new List<Character>(dvergrLostSince.Keys))
			{
				if (!seen.Contains(rider))
				{
					dvergrLostSince.Remove(rider);
				}
			}
		}

		/// <summary>
		/// Flies a valkyrie this client owns in her place in the V at the flight's speed, the lead crying out now and then,
		/// and takes her away with her rider once she's about to fly out of the ground loaded around every player - or at
		/// once, when her flight had its time while it wasn't loaded
		/// </summary>
		/// <param name="flyer">The valkyrie</param>
		private static void Fly(Flyer flyer)
		{
			Character valkyrie = flyer.Valkyrie;
			Flight flight = flyer.Flight;
			float seconds = (float)((NetTime.Now() - flight.SetOut) / (double)System.TimeSpan.TicksPerSecond);
			if (!flyer.Checked)
			{
				flyer.Checked = true;
				if (ValkyrieFlightRules.Expired(seconds, flight.Length, flight.Speed))
				{
					flyers.Remove(valkyrie);
					TakeAway(valkyrie, ValkyrieFlightEvent.Name, "of the flight had its time while it wasn't loaded");
					return;
				}
			}
			Vector3 position = valkyrie.transform.position;
			if (Leaving(position, flight))
			{
				flyers.Remove(valkyrie);
				TakeAway(valkyrie, ValkyrieFlightEvent.Name, "of the flight flew out of every player's reach");
				return;
			}
			float leadAlong = ValkyrieFlightRules.LeadAlong(flight.LeadStart, flight.Speed, seconds);
			Vector3 place = ValkyrieFlightRules.Place(flight.Start, flight.Direction, flight.Heights, leadAlong, flyer.Index);
			Vector3 ahead = ValkyrieFlightRules.Place(flight.Start, flight.Direction, flight.Heights, leadAlong + flight.Speed, flyer.Index);
			float fastest = Mathf.Max(valkyrie.m_flyFastSpeed, flight.Speed);
			ValkyrieLink.FlyAt(valkyrie, ValkyrieFlightRules.Velocity(position, place, ahead, fastest));
			if (flyer.Index == 0 && Time.time >= flyer.NextCry && valkyrie.IsFlying())
			{
				flyer.NextCry = Time.time + Random.Range(ValkyrieFlightRules.CryGapMin, ValkyrieFlightRules.CryGapMax);
				Cry(valkyrie);
			}
		}

		/// <summary>
		/// Checks whether a valkyrie of a flight is about to leave the ground loaded around every player here - LeaveAhead
		/// in front of her is out of it - or is past the end of her line with no player within GoneReach
		/// </summary>
		/// <param name="position">Where she is</param>
		/// <param name="flight">Her flight</param>
		/// <returns>True when she is</returns>
		private static bool Leaving(Vector3 position, Flight flight)
		{
			if (!InReach(position + flight.Direction * LeaveAhead))
			{
				return(true);
			}
			return(Vector3.Dot(position - flight.Start, flight.Direction) > flight.Length && Player.GetClosestPlayer(position, GoneReach) == null);
		}

		/// <summary>
		/// Checks whether a point is in the ground loaded around any player here
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		internal static bool InReach(Vector3 point)
		{
			foreach (Player player in Player.GetAllPlayers())
			{
				if (player != null && ZNetScene.InActiveArea(point, player.transform.position))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Has a valkyrie cry out, the Fallen Valkyrie's call at its full loudness, for every client nearby to hear
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		internal static void Cry(Character valkyrie)
		{
			if (cry == null && ZNetScene.instance != null)
			{
				GameObject prefab = ZNetScene.instance.GetPrefab(CryPrefab);
				MonsterAI ai = ((prefab != null) ? prefab.GetComponent<MonsterAI>() : null);
				cry = ((ai != null) ? ai.m_idleSound : new EffectList());
			}
			if (cry != null)
			{
				// Its sounds are networked objects of their own, so they're left unparented, out of the way of her being
				// taken away while one still plays
				cry.Create(valkyrie.transform.position, Quaternion.identity);
			}
		}

		/// <summary>
		/// Takes a valkyrie of a flight or of the Valkyries Drake Raid Assist away with her rider, on the client that owns
		/// her
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <param name="eventName">Her event's name, for the log</param>
		/// <param name="why">Why, for the log</param>
		internal static void TakeAway(Character valkyrie, string eventName, string why)
		{
			ZDO zdo = valkyrie.m_nview.GetZDO();
			ZDO rider = RiderLink.Find(zdo, ZdoLink.LoadedCharacters());
			if (rider != null)
			{
				GameObject instance = ZNetScene.instance.FindInstance(rider.m_uid);
				ZNetView view = ((instance != null) ? instance.GetComponent<ZNetView>() : null);
				if (view != null && view.IsValid())
				{
					view.ClaimOwnership();
					view.Destroy();
				}
			}
			Plugin.Log.LogInfo(eventName + ": a valkyrie " + why + " at " + Coords.Of(valkyrie.transform.position) + ", and was taken away" + ((rider != null) ? " with her rider" : ""));
			members.Remove(valkyrie);
			fighters.Remove(valkyrie);
			valkyrie.m_nview.Destroy();
		}

		/// <summary>
		/// Forgets the valkyries and riders of the flights and of the Valkyries Drake Raid Assist, as a world is left or
		/// the mod is turned off
		/// </summary>
		public static void Forget()
		{
			flyers.Clear();
			members.Clear();
			fighters.Clear();
			dvergrLostSince.Clear();
			ValkyrieRaidWing.Forget();
		}
	}
}
