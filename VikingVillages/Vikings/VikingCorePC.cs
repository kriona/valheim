using Kriona.Shared;
using UnityEngine;
using VikingVillages;

namespace Kriona.Vikings
{
	/// <summary>
	/// What only a PC viking's core does - its prefab and its life in its village, how its gear is rolled, its
	/// skills rising with its rest and showing as it reaches a new level, the health its food gives it, and its paths
	/// around danger
	/// </summary>
	internal partial class VikingCore
	{
		/// <summary>
		/// The torch a PC viking carries at night, which it starts with one of unless it starts with a dverger circlet
		/// (see Generate)
		/// </summary>
		private const string TorchPrefab = "Torch";

		/// <summary>
		/// Builds the PC viking's prefab, in the dvergr's faction
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <returns>The prefab, or null when the player's or draugr's prefab is missing</returns>
		private static partial GameObject BuildOwnPrefab(ZNetScene scene)
		{
			return(BuildPrefab<PCVikingBody, PCVikingAI>(scene, PCPrefabName, Character.Faction.Dverger, FinishPC));
		}

		/// <summary>
		/// Sets up what only a PC viking's prefab has - provoked like the dvergr, by a player hurting it or another
		/// viking near it, quiet, wary of lava, and posing as it goes about its life (see VikingPoses)
		/// </summary>
		/// <param name="viking">The prefab</param>
		/// <param name="ai">Its AI</param>
		private static void FinishPC(GameObject viking, MonsterAI ai)
		{
			// A PC viking doesn't groan like the draugr its AI comes from
			ai.m_aggravatable = true;
			ai.m_idleSound = new EffectList();
			ai.m_alertedEffects = new EffectList();
			// It keeps off lava (see DangerousGround) - fleeing it, never fleeing onto it, and leaving alone an enemy
			// standing over it
			ai.m_avoidLava = true;
			ai.m_avoidLavaFlee = true;
			ai.m_fleeInLava = true;
			ai.m_skipLavaTargets = true;
			VikingPoses.AddTo(viking);
		}

		/// <summary>
		/// Checks whether a PC viking dying on this client will rise as a zombie, which only Zombie Apocalypse decides
		/// </summary>
		/// <param name="dying">The viking</param>
		/// <returns>True when it will</returns>
		public static partial bool Rises(Character dying)
		{
			return(ZombieLink.Rises(dying));
		}

		/// <summary>
		/// Checks whether a PC viking wears its armor the way a player does, which it does, so its armor reduces
		/// poison, fire and spirit damage too
		/// </summary>
		/// <returns>True</returns>
		public static partial bool WearsArmorLikePlayer()
		{
			return(true);
		}

		/// <summary>
		/// Gets how many rows the viking's inventory has - more with the pockets Haldor sells (see VikingUpgrades)
		/// </summary>
		/// <returns>The rows, or the game's usual number before its data is read</returns>
		public int InventoryRows()
		{
			return((GetData() != null) ? data.Height : VikingUpgrades.PlainRows);
		}

		/// <summary>
		/// Gives the viking the pockets a quest bought from Haldor, a row more in its inventory, when it can take them -
		/// wider pockets with none yet, deeper ones with wider ones (see VikingUpgrades.CanTakePockets) - saving its rows
		/// with its data, where every client and a zombie viking risen from it read them
		/// </summary>
		/// <param name="kind">The quest, to buy wider or deeper pockets</param>
		/// <returns>True when it took them</returns>
		public bool TakePockets(QuestKind kind)
		{
			if (GetData() == null || !VikingUpgrades.CanTakePockets(kind, data.Height))
			{
				return(false);
			}
			data.Height++;
			nview.GetZDO().Set(DataKey, data.ToBytes());
			Inventory inventory = humanoid.GetInventory();
			inventory.m_height = data.Height;
			inventory.Changed();
			return(true);
		}

		/// <summary>
		/// Gives the PC or NPC viking its life in its village, or a dvergr viking its life with the dvergr
		/// </summary>
		partial void AddParts()
		{
			if (GetComponent<DvergrVikingBody>() != null)
			{
				gameObject.AddComponent<DvergrLife>();
				return;
			}
			life = gameObject.AddComponent<VillageLife>();
		}

