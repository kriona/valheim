using System.Runtime.CompilerServices;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps an Ashlands mage's clusterbomb off villages and cities, whose build pieces its bombs would burn. They're thrown
	/// high and scatter over all the ground ahead of the mage, up to about 27 meters off, so it casts it only with nothing
	/// of a village's or city's there that fire hurts (see AshlandsMageRules.FromBombs) - which leaves it for the wild
	/// </summary>
	internal static class AshlandsMageBombs
	{
		/// <summary>
		/// How long a look at the pieces ahead lasts, in seconds
		/// </summary>
		private const float LookInterval = 1f;

		/// <summary>
		/// The last look at the pieces ahead - whether the bombs would harm any, and when it was, in Time.time seconds
		/// </summary>
		private class Look
		{
			public bool Harms;
			public float At = float.MinValue;
		}

		/// <summary>
		/// Each mage's last look, by its own clusterbomb
		/// </summary>
		private static readonly ConditionalWeakTable<ItemDrop.ItemData, Look> looks = new ConditionalWeakTable<ItemDrop.ItemData, Look>();

		/// <summary>
		/// The layers a bomb's blast finds building pieces on, once worked out (see Projectile.Awake)
		/// </summary>
		private static int pieceMask;

		/// <summary>
		/// Checks whether an attack is the Ashlands mage's clusterbomb and would harm a village's or city's build pieces,
		/// looked at every LookInterval seconds once it's ready to cast
		/// </summary>
		/// <param name="mind">The mage's AI</param>
		/// <param name="item">The attack</param>
		/// <returns>True when it would</returns>
		public static bool HarmsPieces(BaseAI mind, ItemDrop.ItemData item)
		{
			if (!CityDvergr.IsAttack(item, AshlandsMage.ClusterbombSpell) || Time.time - item.m_lastAttackTime < item.m_shared.m_aiAttackInterval)
			{
				return(false);
			}
			Look look = looks.GetOrCreateValue(item);
			if (Time.time - look.At >= LookInterval)
			{
				look.At = Time.time;
				look.Harms = FindsPiece(mind, item.m_shared);
			}
			return(look.Harms);
		}

		/// <summary>
		/// Looks for a village's or city's piece the bombs could land on or by that they'd damage
		/// </summary>
		/// <param name="mind">The mage's AI</param>
		/// <param name="spell">The clusterbomb</param>
		/// <returns>True when there's one</returns>
		private static bool FindsPiece(BaseAI mind, ItemDrop.ItemData.SharedData spell)
		{
			Projectile bomb = ((spell.m_attack.m_attackProjectile != null) ? spell.m_attack.m_attackProjectile.GetComponent<Projectile>() : null);
			if (bomb == null || !AnyVillage())
			{
				return(false);
			}
			if (pieceMask == 0)
			{
				pieceMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid");
			}
			Vector3 from = mind.transform.position;
			Character target = mind.GetTargetCreature();
			Vector3 aim = ((target != null) ? target.transform.position - from : mind.transform.forward);
			float drop = ((target != null) ? Mathf.Max(0f, -aim.y) : 0f);
			float range = AshlandsMageRules.ThrowRange(spell.m_attack.m_projectileVel, bomb.m_gravity, spell.m_attack.m_attackHeight + drop);
			float spread = spell.m_attack.m_projectileAccuracy + AshlandsMageRules.BombSpreadMargin;
			float reach = bomb.m_aoe + AshlandsMageRules.BombMargin;
			foreach (Collider part in Physics.OverlapSphere(from, range + reach, pieceMask, QueryTriggerInteraction.UseGlobal))
			{
				Vector3 apart = part.bounds.center - from;
				float half = new Vector2(part.bounds.extents.x, part.bounds.extents.z).magnitude;
				if (AshlandsMageRules.FromBombs(new Vector2(apart.x, apart.z), new Vector2(aim.x, aim.z), range, spread) > reach + half)
				{
					continue;
				}
				GameObject struck = Projectile.FindHitObject(part);
				if (struck != null && struck.TryGetComponent(out WearNTear piece) && VillagePieceHits.Hurts(piece, spell.m_damages) && VillagePieceHits.VillageOf(piece) != null)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether any village or city is loaded
		/// </summary>
		/// <returns>True when one is</returns>
		private static bool AnyVillage()
		{
			foreach (Village _ in Village.Loaded())
			{
				return(true);
			}
			return(false);
		}
	}
}
