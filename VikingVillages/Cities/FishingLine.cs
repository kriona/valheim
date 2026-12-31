using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The game's fishing float on a Viking's or Dvergr's line. The game's own update looks for the float's owner among the
	/// players, so this one follows FishingFloat.FixedUpdate for the pull of the line and the fish (see
	/// FishingLinePatches), and the one fishing says when it's reeled in (see VillageLife.Fish). The fish is made as it
	/// bites, whether or not any swim there
	/// </summary>
	internal static class FishingLine
	{
		/// <summary>
		/// On a float, who fishes with it. Neither the float nor its fish is saved with the world, so the ID holds for as
		/// long as they do
		/// </summary>
		private static readonly KeyValuePair<int, int> CasterKey = ZDO.GetHashZDOID("kriona.VikingVillages.fishingCaster");

		/// <summary>
		/// The game's float, and the end of the rod its line runs to
		/// </summary>
		private const string FloatPrefab = "FishingRodFloat";
		private const string RodTopName = "_RodTop";

		/// <summary>
		/// How long a float flies, in seconds, how much line it gets as it's thrown, and how short the line is as the fish
		/// is caught, in meters
		/// </summary>
		private const float FlightTime = 1.2f;
		private const float LooseLine = 30f;
		private const float CaughtAt = 0.5f;

		/// <summary>
		/// Finds the end of the rod someone holds
		/// </summary>
		/// <param name="caster">Who</param>
		/// <returns>Its end, or null when they hold none</returns>
		internal static Transform RodTop(Character caster)
		{
			return(Utils.FindChild(caster.transform, RodTopName));
		}

		/// <summary>
		/// Throws a float out
		/// </summary>
		/// <param name="caster">Who fishes, owned by this client, a rod in hand</param>
		/// <param name="landing">Where it comes down on the water</param>
		/// <returns>The float, or null when they hold no rod</returns>
		internal static FishingFloat Cast(Character caster, Vector3 landing)
		{
			Transform rod = RodTop(caster);
			GameObject prefab = ZNetScene.instance.GetPrefab(FloatPrefab);
			if (rod == null || prefab == null)
			{
				return(null);
			}
			FishingFloat line = Object.Instantiate(prefab, rod.position, Quaternion.identity).GetComponent<FishingFloat>();
			ZDO zdo = line.m_nview.GetZDO();
			zdo.Persistent = false;
			zdo.Set(CasterKey, caster.GetZDOID());
			line.m_rodLine.SetPeer(caster.GetZDOID());
			line.m_lineLength = LooseLine;
			line.m_body.linearVelocity = HarborFishing.Throw(rod.position, landing, FlightTime, -Physics.gravity.y);
			return(line);
		}

		/// <summary>
		/// Takes up the slack once the float lies on the water
		/// </summary>
		/// <param name="line">The float</param>
		/// <param name="caster">Who fishes</param>
		internal static void Tighten(FishingFloat line, Character caster)
		{
			Transform rod = RodTop(caster);
			if (rod != null)
			{
				line.m_lineLength = Vector3.Distance(rod.position, line.transform.position);
			}
		}

		/// <summary>
		/// Makes a fish and hooks it
		/// </summary>
		/// <param name="line">The float</param>
		/// <param name="kind">The fish's prefab name</param>
		/// <param name="stars">Its stars</param>
		/// <returns>False when the game has no such fish</returns>
		internal static bool Hook(FishingFloat line, string kind, int stars)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(kind);
			Fish fish = ((prefab != null) ? Object.Instantiate(prefab, line.transform.position + Vector3.down, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f)).GetComponent<Fish>() : null);
			if (fish == null)
			{
				return(false);
			}
			fish.m_nview.GetZDO().Persistent = false;
			if (fish.m_itemDrop != null)
			{
				fish.m_itemDrop.SetQuality(stars + 1);
				fish.m_itemDrop.Save();
			}
			line.m_nibbleEffect.Create(line.transform.position, Quaternion.identity, line.transform);
			line.SetCatch(fish);
			return(true);
		}

		/// <summary>
		/// Reels the line in some more, as fast as the game does for a player as skilled
		/// </summary>
		/// <param name="line">The float</param>
		/// <param name="skill">The skill, from 0 to 1</param>
		/// <param name="dt">Seconds since the last time</param>
		/// <returns>True once it's all in</returns>
		internal static bool Reel(FishingFloat line, float skill, float dt)
		{
			line.m_lineLength -= Mathf.Lerp(line.m_pullLineSpeed, line.m_pullLineSpeedMaxSkill, skill) * dt;
			return(line.m_lineLength <= CaughtAt);
		}

		/// <summary>
		/// Takes a float out of the world, with the fish on it
		/// </summary>
		/// <param name="line">The float, or null</param>
		internal static void End(FishingFloat line)
		{
			if (line == null || !line.m_nview.IsValid() || !line.m_nview.IsOwner())
			{
				return;
			}
			Fish fish = line.GetCatch();
			if (fish != null)
			{
				fish.m_nview.ClaimOwnership();
				fish.m_nview.Destroy();
			}
			line.m_nview.Destroy();
		}

		/// <summary>
		/// Pulls at a Viking's or Dvergr's float and its fish, on its owner, taking them out of the world once the one
		/// fishing is gone, run by another client or without their rod
		/// </summary>
		/// <param name="line">The float</param>
		/// <returns>False when it's a player's, for the game to update</returns>
		internal static bool Update(FishingFloat line)
		{
			if (!line.m_nview.IsValid())
			{
				return(false);
			}
			ZDOID id = line.m_nview.GetZDO().GetZDOID(CasterKey);
			if (id.IsNone())
			{
				return(false);
			}
			if (!line.m_nview.IsOwner())
			{
				return(true);
			}
			GameObject instance = ZNetScene.instance.FindInstance(id);
			Character caster = ((instance != null) ? instance.GetComponent<Character>() : null);
			Transform rod = ((caster != null && !caster.IsDead() && caster.IsOwner()) ? RodTop(caster) : null);
			if (rod == null)
			{
				End(line);
				return(true);
			}
			float distance = Vector3.Distance(rod.position, line.transform.position);
			line.m_rodLine.SetSlack((1f - Utils.LerpStep(line.m_lineLength / 2f, line.m_lineLength, distance)) * line.m_maxLineSlack);
			Fish fish = line.GetCatch();
			if (fish != null)
			{
				Utils.Pull(line.m_body, fish.transform.position, 0.5f, line.m_moveForce, 0.5f, 0.3f);
			}
			Utils.Pull(line.m_body, rod.position, line.m_lineLength, line.m_moveForce, 1f, 0.3f);
			return(true);
		}
	}
}