		/// <summary>
		/// Rolls a new PC viking's look, health, skill, power, gear, trinket (see AdrenalineTrinkets.Give), hammer (see
		/// VikingHammers.Give) and food (see
		/// VikingStartFood) for its village's biome (see
		/// VillageCooking.BiomeAt), or a traveler's for the biome it comes from (see Traveler), with a name no viking of
		/// the village it visits goes by, wherever around the village it appears - or out in the wild with no village, the
		/// biome where it stands worked out the same way, or the biome vv_spawnviking spawned it for (see
		/// VikingSpawnCommand.BiomeFor) - as a woman or a man to suit a name it was given before it was rolled (see VikingNames.PresetFirst), and names
		/// it, with the looks its name comes with (see StyleAfterName), and a city's with its profession's gear (see
		/// CityGear) - or an NPC viking's (see GenerateNPC), a dvergr viking's for the Mistlands (see GenerateDvergr) or a
		/// PC or NPC Dvergr's (see GeneratePCDvergr and GenerateNPCDvergr)
		/// </summary>
		private partial void Generate()
		{
			if (IsDvergrViking(humanoid))
			{
				GenerateDvergr();
				return;
			}
			if (IsVillageDvergr(humanoid))
			{
				if (IsNPCViking(humanoid))
				{
					GenerateNPCDvergr();
				}
				else
				{
					GeneratePCDvergr();
				}
				return;
			}
			// A PC or NPC viking just rolled up shares out its village's trinkets once it has loaded (see ShareTrinkets)
			justRolled = true;
			if (IsNPCViking(humanoid))
			{
				GenerateNPC();
				return;
			}
			// A traveler is of the biome it comes from rather than the village it visits
			bool traveler = Traveler.Is(nview.GetZDO());
			int index = (traveler ? Mathf.Clamp(nview.GetZDO().GetInt(Traveler.OriginKey, 0), 0, VikingGear.Biomes.Length - 1) : VillageCooking.BiomeAt(VillageFarm()));
			// One spawned with vv_spawnviking is of the biome it was spawned for
			index = VikingSpawnCommand.BiomeFor(nview.GetZDO(), index);
			VikingData rolled = VikingGear.RollData(index);
			// One of its village's first vikings named before it's rolled is a woman or a man to suit the name
			int model = VikingNames.PresetModel(nview.GetZDO());
			if (model >= 0 && model != rolled.Model)
			{
				VikingGear.SetModel(rolled, model);
			}
			// The harder its biome, the likelier it has bought Haldor's wider and deeper pockets, a row more each
			// A city's PC viking comes with its profession's gear (see CityGear)
			CityProfessions.Profession profession = CityProfessions.OwnOf(nview.GetZDO());
			rolled.Height = CityGear.RowsFor(profession, VikingUpgrades.PCRows(index, Random.value));
			// A PC viking has kept its armor and weapon in repair, all of it from its own biome, and one coming to a
			// village where no viking has a ranged weapon has one
			bool needsRanged = (!traveler && nview.GetZDO().GetBool(NeedsRangedKey));
			Arms arms = VikingGear.PCArms(index, needsRanged, Random.value);
			// One its village doesn't need a bow from may be a mage, by its profession in a city - one of a city's Watch
			// was marked as a mage or not along with its shift (see CityProfessions.Assign)
			bool rollsMage = (!needsRanged && profession != CityProfessions.Profession.Watch && CityGear.MayBeMage(profession));
			if (nview.GetZDO().GetBool(BecomesMageKey) || (rollsMage && VikingGear.PCMage(index, Random.value)))
			{
				arms = Arms.Magic;
			}
			Inventory gear = VikingGear.RollLoadout(index, humanoid.GetLevel(), rolled, true, arms, true, true);
			// With Zombie Apocalypse, from the Mountains on, its weapons may be silver-lined and its bow come with silver
			// arrows
			VikingSilver.Arm(gear, index);
			// With its skills and gear rolled, it may wear the trinket it prefers by them, more often the harder its biome
			AdrenalineTrinkets.Give(gear, rolled, index);
			// It starts with a hammer by its biome's odds, and always when no viking of its village has one
			VikingHammers.Give(nview.GetZDO(), gear, index, Random.value);
			// It starts with a torch of its own for the night, or a dverger circlet, more often the harder its biome - a
			// city's always with a circlet, and its Jarl with the Midsummer Crown too
			CityGear.AddLight(gear, CityGear.LightFor(profession, false, VikingGear.PCCirclet(index, Random.value)), profession, TorchPrefab);
			// A city's wears a linen cape in its colors, and a Woodcutter carries an axe of their own
			CityGear.AddCape(gear, profession, VillageFarm(), nview.GetZDO().m_uid.GetHashCode());
			CityGear.AddAxe(gear, profession);
			// A viking of the Mistlands wears a wisp light against the mist
			if (VikingGear.PCWisp(index))
			{
				VikingGear.AddWisp(gear);
			}
			// And the likelier it has a strength belt, which goes in the same slot as a wisp light - so a viking of the
			// Mistlands keeps its belt in its pack, and wears it for a quest that leaves the mist (see
			// VikingUpgrades.QuestCarryBonus)
			if (VikingUpgrades.PCBelt(index, Random.value))
			{
				ItemDrop.ItemData belt = gear.AddItem(VikingUpgrades.BeltPrefab, 1, 1, 0, 0L, "", false);
				if (belt != null && !VikingGear.PCWisp(index))
				{
					belt.m_equipped = true;
				}
			}
			// It's named for whether it's a woman or a man - model 1 is a woman's - before its looks are saved, since some
			// names come with looks of their own
			ZDO zdo = nview.GetZDO();
			// It has eaten before it comes, and carries more for later - a traveler enough for its long road, and a
			// merchant's guard, who stays only the day, as much as any viking
			if (traveler)
			{
				bool party = Merchant.InParty(zdo);
				VikingStartFood.Give(zdo, gear, index, (party ? VikingStartFood.CarriedMin : Traveler.FoodMin), (party ? VikingStartFood.CarriedMax : Traveler.FoodMax), arms == Arms.Magic);
				VikingNames.GiveTravelerName(zdo, rolled, Traveler.HostOf(zdo));
			}
			else
			{
				VikingStartFood.Give(zdo, gear, index, VikingStartFood.CarriedMin, VikingStartFood.CarriedMax, arms == Arms.Magic);
				VikingNames.GiveName(zdo, rolled, false);
			}
			StyleAfterName(zdo, rolled);
			SaveGenerated(rolled, gear);
			if (TestLog.On)
			{
				Plugin.Log.LogInfo("New viking: " + TestLog.Name(humanoid) + ", rolled up for the " + VikingGear.Biomes[index].Biome + (zdo.GetBool(NeedsRangedKey) ? " with a ranged weapon, since the village had none" : ""));
			}
		}

