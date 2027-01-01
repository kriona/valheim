using System.Collections.Generic;
using TorchChores.Config;
using UnityEngine;

namespace TorchChores.Fuel
{
	/// <summary>
	/// Something fuel chests fill - how it holds its fuel, which fuels it takes and how the game adds them, each kind in
	/// its own class
	/// </summary>
	internal abstract class FuelTarget
	{
		/// <summary>
		/// The fire, shield generator, ballista or hot tub, which Unity makes equal to null once it's destroyed
		/// </summary>
		public readonly MonoBehaviour Source;

		/// <summary>
		/// The target's ZNetView
		/// </summary>
		public readonly ZNetView View;

		/// <summary>
		/// Makes the target
		/// </summary>
		/// <param name="source">The fire, shield generator, ballista or hot tub</param>
		/// <param name="view">Its ZNetView</param>
		protected FuelTarget(MonoBehaviour source, ZNetView view)
		{
			Source = source;
			View = view;
		}

		/// <summary>
		/// Whether the config file lets fuel chests fill the target and it takes fuel - only asked with a valid View
		/// </summary>
		/// <returns>True when it can be filled</returns>
		public abstract bool IsFilled();

		/// <summary>
		/// Works out how many whole pieces of fuel fit in the target
		/// </summary>
		/// <returns>The number of pieces</returns>
		public abstract int Space();

		/// <summary>
		/// Adds the fuels the target takes to a list, the first choice first
		/// </summary>
		/// <param name="fuels">The list</param>
		public abstract void AddFuels(List<ItemDrop> fuels);

		/// <summary>
		/// How long a piece of fuel lasts in the target, for a chest's daily use (see FuelUse)
		/// </summary>
		/// <returns>The seconds, or 0 when it isn't burning or doesn't burn fuel over time</returns>
		public virtual float SecondsPerFuel()
		{
			return(0f);
		}

		/// <summary>
		/// The name its component gives it, for a target with no piece
		/// </summary>
		/// <returns>The name, as a token the game translates</returns>
		protected abstract string OwnName();

		/// <summary>
		/// Adds fuel to the target when the local player owns it
		/// </summary>
		/// <param name="fuel">The fuel</param>
		/// <param name="amount">Pieces of it</param>
		protected abstract void AddHere(ItemDrop fuel, int amount);

		/// <summary>
		/// Hands fuel to the target's owner in another game, through the game's own RPC
		/// </summary>
		/// <param name="fuel">The fuel</param>
		/// <param name="amount">Pieces of it</param>
		protected abstract void SendToOwner(ItemDrop fuel, int amount);

		/// <summary>
		/// Adds fuel to the target through its owner
		/// </summary>
		/// <param name="fuel">The fuel</param>
		/// <param name="amount">Pieces of it taken from the chests</param>
		public void AddFuel(ItemDrop fuel, int amount)
		{
			if (View.IsOwner())
			{
				AddHere(fuel, amount);
			}
			else
			{
				SendToOwner(fuel, amount);
			}
		}

		/// <summary>
		/// Gets the name of the target's piece
		/// </summary>
		/// <returns>The name, as a token the game translates</returns>
		public string Name()
		{
			Piece piece = Source.GetComponentInParent<Piece>();
			return((piece != null) ? piece.m_name : OwnName());
		}

		/// <summary>
		/// Plays a target's fuel-added effects where it stands, when Fill Effects is on
		/// </summary>
		/// <param name="effects">The effects</param>
		protected void PlayEffects(EffectList effects)
		{
			if (FuelConfig.FillEffects)
			{
				effects.Create(Source.transform.position, Source.transform.rotation, Source.transform);
			}
		}
	}

	/// <summary>
	/// A fire, as its line in the config file allows
	/// </summary>
	internal class FireTarget : FuelTarget
	{
		private readonly Fireplace fire;

		/// <summary>
		/// Makes the target
		/// </summary>
		/// <param name="source">The fire</param>
		public FireTarget(Fireplace source) : base(source, source.m_nview)
		{
			fire = source;
		}

		/// <inheritdoc/>
		public override bool IsFilled()
		{
			return(Refuel.TakesFuel(fire) && FuelConfig.ShouldFill(View.GetZDO().GetPrefab()));
		}

		/// <inheritdoc/>
		public override int Space()
		{
			return(FuelMath.Space(View.GetZDO().GetFloat(ZDOVars.s_fuel), fire.m_maxFuel));
		}

		/// <inheritdoc/>
		public override void AddFuels(List<ItemDrop> fuels)
		{
			fuels.Add(fire.m_fuelItem);
		}

		/// <summary>
		/// How long a piece of fuel lasts, the way Fireplace.UpdateFireplace burns it, in a fire that's switched on
		/// </summary>
		/// <returns>The seconds, or 0 when the fire is switched off</returns>
		public override float SecondsPerFuel()
		{
			return((View.GetZDO().GetInt(ZDOVars.s_state, 1) == 1) ? fire.m_secPerFuel : 0f);
		}

