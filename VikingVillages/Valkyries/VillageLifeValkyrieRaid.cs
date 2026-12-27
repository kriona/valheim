using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A rider of the Valkyries Drake Raid Assist (see ValkyrieRaidWing) - shouting that they've come to join the battle as
	/// the valkyries reach the raid and wishing the player luck as they leave, and while they fight over it, standing up in
	/// the saddle to shoot their bow at the nearest enemy, the way a viking on a boat stands up at its seat to shoot
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How often a rider looks for the nearest enemy, in seconds
		/// </summary>
		private const float RaidLookInterval = 0.5f;

		/// <summary>
		/// How few arrows a rider can have left before their quiver is filled again - they never run out over a raid
		/// </summary>
		private const int RaidArrowsLeast = 10;

		/// <summary>
		/// Whether the rider stands in the saddle with their bow drawn, when they last had an enemy to shoot at and when
		/// they next look for one, in Time.time seconds, the enemy, and when they next shoot
		/// </summary>
		private bool raidStanding;
		private float raidTargetSeen;
		private float nextRaidLook;
		private Character raidTarget;
		private float nextRaidShot;

		/// <summary>
		/// When the rider shouts the line due, in Time.time seconds, or below 0 while none is waiting
		/// </summary>
		private float raidLineAt = -1f;

		/// <summary>
		/// Which way a viking standing in a saddle faces, flat, or zero to face the way the saddle does (see HoldAttached)
		/// </summary>
		private Vector3 standFacing;

		/// <summary>
		/// Has a rider of the raid assist shout as the valkyries reach the raid and as they leave, and shoot from the saddle
		/// while they fight over it
		/// </summary>
		/// <param name="mount">Their valkyrie</param>
		private void UpdateRaidRider(Character mount)
		{
			ShoutForRaid(mount);
			bool fighting = (ValkyrieRaidWing.PhaseOf(mount) == ValkyrieRaidWing.Phase.Fighting);
			if (Time.time >= nextRaidLook)
			{
				nextRaidLook = Time.time + RaidLookInterval;
				raidTarget = ((fighting && HasBow(humanoid)) ? RaidTarget() : null);
			}
			Character target = ((fighting && raidTarget != null && raidTarget.m_nview != null && raidTarget.m_nview.IsValid() && !raidTarget.IsDead()) ? raidTarget : null);
			if (target != null)
			{
				raidTargetSeen = Time.time;
			}
			else if (!raidStanding || Time.time - raidTargetSeen > ValkyrieRaidRules.StandSettle)
			{
				SitInSaddle(mount);
				mover = (fighting ? "riding a valkyrie over a drake raid" : "riding a valkyrie in the Valkyries Drake Raid Assist");
				return;
			}
			if (!raidStanding)
			{
				raidStanding = true;
				Sadle saddle = mount.GetComponentInChildren<Sadle>();
				if (saddle != null)
				{
					VikingPoses.SetRidePose(humanoid, saddle.m_attachAnimation, false);
				}
				Plugin.Log.LogInfo(LogName() + " stands up on their valkyrie to shoot at " + TestLog.Name(target));
			}
			aimingBow = true;
			if (target == null)
			{
				mover = "standing on a valkyrie, bow ready";
				return;
			}
			mover = "shooting at " + target.GetHoverName() + " from a valkyrie";
			if (viking != null && !VikingCore.IsRanged(humanoid.GetCurrentWeapon()))
			{
				viking.EquipWeapon();
			}
			KeepArrows();
			Vector3 aim = BirdAim(target.GetCenterPoint(), target.GetVelocity() * LeadShare());
			ai.LookAt(aim);
			Vector3 toward = aim - transform.position;
			toward.y = 0f;
			if (toward.sqrMagnitude > 0.01f)
			{
				standFacing = toward.normalized;
			}
			if (Time.time >= nextRaidShot && ReadyToShoot(aim) && humanoid.StartAttack(null, false))
			{
				nextRaidShot = Time.time + BirdShotInterval;
				TestLog.Count("Events", "arrows shot from valkyries");
			}
		}

		/// <summary>
		/// Finds the nearest enemy within ShootRange of the rider
		/// </summary>
		/// <returns>The enemy, or null for none</returns>
		private Character RaidTarget()
		{
			Character found = null;
			float best = ValkyrieRaidRules.ShootRange;
			Vector3 eye = humanoid.m_eye.position;
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character == humanoid || character.IsDead() || ValkyrieFlyover.IsMember(character))
				{
					continue;
				}
				float distance = Vector3.Distance(character.GetCenterPoint(), eye);
				if (distance < best && BaseAI.IsEnemy(humanoid, character))
				{
					best = distance;
					found = character;
				}
			}
			return(found);
		}

		/// <summary>
		/// Sits a rider who stood up to shoot back down in the saddle, with their bow lowered
		/// </summary>
		/// <param name="mount">Their valkyrie</param>
		private void SitInSaddle(Character mount)
		{
			if (!raidStanding)
			{
				return;
			}
			raidStanding = false;
			aimingBow = false;
			standFacing = Vector3.zero;
			Sadle saddle = mount.GetComponentInChildren<Sadle>();
			if (saddle != null)
			{
				VikingPoses.SetRidePose(humanoid, saddle.m_attachAnimation, true);
			}
		}

		/// <summary>
		/// Fills the rider's quiver again once it's down to RaidArrowsLeast, so they never run out over a raid
		/// </summary>
		private void KeepArrows()
		{
			ItemDrop.ItemData weapon = humanoid.GetCurrentWeapon();
			if (!VikingCore.IsRanged(weapon) || VikingItems.IsAttackStaff(weapon))
			{
				return;
			}
			Inventory inventory = humanoid.GetInventory();
			ItemDrop.ItemData ammo = inventory.GetAmmoItem(weapon.m_shared.m_ammoType);
			if (ammo != null && ammo.m_stack < RaidArrowsLeast && ammo.m_shared.m_maxStackSize > ammo.m_stack)
			{
				ammo.m_stack = ammo.m_shared.m_maxStackSize;
				inventory.Changed();
			}
		}

		/// <summary>
		/// Has the rider shout the line due - that they've come to join the battle once the valkyries reach the raid, and
		/// good luck once they leave - the second rider LineGap after the first, each a different line (see
		/// ValkyrieRaidRules.PickLine), and each line once, noted on the rider
		/// </summary>
		/// <param name="mount">Their valkyrie</param>
		private void ShoutForRaid(Character mount)
		{
			ZDO zdo = nview.GetZDO();
			ValkyrieRaidWing.Phase phase = ValkyrieRaidWing.PhaseOf(mount);
			int due = ((phase == ValkyrieRaidWing.Phase.Leaving) ? 2 : ((phase == ValkyrieRaidWing.Phase.Fighting) ? 1 : 0));
			if (due <= zdo.GetInt(ValkyrieRaidWing.SaidKey))
			{
				raidLineAt = -1f;
				return;
			}
			int index = ValkyrieRaidWing.PlaceOf(zdo);
			if (raidLineAt < 0f)
			{
				raidLineAt = Time.time + index * ValkyrieRaidRules.LineGap;
				return;
			}
			if (Time.time < raidLineAt)
			{
				return;
			}
			raidLineAt = -1f;
			zdo.Set(ValkyrieRaidWing.SaidKey, due);
			string[] lines = ((due == 2) ? ValkyrieRaidRules.LeaveLines : ValkyrieRaidRules.ArriveLines);
			VikingSpeech.Say(humanoid, ValkyrieRaidRules.PickLine(lines, ValkyrieRaidWing.SeedOf(mount), index), VikingSpeech.CallTime, VikingSpeech.CallCull);
		}
	}
}
