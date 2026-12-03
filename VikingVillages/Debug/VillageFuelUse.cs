using System.Collections.Generic;
using System.Linq;

namespace VikingVillages
{
	/// <summary>
	/// How much fuel a village's fires and lights burn in a game day, for its debug summary (see VillageDebug) - every
	/// loaded fire, torch and brazier within it that's switched on and burns fuel that can be added, its own fire
	/// included, each burning one unit every m_secPerFuel seconds of the game's clock, the way
	/// Fireplace.UpdateFireplace burns it, loaded or not
	/// </summary>
	internal static class VillageFuelUse
	{
		/// <summary>
		/// How long a game day is when there's no EnvMan to ask, in seconds - 30 minutes, as the game sets it
		/// </summary>
		private const long DefaultDayLength = 1800L;

		/// <summary>
		/// A fire or light that burns fuel - its fuel's prefab, its own prefab and how many seconds a unit of fuel lasts
		/// </summary>
		internal struct Burner
		{
			public string Fuel;
			public string Prefab;
			public float SecondsPerFuel;

			/// <summary>
			/// Makes a burner
			/// </summary>
			/// <param name="fuel">Its fuel's prefab, like "Wood"</param>
			/// <param name="prefab">Its own prefab, like "piece_groundtorch_wood"</param>
			/// <param name="secondsPerFuel">How many seconds a unit of fuel lasts</param>
			public Burner(string fuel, string prefab, float secondsPerFuel)
			{
				Fuel = fuel;
				Prefab = prefab;
				SecondsPerFuel = secondsPerFuel;
			}
		}

		/// <summary>
		/// Describes the fuel a village's loaded fires and lights burn in a game day
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The line, ending in a line break, or "" when nothing in it burns fuel</returns>
		public static string Describe(Village village)
		{
			List<Burner> burners = new List<Burner>();
			int off = 0;
			if (ZNetScene.instance == null)
			{
				return("");
			}
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				ZNetView view = instance.Value;
				if (view == null || !view.IsValid())
				{
					continue;
				}
				Fireplace fire = view.GetComponent<Fireplace>();
				if (fire == null || !fire.m_canRefill || fire.m_infiniteFuel || fire.m_fuelItem == null || fire.m_secPerFuel <= 0f)
				{
					continue;
				}
				UnityEngine.Vector3 point = instance.Key.GetPosition();
				if (!village.Contains(point) && !village.InHouse(point, 1f))
				{
					continue;
				}
				if (instance.Key.GetInt(ZDOVars.s_state, 1) != 1)
				{
					off++;
					continue;
				}
				burners.Add(new Burner(fire.m_fuelItem.gameObject.name, Utils.GetPrefabName(fire.gameObject), fire.m_secPerFuel));
			}
			long dayLength = ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : DefaultDayLength);
			return(Format(burners, off, dayLength));
		}

		/// <summary>
		/// Works out how much fuel a fire or light burns in a game day
		/// </summary>
		/// <param name="secondsPerFuel">How many seconds a unit of fuel lasts</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <returns>The units it burns, or 0 when it burns none</returns>
		internal static float PerDay(float secondsPerFuel, long dayLength)
		{
			return((secondsPerFuel > 0f) ? dayLength / secondsPerFuel : 0f);
		}

		/// <summary>
		/// Writes the fuel the burners burn in a game day - each fuel with its total, the most first, and how many of
		/// each prefab burn it, the most first and then by name
		/// </summary>
		/// <param name="burners">The fires and lights switched on</param>
		/// <param name="off">How many more are switched off, which burn nothing</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <returns>The line, like "Fuel per game day: Wood 12 (fire_pit 1, piece_groundtorch_wood 4), Resin 3.6
		/// (piece_groundtorch 2)", ending in a line break, or "" when there's nothing to burn it</returns>
		internal static string Format(List<Burner> burners, int off, long dayLength)
		{
			if (burners.Count == 0 && off == 0)
			{
				return("");
			}
			List<string> fuels = new List<string>();
			foreach (IGrouping<string, Burner> fuel in burners.GroupBy((Burner burner) => burner.Fuel).OrderByDescending((IGrouping<string, Burner> group) => group.Sum((Burner burner) => PerDay(burner.SecondsPerFuel, dayLength))).ThenBy((IGrouping<string, Burner> group) => group.Key, System.StringComparer.Ordinal))
			{
				float total = fuel.Sum((Burner burner) => PerDay(burner.SecondsPerFuel, dayLength));
				List<string> kinds = fuel.GroupBy((Burner burner) => burner.Prefab).OrderByDescending((IGrouping<string, Burner> group) => group.Count()).ThenBy((IGrouping<string, Burner> group) => group.Key, System.StringComparer.Ordinal).Select((IGrouping<string, Burner> group) => group.Key + " " + group.Count()).ToList();
				fuels.Add(fuel.Key + " " + Amount(total) + " (" + string.Join(", ", kinds) + ")");
			}
			string burning = ((fuels.Count > 0) ? string.Join(", ", fuels) : "none");
			return("Fuel per game day: " + burning + ((off > 0) ? ", " + off + " switched off" : "") + "\n");
		}

		/// <summary>
		/// Writes an amount of fuel - to a tenth below 10, and whole from there
		/// </summary>
		/// <param name="amount">The amount</param>
		/// <returns>The amount, like "3.6" or "120"</returns>
		internal static string Amount(float amount)
		{
			return((amount < 10f) ? amount.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) : UnityEngine.Mathf.RoundToInt(amount).ToString(System.Globalization.CultureInfo.InvariantCulture));
		}
	}
}
