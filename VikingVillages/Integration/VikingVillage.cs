using System;
using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A village or city, for other mods to look up (see VikingApi.FindVillage). It can be kept - everything it tells is
	/// up to date each time it's asked, and two of the same village are equal
	/// </summary>
	/// <remarks>
	/// Mods are built against these members, so they're kept the way VikingApi's are
	/// </remarks>
	public sealed class VikingVillage : IEquatable<VikingVillage>
	{
		/// <summary>
		/// Notes a village
		/// </summary>
		/// <param name="farm">Where its farm stands</param>
		internal VikingVillage(Vector3 farm)
		{
			Position = farm;
		}

		/// <summary>
		/// Gets what other mods see of a village
		/// </summary>
		/// <param name="village">The village, or null</param>
		/// <returns>The village for them, or null</returns>
		internal static VikingVillage Of(Village village)
		{
			return((village == null) ? null : new VikingVillage(village.Farm));
		}

		/// <summary>
		/// Finds the village itself
		/// </summary>
		/// <returns>The village, or null when it isn't loaded or the mod is turned off</returns>
		internal Village Find()
		{
			return(ModSwitch.IsOn ? Village.ForFarm(Position) : null);
		}

		/// <summary>
		/// Where the village was started. It never changes, so keep what you save about a village by it
		/// </summary>
		public Vector3 Position { get; }

		/// <summary>
		/// Whether the village is loaded in this game. While it isn't, it has no name, Vikings or fire to tell of
		/// </summary>
		public bool IsLoaded
		{
			get
			{
				return(Find() != null);
			}
		}

		/// <summary>
		/// Whether this game runs the village, so it's the one to change the village in
		/// </summary>
		public bool RunsHere
		{
			get
			{
				Village village = Find();
				return(village != null && village.IsOwner());
			}
		}

		/// <summary>
		/// The village's name, or "" when it has none yet
		/// </summary>
		public string Name
		{
			get
			{
				return(VillageNames.Get(Find()));
			}
		}

		/// <summary>
		/// Whether it's a city
		/// </summary>
		public bool IsCity
		{
			get
			{
				Village village = Find();
				return(village != null && village.IsCity());
			}
		}

		/// <summary>
		/// The biome the village goes by, or None when it isn't loaded
		/// </summary>
		public Heightmap.Biome Biome
		{
			get
			{
				Village village = Find();
				return((village != null) ? VikingGear.Get(VillageCooking.VillageBiome(village)).Biome : Heightmap.Biome.None);
			}
		}

		/// <summary>
		/// The middle of the village's houses, which moves as it grows, or Position when it isn't loaded
		/// </summary>
		public Vector3 Middle
		{
			get
			{
				Village village = Find();
				return((village != null) ? village.Middle : Position);
			}
		}

		/// <summary>
		/// How far the village reaches from its middle, in meters, or 0 when it isn't loaded
		/// </summary>
		public float Radius
		{
			get
			{
				Village village = Find();
				return((village != null) ? village.Radius : 0f);
			}
		}

		/// <summary>
		/// Checks whether a point is in the village
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		public bool Contains(Vector3 point)
		{
			Village village = Find();
			return(village != null && village.Contains(point));
		}

		/// <summary>
		/// Lists the Vikings and Dvergr who live in the village and are loaded in this game
		/// </summary>
		/// <returns>A new list of them, all alive</returns>
		public List<Character> Vikings()
		{
			Village village = Find();
			return((village != null) ? new List<Character>(village.Vikings()) : new List<Character>());
		}

		/// <summary>
		/// Finds the fire the village gathers at
		/// </summary>
		/// <returns>The fire, or null when it has none loaded</returns>
		public Fireplace Fire()
		{
			Village village = Find();
			return((village != null) ? village.Fire() : null);
		}

		/// <summary>
		/// Finds a random spot on open ground in the village that its Vikings can walk to
		/// </summary>
		/// <param name="spot">Set to the spot</param>
		/// <returns>False when none was found</returns>
		public bool FindOpenSpot(out Vector3 spot)
		{
			Village village = Find();
			if (village == null)
			{
				spot = Vector3.zero;
				return(false);
			}
			return(village.RandomOpenSpot(out spot));
		}

		/// <summary>
		/// Finds one of a city's buildings
		/// </summary>
		/// <param name="name">The name of its blueprint without a number, like "Bakery" or "Chapel"</param>
		/// <param name="middle">Set to its middle</param>
		/// <returns>False when the city has none, or the village isn't a city</returns>
		public bool FindBuilding(string name, out Vector3 middle)
		{
			Village village = Find();
			if (village != null && !string.IsNullOrEmpty(name) && CityHomes.Find(village, name, out CityHomes.Place place))
			{
				middle = place.House.Center;
				return(true);
			}
			middle = Vector3.zero;
			return(false);
		}

		/// <summary>
		/// Checks whether this is the same village as another
		/// </summary>
		/// <param name="other">The other, or null</param>
		/// <returns>True when it is</returns>
		public bool Equals(VikingVillage other)
		{
			return(!ReferenceEquals(other, null) && Position.Equals(other.Position));
		}

		/// <summary>
		/// Checks whether this is the same village as something else
		/// </summary>
		/// <param name="other">The other, or null</param>
		/// <returns>True when it is</returns>
		public override bool Equals(object other)
		{
			return(Equals(other as VikingVillage));
		}

		/// <summary>
		/// Gets a number that's the same for the same village
		/// </summary>
		/// <returns>The number</returns>
		public override int GetHashCode()
		{
			return(Position.GetHashCode());
		}
	}
}
