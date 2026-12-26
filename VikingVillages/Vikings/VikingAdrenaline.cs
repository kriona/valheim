using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A PC, NPC or dvergr viking's adrenaline, which fills as it fights while it wears a trinket that holds it (see
	/// AdrenalineTrinkets), and gives each worn trinket's effect once full, the way a player's does (see
	/// Player.AddAdrenaline) - with the player's prefab's numbers, kept on the viking's owner and shown to every client
	/// through its ZDO (see VikingAdrenalineBar)
	/// </summary>
	internal class VikingAdrenaline
	{
		/// <summary>
		/// The ZDO key the viking's owner keeps its max adrenaline in, beside the game's own key for its adrenaline
		/// </summary>
		public static readonly int MaxKey = "kriona.VikingVillages.maxAdrenaline".GetStableHashCode();

		/// <summary>
		/// The ZDO key that marks the effect of a trinket going off as a viking's
		/// </summary>
		private static readonly int PopKey = "kriona.VikingVillages.trinketPop".GetStableHashCode();

		/// <summary>
		/// The player's prefab, whose numbers a viking's adrenaline goes by
		/// </summary>
		private const string PlayerPrefab = "Player";

		/// <summary>
		/// The player the numbers are read from, once found
		/// </summary>
		private static Player source;

		/// <summary>
		/// The viking's body
		/// </summary>
		private readonly LivingVikingBody body;

		/// <summary>
		/// Its adrenaline, how long until it starts to drain, in seconds, and its max adrenaline as last worked out while
		/// it had any
		/// </summary>
		private float adrenaline;
		private float degenTimer;
		private float lastMax;

		/// <summary>
		/// Sets up the viking's adrenaline
		/// </summary>
		/// <param name="body">The viking's body</param>
		public VikingAdrenaline(LivingVikingBody body)
		{
			this.body = body;
		}

		/// <summary>
		/// Finds the player whose numbers a viking's adrenaline goes by - the player's prefab
		/// </summary>
		/// <returns>The player, or null before the world's prefabs are in</returns>
		public static Player Source()
		{
			if (source == null && ZNetScene.instance != null)
			{
				GameObject prefab = ZNetScene.instance.GetPrefab(PlayerPrefab);
				source = ((prefab != null) ? prefab.GetComponent<Player>() : null);
			}
			return(source);
		}

		/// <summary>
		/// Gets the viking's adrenaline
		/// </summary>
		/// <returns>The adrenaline</returns>
		public float Get()
		{
			return(adrenaline);
		}

		/// <summary>
		/// Gets the most adrenaline the viking can have - the player's base and what its trinkets hold, the way a
		/// player's is (see Player.GetMaxAdrenaline)
		/// </summary>
		/// <param name="equipment">What its trinkets hold</param>
		/// <returns>The adrenaline</returns>
		public static float Max(float equipment)
		{
			Player player = Source();
			return(((player != null) ? player.m_maxAdrenaline : 0f) + equipment);
		}

		/// <summary>
		/// Checks whether a change to a viking's adrenaline counts - any loss does, and a gain unless what it's fighting
		/// is tamed, since striking a tamed animal, like the livestock it slaughters, is no fight
		/// </summary>
		/// <param name="v">The adrenaline added, negative for taken away</param>
		/// <param name="targetTamed">Whether what the viking is fighting is tamed</param>
		/// <returns>True when it counts</returns>
		internal static bool Gains(float v, bool targetTamed)
		{
			return(v <= 0f || !targetTamed);
		}

		/// <summary>
		/// Adds adrenaline to the viking or takes it away, the way the game does a player's (see Player.AddAdrenaline) -
		/// a gain only while it has room for it, slowed as it fills and put off draining for a while, and once full, each
		/// worn trinket's effect started and the adrenaline emptied
		/// </summary>
		/// <param name="v">The adrenaline to add, negative to take away</param>
		public void Add(float v)
		{
			Player player = Source();
			if (player == null)
			{
				return;
			}
			float max = body.GetMaxAdrenaline();
			if (v > 0f && max > 0f)
			{
				float time = adrenaline / max;
				degenTimer = player.m_adrenalineDegenDelay.Evaluate(time);
				v *= Game.m_adrenalineRate;
				v *= player.m_adrenalineGainMultiplier.Evaluate(time);
				body.GetSEMan().ModifyAdrenaline(v, ref v);
			}
			if (v < 0f || (v > 0f && adrenaline < max))
			{
				adrenaline += v;
			}
			if (adrenaline >= max && max > 0f)
			{
				bool given = false;
				foreach (ItemDrop.ItemData item in body.GetInventory().GetAllItems())
				{
					if (!item.m_equipped || item.m_shared.m_fullAdrenalineSE == null)
					{
						continue;
					}
					given = true;
					StatusEffect running = body.GetSEMan().GetStatusEffect(item.m_shared.m_fullAdrenalineSE.NameHash());
					if (running != null)
					{
						running.ResetTime();
					}
					else
					{
						body.GetSEMan().AddStatusEffect(item.m_shared.m_fullAdrenalineSE, false, 0, 0f, -1);
					}
				}
				adrenaline = (given ? 0f : max);
				if (given)
				{
					MarkPop(player.m_adrenalinePopEffects.Create(body.transform.position, Quaternion.identity));
				}
			}
			if (adrenaline < 0f)
			{
				adrenaline = 0f;
			}
			UpdateLevelEffects(player);
		}

		/// <summary>
		/// Marks the effects of a viking's trinket going off as a viking's for every client, and has their sounds fade
		/// with distance on this one
		/// </summary>
		/// <param name="created">What the effect made</param>
		private static void MarkPop(GameObject[] created)
		{
			foreach (GameObject effect in created)
			{
				ZNetView view = effect.GetComponent<ZNetView>();
				if (view != null && view.IsValid())
				{
					view.GetZDO().Set(PopKey, true);
				}
				foreach (AudioSource sound in effect.GetComponentsInChildren<AudioSource>(true))
				{
					FadeWithDistance(sound);
				}
			}
		}

		/// <summary>
		/// Checks whether a sound is part of the effect of a viking's trinket going off
		/// </summary>
		/// <param name="sound">The sound</param>
		/// <returns>True when it is</returns>
		public static bool IsPopSound(ZSFX sound)
		{
			Transform parent = sound.transform.parent;
			ZNetView view = ((parent != null) ? parent.GetComponent<ZNetView>() : null);
			return(view != null && view.IsValid() && view.GetZDO().GetBool(PopKey));
		}

		/// <summary>
		/// Has a sound come from its place in the world however far away it is, so it fades out by the end of its range
		/// </summary>
		/// <remarks>
		/// The trinket's sound turns 2D with distance, and Unity plays a 2D sound at full volume at any distance
		/// </remarks>
		/// <param name="sound">The sound</param>
		public static void FadeWithDistance(AudioSource sound)
		{
			sound.spatialBlend = 1f;
		}

		/// <summary>
		/// Gives the viking the effect of the adrenaline level it has reached, of the player's levels, taking the others
		/// off, the way the game does a player's (see Player.AddAdrenaline)
		/// </summary>
		/// <param name="player">The player whose levels it goes by</param>
		private void UpdateLevelEffects(Player player)
		{
			if (player.m_adrenalineEffects.Count <= 0)
			{
				return;
			}
			StatusEffect reached = null;
			for (int i = player.m_adrenalineEffects.Count - 1; i >= 0; i--)
			{
				if (adrenaline >= player.m_adrenalineEffects[i].m_rate)
				{
					reached = player.m_adrenalineEffects[i].m_se;
					break;
				}
			}
			SEMan seman = body.GetSEMan();
			bool reachedOn = (reached != null && seman.GetStatusEffect(reached.NameHash()) != null);
			bool firstOn = (seman.GetStatusEffect(player.m_adrenalineEffects[0].m_se.NameHash()) != null);
			if ((reached != null && reachedOn) || (reached == null && !firstOn))
			{
				return;
			}
			foreach (Player.StatusEffectLevel level in player.m_adrenalineEffects)
			{
				seman.RemoveStatusEffect(level.m_se.NameHash());
			}
			if (reached != null)
			{
				seman.AddStatusEffect(reached.NameHash(), true, 0, 0f, -1);
			}
		}

		/// <summary>
		/// Drains the viking's adrenaline once it has gone a while without gaining any, the way the game drains a
		/// player's (see Player.UpdateStats), and keeps it and its max adrenaline in its ZDO for every client - call it
		/// on the viking's owner
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		public void Update(float dt)
		{
			Player player = Source();
			if (player == null)
			{
				return;
			}
			float max = body.GetMaxAdrenaline();
			if (max > 0f)
			{
				lastMax = max;
			}
			degenTimer -= dt;
			if (adrenaline > 0f && degenTimer <= 0f && lastMax > 0f)
			{
				Add(0f - player.m_adrenalineDegen.Evaluate(adrenaline / lastMax) * dt);
			}
			// A viking with no room for adrenaline, like one without a trinket, leaves nothing in its ZDO
			ZDO zdo = body.m_nview.GetZDO();
			if (max <= 0f && adrenaline <= 0f && zdo.GetFloat(MaxKey, 0f) <= 0f && zdo.GetFloat(ZDOVars.s_adrenaline, 0f) <= 0f)
			{
				return;
			}
			zdo.Set(ZDOVars.s_adrenaline, adrenaline);
			zdo.Set(MaxKey, max);
		}

		/// <summary>
		/// Reads a viking's adrenaline and max adrenaline from its ZDO, as its owner keeps them
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="max">Set to its max adrenaline</param>
		/// <returns>Its adrenaline</returns>
		public static float Read(ZDO zdo, out float max)
		{
			max = zdo.GetFloat(MaxKey, 0f);
			return(zdo.GetFloat(ZDOVars.s_adrenaline, 0f));
		}
	}
}
