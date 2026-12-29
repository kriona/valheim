using UnityEngine;
using VikingVillages;

namespace Kriona.Vikings
{
	/// <summary>
	/// What a PC viking who's a mage does in Viking Villages alone - taking the staff it shields its fellows with in hand
	/// while it casts (see VillageLife.UpdateWard) - and which are mages, from their ZDOs
	/// </summary>
	internal partial class VikingCore
	{
		/// <summary>
		/// On a PC viking whose gear isn't rolled yet, that it's to be rolled as a mage - one of a harbor's Watch (see
		/// CityProfessions.Assign), or one spawned as a mage (see VikingSpawnCommand)
		/// </summary>
		public static readonly int BecomesMageKey = "kriona.VikingVillages.vikingBecomesMage".GetStableHashCode();

		/// <summary>
		/// Checks whether a PC viking or PC Dvergr is a mage, from its ZDO - one whose gear holds a mage's staff of its own,
		/// or one marked to be rolled as a mage
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True when it is</returns>
		public static bool IsMage(ZDO zdo)
		{
			if (PCDvergrMage.Of(zdo) != PCDvergrMage.None)
			{
				return(true);
			}
			Inventory inventory = SavedInventory(zdo);
			return((inventory != null) ? HasMageStaff(inventory) : zdo.GetBool(BecomesMageKey));
		}

		/// <summary>
		/// The least radius a spell's blast has to have to catch a swarm of small enemies at once, in meters - the Staff of
		/// Embers' has 3
		/// </summary>
		internal const float SwarmBlast = 2f;

		/// <summary>
		/// Measures how hard the blast of a mage's staff hits a creature, for a staff whose shot goes off in one wide
		/// enough to catch a swarm (see SwarmBlast), like the Staff of Embers
		/// </summary>
		/// <param name="resistances">The creature's resistances</param>
		/// <returns>The damage, or 0 for a viking with no such staff it can use</returns>
		public float StaffBlast(HitData.DamageModifiers resistances)
		{
			ItemDrop.ItemData staff = BestRanged(resistances);
			return((VikingItems.IsAttackStaff(staff) && BlastRadius(staff) >= SwarmBlast) ? Hurt(staff, resistances) : 0f);
		}

		/// <summary>
		/// Gets how wide the shot of a staff or spell goes off
		/// </summary>
		/// <param name="caster">The staff or spell</param>
		/// <returns>The blast's radius, in meters, or 0 when it doesn't shoot one</returns>
		internal static float BlastRadius(ItemDrop.ItemData caster)
		{
			GameObject shot = caster.m_shared.m_attack?.m_attackProjectile;
			Projectile projectile = ((shot != null) ? shot.GetComponent<Projectile>() : null);
			return((projectile != null) ? projectile.m_aoe : 0f);
		}

		/// <summary>
		/// Finds the staff a mage is shielding its fellows with
		/// </summary>
		/// <param name="staff">Set to the staff, or left as it is while it isn't</param>
		partial void CastingStaff(ref ItemDrop.ItemData staff)
		{
			ItemDrop.ItemData casting = ((life is VillageLife villageLife) ? villageLife.WardInHand() : null);
			if (casting != null)
			{
				staff = casting;
			}
		}
	}
}
