using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeping the village's lights burning (see LightFuelJob), and adding torches along a path that has none (see
	/// LightBuildJob) - see VillageLighting
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// On a PC viking, until when in ZNet time ticks it's fueling the village's lights, and until when it's adding a
		/// torch, so only one viking does each at once (see VikingsPerJob)
		/// </summary>
		internal static readonly int LightFuelKey = "kriona.VikingVillages.vikingFuelingLights".GetStableHashCode();
		internal static readonly int LightBuildKey = "kriona.VikingVillages.vikingAddingLights".GetStableHashCode();

		/// <summary>
		/// The most fuel a viking takes from a chest for the village's lights at once, and the most it puts on them in one
		/// job
		/// </summary>
		private const int LightFuelCarry = 20;
		private const int LightFuelMax = 40;

		/// <summary>
		/// How near a light a viking walks to fuel it, fueling it as soon as it reaches it on the way (see WalkToReach), in
		/// meters
		/// </summary>
		private const float LightFuelReach = 1.5f;

		/// <summary>
		/// Finds the village's light work - fueling its lights that have burnt down (see LightFuelJob), then adding a torch
		/// along a path that has none (see LightBuildJob)
		/// </summary>
		/// <param name="missing">Set to what the work is short of, like resin, when there's work but not what it takes, or
		/// null</param>
		/// <returns>The job, or null when there's none, or not what it takes</returns>
		private Job FindLightWork(out string missing)
		{
			Job fuel = FindLightFuelWork(out missing);
			if (fuel != null || missing != null)
			{
				return(fuel);
			}
			return(FindLightBuildWork(out missing));
		}

		/// <summary>
		/// Finds the job that gets what the village's light work is short of, like a hunt for greylings or greydwarfs for
		/// their resin (see GatherFor) - out of resin, the village also sends a quest for it (see VillageLighting.WantsResin)
		/// </summary>
		/// <returns>The job, or null when there's none</returns>
		private Job FindLightSupplyWork()
		{
			FindLightWork(out string missing);
			return(GatherFor(missing));
		}

		/// <summary>
		/// Lists the village's lights to fuel by hand - those that have burnt down to half (see VillageLighting.Low), but
		/// for those filled from the chests (see FilledFromChests)
		/// </summary>
		/// <returns>The lights</returns>
		private List<Fireplace> LightsToFuel()
		{
			List<Fireplace> low = VillageLighting.NeedingFuel(village);
			low.RemoveAll((Fireplace light) => FilledFromChests(light));
			return(low);
		}

		/// <summary>
		/// Finds the village's lights to fuel - when one has burnt down to half and isn't filled from the chests (see
		/// LightsToFuel), no other viking is fueling them, and its fuel is carried or in the village's chests
		/// </summary>
		/// <param name="missing">Set to the fuel when a light needs it and there's none, or null</param>
		/// <returns>The job, or null when there's none</returns>
		private Job FindLightFuelWork(out string missing)
		{
			missing = null;
			if (OtherDoing(LightFuelKey))
			{
				return(null);
			}
			Fireplace nearest = Nearest(LightsToFuel());
			string fuel = VillageLighting.FuelOf(nearest);
			if (fuel == null)
			{
				return(null);
			}
			if (CarriedCraft(fuel) <= 0 && ChestWithCraft(fuel) == null)
			{
				missing = fuel;
				return(null);
			}
			return(new LightFuelJob(this, fuel));
		}

		/// <summary>
		/// Finds the light nearest the viking
		/// </summary>
		/// <param name="found">The lights</param>
		/// <returns>The nearest, or null when there are none</returns>
		private Fireplace Nearest(List<Fireplace> found)
		{
			Fireplace nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Fireplace light in found)
			{
				float distance = Utils.DistanceXZ(light.transform.position, transform.position);
				if (distance < nearestDistance)
				{
					nearest = light;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Finds a torch for the viking to add by the door of one of the village's houses that has no light, or else along
		/// one of its paths that runs far from every light (see VillageLighting.FindUnlitSpot) - when it has a hammer that
		/// works (see HasHammer), no other viking is adding one, what it takes besides wood is carried or in the village's
		/// chests, and there's wood it can get
		/// </summary>
		/// <param name="missing">Set to what the torch takes besides wood when there's none, or null</param>
		/// <returns>The job, or null when there's none</returns>
		private Job FindLightBuildWork(out string missing)
		{
			missing = null;
			if (!HasHammer() || OtherDoing(LightBuildKey))
			{
				return(null);
			}
			string prefab = VillageLighting.TorchPrefab(VillageCooking.GameBiomeAt(village.Farm));
			if (!VillageLighting.Cost(prefab, out int wood, out List<KeyValuePair<string, int>> others))
			{
				return(null);
			}
			if (!VillageLighting.FindUnlitSpot(village, out Vector3 spot) || Warded(spot))
			{
				return(null);
			}
			foreach (KeyValuePair<string, int> other in others)
			{
				if (CarriedCraft(other.Key) < other.Value && ChestWithCraft(other.Key) == null)
				{
					missing = other.Key;
					return(null);
				}
			}
			if (Time.time < noWoodUntil && CarriedWood() < wood && FindWoodChest() == null)
			{
				return(null);
			}
			return(new LightBuildJob(this, prefab, spot, wood, others));
		}

		/// <summary>
		/// Uses up what the viking carries for crafting of an item
		/// </summary>
		/// <param name="name">The item's prefab name</param>
		/// <param name="count">How many</param>
		/// <returns>False when it carries fewer, which uses none</returns>
		private bool UseCarriedCraft(string name, int count)
		{
			if (CarriedCraft(name) < count)
			{
				return(false);
			}
			Inventory inventory = humanoid.GetInventory();
			int left = count;
			foreach (ItemDrop.ItemData item in inventory.m_inventory.FindAll((ItemDrop.ItemData carried) => IsCarriedFor(carried, CarryCraft) && carried.m_dropPrefab != null && carried.m_dropPrefab.name == name))
			{
				if (left <= 0)
				{
					break;
				}
				int used = Mathf.Min(left, item.m_stack);
				inventory.RemoveItem(item, used);
				left -= used;
			}
			return(true);
		}

		/// <summary>
		/// Getting an item from the village's chests for a job, step by step - walking to the nearest chest holding it,
		/// opening it and taking as many as the job needs and the viking can carry, to carry for crafting
		/// </summary>
		private class CraftFetch
		{
			private readonly VillageLife life;
			private readonly bool laden;
			private Container chest;
			private float takeAt = -1f;

			/// <summary>
			/// Starts getting items for a viking
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="overload">True to take all the job needs however laden that leaves the viking</param>
			public CraftFetch(VillageLife owner, bool overload = false)
			{
				life = owner;
				laden = overload;
			}

			/// <summary>
			/// Walks to the nearest chest holding the item and takes it - giving up when no chest holds it any more
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="name">The item's prefab name</param>
			/// <param name="needed">How many more the job needs</param>
			/// <returns>True when there's none to be had, which ends the job</returns>
			public bool Tick(float dt, string name, int needed)
			{
				if (chest == null || !life.Usable(chest))
				{
					chest = life.ChestWithCraft(name);
					takeAt = -1f;
					if (chest == null)
					{
						return(true);
					}
				}
				if (!life.AtChest(chest))
				{
					life.GoToChest(dt, chest);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(chest.m_nview);
						chest = null;
					}
					return(false);
				}
				if (takeAt < 0f)
				{
					life.Face(chest.transform.position);
					VikingPoses.Interact(life.humanoid);
					life.ShowChestOpen(chest);
					takeAt = Time.time + ReachTime;
					return(false);
				}
				if (Time.time < takeAt)
				{
					return(false);
				}
				// A chest it took nothing from - no room to carry it, say - is left alone for a while
				if (life.TakeCraft(chest, name, needed, laden) <= 0)
				{
					life.Avoid(chest.m_nview);
				}
				chest = null;
				takeAt = -1f;
				return(false);
			}
		}

		/// <summary>
		/// Fueling the village's lights - taking their fuel from the village's chests, enough for those that have burnt
		/// down, then walking to each, nearest first, and adding it a piece at a time until it's full, while the fuel
		/// lasts, switching one that was put out, like a resin candle, back on (see VillageLighting.SwitchOn). One viking
		/// fuels the lights at a time, and what it carries back is put away
		/// </summary>
		private class LightFuelJob : Job
		{
			private readonly string fuel;
			private readonly CraftFetch fetch;
			private Fireplace light;
			private float addAt = -1f;
			private int added;
			private float nextRenew;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="fuelItem">The fuel's prefab name - those lights burning it are the ones fueled</param>
			public LightFuelJob(VillageLife owner, string fuelItem) : base(owner)
			{
				fuel = fuelItem;
				fetch = new CraftFetch(owner);
			}

			/// <summary>
			/// Marks the viking as fueling the lights, so no other viking starts
			/// </summary>
			public override void Begin()
			{
				life.SetDoing(LightFuelKey, true);
				nextRenew = Time.time + ClaimRenew;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return("Fuel lights with " + fuel + ((light != null) ? ", " + Utils.DistanceXZ(light.transform.position, life.transform.position).ToString("F1") + "m from the next" : "") + ", " + added + " added");
			}

			/// <summary>
			/// Gets the fuel, then fills each light that has burnt down
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once none needs fuel, it has added LightFuelMax, there's no fuel left to get, or it can't get
			/// to a light</returns>
			public override bool Tick(float dt)
			{
				if (Time.time >= nextRenew)
				{
					nextRenew = Time.time + ClaimRenew;
					life.SetDoing(LightFuelKey, true);
				}
				if (added >= LightFuelMax)
				{
					return(true);
				}
				// Once it starts on a light it fills it, and then goes on to the next that has burnt down
				if (light == null || VillageLighting.FuelWanted(light) <= 0)
				{
					addAt = -1f;
					light = life.Nearest(life.LightsToFuel().FindAll((Fireplace low) => VillageLighting.FuelOf(low) == fuel));
					if (light == null)
					{
						return(true);
					}
				}
				if (life.CarriedCraft(fuel) <= 0)
				{
					int wanted = 0;
					foreach (Fireplace low in life.LightsToFuel())
					{
						wanted += ((VillageLighting.FuelOf(low) == fuel) ? VillageLighting.FuelWanted(low) : 0);
					}
					return(fetch.Tick(dt, fuel, Mathf.Clamp(wanted, 1, LightFuelCarry)));
				}
				if (addAt >= 0f)
				{
					if (Time.time < addAt)
					{
						return(false);
					}
					addAt = -1f;
					int adding = QuickFill.PerReach(life.CarriedCraft(fuel), Mathf.Min(VillageLighting.FuelWanted(light), LightFuelMax - added), QuickFill.Installed());
					if (adding > 0 && light.m_nview != null && light.m_nview.IsValid() && life.UseCarriedCraft(fuel, adding))
					{
						for (int i = 0; i < adding; i++)
						{
							light.m_nview.InvokeRPC("RPC_AddFuel");
						}
						if (VillageLighting.SwitchOn(light))
						{
							TestLog.Count("Work done", "lights switched back on");
						}
						added += adding;
						Worked();
						TestLog.Count("Work done", "fuel put on lights", adding);
					}
					return(false);
				}
				if (!life.WalkToReach(dt, light.gameObject, light.transform.position, LightFuelReach))
				{
					return(life.moveFailed);
				}
				life.Face(light.transform.position);
				VikingPoses.Interact(life.humanoid);
				addAt = Time.time + 0.8f;
				return(false);
			}

			/// <summary>
			/// Lets go of its mark as the one fueling the lights, and carries what fuel it has left back to a chest
			/// </summary>
			public override void End()
			{
				life.SetDoing(LightFuelKey, false);
				life.ReturnCraft();
			}
		}

		/// <summary>
		/// Adding a torch along a path that has none - getting what it takes besides wood from the village's chests, then
		/// its wood, walking to the torch's spot beside the path and hammering it together, using them up. One viking adds
		/// a torch at a time, by day
		/// </summary>
		private class LightBuildJob : Job
		{
			private readonly string prefab;
			private readonly Vector3 spot;
			private readonly int wood;
			private readonly List<KeyValuePair<string, int>> others;
			private readonly CraftFetch fetch;
			private readonly HammerWork work;
			private WoodRun run;
			private float nextRenew;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="torch">The torch's prefab</param>
			/// <param name="where">Where it goes, on the ground</param>
			/// <param name="woodCost">The wood it takes</param>
			/// <param name="rest">The rest it takes, by prefab</param>
			public LightBuildJob(VillageLife owner, string torch, Vector3 where, int woodCost, List<KeyValuePair<string, int>> rest) : base(owner)
			{
				prefab = torch;
				spot = where;
				wood = woodCost;
				others = rest;
				fetch = new CraftFetch(owner);
				work = new HammerWork(owner, RebuildSwings);
			}

			/// <summary>
			/// Marks the viking as adding a torch, so no other viking starts one
			/// </summary>
			public override void Begin()
			{
				life.SetDoing(LightBuildKey, true);
				nextRenew = Time.time + ClaimRenew;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return("Add a " + prefab + " at " + Coords.Of(spot) + ", " + Utils.DistanceXZ(spot, life.transform.position).ToString("F1") + "m off");
			}

			/// <summary>
			/// Gets what the torch takes, then builds it
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's built, or it can't be - what it takes is gone, there's no room left, or it's
			/// dusk</returns>
			public override bool Tick(float dt)
			{
				if (IsNight() || IsDusk())
				{
					return(true);
				}
				if (Time.time >= nextRenew)
				{
					nextRenew = Time.time + ClaimRenew;
					life.SetDoing(LightBuildKey, true);
				}
				foreach (KeyValuePair<string, int> other in others)
				{
					int shortBy = other.Value - life.CarriedCraft(other.Key);
					if (shortBy > 0)
					{
						return(fetch.Tick(dt, other.Key, shortBy));
					}
				}
				if (!life.HaveWood(wood, ref run, dt, out bool done))
				{
					return(done);
				}
				if (!work.Tick(dt, spot))
				{
					if (life.moveFailed)
					{
						life.moveFailed = false;
						return(true);
					}
					return(false);
				}
				// Someone may have built or dropped something there while it was getting what it takes
				if (VillageLighting.HasRoom(life.village, spot) && life.CarriedWood() >= wood && !others.Exists((KeyValuePair<string, int> other) => life.CarriedCraft(other.Key) < other.Value))
				{
					foreach (KeyValuePair<string, int> other in others)
					{
						life.UseCarriedCraft(other.Key, other.Value);
					}
					life.UseWood(wood);
					VillageLighting.BuildTorch(life.village, prefab, spot);
					TestLog.Count("Work done", "torches added");
				}
				return(true);
			}

			/// <summary>
			/// Checks whether the wood the viking is after lies outside the village
			/// </summary>
			/// <returns>True when it does</returns>
			public override bool Outing()
			{
				return(run != null && run.Outing());
			}

			/// <summary>
			/// Lets go of the wood it was after and its mark as the one adding a torch, and carries what it has left for the
			/// torch back to a chest
			/// </summary>
			public override void End()
			{
				if (run != null)
				{
					run.Release();
				}
				life.SetDoing(LightBuildKey, false);
				life.ReturnCraft();
			}
		}
	}
}
