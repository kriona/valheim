using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The body of a viking that's alive - a PC, NPC or dvergr viking - which moves, swims, falls and shows its name the
	/// way a player does, knows the forsaken powers it was given, fills with adrenaline like a player and can be immune
	/// to frost by its name - or of a PC or NPC Dvergr, who does less of it (see IsVillageDvergr)
	/// </summary>
	internal abstract class LivingVikingBody : VikingBody
	{
		/// <summary>
		/// The color the viking's job shows in under its name in debug mode, so it stands apart from the name - in the
		/// hover text, over the health bar and on other mods' markers, which all show the name as rich text
		/// </summary>
		internal const string JobColor = "#C0C0C0";

		/// <summary>
		/// What shows after the name of a viking that doesn't know the local player, in JobColor
		/// </summary>
		internal const string StrangerMark = "(?)";

		/// <summary>
		/// What shows after an NPC viking's name that isn't a city's (see CityFolk.NameMark), and its color
		/// </summary>
		private const string NPCMark = "(Villager)";
		private const string NPCColor = "#33CCFF";

		/// <summary>
		/// What shows after a traveler's name once it knows the local player, or always in debug mode, and its color
		/// </summary>
		internal const string TravelerMark = "(Traveler)";
		internal const string TravelerColor = "#FF66CC";

		/// <summary>
		/// What shows after the name of a merchant, always, or of its guard, once it knows the local player or always in
		/// debug mode, and their color
		/// </summary>
		internal const string MerchantMark = "(Trader)";
		internal const string GuardMark = "(Guard)";
		internal const string MerchantColor = "#FFD700";

		/// <summary>
		/// How near the local player a viking has to be, in meters, for its name to show what it's doing - the short name,
		/// and in debug mode all of it - so the names of a crowd farther off, like a city's, don't fill the screen in other
		/// mods' markers
		/// </summary>
		private const float JobReach = 10f;

		/// <summary>
		/// The forsaken powers the viking knows and uses
		/// </summary>
		public VikingPowers Powers { get; private set; }

		/// <summary>
		/// The viking's adrenaline, which fills while it wears a trinket that holds it
		/// </summary>
		public VikingAdrenaline Adrenaline { get; private set; }

		/// <summary>
		/// The viking's roll out of the way of an attack
		/// </summary>
		public VikingRoll Roll { get; private set; }

		/// <summary>
		/// The viking's watch for attacks to roll out of the way of
		/// </summary>
		public VikingDodge Dodge { get; private set; }

		/// <summary>
		/// The viking's power attacks
		/// </summary>
		public VikingPowerAttacks PowerAttacks { get; private set; }

		/// <summary>
		/// Gets the viking this is the body of
		/// </summary>
		/// <returns>The viking, or null before it's set up</returns>
		public VikingCore Core()
		{
			return(viking);
		}

		/// <summary>
		/// Holds the viking still when the piece it stands on unloads before it does (see UnloadHold)
		/// </summary>
		private UnloadHold unloadHold;

		/// <summary>
		/// The viking's own frost modifier from its prefab, the name it was last checked for frost immunity by and
		/// whether that name makes it immune (see FrostImmune)
		/// </summary>
		private HitData.DamageModifier ownFrost;
		private string frostName;
		private bool frostImmune;

		/// <summary>
		/// Whether her hands are shown empty for a spell she's casting (see FreeHands)
		/// </summary>
		private bool handsFree;

		/// <summary>
		/// Whether the weapon and shield on the viking's back are hidden while it sleeps (see UpdateSleepingGear)
		/// </summary>
		private bool gearHidden;

		/// <summary>
		/// Whether the viking lies on a bed or sits on a chair
		/// </summary>
		private bool seated;

		/// <summary>
		/// Notes whether the viking lies on a bed or sits on a chair, which the game counts as attached the way it does a
		/// player sitting down - so its collider isn't pushed around by what's near it, its body doesn't bend to look
		/// around and its model doesn't tilt to the slope under it
		/// </summary>
		/// <param name="value">Whether it's seated</param>
		public void SetSeated(bool value)
		{
			seated = value;
		}

		/// <summary>
		/// Counts the viking lying on a bed or sitting on a chair as attached, the way the game counts a player sitting
		/// down, so the game holds it still the same way
		/// </summary>
		/// <returns>True while it's attached</returns>
		public override bool IsAttached()
		{
			return(base.IsAttached() || seated);
		}

		/// <summary>
		/// Starts the viking's forsaken powers as the body wakes, and notes it as lost when a console command just made it
		/// (see VillageTravel.NoteSpawned)
		/// </summary>
		public override void Awake()
		{
			base.Awake();
			if (m_nview != null && m_nview.GetZDO() != null)
			{
				VillageTravel.NoteSpawned(m_nview.GetZDO());
			}
			ownFrost = m_damageModifiers.m_frost;
			Powers = new VikingPowers(this);
			Adrenaline = new VikingAdrenaline(this);
			Roll = new VikingRoll(this);
			Dodge = new VikingDodge(this);
			PowerAttacks = new VikingPowerAttacks(this);
			unloadHold = new UnloadHold(this);
		}

		/// <summary>
		/// Adds up the adrenaline the gear the viking wears holds, the way the game adds up a player's - each equipped
		/// piece's max adrenaline, which only trinkets have
		/// </summary>
		/// <returns>The adrenaline</returns>
		public override float GetEquipmentMaxAdrenaline()
		{
			return(MaxAdrenaline(m_rightItem) + MaxAdrenaline(m_leftItem) + MaxAdrenaline(m_chestItem) + MaxAdrenaline(m_legItem) + MaxAdrenaline(m_helmetItem) + MaxAdrenaline(m_shoulderItem) + MaxAdrenaline(m_utilityItem) + MaxAdrenaline(m_trinketItem));
		}

		/// <summary>
		/// Gets the adrenaline an equipped piece holds
		/// </summary>
		/// <param name="item">The piece, or null for an empty slot</param>
		/// <returns>Its max adrenaline, or 0 for an empty slot</returns>
		private static float MaxAdrenaline(ItemDrop.ItemData item)
		{
			return((item != null) ? item.m_shared.m_maxAdrenaline : 0f);
		}

		/// <summary>
		/// Gets the most adrenaline the viking can have, the way a player's is worked out (see VikingAdrenaline.Max)
		/// </summary>
		/// <returns>The adrenaline</returns>
		public override float GetMaxAdrenaline()
		{
			return(VikingAdrenaline.Max(GetEquipmentMaxAdrenaline()));
		}

		/// <summary>
		/// Adds adrenaline to the viking or takes it away, the way the game does a player's (see VikingAdrenaline.Add) -
		/// the game calls it as a creature lands a hit or blocks one, and VikingAdrenalinePatches for what it only does
		/// for a player. Nothing is gained while what it's fighting is tamed, like livestock it slaughters (see
		/// VikingAdrenaline.Gains)
		/// </summary>
		/// <param name="v">The adrenaline to add, negative to take away</param>
		public override void AddAdrenaline(float v)
		{
			VikingMissPatch.NoteGain(this);
			BaseAI ai = GetBaseAI();
			Character target = ((ai != null) ? ai.GetTargetCreature() : null);
			if (Adrenaline != null && VikingAdrenaline.Gains(v, target != null && target.IsTamed()))
			{
				Adrenaline.Add(v);
			}
		}

		/// <summary>
		/// Checks whether the viking is immune to frost by its name (see VikingBodyRules.FrostImmune) - frost damage, the
		/// frost effect a hit gives and the weather's cold and freezing - keeping its own frost modifier Immune while it
		/// is, since that's the one the game checks before a hit gives it the frost effect. A name does nothing for a PC or
		/// NPC Dvergr
		/// </summary>
		/// <returns>True when it is</returns>
		public bool FrostImmune()
		{
			if (IsVillageDvergr() || m_nview == null || !m_nview.IsValid())
			{
				return(false);
			}
			VikingNames.ReadRaw(m_nview.GetZDO(), out string name, out string _);
			if (name != frostName)
			{
				frostName = name;
				frostImmune = VikingBodyRules.FrostImmune(name);
				m_damageModifiers.m_frost = (frostImmune ? HitData.DamageModifier.Immune : ownFrost);
			}
			return(frostImmune);
		}

		/// <summary>
		/// Checks whether the viking casts the Dvergr ice mage's spells (see IceSpells) - an Elsa, the same name that makes
		/// her immune to frost (see FrostImmune)
		/// </summary>
		/// <returns>True when she does</returns>
		public bool CastsIce()
		{
			return(FrostImmune());
		}

		/// <summary>
		/// Speeds the viking's run by its Run skill the way a player's is (see VikingCore.RunSkillBonus), and by what its
		/// gear does to its speed half again as much, as a player's run is (see GetEquipmentMovementModifier)
		/// </summary>
		/// <returns>Its run speed factor</returns>
		public override float GetRunSpeedFactor()
		{
			return(RunFactor(GetEquipmentMovementModifier()));
		}

		/// <summary>
		/// Works out the viking's run speed factor with a two-handed weapon, like a bow, in its hands in place of what it
		/// holds now
		/// </summary>
		/// <param name="weapon">The weapon, or null for empty hands</param>
		/// <returns>Its run speed factor</returns>
		public float RunFactorHolding(ItemDrop.ItemData weapon)
		{
			return(RunFactor(GetEquipmentMovementModifier() - Movement(m_rightItem) - Movement(m_leftItem) + Movement(weapon)));
		}

		/// <summary>
		/// Works out the viking's run speed factor from its Run skill and what its gear does to its speed (see
		/// GetRunSpeedFactor)
		/// </summary>
		/// <param name="gear">What its gear does to its speed, as a movement modifier</param>
		/// <returns>Its run speed factor</returns>
		private float RunFactor(float gear)
		{
			float factor = base.GetRunSpeedFactor();
			float level = ((viking != null) ? viking.SkillLevel(Skills.SkillType.Run) : 0f);
			if (level > 0f)
			{
				factor *= VikingCore.SkillBoost(level, VikingCore.RunSkillBonus);
			}
			return(factor * (1f + gear * 1.5f));
		}

		/// <summary>
		/// Speeds or slows the viking's jog by what its gear does to its speed, the way a player's is (see
		/// GetEquipmentMovementModifier)
		/// </summary>
		/// <returns>Its jog speed factor</returns>
		public override float GetJogSpeedFactor()
		{
			return(1f + GetEquipmentMovementModifier());
		}

		/// <summary>
		/// Adds up what the gear the viking wears and holds does to its speed, the way the game adds up a player's - each
		/// equipped piece's movement modifier, like a Fenris piece's bonus or iron armor's, a heavy weapon's or a tower
		/// shield's penalty. A weapon it has put away counts for nothing, the same as one on a player's back. The game
		/// also goes by it for how far the viking is pushed and what a jump costs it
		/// </summary>
		/// <returns>The modifier - 0.03 for 3% faster, -0.05 for 5% slower</returns>
		public override float GetEquipmentMovementModifier()
		{
			return(Movement(m_rightItem) + Movement(m_leftItem) + Movement(m_chestItem) + Movement(m_legItem) + Movement(m_helmetItem) + Movement(m_shoulderItem) + Movement(m_utilityItem) + Movement(m_trinketItem));
		}

		/// <summary>
		/// Gets what an equipped piece does to its wearer's speed
		/// </summary>
		/// <param name="item">The piece, or null for an empty slot</param>
		/// <returns>Its movement modifier, or 0 for an empty slot</returns>
		private static float Movement(ItemDrop.ItemData item)
		{
			return((item != null) ? item.m_shared.m_movementModifier : 0f);
		}

		/// <summary>
		/// Adds up what the gear the viking wears and holds does to the stamina swimming takes it, the way the game adds
		/// up a player's
		/// </summary>
		/// <returns>The modifier - 0.1 for 10% more stamina, -0.1 for 10% less</returns>
		public override float GetEquipmentSwimStaminaModifier()
		{
			return(SwimStamina(m_rightItem) + SwimStamina(m_leftItem) + SwimStamina(m_chestItem) + SwimStamina(m_legItem) + SwimStamina(m_helmetItem) + SwimStamina(m_shoulderItem) + SwimStamina(m_utilityItem) + SwimStamina(m_trinketItem));
		}

		/// <summary>
		/// Gets what an equipped piece does to the stamina swimming takes its wearer
		/// </summary>
		/// <param name="item">The piece, or null for an empty slot</param>
		/// <returns>Its swim stamina modifier, or 0 for an empty slot</returns>
		private static float SwimStamina(ItemDrop.ItemData item)
		{
			return((item != null) ? item.m_shared.m_swimStaminaModifier : 0f);
		}

		/// <summary>
		/// Adds up what the gear the viking wears and holds does to one kind of stamina use, the way the game adds up a
		/// player's
		/// </summary>
		/// <param name="modifier">Reads the modifier off a piece</param>
		/// <returns>The modifier - 0.1 for 10% more stamina, -0.1 for 10% less</returns>
		private float GearStamina(System.Func<ItemDrop.ItemData.SharedData, float> modifier)
		{
			return(GearStamina(m_rightItem, modifier) + GearStamina(m_leftItem, modifier) + GearStamina(m_chestItem, modifier) + GearStamina(m_legItem, modifier) + GearStamina(m_helmetItem, modifier) + GearStamina(m_shoulderItem, modifier) + GearStamina(m_utilityItem, modifier) + GearStamina(m_trinketItem, modifier));
		}

		/// <summary>
		/// Gets what an equipped piece does to one kind of stamina use
		/// </summary>
		/// <param name="item">The piece, or null for an empty slot</param>
		/// <param name="modifier">Reads the modifier off a piece</param>
		/// <returns>The modifier, or 0 for an empty slot</returns>
		private static float GearStamina(ItemDrop.ItemData item, System.Func<ItemDrop.ItemData.SharedData, float> modifier)
		{
			return((item != null) ? modifier(item.m_shared) : 0f);
		}

		/// <summary>
		/// Adds up what the viking's gear does to the stamina attacks take it (see GearStamina)
		/// </summary>
		/// <returns>The modifier</returns>
		public override float GetEquipmentAttackStaminaModifier()
		{
			return(GearStamina((ItemDrop.ItemData.SharedData shared) => shared.m_attackStaminaModifier));
		}

		/// <summary>
		/// Adds up what the viking's gear does to the stamina blocks take it (see GearStamina)
		/// </summary>
		/// <returns>The modifier</returns>
		public override float GetEquipmentBlockStaminaModifier()
		{
			return(GearStamina((ItemDrop.ItemData.SharedData shared) => shared.m_blockStaminaModifier));
		}

		/// <summary>
		/// Adds up what the viking's gear does to the stamina a roll takes it (see GearStamina)
		/// </summary>
		/// <returns>The modifier</returns>
		public override float GetEquipmentDodgeStaminaModifier()
		{
			return(GearStamina((ItemDrop.ItemData.SharedData shared) => shared.m_dodgeStaminaModifier));
		}

		/// <summary>
		/// Adds up what the viking's gear does to the stamina running takes it (see GearStamina)
		/// </summary>
		/// <returns>The modifier</returns>
		public override float GetEquipmentRunStaminaModifier()
		{
			return(GearStamina((ItemDrop.ItemData.SharedData shared) => shared.m_runStaminaModifier));
		}

		/// <summary>
		/// Gets the world's rate of stamina use swimming, the way a player's goes by it - its rate for moving (see
		/// Player.OnSwimming) times its rate for all stamina use (see Player.UseStamina)
		/// </summary>
		/// <returns>The rate, 1 in a world with neither changed</returns>
		public static float SwimStaminaRate()
		{
			return(Game.m_moveStaminaRate * Game.m_staminaRate);
		}

		/// <summary>
		/// Checks whether this is the body of a PC or NPC Dvergr, who lives among the vikings but has no skills, stamina,
		/// rolls or armor, takes falls and critical hits as the game's Dvergr do and never gets cold
		/// </summary>
		/// <returns>True when it is</returns>
		public virtual bool IsVillageDvergr()
		{
			return(false);
		}

		/// <summary>
		/// Checks whether the viking takes fall damage the way a player does - every one but a PC or NPC Dvergr
		/// </summary>
		/// <returns>True when it does</returns>
		public virtual bool TakesFallDamage()
		{
			return(!IsVillageDvergr());
		}

		/// <summary>
		/// Checks whether swimming uses the viking's stamina and drowns it once it has none left, the way it does a
		/// player (see OnSwimming) - every one but a PC or NPC Dvergr, who has no stamina
		/// </summary>
		/// <returns>True when it does</returns>
		public virtual bool TiresSwimming()
		{
			return(!IsVillageDvergr());
		}

		/// <summary>
		/// Keeps the height the viking falls from at where it stands while another client owns it, since the game only
		/// follows it on the client that owns it - so a viking handed back to this client doesn't land from where it was
		/// when this client last had it - and on the client that owns it, holds it still when the piece it stands on
		/// unloads before it does (see UnloadHold)
		/// </summary>
		/// <param name="fixedDeltaTime">Seconds since the last physics update</param>
		public override void CustomFixedUpdate(float fixedDeltaTime)
		{
			if (Roll != null && m_nview != null && m_nview.IsValid() && m_nview.IsOwner())
			{
				Dodge.Update();
				Roll.Update();
			}
			base.CustomFixedUpdate(fixedDeltaTime);
			if (m_nview != null && m_nview.IsValid() && !m_nview.IsOwner())
			{
				m_maxAirAltitude = transform.position.y;
				unloadHold.Forget();
				Roll.Forget();
				Dodge.Forget();
				staminaLoaded = false;
			}
			else if (m_nview != null && m_nview.IsValid())
			{
				LoadStamina();
				RegainStamina(fixedDeltaTime);
				SaveStamina();
				Adrenaline.Update(fixedDeltaTime);
				unloadHold.Update();
				UpdateSleepingGear();
			}
		}

		/// <summary>
		/// The viking's stamina, or a negative number while it's full - kept on its owner
		/// </summary>
		private float stamina = -1f;

		/// <summary>
		/// Whether this client has read the stamina the viking's last owner saved since it took the viking over (see
		/// LoadStamina), whether the viking's ZDO holds its stamina, when it's next saved, in Time.time seconds, and how
		/// long between saves, in seconds
		/// </summary>
		private bool staminaLoaded;
		private bool staminaSaved;
		private float nextStaminaSave;
		private const float StaminaSaveInterval = 1f;

		/// <summary>
		/// The stamina a roll takes the viking, as last worked out, and when it's next worked out, in Time.time seconds
		/// </summary>
		private float rollCost;
		private float nextRollCost;

		/// <summary>
		/// When the viking last used stamina, in Time.time seconds, and how long it has been drowning since it last took
		/// damage for it
		/// </summary>
		private float staminaUsedAt;
		private float drownTimer;

		/// <summary>
		/// The most stamina the viking can have, as last worked out, and when it's next worked out, in Time.time seconds
		/// </summary>
		private float maxStamina;
		private float nextMaxStamina;

		/// <summary>
		/// Seconds between workings out of how much stamina the viking can have, which its food changes slowly
		/// </summary>
		private const float MaxStaminaInterval = 1f;

		/// <summary>
		/// Gets the stamina the viking's food gives it, on top of a player's base stamina
		/// </summary>
		/// <returns>The stamina - none for a viking that doesn't eat</returns>
		public virtual float FoodStamina()
		{
			return(0f);
		}

		/// <summary>
		/// Gets the most stamina the viking can have - a player's base stamina and what its food gives, the way a
		/// player's is (see Player.GetMaxStamina)
		/// </summary>
		/// <returns>The stamina</returns>
		public float MaxStamina()
		{
			if (Time.time >= nextMaxStamina)
			{
				nextMaxStamina = Time.time + MaxStaminaInterval;
				maxStamina = BoatRules.BaseStamina + FoodStamina();
			}
			return(maxStamina);
		}

		/// <summary>
		/// Gets the most stamina the viking can have (see MaxStamina), which the game's stamina meads go by for what they
		/// give as a share of it
		/// </summary>
		/// <returns>The stamina</returns>
		public override float GetMaxStamina()
		{
			return(MaxStamina());
		}

		/// <summary>
		/// Gives the viking stamina, up to the most it can have, the way the game gives a player theirs (see
		/// Player.AddStamina) - which is how a stamina mead's effect fills it
		/// </summary>
		/// <param name="v">The stamina to give</param>
		public override void AddStamina(float v)
		{
			if (stamina < 0f || v <= 0f)
			{
				return;
			}
			stamina += v;
			if (stamina >= MaxStamina())
			{
				stamina = -1f;
			}
		}

		/// <summary>
		/// Gets the stamina the viking has left
		/// </summary>
		/// <returns>The stamina</returns>
		public float Stamina()
		{
			return((stamina < 0f) ? MaxStamina() : Mathf.Min(stamina, MaxStamina()));
		}

		/// <summary>
		/// Gets the stamina the viking has left as this client knows it - on another client than its owner's, what its
		/// owner last saved in a fight (see SaveStamina), and full outside one
		/// </summary>
		/// <returns>The stamina</returns>
		public float KnownStamina()
		{
			if (m_nview.IsOwner())
			{
				return(Stamina());
			}
			float saved = m_nview.GetZDO().GetFloat(ZDOVars.s_stamina, -1f);
			return((saved < 0f) ? MaxStamina() : Mathf.Min(saved, MaxStamina()));
		}

		/// <summary>
		/// Checks whether the viking dodges in a fight, so it keeps a roll's worth of stamina back for it (see
		/// KeptStamina) - every one but a PC or NPC Dvergr
		/// </summary>
		/// <returns>True when it does</returns>
		public virtual bool Dodges()
		{
			return(!IsVillageDvergr());
		}

		/// <summary>
		/// Works out the stamina a roll takes the viking, the way the game does a player's (see
		/// Player.GetDodgeStaminaUse) - by its Dodge skill, gear, effects and the world's stamina rate
		/// </summary>
		/// <returns>The stamina</returns>
		public float RollCost()
		{
			if (Time.time >= nextRollCost)
			{
				nextRollCost = Time.time + MaxStaminaInterval;
				float cost = StaminaRules.RollCost * (1f - GetEquipmentMovementModifier() + GetEquipmentDodgeStaminaModifier());
				m_seman.ModifyDodgeStaminaUsage(cost, ref cost);
				rollCost = StaminaRules.Skilled(cost, GetSkillFactor(Skills.SkillType.Dodge)) * Game.m_staminaRate;
			}
			return(rollCost);
		}

		/// <summary>
		/// Takes the stamina of a roll from the viking (see RollCost), which nothing is kept back from
		/// </summary>
		public void SpendRoll()
		{
			stamina = Mathf.Max(0f, Stamina() - RollCost());
			staminaUsedAt = Time.time;
		}

		/// <summary>
		/// Checks whether the viking is rolling out of the way of an attack, on its owner, the way the game asks of a
		/// player
		/// </summary>
		/// <returns>True while it is</returns>
		public override bool InDodge()
		{
			return(base.InDodge() || (Roll != null && Roll.Rolling()));
		}

		/// <summary>
		/// Checks whether the viking's roll keeps it from being hit now, the way the game asks of a player - telling its
		/// owner when an attack passes it over for it, as the game tells a player (see RollHits)
		/// </summary>
		/// <returns>True while it does</returns>
		public override bool IsDodgeInvincible()
		{
			if (Roll == null || !Roll.Safe())
			{
				return(base.IsDodgeInvincible());
			}
			if (RollHits.Finding(out Character attacker, out bool shot))
			{
				Roll.NoteEvaded();
				if (TestLog.On)
				{
					FightLog.Dodge(this, attacker as Humanoid, shot);
				}
			}
			return(true);
		}

		/// <summary>
		/// Gets the stamina running, attacking and blocking leave the viking - a roll's worth while it's in danger, so it
		/// can still dodge
		/// </summary>
		/// <returns>The stamina, or 0 when it keeps none back</returns>
		private float KeptStamina()
		{
			return((Dodges() && viking != null && !viking.NoDangerNear()) ? RollCost() : 0f);
		}

		/// <summary>
		/// Uses the viking's stamina at the world's stamina rate, the way the game uses a player's (see
		/// Player.UseStamina) - the game calls it for attacks and blocks. The action goes ahead whatever it has left (see
		/// StaminaRules.Spent), since the game's HaveStamina says yes for anyone but a player, and one it has nothing to
		/// spend on doesn't hold back its stamina coming back, so fighting on while it's spent doesn't keep it that way.
		/// Nothing takes any from a PC or NPC Dvergr
		/// </summary>
		/// <param name="v">The stamina the action takes</param>
		public override void UseStamina(float v)
		{
			if (IsVillageDvergr() || float.IsNaN(v) || m_nview == null || !m_nview.IsValid() || !m_nview.IsOwner())
			{
				return;
			}
			float left = Stamina();
			float spent = StaminaRules.Spent(left, v * Game.m_staminaRate, KeptStamina());
			if (spent <= 0f)
			{
				return;
			}
			stamina = left - spent;
			staminaUsedAt = Time.time;
		}

		/// <summary>
		/// Uses the viking's stamina as it runs, the way the game does a player's (see Player.CheckRun) - by its Run
		/// skill, gear and effects - while it runs on with none left
		/// </summary>
		/// <param name="moveDir">Which way it's moving</param>
		/// <param name="dt">Seconds since the last physics update</param>
		/// <returns>True when it runs</returns>
		public override bool CheckRun(Vector3 moveDir, float dt)
		{
			if (!base.CheckRun(moveDir, dt))
			{
				return(false);
			}
			float drain = StaminaRules.Skilled(StaminaRules.RunDrain, GetSkillFactor(Skills.SkillType.Run));
			drain -= drain * GetEquipmentMovementModifier();
			drain += drain * GetEquipmentRunStaminaModifier();
			m_seman.ModifyRunStaminaDrain(drain, ref drain, moveDir);
			UseStamina(dt * drain * Game.m_moveStaminaRate);
			return(true);
		}

		/// <summary>
		/// Uses the stamina a full draw of the viking's bow or a reload of its crossbow takes a player, as it shoots (see
		/// Player.UpdateAttackBowDraw and Player.QueueReloadAction), since only a player draws and reloads
		/// </summary>
		private void UseShotStamina()
		{
			ItemDrop.ItemData weapon = GetCurrentWeapon();
			if (weapon == null)
			{
				return;
			}
			Attack attack = weapon.m_shared.m_attack;
			float skill = GetSkillFactor(weapon.m_shared.m_skillType);
			if (attack.m_bowDraw && attack.m_drawStaminaDrain > 0f)
			{
				float cost = StaminaRules.DrawCost(attack.m_drawStaminaDrain, attack.m_drawDurationMin, skill);
				cost += cost * GetEquipmentAttackStaminaModifier();
				m_seman.ModifyAttackStaminaUsage(cost, ref cost);
				UseStamina(cost);
			}
			else if (attack.m_requiresReload && attack.m_reloadStaminaDrain > 0f)
			{
				UseStamina(StaminaRules.ReloadCost(attack.m_reloadStaminaDrain, attack.m_reloadTime, skill));
			}
		}

		/// <summary>
		/// Checks whether the viking can parry - not with no stamina left, as a player can't
		/// </summary>
		/// <returns>True when it can</returns>
		public override bool MayParry()
		{
			return(Stamina() > 0f);
		}

		/// <summary>
		/// Takes up the stamina the viking's last owner saved in a fight, once each time this client takes the viking over
		/// </summary>
		private void LoadStamina()
		{
			if (staminaLoaded)
			{
				return;
			}
			staminaLoaded = true;
			stamina = m_nview.GetZDO().GetFloat(ZDOVars.s_stamina, -1f);
			staminaSaved = (stamina >= 0f);
		}

		/// <summary>
		/// Saves the viking's stamina to its ZDO every StaminaSaveInterval seconds while it's in danger, so another client
		/// taking it over in the middle of a fight goes on from it, and clears it once the danger is over. Counts how long
		/// vikings fight at each level of stamina for the test log
		/// </summary>
		private void SaveStamina()
		{
			if (Time.time < nextStaminaSave || viking == null)
			{
				return;
			}
			nextStaminaSave = Time.time + StaminaSaveInterval;
			bool danger = !viking.NoDangerNear();
			if (danger || staminaSaved)
			{
				float saved = (danger ? stamina : -1f);
				m_nview.GetZDO().Set(ZDOVars.s_stamina, saved);
				staminaSaved = (saved >= 0f);
			}
			BaseAI ai = GetBaseAI();
			if (TestLog.On && ai != null && ai.GetTargetCreature() != null)
			{
				float left = Stamina();
				string level = ((left <= 0f) ? "with none left" : ((left < RollCost()) ? "with less than a roll takes" : ((left < RollCost() + 1f) ? "down to a roll's worth" : "with stamina to spare")));
				TestLog.Count("Seconds Vikings fought, by stamina", level, StaminaSaveInterval);
			}
		}

		/// <summary>
		/// Checks whether the viking is drowning - in the water with no stamina left
		/// </summary>
		/// <returns>True while it is</returns>
		public bool Drowning()
		{
			return(IsSwimming() && Stamina() <= 0f);
		}

		/// <summary>
		/// Checks whether the viking may use its weapon's power attack in place of a normal blow
		/// </summary>
		/// <returns>True when it may</returns>
		protected virtual bool MayPowerAttack()
		{
			return(true);
		}

		/// <summary>
		/// Checks whether the viking makes a normal blow in place of its weapon's power attack to spare the trees and
		/// bushes around it
		/// </summary>
		/// <param name="target">The enemy it attacks</param>
		/// <returns>True when it does</returns>
		protected virtual bool SparesTrees(Character target)
		{
			return(false);
		}

		/// <summary>
		/// Checks whether the attack the viking has started still waits for its animation to begin, like a swing held up
		/// while its shield goes down (see SwingRules.AwaitsAnimation)
		/// </summary>
		/// <returns>True while it does</returns>
		public bool AwaitsSwing()
		{
			return(m_currentAttack != null && SwingRules.AwaitsAnimation(m_currentAttack.IsDone(), m_currentAttack.m_wasInAttack, m_currentAttack.m_time));
		}

		/// <summary>
		/// Makes the viking's blow at an enemy its weapon's power attack when that's a smart move (see
		/// VikingPowerAttacks.Uses) and it doesn't hold it back (see SparesTrees), and otherwise the blow it was asked for -
		/// neither while the last attack it started still waits for its animation (see AwaitsSwing)
		/// </summary>
		/// <param name="target">What it attacks, or null</param>
		/// <param name="secondaryAttack">Whether it's the weapon's secondary attack</param>
		/// <returns>Whether the attack started</returns>
		public override bool StartAttack(Character target, bool secondaryAttack)
		{
			if (AwaitsSwing())
			{
				return(false);
			}
			if (!secondaryAttack && MayPowerAttack() && PowerAttacks.Uses(target) && !SparesTrees(target) && Strike(target, true))
			{
				PowerAttacks.Made(target);
				return(true);
			}
			return(Strike(target, secondaryAttack));
		}

		/// <summary>
		/// Keeps the viking from attacking while it blocks (see VikingCore.HoldsSwing) or is about to roll (see
		/// VikingDodge.HoldsSwing), and while it swims with nothing under its feet, as players are kept from it, unless a
		/// mod lets players use their gear in water (see WaterTools) - and uses the stamina a shot takes as it shoots (see
		/// UseShotStamina)
		/// </summary>
		/// <param name="target">What it attacks, or null</param>
		/// <param name="secondaryAttack">Whether it's the weapon's secondary attack</param>
		/// <returns>Whether the attack started</returns>
		private bool Strike(Character target, bool secondaryAttack)
		{
			if (!WaterTools.MayUseGear(this) || (viking != null && viking.HoldsSwing(target)) || Dodge.HoldsSwing(target))
			{
				return(false);
			}
			bool started = base.StartAttack(target, secondaryAttack);
			if (started && !secondaryAttack)
			{
				UseShotStamina();
			}
			return(started);
		}

		/// <summary>
		/// Works out the stamina a second of swimming takes the viking, the way the game does a player's (see
		/// Player.OnSwimming) - by its Swim skill, gear and effects at the world's stamina rate
		/// </summary>
		/// <returns>The stamina</returns>
		public float SwimDrain()
		{
			float drain = BoatRules.SwimDrain(GetSkillFactor(Skills.SkillType.Swim));
			drain += drain * GetEquipmentSwimStaminaModifier();
			m_seman.ModifySwimStaminaUsage(drain, ref drain);
			return(drain * SwimStaminaRate());
		}

		/// <summary>
		/// When the viking next looks for a stamina mead to drink as it's about to drown, in Time.time seconds, and how
		/// long it waits between looks
		/// </summary>
		private float nextStaminaDrink;
		private const float StaminaDrinkInterval = 1f;

		/// <summary>
		/// Uses the viking's stamina as it swims and drowns it once it has none left, the way the game does a player's
		/// (see Player.OnSwimming) - stamina drains only while it swims somewhere (see SwimDrain), and with none left it
		/// loses a share of its max health every second (see BoatRules.DrownDamage) - unless it never tires swimming (see
		/// TiresSwimming). Just before its stamina runs out, it drinks a stamina mead when it has one (see
		/// VikingMeads.DrinkForStamina)
		/// </summary>
		/// <param name="targetVel">Where it's swimming to</param>
		/// <param name="dt">Seconds since the last physics update</param>
		public override void OnSwimming(Vector3 targetVel, float dt)
		{
			base.OnSwimming(targetVel, dt);
			if (!TiresSwimming())
			{
				return;
			}
			float drain = 0f;
			if (targetVel.magnitude > 0.1f)
			{
				drain = SwimDrain();
				stamina = Mathf.Max(0f, Stamina() - dt * drain);
				staminaUsedAt = Time.time;
			}
			if (Time.time >= nextStaminaDrink && MeadRules.AboutToDrown(Stamina(), drain))
			{
				nextStaminaDrink = Time.time + StaminaDrinkInterval;
				VikingMeads.DrinkForStamina(this, MaxStamina() - Stamina());
			}
			if (Stamina() > 0f)
			{
				return;
			}
			drownTimer += dt;
			if (drownTimer <= 1f)
			{
				return;
			}
			drownTimer = 0f;
			HitData hit = new HitData();
			hit.m_damage.m_damage = BoatRules.DrownDamage(GetMaxHealth());
			hit.m_point = GetCenterPoint();
			hit.m_dir = Vector3.down;
			hit.m_pushForce = 10f;
			hit.m_hitType = HitData.HitType.Drowning;
			Damage(hit);
		}

		/// <summary>
		/// Gives the viking its stamina back the way a player gets theirs (see Player.UpdateStats) - not while it's in the
		/// water off the ground, in the middle of an attack or a roll or carrying more than it can, slower while it blocks,
		/// and only StaminaRegenDelay seconds after it last used any, by its effects and the world's stamina regen rate
		/// </summary>
		/// <param name="dt">Seconds since the last physics update</param>
		private void RegainStamina(float dt)
		{
			if (stamina < 0f || (IsSwimming() && !IsOnGround()) || InAttack() || InDodge() || IsEncumbered() || Time.time - staminaUsedAt < BoatRules.StaminaRegenDelay)
			{
				return;
			}
			float max = MaxStamina();
			float multiplier = 1f;
			m_seman.ModifyStaminaRegen(ref multiplier);
			if (IsBlocking())
			{
				multiplier *= StaminaRules.BlockingRegen;
			}
			stamina += BoatRules.StaminaRegain(stamina, max) * multiplier * dt * Game.m_staminaRegenRate;
			if (stamina >= max)
			{
				stamina = -1f;
			}
		}

		/// <summary>
		/// Gets how far the viking has fallen as it touches the ground, measured the way the game measures a player's fall
		/// (see Character.UpdateGroundContact), before the game sets the height it fell from back to where it stands
		/// </summary>
		/// <returns>The height, in meters, or 0 when it isn't touching the ground or takes no fall damage</returns>
		public float LandingHeight()
		{
			if (!m_groundContact || !TakesFallDamage())
			{
				return(0f);
			}
			return(Mathf.Max(0f, m_maxAirAltitude - transform.position.y));
		}

		/// <summary>
		/// A fall the viking lands from, for the test log - how far it fell, where it left the ground and what it stood on
		/// there, how long the game counted it in the air, and what it landed on, with what it was doing as it landed,
		/// before the fall's hurt drops its job - its job, for the line and the totals, what last moved it, and whether it
		/// was running and climbing a slope (see VillageLife.NoteLanding)
		/// </summary>
		public struct Fall
		{
			public float Height;
			public Vector3 From;
			public Collider FromCollider;
			public float AirTime;
			public Collider LandedOn;
			public string Job;
			public string JobName;
			public string Mover;
			public bool Running;
			public bool Climbing;
		}

		/// <summary>
		/// The last fall the viking landed from that hurt it (see Land)
		/// </summary>
		public Fall LastFall;

		/// <summary>
		/// Gets the fall the viking lands from as it touches the ground (see LandingHeight) - with where it left the ground
		/// and what it stood on there, which the game keeps from its last touch of the ground until it sets them to where it
		/// lands, and how long it was counted in the air, which starts once it's off the ground for a moment, or as it jumps
		/// </summary>
		/// <returns>The fall, with a height of 0 when it isn't landing from one</returns>
		public Fall Falling()
		{
			Fall fall = new Fall();
			fall.Height = LandingHeight();
			if (fall.Height > 0f)
			{
				fall.From = m_lastGroundPoint;
				fall.FromCollider = m_lastGroundCollider;
				fall.AirTime = m_fallTimer;
			}
			return(fall);
		}

		/// <summary>
		/// Works out how much a fall would hurt the viking, the way the game works out a player's (see
		/// Character.UpdateGroundContact) - by the fall's height, less what its effects take off it, like a feather cape's
		/// </summary>
		/// <param name="height">How far it falls, in meters</param>
		/// <returns>The damage before its armor, or 0 when the fall doesn't hurt it</returns>
		public float FallDamage(float height)
		{
			if (!TakesFallDamage())
			{
				return(0f);
			}
			float damage = VikingBodyRules.FallDamage(height);
			if (damage <= 0f)
			{
				return(0f);
			}
			m_seman.ModifyFallDamage(damage, ref damage);
			return(Mathf.Max(0f, damage));
		}

		/// <summary>
		/// Hurts the viking for a fall the way the game hurts a player - by the fall's height, less what its effects take
		/// off it (see FallDamage) - through its armor (see VikingArmorPatch),
		/// keeping the fall as LastFall, with what it landed on and what it was doing, for the test log's line about it
		/// (see TestLog.OnHit)
		/// </summary>
		/// <param name="fall">The fall, from Falling as it touched the ground</param>
		public void Land(Fall fall)
		{
			float damage = FallDamage(fall.Height);
			if (damage <= 0f)
			{
				return;
			}
			fall.LandedOn = m_lastGroundCollider;
			fall.Running = IsRunning();
			// Noted before the hit, which drops its job for being hurt
			if (TryGetComponent(out VillageLife life))
			{
				life.NoteLanding(ref fall);
			}
			LastFall = fall;
			HitData hit = new HitData();
			hit.m_damage.m_damage = damage;
			hit.m_point = m_lastGroundPoint;
			hit.m_dir = m_lastGroundNormal;
			hit.m_hitType = HitData.HitType.Fall;
			Damage(hit);
		}

		/// <summary>
		/// Shows the viking with her hands empty while she casts a spell (see VillageLife.UpdateIceSpells), with what she
		/// holds on her back, or puts it back in her hands
		/// </summary>
		/// <param name="free">True to empty her hands</param>
		public void FreeHands(bool free)
		{
			if (handsFree == free)
			{
				return;
			}
			handsFree = free;
			if (m_visEquipment != null && m_nview != null && m_nview.IsValid() && m_nview.IsOwner())
			{
				SetupVisEquipment(m_visEquipment, false);
			}
		}

		/// <summary>
		/// Checks whether the viking is asleep, lying in bed
		/// </summary>
		/// <returns>True when it is</returns>
		protected virtual bool IsAsleep()
		{
			return(VikingPoses.SettledDown(this, out bool lying) && lying);
		}

		/// <summary>
		/// Hides the weapon and shield on the viking's back as it falls asleep, and shows them again as it gets up - on its
		/// owner, whose equipment visuals every client shows
		/// </summary>
		private void UpdateSleepingGear()
		{
			bool asleep = IsAsleep();
			if (asleep == gearHidden || m_visEquipment == null)
			{
				return;
			}
			gearHidden = asleep;
			SetupVisEquipment(m_visEquipment, false);
		}

		/// <summary>
		/// Shows the viking's equipment, with the weapon and shield it has sheathed on its back, which the game only shows
		/// for a player - or while her hands are empty for a spell (see FreeHands), what she holds on her back instead, or
		/// while it sleeps, nothing on its back (see UpdateSleepingGear)
		/// </summary>
		/// <param name="visEq">Its equipment visuals</param>
		/// <param name="isRagdoll">Whether they're its corpse's</param>
		public override void SetupVisEquipment(VisEquipment visEq, bool isRagdoll)
		{
			base.SetupVisEquipment(visEq, isRagdoll);
			if (isRagdoll || visEq == null)
			{
				return;
			}
			ItemDrop.ItemData left = m_hiddenLeftItem;
			ItemDrop.ItemData right = m_hiddenRightItem;
			if (handsFree)
			{
				left = ((m_leftItem != null) ? m_leftItem : left);
				right = ((m_rightItem != null) ? m_rightItem : right);
				visEq.SetLeftItem(0, 0, 0);
				visEq.SetRightItem(0, 0);
			}
			if (gearHidden)
			{
				left = null;
				right = null;
			}
			visEq.SetLeftBackItem((left != null && left.m_dropPrefab != null) ? left.m_dropPrefab.name.GetStableHashCode() : 0, ((left != null) ? left.m_variant : 0), ((left != null) ? left.m_quality : 0));
			visEq.SetRightBackItem((right != null && right.m_dropPrefab != null) ? right.m_dropPrefab.name.GetStableHashCode() : 0, ((right != null) ? right.m_quality : 0));
		}

		/// <summary>
		/// Gets the viking's name as the local player knows it - the name a player gave it once it knows them, or else
		/// plain Viking with "(?)" after it while it doesn't, until it greets them or they talk to it - with "(Villager)"
		/// after an NPC viking's that isn't traveling or a city's in NPCColor, a city's viking's mark after its name - the
		/// Jarl's, its profession once it knows them, or "(Townsfolk)" (see CityFolk.NameMark) - "(Traveler)" after a
		/// traveler's in TravelerColor and "(Guard)" after a merchant's guard's in MerchantColor, once it knows them,
		/// "(Trader)" after a merchant's in MerchantColor, always, so "Viking (?) (Trader)" to a player it doesn't know,
		/// "(Envoy)" after a Dvergr envoy's while it's in a city (see Envoy.CityNameMark), and the short name of what it's
		/// doing on a line under it in JobColor, like "cook", once it knows them, while it's within JobReach of the local
		/// player (see VillageLife.JobLabel). In debug mode, the traveler's or guard's mark and the short name whether it
		/// knows them or not, and while it's within JobReach, under the short name, a city
		/// viking's profession and what its schedule has it doing, and all of what it's doing - wherever its name shows:
		/// its hover text, the health bar over it (see VikingHudName), and other mods' markers that read its name
		/// </summary>
		/// <returns>Its name</returns>
		public override string GetHoverName()
		{
			string name = KnownName();
			bool debug = (Player.m_debugMode && viking != null);
			Player local = Player.m_localPlayer;
			bool near = (local != null && Vector3.Distance(local.transform.position, transform.position) <= JobReach);
			bool traveler = Traveler.Is(this);
			ZDO zdo = ((m_nview != null && m_nview.IsValid()) ? m_nview.GetZDO() : null);
			bool npc = VikingCore.IsNPCViking(this);
			if (CityFolk.IsJarl(zdo) || CityFolk.IsTownsfolk(zdo))
			{
				string mark = CityFolk.NameMark(CityFolk.IsJarl(zdo), CityFolk.IsTownsfolk(zdo), npc, (debug || !Stranger()), CityProfessions.OwnOf(zdo));
				if (mark.Length > 0)
				{
					name += " " + mark;
				}
			}
			else if (npc && !traveler)
			{
				name += " <color=" + NPCColor + ">" + NPCMark + "</color>";
			}
			bool merchant = Merchant.IsMerchant(this);
			if (traveler && (merchant || debug || !Stranger()))
			{
				bool party = Merchant.InParty(this);
				string mark = (party ? (merchant ? MerchantMark : GuardMark) : TravelerMark);
				name += " <color=" + (party ? MerchantColor : TravelerColor) + ">" + mark + "</color>";
			}
			string envoy = Envoy.CityNameMark(this);
			if (envoy.Length > 0)
			{
				name += " " + envoy;
			}
			string label = ((zdo != null && near && (debug || !Stranger())) ? zdo.GetString(VillageLife.JobLabelKey, "") : "");
			if (label.Length > 0)
			{
				name += "\n<color=" + JobColor + ">" + label + "</color>";
			}
			if (!debug || !near)
			{
				return(name);
			}
			string job = viking.DebugJob();
			CityProfessions.Profession profession = CityProfessions.OwnOf(zdo);
			if (profession != CityProfessions.Profession.None && CitySchedule.Now(zdo, out CitySchedule.Activity activity))
			{
				string shift = ((profession == CityProfessions.Profession.Watch || CityProfessions.Of(zdo) == CityProfessions.Profession.Watch) ? ", " + CityProfessions.ShiftOf(zdo) + " shift" : "");
				CityProfessions.Profession standIn = CityStandIns.Of(zdo);
				string standing = ((standIn != CityProfessions.Profession.None) ? ", standing in as " + CityProfessions.Name(standIn) : "");
				job = CityProfessions.Name(profession) + shift + standing + " - " + activity + (string.IsNullOrEmpty(job) ? "" : "\n" + job);
			}
			return(string.IsNullOrEmpty(job) ? name : name + "\n<color=" + JobColor + ">" + job + "</color>");
		}

		/// <summary>
		/// Gets the viking's name as the local player knows it - the name a player gave it once it knows them, or else
		/// plain Viking with "(?)" after it while it doesn't - without what it's doing, which shows under it in debug mode
		/// (see GetHoverName)
		/// </summary>
		/// <returns>Its name</returns>
		public string KnownName()
		{
			string given = ShownName();
			if (given.Length > 0)
			{
				return(given);
			}
			string name = base.GetHoverName();
			return(Stranger() ? name + " <color=" + JobColor + ">" + StrangerMark + "</color>" : name);
		}

		/// <summary>
		/// Gets a viking's name as the local player knows it (see KnownName), for messages about it
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>Its name</returns>
		public static string NameOf(Character viking)
		{
			return((viking is LivingVikingBody body) ? body.KnownName() : viking.GetHoverName());
		}

		/// <summary>
		/// Checks whether the viking doesn't know the local player yet - hasn't greeted them, been talked to or been named
		/// by them
		/// </summary>
		/// <returns>True when it doesn't, false when it does or there's no local player</returns>
		public bool Stranger()
		{
			Player player = Player.m_localPlayer;
			return(player != null && !VikingSpeech.Knows(this, player.GetPlayerID()));
		}

		/// <summary>
		/// Gets the name a player gave the viking, as the local player may see it - only once the viking knows them
		/// </summary>
		/// <returns>The name, or "" when it has none or doesn't know the local player</returns>
		public string ShownName()
		{
			return(Stranger() ? "" : VikingNames.Get(this));
		}

		/// <summary>
		/// Leaves the debug summary off the hover text while the viking's inventory is open, which shows it beside it (see
		/// VikingInventoryDebug), so it isn't shown twice
		/// </summary>
		/// <returns>True when the hover text shows it</returns>
		protected override bool HoverShowsSummary()
		{
			return(VikingInventory.OpenViking() != this);
		}
	}
}
