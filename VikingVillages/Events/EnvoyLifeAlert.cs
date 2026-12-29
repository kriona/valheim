using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// An envoy's rogues and mages staying alert, their weapons drawn (see VikingCore.UpdateSheath), from when a raid on
	/// the city they visit begins until it's over, with an enemy in sight or not (see PLAINS_CITIES.md's Dvergr Envoy)
	/// </summary>
	internal partial class EnvoyLife
	{
		/// <summary>
		/// Checks whether a raid on its city has it alert - a rogue or a mage, unless it's sitting (see
		/// CityRaid.EnvoyAlert)
		/// </summary>
		/// <returns>True when one does</returns>
		public bool AlertInRaid()
		{
			return(AlertInRaid(seated));
		}

		/// <summary>
		/// Checks whether a raid on its city has a rogue or a mage alert, by whether it's sitting
		/// </summary>
		/// <param name="sitting">Whether it's sitting</param>
		/// <returns>True when one does</returns>
		private bool AlertInRaid(bool sitting)
		{
			if (character == null || VikingCore.IsDvergrViking(character) || Zdo() == null || !ServerCheck.Active)
			{
				return(false);
			}
			Village host = Host();
			return(host != null && CityRaid.EnvoyAlert(host.IsCity(), sitting, VillageRaids.On(host)));
		}

		/// <summary>
		/// Checks whether it's sitting in a tavern, or on its way to a chair there, with a raid on that has it up and alert
		/// </summary>
		/// <returns>True when it is</returns>
		private bool LeavesTavernForRaid()
		{
			return((doing == Doing.TavernSit || (seated && CityTask() != Envoy.CityJarl)) && AlertInRaid(false));
		}
	}
}