		/// <inheritdoc/>
		protected override string OwnName()
		{
			return(fire.m_name);
		}

		/// <summary>
		/// Adds the fuel through the fire's own RPC_AddFuelAmount, which plays its effects - or with Fill Effects off, the
		/// way that RPC does without them
		/// </summary>
		/// <param name="fuel">The fuel</param>
		/// <param name="amount">Pieces of it</param>
		protected override void AddHere(ItemDrop fuel, int amount)
		{
			if (FuelConfig.FillEffects)
			{
				SendToOwner(fuel, amount);
				return;
			}
			ZDO zdo = View.GetZDO();
			zdo.Set(ZDOVars.s_fuel, Mathf.Clamp(zdo.GetFloat(ZDOVars.s_fuel) + amount, 0f, fire.m_maxFuel));
			fire.UpdateState();
		}

		/// <inheritdoc/>
		protected override void SendToOwner(ItemDrop fuel, int amount)
		{
			View.InvokeRPC("RPC_AddFuelAmount", (float)amount);
		}
	}

	/// <summary>
	/// A shield generator, while Fill Shield Generators is on - it takes any of several fuels, and the Charred's take none
	/// </summary>
	internal class ShieldTarget : FuelTarget
	{
		private readonly ShieldGenerator shield;

		/// <summary>
		/// Makes the target
		/// </summary>
		/// <param name="source">The shield generator</param>
		public ShieldTarget(ShieldGenerator source) : base(source, source.m_nview)
		{
			shield = source;
		}

		/// <inheritdoc/>
		public override bool IsFilled()
		{
			return(FuelConfig.FillShields && shield.m_fuelItems.Count > 0);
		}

		/// <inheritdoc/>
		public override int Space()
		{
			return(FuelMath.Space(shield.GetFuel(), shield.m_maxFuel));
		}

		/// <inheritdoc/>
		public override void AddFuels(List<ItemDrop> fuels)
		{
			fuels.AddRange(shield.m_fuelItems);
		}

		/// <inheritdoc/>
		protected override string OwnName()
		{
			return(shield.m_name);
		}

		/// <inheritdoc/>
		protected override void AddHere(ItemDrop fuel, int amount)
		{
			shield.SetFuel(shield.GetFuel() + amount);
			PlayEffects(shield.m_fuelAddedEffects);
		}

		/// <summary>
		/// Hands the fuel over a piece at a time, all the generator's RPC_AddFuel takes
		/// </summary>
		/// <param name="fuel">The fuel</param>
		/// <param name="amount">Pieces of it</param>
		protected override void SendToOwner(ItemDrop fuel, int amount)
		{
			for (int i = 0; i < amount; i++)
			{
				View.InvokeRPC("RPC_AddFuel");
			}
		}
	}

	/// <summary>
	/// A ballista a player built, while Fill Ballistas is on. One with bolts left takes only more of the same, the way the
	/// game loads it, and an empty one the kind it last held, or else the first of the others a chest has
	/// </summary>
	internal class BallistaTarget : FuelTarget
	{
		private readonly Turret turret;
		private readonly Piece piece;

		/// <summary>
		/// Makes the target
		/// </summary>
		/// <param name="source">The ballista</param>
		public BallistaTarget(Turret source) : base(source, source.m_nview)
		{
			turret = source;
			piece = source.GetComponent<Piece>();
		}

		/// <summary>
		/// Whether Fill Ballistas is on and a player built the ballista - the Fulings' shoot players and take the same bolts
		/// </summary>
		/// <returns>True when it can be filled</returns>
		public override bool IsFilled()
		{
			return(FuelConfig.FillBallistas && turret.m_maxAmmo > 0 && piece != null && piece.IsPlacedByPlayer());
		}

		/// <inheritdoc/>
		public override int Space()
		{
			return(FuelMath.Space(turret.GetAmmo(), turret.m_maxAmmo));
		}

		/// <inheritdoc/>
		public override void AddFuels(List<ItemDrop> fuels)
		{
			string held = turret.GetAmmoType();
			List<string> kinds = new List<string>();
			foreach (Turret.AmmoType kind in turret.m_allowedAmmo)
			{
				kinds.Add((kind.m_ammo != null) ? kind.m_ammo.name : "");
			}
			foreach (int index in BoltOrder(kinds, held, turret.GetAmmo() > 0))
			{
				fuels.Add(turret.m_allowedAmmo[index].m_ammo);
			}
		}