		/// <summary>
		/// Gives a viking being rolled the looks its name comes with - an Elsa (see VikingNames.IsElsa) wears the game's
		/// Long Braid, with the blondest hair a viking is rolled with, and an Anna (see VikingNames.IsAnna) its Twin
		/// Braids, with red hair - and an Elsa Elemental Magic of her biome's range for the spells she casts, even as an
		/// NPC viking (see VikingBodyRules.ElsaMagic)
		/// </summary>
		/// <param name="zdo">Its ZDO, with the name it was given</param>
		/// <param name="rolled">Its data, not saved yet</param>
		private static void StyleAfterName(ZDO zdo, VikingData rolled)
		{
			VikingNames.ReadRaw(zdo, out string name, out string _);
			if (VikingNames.IsElsa(name))
			{
				rolled.Hair = VikingGear.LongBraidHair;
				VikingGear.MakeBlondest(rolled);
				BiomeGear gear = VikingGear.Get(rolled.Biome);
				int magic = (int)Skills.SkillType.ElementalMagic;
				rolled.Skills.TryGetValue(magic, out float level);
				rolled.Skills[magic] = VikingBodyRules.ElsaMagic(level, gear.SkillMin, gear.SkillMax, Random.value);
			}
			else if (VikingNames.IsAnna(name))
			{
				rolled.Hair = VikingGear.TwinBraidsHair;
				VikingGear.MakeRedhead(rolled);
			}
		}

