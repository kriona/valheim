using VikingVillages;

namespace Kriona.Vikings
{
	/// <summary>
	/// Which trinket a PC viking prefers by its gear and skills as they are now (see AdrenalineTrinkets), so it takes it
	/// up from a chest and its village works toward one for it
	/// </summary>
	internal partial class VikingCore
	{
		/// <summary>
		/// Checks whether the PC or dvergr viking would take up a trinket - the one it prefers now, when it doesn't wear it
		/// already
		/// </summary>
		/// <param name="item">The trinket</param>
		/// <param name="wants">Set to true when it would</param>
		partial void WantsTrinket(ItemDrop.ItemData item, ref bool wants)
		{
			string prefab = ((item.m_dropPrefab != null) ? item.m_dropPrefab.name : null);
			if (prefab == null || !(IsPCViking(humanoid) || IsDvergrViking(humanoid)) || !AdrenalineTrinkets.IsTrinket(prefab))
			{
				return;
			}
			ItemDrop.ItemData worn = humanoid.m_trinketItem;
			if (worn != null && worn.m_dropPrefab != null && worn.m_dropPrefab.name == prefab)
			{
				return;
			}
			wants = (PreferredTrinket() == prefab);
		}

		/// <summary>
		/// Picks the trinket the viking prefers by its gear and skills as they are now, of its biome's and every easier
		/// one's (see AdrenalineTrinkets.PreferredFor) - with ties broken the same way each time for the same viking
		/// </summary>
		/// <returns>The trinket's prefab, or null before its data is read or when the game has none it can prefer</returns>
		public string PreferredTrinket()
		{
			if (GetData() == null)
			{
				return(null);
			}
			TrinketWearer wearer = AdrenalineTrinkets.WearerOf(humanoid.GetInventory(), MainWeaponItem(), SkillLevel, humanoid.GetMaxHealth());
			float tie = (nview.GetZDO().m_uid.ID % 1000) / 1000f;
			return(AdrenalineTrinkets.PreferredFor(System.Math.Max(0, data.Biome), wearer, tie));
		}

		/// <summary>
		/// Adds the viking's stamina to its debug summary, after its health, on its owner, and its adrenaline and max
		/// adrenaline while it has room for any - from its own count on its owner, or from its ZDO on another client
		/// </summary>
		/// <param name="text">The summary so far</param>
		partial void AddDebugAdrenaline(System.Text.StringBuilder text)
		{
			LivingVikingBody body = humanoid as LivingVikingBody;
			if (body == null || nview == null || !nview.IsValid())
			{
				return;
			}
			float max;
			float adrenaline;
			if (nview.IsOwner())
			{
				text.Append(", " + UnityEngine.Mathf.FloorToInt(body.Stamina()) + "/" + UnityEngine.Mathf.CeilToInt(body.MaxStamina()) + " stamina");
				max = body.GetMaxAdrenaline();
				adrenaline = body.Adrenaline.Get();
			}
			else
			{
				adrenaline = VikingAdrenaline.Read(nview.GetZDO(), out max);
			}
			if (max <= 0f)
			{
				return;
			}
			text.Append(", " + UnityEngine.Mathf.FloorToInt(adrenaline) + "/" + UnityEngine.Mathf.CeilToInt(max) + " adrenaline");
		}
	}
}
