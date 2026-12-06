using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The cities' color schemes - each city gets one no other city in the world has, at random, until all are taken -
	/// and what each colors: the city's banners, its vikings' linen capes, and with Light Color installed, the glow of
	/// its wards and portals - and with Light Color, the city's Dvergr pole lanterns shining twice as bright
	/// </summary>
	/// <remarks>
	/// Light Color reads the color to show from text kept on the piece (see ColorKey), which the city sets as it's built,
	/// so it shows once Light Color is installed and needs nothing from it otherwise. The game has no green banner, so a
	/// green city keeps the banners its designs have
	/// </remarks>
	internal static class CityColors
	{
		/// <summary>
		/// One of the color schemes - its name, the banner its banners are swapped for or null to keep them, the colors
		/// its portals and wards glow, as Light Color reads them, or "" to leave them their own, and the styles of linen
		/// cape its vikings wear, shared out among them (see CapeStyle)
		/// </summary>
		internal struct Scheme
		{
			public string Name;
			public string Banner;
			public string Portal;
			public string Ward;
			public int[] Capes;
		}

		/// <summary>
		/// The linen cape every city viking wears, and its styles in the game's order
		/// </summary>
		internal const string CapePrefab = "CapeLinen";
		internal const int CapeRed = 0;
		internal const int CapeBlue = 1;
		internal const int CapeGreen = 2;
		internal const int CapeYellow = 3;

		/// <summary>
		/// Picks the style of linen cape a city's viking wears - one of its scheme's, by a number of the viking's own, so
		/// a scheme of two colors dresses half its vikings in each
		/// </summary>
		/// <param name="scheme">The city's scheme</param>
		/// <param name="seed">A number of the viking's own</param>
		/// <returns>The style</returns>
		internal static int CapeStyle(Scheme scheme, int seed)
		{
			if (scheme.Capes == null || scheme.Capes.Length == 0)
			{
				return(0);
			}
			return(scheme.Capes[(int)((uint)seed % (uint)scheme.Capes.Length)]);
		}

		/// <summary>
		/// The color schemes, by the index a city's anchor notes (see CityAnchor.ColorKey)
		/// </summary>
		internal static readonly Scheme[] Schemes =
		{
			new Scheme { Name = "red", Banner = "piece_banner04", Portal = "#300", Ward = "#B00", Capes = new[] { CapeRed } },
			new Scheme { Name = "blue", Banner = "piece_banner07", Portal = "#003", Ward = "#008", Capes = new[] { CapeBlue } },
			new Scheme { Name = "green", Banner = null, Portal = "#030", Ward = "green", Capes = new[] { CapeGreen } },
			new Scheme { Name = "yellow", Banner = "piece_banner08", Portal = "#660", Ward = "#660", Capes = new[] { CapeYellow } },
			new Scheme { Name = "orange", Banner = "piece_banner10", Portal = "", Ward = "orange", Capes = new[] { CapeYellow } },
			new Scheme { Name = "purple", Banner = "piece_banner09", Portal = "#306", Ward = "#306", Capes = new[] { CapeRed, CapeBlue } }
		};

		/// <summary>
		/// The key Light Color keeps a piece's color under, as its text
		/// </summary>
		internal static readonly int ColorKey = "kriona.LightColor".GetStableHashCode();

		/// <summary>
		/// The start of the names of the game's banners, and the prefab of the city's wards, its blueprints' and its
		/// farms'
		/// </summary>
		internal const string BannerStart = "piece_banner";
		internal const string WardPrefab = VikingWard.PrefabName;

		/// <summary>
		/// The Dvergr pole lantern, and how bright the city's are, as Light Color reads it - twice their own brightness,
		/// in their own color
		/// </summary>
		internal const string PoleLanternPrefab = "piece_dvergr_lantern_pole";
		internal const string PoleLanternLight = "200%";

		/// <summary>
		/// Picks a color scheme no other city has, at random, or any at random once all are taken
		/// </summary>
		/// <param name="taken">The schemes the other cities have</param>
		/// <param name="pick">Picks a number from 0 up to but not including the one given</param>
		/// <returns>The scheme's index</returns>
		internal static int Pick(ICollection<int> taken, System.Func<int, int> pick)
		{
			List<int> free = new List<int>();
			for (int i = 0; i < Schemes.Length; i++)
			{
				if (!taken.Contains(i))
				{
					free.Add(i);
				}
			}
			return((free.Count > 0) ? free[pick(free.Count)] : pick(Schemes.Length));
		}

		/// <summary>
		/// Picks a color scheme for a new city, from those the cities this game knows of don't have
		/// </summary>
		/// <returns>The scheme's index</returns>
		public static int PickNew()
		{
			HashSet<int> taken = new HashSet<int>();
			foreach (ZDO anchor in CitySites.All())
			{
				int color = anchor.GetInt(CityAnchor.ColorKey, -1);
				if (color >= 0)
				{
					taken.Add(color);
				}
			}
			return(Pick(taken, (int count) => Random.Range(0, count)));
		}

		/// <summary>
		/// Gets a city's color scheme
		/// </summary>
		/// <param name="anchor">The city's anchor's ZDO</param>
		/// <returns>The scheme</returns>
		public static Scheme Of(ZDO anchor)
		{
			int index = anchor.GetInt(CityAnchor.ColorKey, -1);
			return(Schemes[Mathf.Clamp(index, 0, Schemes.Length - 1)]);
		}

		/// <summary>
		/// Gets the banner a design's banner is built as in a city of a scheme
		/// </summary>
		/// <param name="prefab">The design's piece's prefab name</param>
		/// <param name="scheme">The city's scheme</param>
		/// <returns>The banner's prefab name, or the piece's own when it isn't a banner or the scheme keeps them</returns>
		internal static string BannerFor(string prefab, Scheme scheme)
		{
			if (scheme.Banner == null || !prefab.StartsWith(BannerStart, System.StringComparison.OrdinalIgnoreCase))
			{
				return(prefab);
			}
			return(scheme.Banner);
		}

		/// <summary>
		/// Sets the glow of a city's ward or portal just built to its scheme's, and a Dvergr pole lantern's to
		/// PoleLanternLight, for Light Color to show
		/// </summary>
		/// <param name="instance">The piece</param>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="scheme">The city's scheme</param>
		public static void Tint(GameObject instance, ZDO zdo, Scheme scheme)
		{
			string color = "";
			string prefab = Utils.GetPrefabName(instance);
			if (instance.GetComponent<TeleportWorld>() != null)
			{
				color = scheme.Portal;
			}
			else if (prefab == WardPrefab)
			{
				color = scheme.Ward;
			}
			else if (prefab == PoleLanternPrefab)
			{
				color = PoleLanternLight;
			}
			if (color.Length > 0)
			{
				zdo.Set(ColorKey, color);
			}
		}
	}
}
