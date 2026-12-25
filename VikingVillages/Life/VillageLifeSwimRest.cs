using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The part of a viking's life that gets it across water without drowning - resting on the bank until it has the
	/// stamina for the swim ahead, which running there may have used up, and knowing in the water whether what it has
	/// left gets it across
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How near a swim has to start for the viking to rest before it, how high above the water it can stand and still
		/// look for one, and how far apart its way is looked at, in meters
		/// </summary>
		private const float BankReach = 6f;
		private const float BankHeight = 5f;
		private const float SwimLookStep = 2f;

		/// <summary>
		/// How far above the water its way can go and still be a swim rather than a bridge or dock over it, in meters, and
		/// how much shallower than its swim depth the game has it swimming (see Character.InLiquidSwimDepth)
		/// </summary>
		private const float SwimSurface = 0.2f;
		private const float SwimDepthMargin = 0.4f;

		/// <summary>
		/// How many points of its road past the one it's walking to the viking looks along for the end of a swim
		/// </summary>
		private const int SwimRoadPoints = 4;

		/// <summary>
		/// Seconds between looks for a swim ahead, the longest it rests before one, and how long after it sets off again
		/// before it looks for another
		/// </summary>
		private const float BankLookInterval = 0.5f;
		private const float BankRestMost = 40f;
		private const float BankSetOffTime = 10f;

		/// <summary>
		/// When the viking next looks for a swim ahead, until when it rests on the bank at the most, or below 0 while it
		/// isn't resting, both in Time.time seconds, and the stamina the swim it rests for takes
		/// </summary>
		private float nextBankLook;
		private float bankRestUntil = -1f;
		private float bankSwimCost;

		/// <summary>
		/// Has the viking rest on the bank before a swim on its way until it has the stamina for it (see
		/// StaminaRules.RestsBeforeSwim), for BankRestMost seconds at the most - but not with danger near or on fire
		/// </summary>
		/// <param name="target">Where it's walking to</param>
		/// <returns>True while it rests</returns>
		private bool RestBeforeSwim(Vector3 target)
		{
			if (body == null || viking == null || !body.TiresSwimming() || humanoid.IsSwimming() || !viking.NoDangerNear() || humanoid.IsEncumbered() || humanoid.GetSEMan().HaveStatusEffect(SEMan.s_statusEffectBurning))
			{
				bankRestUntil = -1f;
				return(false);
			}
			if (bankRestUntil < 0f)
			{
				if (Time.time < nextBankLook)
				{
					return(false);
				}
				nextBankLook = Time.time + BankLookInterval;
				if (body.Stamina() >= body.MaxStamina() || ZoneSystem.instance == null || transform.position.y > ZoneSystem.instance.m_waterLevel + BankHeight)
				{
					return(false);
				}
				float meters = SwimAhead(target);
				bankSwimCost = StaminaRules.SwimCost(meters, body.SwimDrain(), humanoid.m_swimSpeed);
				if (meters <= 0f || !StaminaRules.RestsBeforeSwim(body.Stamina(), body.MaxStamina(), bankSwimCost))
				{
					return(false);
				}
				bankRestUntil = Time.time + BankRestMost;
				TestLog.Count("Travel", "rests on the bank before a swim");
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Swim: " + LogName() + " rests on the bank at " + Coords.Of(transform.position) + " with " + body.Stamina().ToString("F0") + " of " + body.MaxStamina().ToString("F0") + " stamina, before a swim of " + meters.ToString("F0") + "m that takes " + bankSwimCost.ToString("F0"));
				}
			}
			if (Time.time >= bankRestUntil || !StaminaRules.RestsBeforeSwim(body.Stamina(), body.MaxStamina(), bankSwimCost))
			{
				bankRestUntil = -1f;
				nextBankLook = Time.time + BankSetOffTime;
				return(false);
			}
			mover = "resting before a swim";
			ai.StopMoving();
			ResetStuck();
			return(true);
		}

		/// <summary>
		/// Checks whether the viking, swimming somewhere, has the stamina left to get across
		/// </summary>
		/// <returns>True when it does, false when it doesn't or isn't on its way anywhere</returns>
		private bool SwimsAcross()
		{
			if (humanoid.m_moveDir.magnitude < 0.1f)
			{
				return(false);
			}
			Vector3 target = ((road == Road.Travelling && roadLeg < travelRoad.Count) ? travelRoad.Points[roadLeg] : transform.position);
			float meters = SwimAhead(target);
			return(meters > 0f && body.Stamina() >= StaminaRules.SwimCost(meters, body.SwimDrain(), humanoid.m_swimSpeed));
		}

		/// <summary>
		/// Measures the swim the viking's way starts with, within BankReach of it - along the path it's walking, and on
		/// along its road when that's where the path leads, since a point of its road can lie in the middle of a lake
		/// </summary>
		/// <param name="target">Where it's walking to</param>
		/// <returns>How long the swim is, in meters, or 0 when there's none</returns>
		private float SwimAhead(Vector3 target)
		{
			if (ai.m_path == null || ai.m_path.Count == 0 || ZoneSystem.instance == null)
			{
				return(0f);
			}
			List<Vector3> way = new List<Vector3> { transform.position };
			way.AddRange(ai.m_path);
			if (road == Road.Travelling && roadLeg < travelRoad.Count && target == travelRoad.Points[roadLeg])
			{
				for (int i = roadLeg + 1; i < travelRoad.Count && i <= roadLeg + SwimRoadPoints && travelRoad.LegTo(i) == TravelLeg.Foot; i++)
				{
					Vector3 point = travelRoad.Points[i];
					point.y = ZoneSystem.instance.m_waterLevel;
					way.Add(point);
				}
			}
			return(StaminaRules.SwimAhead(way, SwimLookStep, BankReach, HasToSwim));
		}

		/// <summary>
		/// Checks whether the viking has to swim at a spot on its way - over ground too deep to wade, with the way down at
		/// the water - by the world's plan where the ground isn't loaded
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>True when it has to</returns>
		private bool HasToSwim(Vector3 spot)
		{
			float water = ZoneSystem.instance.m_waterLevel;
			if (spot.y > water + SwimSurface)
			{
				return(false);
			}
			if (!ZoneSystem.instance.GetGroundHeight(spot, out float ground))
			{
				if (WorldGenerator.instance == null)
				{
					return(false);
				}
				ground = WorldGenerator.instance.GetHeight(spot.x, spot.z);
			}
			return(water - ground > humanoid.m_swimDepth - SwimDepthMargin);
		}
	}
}
