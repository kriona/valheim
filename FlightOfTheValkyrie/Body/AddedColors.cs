using System.Collections.Generic;
using UnityEngine;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// The colors other mods add (see ValkyrieApi.AddColor), in the order they were added. That order can differ between
	/// games, so a valkyrie's ZDO holds an added color by its ID rather than its index
	/// </summary>
	internal class AddedColors
	{
		private readonly List<string> ids = new List<string>();
		private readonly List<string> names = new List<string>();
		private readonly List<Color32> targets = new List<Color32>();

		/// <summary>
		/// How many have been added
		/// </summary>
		public int Count
		{
			get
			{
				return(ids.Count);
			}
		}

		/// <summary>
		/// Adds a color
		/// </summary>
		/// <param name="id">The ID it's saved by</param>
		/// <param name="name">Its name</param>
		/// <param name="color">What the red of her texture is painted over in</param>
		/// <returns>Why it can't be added, or null once it's added</returns>
		public string Add(string id, string name, Color32 color)
		{
			if (string.IsNullOrWhiteSpace(id))
			{
				return("it has no ID");
			}
			if (string.IsNullOrWhiteSpace(name))
			{
				return("it has no name");
			}
			if (ids.Contains(id))
			{
				return("there's already a color with its ID");
			}
			ids.Add(id);
			names.Add(name);
			targets.Add(color);
			return(null);
		}

		/// <summary>
		/// Finds a color by its ID
		/// </summary>
		/// <param name="id">The ID</param>
		/// <returns>Its index among the added colors, or -1 when no installed mod adds it</returns>
		public int IndexOf(string id)
		{
			return(ids.IndexOf(id));
		}

		/// <summary>
		/// Gets a color's ID
		/// </summary>
		/// <param name="index">Its index among the added colors</param>
		/// <returns>The ID</returns>
		public string Id(int index)
		{
			return(ids[index]);
		}

		/// <summary>
		/// Gets a color's name
		/// </summary>
		/// <param name="index">Its index among the added colors</param>
		/// <returns>The name</returns>
		public string Name(int index)
		{
			return(names[index]);
		}

		/// <summary>
		/// Gets what a color paints the red of her texture over in
		/// </summary>
		/// <param name="index">Its index among the added colors</param>
		/// <returns>The color</returns>
		public Color32 Target(int index)
		{
			return(targets[index]);
		}
	}
}
