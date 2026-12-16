using System.Runtime.CompilerServices;

namespace ZombieApocalypse
{
	/// <summary>
	/// Remembers which creatures were last hit with a butcher knife, so livestock slaughtered with one stays dead
	/// </summary>
	/// <remarks>
	/// A hit carries no weapon, so it counts as the knife's when it's a knife hit from an attacker wielding a weapon that
	/// only hits tamed creatures, read from the right-hand item the attacker's ZDO shows every client
	/// </remarks>
	internal static class ButcherKills
	{
		/// <summary>
		/// The creatures whose last hit was a butcher knife's
		/// </summary>
		private static ConditionalWeakTable<Character, object> butcherHit = new ConditionalWeakTable<Character, object>();

		/// <summary>
		/// Forgets every creature's last hit, as the mod is turned off and stops noting them
		/// </summary>
		public static void Forget()
		{
			butcherHit = new ConditionalWeakTable<Character, object>();
		}

		/// <summary>
		/// Records whether a creature's last hit was a butcher knife's
		/// </summary>
		/// <param name="character">The creature</param>
		/// <param name="butcher">Whether the hit was a butcher knife's</param>
		public static void SetLastHit(Character character, bool butcher)
		{
			butcherHit.Remove(character);
			if (butcher)
			{
				butcherHit.Add(character, null);
			}
		}

		/// <summary>
		/// Checks whether a creature's last hit was a butcher knife's
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>True when it was</returns>
		public static bool LastHitWasButcher(Character character)
		{
			return(butcherHit.TryGetValue(character, out _));
		}

		/// <summary>
		/// Checks whether a hit is a butcher knife's - a knife hit from an attacker holding a weapon that only hits tamed
		/// creatures in its right hand
		/// </summary>
		/// <param name="hit">The hit, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsButcherHit(HitData hit)
		{
			if (hit == null || hit.m_skill != Skills.SkillType.Knives || hit.m_attacker.IsNone() || ZDOMan.instance == null || ObjectDB.instance == null)
			{
				return(false);
			}
			ZDO attacker = ZDOMan.instance.GetZDO(hit.m_attacker);
			if (attacker == null)
			{
				return(false);
			}
			int rightItem = attacker.GetInt(ZDOVars.s_rightItem);
			if (rightItem == 0)
			{
				return(false);
			}
			UnityEngine.GameObject prefab = ObjectDB.instance.GetItemPrefab(rightItem);
			ItemDrop item = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
			return(item != null && item.m_itemData.m_shared.m_tamedOnly);
		}
	}
}
