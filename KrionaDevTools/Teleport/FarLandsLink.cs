using System;
using Kriona.Vikings;
using UnityEngine;

namespace KrionaDevTools
{
	/// <summary>
	/// Asks FarLands, another author's mod that draws the land past what the game loads, how far it draws it, through its
	/// public FarLandsReach class
	/// </summary>
	internal static class FarLandsLink
	{
		private static readonly ModLink link = new ModLink("ru.ivest.farlands", "FarLands.FarLandsReach");

		/// <summary>
		/// Gets how far off the land can be drawn - to the corners of the square around the player that FarLands draws
		/// </summary>
		/// <returns>The distance in meters, or 0 when FarLands is missing or isn't drawing</returns>
		public static float Reach()
		{
			// The getters of its Active and Size properties, Size being the length of the square's sides
			Func<bool> active = link.Get<Func<bool>>("get_Active");
			Func<float> size = link.Get<Func<float>>("get_Size");
			return((active != null && size != null && active() ? size() / Mathf.Sqrt(2f) : 0f));
		}
	}
}