		/// <summary>
		/// Finds where the farm of the PC viking's village stands - the one it belongs to, or else the nearest to it,
		/// for one spawned with its village that hasn't been taken in yet
		/// </summary>
		/// <returns>Where the farm stands, or where the viking stands when there's none</returns>
		private Vector3 VillageFarm()
		{
			Vector3 farm = nview.GetZDO().GetVec3(Village.VillageKey, Vector3.zero);
			if (farm != Vector3.zero)
			{
				return(farm);
			}
			ZDO generator = VillageRespawn.FindGenerator(transform.position);
			return((generator != null) ? generator.GetPosition() : transform.position);
		}

		/// <summary>
		/// Has a city viking keep its linen cape in its city's colors rather than take up a better cape (see
		/// CityGear.KeepsCape)
		/// </summary>
		/// <param name="type">The slot's item type</param>
		/// <param name="worn">What it wears there, or null</param>
		/// <param name="keeps">Set to true to keep it</param>
		partial void KeepsWorn(ItemDrop.ItemData.ItemType type, ItemDrop.ItemData worn, ref bool keeps)
		{
			if (type == ItemDrop.ItemData.ItemType.Shoulder && nview != null && nview.IsValid() && CityGear.KeepsCape(CityProfessions.OwnOf(nview.GetZDO()), worn))
			{
				keeps = true;
			}
		}

		/// <summary>
		/// Calls a piece of a viking's gear worn out when it's worn below the share it's repaired at and no station its
		/// village counts on repairs it (see VillageLife.IsWornOut), so it gives it up for one it can keep repaired - the
		/// workbench and forge only, for a viking with no village life
		/// </summary>
		/// <param name="item">The piece</param>
		/// <param name="wornOut">Set to true when it's worn out</param>
		partial void WornOut(ItemDrop.ItemData item, ref bool wornOut)
		{
			VillageLife villageLife = (life as VillageLife);
			if ((villageLife != null) ? villageLife.IsWornOut(item) : VillageLife.IsWornOut(item, null))
			{
				wornOut = true;
			}
		}

		/// <summary>
		/// Has a viking hang on to its own hammer when it lightens its load, since it builds and repairs with it (see
		/// VikingHammers), and a city's Woodcutter its own axe (see CityGear.KeepsAxe)
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="keeps">Set to true to keep it</param>
		partial void KeepsTool(ItemDrop.ItemData item, ref bool keeps)
		{
			if (VikingHammers.IsHammer(item) && !VikingItems.IsProp(item))
			{
				keeps = true;
			}
			else if (CityGear.Chops(item) && nview != null && nview.IsValid() && CityGear.KeepsAxe(CityProfessions.OwnOf(nview.GetZDO())))
			{
				keeps = true;
			}
		}

		/// <summary>
		/// Keeps an NPC viking other than a city's Jarl from taking up a dverger circlet, which it never has (see
		/// CityGear.WantsCirclet)
		/// </summary>
		/// <param name="wants">Whether it would take one up, set to false to keep it from it</param>
		partial void WantsCirclet(ref bool wants)
		{
			ZDO zdo = ((nview != null && nview.IsValid()) ? nview.GetZDO() : null);
			if (!CityGear.WantsCirclet(IsNPCViking(humanoid), CityProfessions.OwnOf(zdo)))
			{
				wants = false;
			}
		}

		/// <summary>
		/// Raises the PC or NPC viking's skills faster while it's rested, the way a player's do
		/// </summary>
		/// <param name="skill">The skill</param>
		/// <param name="multiplier">How much it rises, changed here</param>
		partial void ModifySkillGain(Skills.SkillType skill, ref float multiplier)
		{
			if (humanoid is PlayerLikeVikingBody body)
			{
				body.Rest.ModifyRaiseSkill(skill, ref multiplier);
			}
		}