		/// <summary>
		/// Picks the kinds of bolt a ballista takes, the first choice first - only the kind it holds while it has any left,
		/// and otherwise the kind it last held, then the others in the game's order
		/// </summary>
		/// <param name="kinds">The prefab names of the kinds it can fire, blank for one that's missing</param>
		/// <param name="held">The prefab name of the kind it holds or last held, or blank when it never held any</param>
		/// <param name="loaded">Whether it has any left</param>
		/// <returns>The indexes of the kinds</returns>
		internal static List<int> BoltOrder(List<string> kinds, string held, bool loaded)
		{
			List<int> order = new List<int>();
			for (int index = 0; index < kinds.Count; index++)
			{
				if (kinds[index] == "")
				{
					continue;
				}
				if (kinds[index] == held)
				{
					order.Insert(0, index);
				}
				else if (!loaded)
				{
					order.Add(index);
				}
			}
			return(order);
		}

		/// <inheritdoc/>
		protected override string OwnName()
		{
			return(turret.m_name);
		}

		/// <summary>
		/// Loads the bolts at once, the way Turret.RPC_AddAmmo loads one
		/// </summary>
		/// <param name="fuel">The bolts' kind</param>
		/// <param name="amount">How many</param>
		protected override void AddHere(ItemDrop fuel, int amount)
		{
			ZDO zdo = View.GetZDO();
			zdo.Set(ZDOVars.s_ammo, turret.GetAmmo() + amount);
			zdo.Set(ZDOVars.s_ammoType, fuel.name);
			if (FuelConfig.FillEffects)
			{
				turret.m_addAmmoEffect.Create(turret.m_turretBody.transform.position, turret.m_turretBody.transform.rotation);
			}
			turret.UpdateVisualBolt();
		}

		/// <summary>
		/// Hands the bolts over one at a time, all the ballista's RPC_AddAmmo takes
		/// </summary>
		/// <param name="fuel">The bolts' kind</param>
		/// <param name="amount">How many</param>
		protected override void SendToOwner(ItemDrop fuel, int amount)
		{
			for (int i = 0; i < amount; i++)
			{
				View.InvokeRPC("RPC_AddAmmo", fuel.name);
			}
		}
	}

	/// <summary>
	/// A hot tub, while Fill Hot Tubs is on - the game makes one a Smelter that burns fuel and makes nothing
	/// </summary>
	internal class HotTubTarget : FuelTarget
	{
		private readonly Smelter tub;

		/// <summary>
		/// Makes the target
		/// </summary>
		/// <param name="source">The hot tub</param>
		public HotTubTarget(Smelter source) : base(source, source.m_nview)
		{
			tub = source;
		}

		/// <summary>
		/// Whether a Smelter is a hot tub rather than a station that makes something, like a smelter or windmill
		/// </summary>
		/// <param name="smelter">The Smelter</param>
		/// <returns>True for a hot tub</returns>
		public static bool IsHotTub(Smelter smelter)
		{
			return(smelter.m_fuelItem != null && BurnsOnly(smelter.m_maxFuel, smelter.m_maxOre, smelter.m_conversion.Count));
		}

		/// <summary>
		/// Whether a Smelter with a fuel only burns it
		/// </summary>
		/// <param name="maxFuel">The most fuel it holds</param>
		/// <param name="maxOre">The most ore, or anything else it works on, it holds</param>
		/// <param name="conversions">How many things it can make</param>
		/// <returns>True when it takes fuel and makes nothing</returns>
		internal static bool BurnsOnly(int maxFuel, int maxOre, int conversions)
		{
			return(maxFuel > 0 && maxOre == 0 && conversions == 0);
		}

		/// <inheritdoc/>
		public override bool IsFilled()
		{
			return(FuelConfig.FillHotTubs);
		}

		/// <inheritdoc/>
		public override int Space()
		{
			return(FuelMath.Space(tub.GetFuel(), tub.m_maxFuel));
		}

		/// <inheritdoc/>
		public override void AddFuels(List<ItemDrop> fuels)
		{
			fuels.Add(tub.m_fuelItem);
		}

		/// <summary>
		/// How long a piece of fuel lasts, the way Smelter.UpdateSmelter burns it
		/// </summary>
		/// <returns>The seconds</returns>
		public override float SecondsPerFuel()
		{
			return((tub.m_fuelPerProduct > 0) ? tub.m_secPerProduct / tub.m_fuelPerProduct : 0f);
		}

		/// <inheritdoc/>
		protected override string OwnName()
		{
			return(tub.m_name);
		}

		/// <inheritdoc/>
		protected override void AddHere(ItemDrop fuel, int amount)
		{
			tub.SetFuel(tub.GetFuel() + amount);
			PlayEffects(tub.m_fuelAddedEffects);
		}

		/// <summary>
		/// Hands the fuel over a piece at a time, all the hot tub's RPC_AddFuel takes
		/// </summary>
		/// <param name="fuel">The fuel</param>
		/// <param name="amount">Pieces of it</param>
		protected override void SendToOwner(ItemDrop fuel, int amount)
		{
			for (int i = 0; i < amount; i++)
			{
				View.InvokeRPC("RPC_AddFuel");
			}
		}
	}
}
