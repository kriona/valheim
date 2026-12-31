using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A harbor's valkyries carrying riders (see HarborFlightRules) - each comes down to the landing spot of her roost once
	/// it's free, waits for her rider to get on (see VillageLife.UpdateHarborFlight), flies them out over the sea and home
	/// again, and lets them off. She's flown by the client that owns her, and goes back to her perch by herself after
	/// </summary>
	/// <remarks>
	/// Each valkyrie's ZDO holds what she's doing and where to, so whichever client owns her carries on
	/// </remarks>
	internal static class HarborFlights
	{
		/// <summary>
		/// On a rider, the link to their valkyrie, and on a valkyrie, the link to her rider (see ZdoLink)
		/// </summary>
		private static readonly ZdoLink MountLink = new ZdoLink("kriona.VikingVillages.harborFlightMount");
		private static readonly ZdoLink RiderLink = new ZdoLink("kriona.VikingVillages.harborFlightRider");

		/// <summary>
		/// On a valkyrie, what she's doing (see HarborFlightRules.Phase), since when, in ZNet time ticks, where she comes
		/// down for her rider, and where she flies them
		/// </summary>
		private static readonly int PhaseKey = "kriona.VikingVillages.harborFlightPhase".GetStableHashCode();
		private static readonly int SinceKey = "kriona.VikingVillages.harborFlightSince".GetStableHashCode();
		private static readonly int LandingKey = "kriona.VikingVillages.harborFlightLanding".GetStableHashCode();
		private static readonly int OutKey = "kriona.VikingVillages.harborFlightOut".GetStableHashCode();

		/// <summary>
		/// How often the loaded characters are looked through for valkyries carrying riders, in seconds
		/// </summary>
		private const float ScanInterval = 1f;

		/// <summary>
		/// How near the landing spot she waits for it to be free on her way home, how near the end of her way out counts as
		/// there, how far ahead of her the ground has to be loaded for her to fly on, and how far over or under the landing
		/// spot she can stand on it, in meters
		/// </summary>
		private const float HomeReach = 40f;
		private const float OutReach = 10f;
		private const float LookAhead = 30f;
		private const float LandedHeight = 1f;

		/// <summary>
		/// The valkyries carrying riders loaded on this client, and when they're next looked for, in Time.time seconds
		/// </summary>
		private static readonly List<Character> flyers = new List<Character>();
		private static float nextScan;

		/// <summary>
		/// Finds what a valkyrie is doing
		/// </summary>
		/// <param name="zdo">Her ZDO</param>
		/// <returns>What she's doing, None when she carries no one</returns>
		internal static HarborFlightRules.Phase PhaseOf(ZDO zdo)
		{
			return((HarborFlightRules.Phase)zdo.GetInt(PhaseKey));
		}

		/// <summary>
		/// Checks whether a viking rides one of a harbor's valkyries or is about to, by its ZDO
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True when it does</returns>
		internal static bool IsRider(ZDO zdo)
		{
			return(zdo != null && MountLink.IsSet(zdo));
		}

		/// <summary>
		/// Finds a rider's valkyrie
		/// </summary>
		/// <param name="rider">The rider's ZDO</param>
		/// <returns>The valkyrie, or null when she isn't loaded</returns>
		internal static Character MountOf(ZDO rider)
		{
			return(CharacterOf(MountLink.Find(rider, ZdoLink.LoadedCharacters())));
		}

		/// <summary>
		/// Has a rider be done with their valkyrie, on the client that owns the rider
		/// </summary>
		/// <param name="rider">The rider's ZDO</param>
		internal static void LetGo(ZDO rider)
		{
			MountLink.Clear(rider);
		}

		/// <summary>
		/// Calls a harbor's valkyrie down to carry a rider
		/// </summary>
		/// <param name="valkyrie">The valkyrie, who has a perch</param>
		/// <param name="rider">The rider's ZDO, on the client that owns it</param>
		/// <param name="landing">Where she comes down for them</param>
		/// <param name="far">How far out she flies them, in meters</param>
		internal static void Call(Character valkyrie, ZDO rider, Vector3 landing, float far)
		{
			ZNetView view = valkyrie.m_nview;
			view.ClaimOwnership();
			ZDO zdo = view.GetZDO();
			HarborPerches.PerchOf(zdo, out Vector3 perch);
			zdo.Set(LandingKey, landing);
			zdo.Set(OutKey, landing + HarborFlightRules.WayOut(landing, perch) * far);
			RiderLink.Set(zdo, rider);
			MountLink.Set(rider, zdo);
			Enter(zdo, HarborFlightRules.Phase.Called);
			if (!flyers.Contains(valkyrie))
			{
				flyers.Add(valkyrie);
			}
		}

		/// <summary>
		/// Flies the valkyries carrying riders that this client owns - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (Time.time >= nextScan)
			{
				nextScan = Time.time + ScanInterval;
				flyers.Clear();
				flyers.AddRange(Character.GetAllCharacters().FindAll((Character character) => Loaded(character) && PhaseOf(character.m_nview.GetZDO()) != HarborFlightRules.Phase.None));
			}
			foreach (Character valkyrie in flyers)
			{
				if (Loaded(valkyrie) && !valkyrie.IsDead() && valkyrie.m_nview.IsOwner())
				{
					Fly(valkyrie);
				}
			}
		}

		/// <summary>
		/// Works out what a valkyrie does next and flies her there
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		private static void Fly(Character valkyrie)
		{
			ZDO zdo = valkyrie.m_nview.GetZDO();
			HarborFlightRules.Phase phase = PhaseOf(zdo);
			if (phase == HarborFlightRules.Phase.None)
			{
				return;
			}
			Vector3 position = valkyrie.transform.position;
			Vector3 landing = zdo.GetVec3(LandingKey, position);
			Vector3 far = zdo.GetVec3(OutKey, position);
			Character rider = CharacterOf(RiderLink.Find(zdo, ZdoLink.LoadedCharacters()));
			HarborFlightRules.Phase next = HarborFlightRules.Next(phase, new HarborFlightRules.State
			{
				RiderGone = rider == null || rider.IsDead(),
				Aboard = rider != null && rider.m_nview.GetZDO().GetBool(TravelerPets.RidingKey),
				LandingFree = LandingFree(valkyrie, landing),
				Landed = !ValkyrieLink.IsFlying(valkyrie) && Utils.DistanceXZ(position, landing) <= ValkyrieLink.ArriveRadius() && Mathf.Abs(position.y - landing.y) <= LandedHeight,
				FarOut = Utils.DistanceXZ(position, far) <= OutReach || !ValkyrieFlyover.InReach(position + HarborFlightRules.WayOut(position, far) * LookAhead),
				NearHome = Utils.DistanceXZ(position, landing) <= HomeReach,
				Seconds = (float)((NetTime.Now() - zdo.GetLong(SinceKey, NetTime.Now())) / (double)System.TimeSpan.TicksPerSecond)
			});
			if (next != phase)
			{
				Plugin.Log.LogInfo("Harbor flight: " + ValkyrieLink.Name(valkyrie) + " at " + Coords.Of(position) + " goes from " + phase + " to " + next + ((rider == null) ? ", her rider gone" : ""));
				Enter(zdo, next);
				phase = next;
			}
			switch (phase)
			{
				case HarborFlightRules.Phase.None:
					RiderLink.Clear(zdo);
					break;
				case HarborFlightRules.Phase.Fetching:
				case HarborFlightRules.Phase.Boarding:
				case HarborFlightRules.Phase.Alighting:
					ValkyrieLink.Pilot(valkyrie, landing, true);
					break;
				case HarborFlightRules.Phase.Leaving:
					ValkyrieLink.Pilot(valkyrie, far, false);
					break;
				case HarborFlightRules.Phase.Returning:
					// Over her own perch, clear of the others waiting to come down
					ValkyrieLink.Pilot(valkyrie, (HarborPerches.PerchOf(zdo, out Vector3 perch) ? perch : landing), false);
					break;
			}
		}

		/// <summary>
		/// Notes what a valkyrie does from now on
		/// </summary>
		/// <param name="zdo">Her ZDO, on the client that owns it</param>
		/// <param name="phase">What she does</param>
		private static void Enter(ZDO zdo, HarborFlightRules.Phase phase)
		{
			zdo.Set(PhaseKey, (int)phase);
			zdo.Set(SinceKey, NetTime.Now());
		}

		/// <summary>
		/// Checks whether no other valkyrie has a landing spot
		/// </summary>
		/// <param name="valkyrie">The valkyrie asking</param>
		/// <param name="landing">The landing spot</param>
		/// <returns>True when it's free for her</returns>
		private static bool LandingFree(Character valkyrie, Vector3 landing)
		{
			return(!flyers.Exists((Character other) => other != valkyrie && Loaded(other) && !other.IsDead() && HarborFlightRules.TakesLanding(PhaseOf(other.m_nview.GetZDO())) && Utils.DistanceXZ(other.m_nview.GetZDO().GetVec3(LandingKey, Vector3.zero), landing) < 1f));
		}

		/// <summary>
		/// Checks whether a character is still in the world here
		/// </summary>
		/// <param name="character">The character, or null</param>
		/// <returns>True when it is</returns>
		private static bool Loaded(Character character)
		{
			return(character != null && character.m_nview != null && character.m_nview.IsValid());
		}

		/// <summary>
		/// Finds the character a ZDO is of
		/// </summary>
		/// <param name="zdo">The ZDO, or null</param>
		/// <returns>The character, or null when it isn't loaded</returns>
		private static Character CharacterOf(ZDO zdo)
		{
			GameObject instance = ((zdo != null && ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(zdo.m_uid) : null);
			return((instance != null) ? instance.GetComponent<Character>() : null);
		}

		/// <summary>
		/// Forgets the valkyries, as the mod is turned off
		/// </summary>
		public static void Forget()
		{
			flyers.Clear();
			nextScan = 0f;
		}
	}
}
