using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Fishing from a harbor's decks - throwing a float out, waiting for a bite and reeling the fish in (see FishingLine),
	/// from one fishing spot and then another (see FishingSpots)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// What a viking fishing is doing
		/// </summary>
		private enum FishingStep
		{
			None,
			Draw,
			Throw,
			Wait,
			Reel
		}

		/// <summary>
		/// On a viking vv_tryharbor has fishing, that it does, and on any viking fishing, the spot it has
		/// </summary>
		internal static readonly int FishesKey = "kriona.VikingVillages.fishes".GetStableHashCode();
		private static readonly int FishingAtKey = "kriona.VikingVillages.fishingAt".GetStableHashCode();

		/// <summary>
		/// How long the rod's drawn back, and how far into the throw the float leaves it, in seconds, how long until the
		/// float lies on the water, and how often a hooked fish's reeling raises the skill, as the game does for a player
		/// </summary>
		private const float FishingDrawTime = 1.5f;
		private const float FishingReleaseTime = 0.6f;
		private const float FishingSettleTime = 2.5f;
		private const float FishingSkillEvery = 0.5f;

		/// <summary>
		/// How long a viking trying out fishing waits for a bite, in seconds, how far off its spots can be, how near one it
		/// has to stand and how much farther still counts, in meters, and how often it looks for one with none free, in
		/// seconds
		/// </summary>
		private const float TryFishingWait = 15f;
		private const float TryFishingReach = 100f;
		private const float FishingStandReach = 0.6f;
		private const float FishingStandSlack = 0.4f;
		private const float FishingLookEvery = 5f;

		/// <summary>
		/// What the viking does as it fishes, its float, when it goes on, whether the slack is taken up, when reeling next
		/// raises its skill, in Time.time seconds, and what's on its line
		/// </summary>
		private FishingStep fishingStep;
		private FishingFloat fishingLine;
		private float fishingNext;
		private bool fishingTight;
		private float fishingSkillAt;
		private string fishingKind;
		private int fishingStars;

		/// <summary>
		/// The spot a viking trying out fishing goes to or fishes from, whether it has one, and when it next looks for one,
		/// in Time.time seconds
		/// </summary>
		private FishingSpots.Spot fishingSpot;
		private bool hasFishingSpot;
		private float fishingLookAt;

		/// <summary>
		/// Fishes from a spot the viking stands at, a rod in its hands, throwing out again after each catch or a lost float
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="spot">The spot</param>
		/// <param name="wait">How long until a fish bites, in seconds from the throw</param>
		/// <returns>True as it lands a fish, fishingKind and fishingStars saying which</returns>
		private bool Fish(float dt, FishingSpots.Spot spot, float wait)
		{
			ai.StopMoving();
			Face(transform.position + spot.Way * FishingSpots.CastOut);
			if (fishingStep >= FishingStep.Wait && fishingLine == null)
			{
				StopFishing();
			}
			switch (fishingStep)
			{
				case FishingStep.None:
					if (FishingLine.RodTop(humanoid) == null)
					{
						return(false);
					}
					humanoid.m_zanim.SetBool(RodDrawBool, true);
					fishingNext = Time.time + FishingDrawTime;
					fishingStep = FishingStep.Draw;
					break;
				case FishingStep.Draw:
					if (Time.time >= fishingNext)
					{
						humanoid.m_zanim.SetBool(RodDrawBool, false);
						VikingPoses.Swing(humanoid, humanoid.m_rightItem);
						fishingNext = Time.time + FishingReleaseTime;
						fishingStep = FishingStep.Throw;
					}
					break;
				case FishingStep.Throw:
					if (Time.time >= fishingNext)
					{
						fishingLine = FishingLine.Cast(humanoid, spot.Landing);
						fishingTight = false;
						fishingNext = Time.time + Mathf.Max(wait, FishingSettleTime);
						fishingStep = ((fishingLine != null) ? FishingStep.Wait : FishingStep.None);
					}
					break;
				case FishingStep.Wait:
					if (!fishingTight && Time.time >= fishingNext - Mathf.Max(wait, FishingSettleTime) + FishingSettleTime)
					{
						FishingLine.Tighten(fishingLine, humanoid);
						fishingTight = true;
					}
					if (Time.time >= fishingNext)
					{
						fishingKind = HarborFishing.Kinds[Random.Range(0, HarborFishing.Kinds.Length)];
						fishingStars = HarborFishing.Stars(Random.value);
						if (!FishingLine.Hook(fishingLine, fishingKind, fishingStars))
						{
							StopFishing();
							break;
						}
						fishingSkillAt = Time.time + FishingSkillEvery;
						fishingStep = FishingStep.Reel;
					}
					break;
				case FishingStep.Reel:
					// Reeling is how a player blocks with a rod in hand
					humanoid.m_blocking = true;
					if (Time.time >= fishingSkillAt)
					{
						fishingSkillAt = Time.time + FishingSkillEvery;
						RaiseSkill(Skills.SkillType.Fishing, 1f);
					}
					if (FishingLine.Reel(fishingLine, humanoid.GetSkillFactor(Skills.SkillType.Fishing), dt))
					{
						StopFishing();
						humanoid.m_pickupEffects.Create(transform.position, Quaternion.identity);
						return(true);
					}
					break;
			}
			return(false);
		}

		/// <summary>
		/// Has the viking stop fishing, taking in its line
		/// </summary>
		private void StopFishing()
		{
			if (fishingStep == FishingStep.None)
			{
				return;
			}
			humanoid.m_zanim.SetBool(RodDrawBool, false);
			humanoid.m_blocking = false;
			FishingLine.End(fishingLine);
			fishingLine = null;
			fishingStep = FishingStep.None;
		}

		/// <summary>
		/// Checks whether another viking has a fishing spot
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>True when one does</returns>
		private bool FishingSpotTaken(FishingSpots.Spot spot)
		{
			return(Character.GetAllCharacters().Exists((Character other) => other != null && other != humanoid && !other.IsDead() && other.m_nview != null && other.m_nview.IsValid() && other.m_nview.GetZDO().GetVec3(FishingAtKey, Vector3.zero) != Vector3.zero && Vector3.Distance(other.m_nview.GetZDO().GetVec3(FishingAtKey, Vector3.zero), spot.Stand) < 1f));
		}

		/// <summary>
		/// Picks the fishing spot the viking goes to next (see HarborFishing.NextSpot), and notes on it that it has it
		/// </summary>
		/// <param name="spots">The spots there are</param>
		/// <returns>False when there's none for it</returns>
		private bool TakeFishingSpot(List<FishingSpots.Spot> spots)
		{
			int current = (hasFishingSpot ? spots.FindIndex((FishingSpots.Spot spot) => Vector3.Distance(spot.Stand, fishingSpot.Stand) < 0.1f) : -1);
			int next = HarborFishing.NextSpot(spots.Count, current, (int i) => FishingSpotTaken(spots[i]), Random.value);
			hasFishingSpot = (next >= 0);
			if (hasFishingSpot)
			{
				fishingSpot = spots[next];
			}
			nview.GetZDO().Set(FishingAtKey, (hasFishingSpot ? fishingSpot.Stand : Vector3.zero));
			return(hasFishingSpot);
		}

		/// <summary>
		/// Goes on fishing for a viking vv_tryharbor has doing it - a catch from each spot, jogging from one to the next
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		private void TryFishing(float dt)
		{
			if (!hasFishingSpot)
			{
				ai.StopMoving();
				if (Time.time >= fishingLookAt)
				{
					fishingLookAt = Time.time + FishingLookEvery;
					TakeFishingSpot(FishingSpots.Near(transform.position, TryFishingReach));
				}
				return;
			}
			if (fishingStep == FishingStep.None && Vector3.Distance(transform.position, fishingSpot.Stand) > FishingStandReach + FishingStandSlack)
			{
				Hurry();
				if (Go(dt, fishingSpot.Stand, FishingStandReach, false) && moveFailed)
				{
					moveFailed = false;
					Plugin.Log.LogInfo("Fishing: " + LogName() + " found no way to the fishing spot at " + Coords.Of(fishingSpot.Stand));
					TakeFishingSpot(FishingSpots.Near(transform.position, TryFishingReach));
				}
				return;
			}
			HoldProp(FishingRodPrefab);
			if (Fish(dt, fishingSpot, TryFishingWait))
			{
				Plugin.Log.LogInfo("Fishing: " + LogName() + " caught a " + fishingKind + " with " + fishingStars + " stars, worth " + HarborFishing.RawFrom(fishingStars) + " raw fish, at " + Coords.Of(fishingSpot.Stand));
				TestLog.Count("City", "Fish caught");
				TakeFishingSpot(FishingSpots.Near(transform.position, TryFishingReach));
			}
		}
	}
}