		/// <summary>
		/// Glows around the PC viking's head on every client as it reaches a new level, the way a player does, and
		/// has it say so, noting when for its village life (see VillageLife.NoteLevelUp)
		/// </summary>
		/// <param name="skill">The skill</param>
		/// <param name="raised">Its new level</param>
		partial void OnLevelUp(Skills.SkillType skill, float raised)
		{
			VillageSignals.SendEffect(VillageSignals.LevelUpEffect, humanoid.GetZDOID());
			VikingSpeech.Proud(humanoid, skill, Mathf.FloorToInt(raised));
			if (life is VillageLife own)
			{
				own.NoteLevelUp();
			}
		}

		/// <summary>
		/// Sets the PC or NPC viking's max health from what it has eaten (see VikingFood.MaxHealth) - a
		/// dvergr viking's is its biome's and its stars', the same as a zombie viking of the world's
		/// </summary>
		/// <param name="health">Its max health, set here</param>
		partial void PCMaxHealth(ref float health)
		{
			if (humanoid is PlayerLikeVikingBody body && IsPlayerLikeViking(humanoid))
			{
				health = body.Food.MaxHealth();
			}
		}

		/// <summary>
		/// Drops a dying viking's things on the bank of a city's moat when it dies over the moat or near the edge of a
		/// bank (see CityMoat.OffLip), so they don't roll into the moat, where no viking goes after them - or
		/// on a harbor's deck when it dies at its edge (see HarborEdge.OffEdge)
		/// </summary>
		/// <param name="spot">Where they're dropped, set here</param>
		partial void DropSpot(ref Vector3 spot)
		{
			if (HarborEdge.OffEdge(spot, out Vector3 deck))
			{
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Death drop: " + TestLog.Name(humanoid) + " died at " + Coords.Of(spot) + ", by the edge of a harbor's decks, so its things are dropped on the deck at " + Coords.Of(deck));
					TestLog.Count("City", "Dead vikings' things dropped on a harbor's deck");
				}
				spot = deck;
				return;
			}
			if (!CityMoat.OffLip(spot, out Vector3 bank))
			{
				return;
			}
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Death drop: " + TestLog.Name(humanoid) + " died at " + Coords.Of(spot) + ", by the edge of a city's moat, so its things are dropped on the bank at " + Coords.Of(bank));
				TestLog.Count("City", "Dead vikings' things dropped on the moat's bank");
			}
			spot = bank;
		}

		/// <summary>
		/// Marks what a dying viking has as kept, so neither it nor the zombie it rises as leaves it behind (see NoLoot) -
		/// all but what came from players (see NoLoot.IsGiven)
		/// </summary>
		public void KeepItems()
		{
			if (!loaded)
			{
				Load();
			}
			if (!loaded)
			{
				return;
			}
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (NoLoot.IsGiven(item))
				{
					continue;
				}
				item.m_customData.Remove(VikingItems.CarryKey);
				item.m_customData[KeptKey] = "1";
			}
		}

		/// <summary>
		/// Has a dying viking who leaves no tombstone - a PC or NPC Dvergr or a dvergr viking - drop what came from players
		/// (see NoLoot.IsGiven) on the ground with what it carries for its village, and its tools (see PCDvergr.IsTool)
		/// when it leaves those - but nothing marked as kept (see KeepItems)
		/// </summary>
		/// <param name="tools">Whether it drops its tools</param>
		public void DropDvergrThings(bool tools)
		{
			if (!loaded)
			{
				Load();
			}
			if (!loaded)
			{
				return;
			}
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (!IsKept(item) && !VikingItems.IsProp(item) && (NoLoot.IsGiven(item) || (tools && PCDvergr.IsTool(item))))
				{
					item.m_equipped = false;
					item.m_customData[VikingItems.CarryKey] = "dropped";
				}
			}
		}

		/// <summary>
		/// Adds the PC viking's ID (see VikingIdentity) and door line (see VikingDoors.DebugLine) to its debug summary
		/// </summary>
		/// <param name="text">The summary so far</param>
		partial void AddDebugLines(System.Text.StringBuilder text)
		{
			string id = ((humanoid.m_nview != null) ? VikingIdentity.Get(humanoid.m_nview.GetZDO()) : "");
			text.Append("ID: " + ((id.Length > 0) ? id : "none yet") + "\n");
			text.Append(VikingDoors.DebugLine(humanoid));
		}

		/// <summary>
		/// Names the PC viking for the log by the name its village knows it by (see VikingNames)
		/// </summary>
		/// <param name="label">Set to its name</param>
		partial void NameForLog(ref string label)
		{
			label = TestLog.Label(humanoid);
		}

		/// <summary>
		/// Has the PC viking keep out of the water while it has an enemy or is hunting and isn't on fire - its paths
		/// leave the water out, so a chase into it ends at the shore and a hunter shoots prey in the water, like a leech,
		/// from the bank - and walk the usual paths otherwise, which in a village are the ones kept off roofs (see
		/// AvoidsRoofs)
		/// </summary>
		public void UpdatePathing()
		{
			if (ai == null)
			{
				return;
			}
			// A viking on fire runs for the water, even in a fight (see VillageLife.UpdateDousing)
			bool burning = humanoid.GetSEMan().HaveStatusEffect(SEMan.s_statusEffectBurning);
			bool ashore = (ai.GetTargetCreature() != null || (life != null && life.Hunting()));
			ai.m_pathAgentType = ((ashore && !burning) ? Pathfinding.AgentType.HumanoidAvoidWater : Pathfinding.AgentType.Humanoid);
		}

		/// <summary>
		/// Checks whether the PC viking keeps off roofs - in a village, unless it's in a fight, as it only walks over a
		/// roof to get at an enemy: it has a target, is wary (see IVikingLife.IsWary) or has a deathsquito after it. Being
		/// alerted or hurt a moment ago with no enemy to fight doesn't take it onto a roof. A city's vikings walk its
		/// roofs like any other ground, since a city's roofs can't be walked onto from the ground the way a village's can
		/// </summary>
		/// <returns>True when it does</returns>
		public bool AvoidsRoofs()
		{
			return(!Fighting() && !(life is VillageLife own && own.OfCity()));
		}

		/// <summary>
		/// Checks whether the PC viking is in a fight - it has a target, is wary (see IVikingLife.IsWary) or has a
		/// deathsquito after it
		/// </summary>
		/// <returns>True when it is</returns>
		private bool Fighting()
		{
			return((life != null && life.IsWary()) || diver != null || (ai != null && ai.GetTargetCreature() != null));
		}

		/// <summary>
		/// Checks whether the PC viking has no danger near - not alerted, without a target, not hurt in the last few
		/// seconds, not waiting for a corpse to rise and with no deathsquito after it
		/// </summary>
		/// <returns>True when it has none</returns>
		public bool NoDangerNear()
		{
			return(!InDanger());
		}

		/// <summary>
		/// Gets the navmesh areas the PC viking's paths leave out - always the lava, the boiling sea (see
		/// DangerousGround), a city's moat (see CityMoat) and a harbor's deep water unless it's boarding or getting off a
		/// boat there or swimming out of it (see HarborEdge), the ground stakes hit (see StakeSafety) and the ground in a
		/// fire's flames (see NavmeshRoofs.FireArea) unless it stands in one of those two already, so it can walk out,
		/// and roofs while it keeps off them (see AvoidsRoofs)
		/// </summary>
		/// <remarks>
		/// The barrier over a moat moves a viking off it at once (see CityMoatBarrierPatch), so its paths never need to
		/// cross the moat. Where the ground past the moat lies level with its floor, a viking walking along the far side
		/// stands beside the moat's navmesh, and letting the moat in there would send its paths across the floor
		/// </remarks>
		/// <returns>The areas, as a navmesh area mask</returns>
		public int AvoidedAreas()
		{
			int hazards = (1 << StakeSafety.StakeArea) | (1 << NavmeshRoofs.FireArea);
			if (ai != null)
			{
				hazards &= ~NavmeshRoofs.AreasUnder(transform.position, ai.m_pathAgentType, hazards);
			}
			bool boarding = (CalmWater.Any && HarborEdge.KeepingOf(humanoid) != HarborEdge.Keeping.Held && CalmWater.Near(transform.position, 0f));
			return(DangerousGround.AreaMask | (1 << CityMoat.MoatArea) | (boarding ? 0 : (1 << HarborEdge.WaterArea)) | hazards | (AvoidsRoofs() ? (1 << NavmeshRoofs.RoofArea) : 0));
		}
	}
}
