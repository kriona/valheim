using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TorchChores.Config;
using UnityEngine;

namespace TorchChores.Fuel
{
	/// <summary>
	/// How much fuel the fires and hot tubs a fuel chest fills burn in a game day, for its hover text - every loaded one
	/// that takes fuel, is switched on and is filled under the config file, counted for the fuel chest it would take its
	/// fuel from (see Supplier), each burning one unit every so many seconds of the game's clock (see
	/// FuelTarget.SecondsPerFuel)
	/// </summary>
	internal static class FuelUse
	{
		/// <summary>
		/// How long a game day is when there's no EnvMan to ask, in seconds - 30 minutes, as the game sets it
		/// </summary>
		private const long DefaultDayLength = 1800L;

		/// <summary>
		/// Seconds the hovered chest's line is kept before it's worked out again, since the hover text is built every
		/// frame and the line looks through every loaded fire and fuel chest
		/// </summary>
		private const float RefreshInterval = 1f;

		/// <summary>
		/// The chest the line was last worked out for, when, as a Time.time value, and the line
		/// </summary>
		private static Container keptChest;
		private static float keptAt;
		private static string keptLine = "";

		/// <summary>
		/// Builds the hover line saying how much of each fuel the fires a fuel chest fills burn in a game day, from the
		/// last one when it's recent
		/// </summary>
		/// <param name="chest">The fuel chest being hovered</param>
		/// <returns>The line, like "\nDaily: Wood x10, Resin x3.6", or "" when it fills no fire</returns>
		public static string DailyLine(Container chest)
		{
			if (chest == keptChest && Time.time - keptAt < RefreshInterval)
			{
				return(keptLine);
			}
			keptChest = chest;
			keptAt = Time.time;
			keptLine = Format(Daily(chest));
			return(keptLine);
		}

		/// <summary>
		/// Adds up how much of each fuel the loaded fires a fuel chest would fill burn in a game day
		/// </summary>
		/// <param name="chest">The fuel chest</param>
		/// <returns>Each fuel's name with the units burned</returns>
		private static Dictionary<string, float> Daily(Container chest)
		{
			Dictionary<string, float> daily = new Dictionary<string, float>();
			List<Container> fuelChests = FuelChest.Loaded.Where(found => found != null && FuelChest.IsFuelChest(found)).ToList();
			long dayLength = ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : DefaultDayLength);
			float range = FuelConfig.Range;
			float rangeSquared = ((range > 0f) ? range * range : float.PositiveInfinity);
			List<ItemDrop> fuels = new List<ItemDrop>();
			foreach (FuelTarget fire in Refuel.Targets)
			{
				if (fire.Source == null || fire.View == null || !fire.View.IsValid() || !fire.IsFilled())
				{
					continue;
				}
				float secondsPerFuel = fire.SecondsPerFuel();
				if (secondsPerFuel <= 0f)
				{
					continue;
				}
				// What burns over time takes a single fuel
				fuels.Clear();
				fire.AddFuels(fuels);
				string fuelName = fuels[0].m_itemData.m_shared.m_name;
				Vector3 position = fire.Source.transform.position;
				List<float> distances = fuelChests.Select(found => (found.transform.position - position).sqrMagnitude).ToList();
				List<bool> holding = fuelChests.Select(found => found.GetInventory().CountItems(fuelName) > 0).ToList();
				int supplier = Supplier(distances, holding, rangeSquared);
				if (supplier < 0 || fuelChests[supplier] != chest)
				{
					continue;
				}
				string name = ((Localization.instance != null) ? Localization.instance.Localize(fuelName) : fuelName);
				daily.TryGetValue(name, out float units);
				daily[name] = units + PerDay(secondsPerFuel, dayLength);
			}
			return(daily);
		}

		/// <summary>
		/// Picks the fuel chest a fire takes its fuel from - the nearest in range holding its fuel, the way Refuel fills
		/// it, or the nearest in range when none holds any, which it would take from once stocked
		/// </summary>
		/// <param name="distancesSquared">Each fuel chest's squared distance from the fire</param>
		/// <param name="holding">Whether each fuel chest holds the fire's fuel</param>
		/// <param name="rangeSquared">The squared range a fuel chest reaches</param>
		/// <returns>The chest's index, or -1 when none is in range</returns>
		internal static int Supplier(List<float> distancesSquared, List<bool> holding, float rangeSquared)
		{
			int nearest = -1;
			int nearestHolding = -1;
			for (int index = 0; index < distancesSquared.Count; index++)
			{
				float distance = distancesSquared[index];
				if (distance > rangeSquared)
				{
					continue;
				}
				if (nearest < 0 || distance < distancesSquared[nearest])
				{
					nearest = index;
				}
				if (holding[index] && (nearestHolding < 0 || distance < distancesSquared[nearestHolding]))
				{
					nearestHolding = index;
				}
			}
			return((nearestHolding >= 0) ? nearestHolding : nearest);
		}

		/// <summary>
		/// Works out how much fuel a fire burns in a game day
		/// </summary>
		/// <param name="secondsPerFuel">How many seconds a unit of fuel lasts</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <returns>The units it burns, or 0 when it burns none</returns>
		internal static float PerDay(float secondsPerFuel, long dayLength)
		{
			return((secondsPerFuel > 0f) ? dayLength / secondsPerFuel : 0f);
		}

		/// <summary>
		/// Writes the hover line for how much of each fuel is burned in a game day, the most first and then by name
		/// </summary>
		/// <param name="daily">Each fuel's name with the units burned</param>
		/// <returns>The line, like "\nDaily: Wood x10, Resin x3.6", or "" when there's none</returns>
		internal static string Format(Dictionary<string, float> daily)
		{
			if (daily.Count == 0)
			{
				return("");
			}
			IEnumerable<string> fuels = daily.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key, System.StringComparer.Ordinal).Select(pair => pair.Key + " x" + Amount(pair.Value));
			return("\nDaily: " + string.Join(", ", fuels));
		}

		/// <summary>
		/// Writes an amount of fuel - to a tenth below 10, and whole from there
		/// </summary>
		/// <param name="amount">The amount</param>
		/// <returns>The amount, like "3.6" or "120"</returns>
		internal static string Amount(float amount)
		{
			return((amount < 10f) ? amount.ToString("0.#", CultureInfo.InvariantCulture) : Mathf.RoundToInt(amount).ToString(CultureInfo.InvariantCulture));
		}
	}
}
