using System.Collections.Generic;
using Kriona.Shared;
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
	/// so it shows once Light Color is installed and needs nothing from it otherwise. Every banner in the city's designs
	/// is built as its scheme's, so the designs' own banners only mark where banners go.
	///
	/// A city named Arendelle (see GreenCity) is always green, and while one is, no other city is. A city's scheme is
	/// picked as its anchor is saved, before it's named, so it's settled again as it's named (see Named) - green for
	/// Arendelle, taken from a city that has it and hasn't started being built, which gets another. A city isn't named
	/// Arendelle while green belongs to one that can't give it up (see GreenFree), and every city is named before it
	/// starts being built (see CityNaming)
	/// </remarks>
	internal static class CityColors
	{
		/// <summary>
		/// One of the color schemes - its name, the banner its banners are swapped for, the colors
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
			new Scheme { Name = "blue", Banner = "piece_banner02", Portal = "#003", Ward = "#008", Capes = new[] { CapeBlue } },
			new Scheme { Name = "green", Banner = "piece_banner05", Portal = "#030", Ward = "green", Capes = new[] { CapeGreen } },
			new Scheme { Name = "yellow", Banner = "piece_banner08", Portal = "#660", Ward = "#660", Capes = new[] { CapeYellow } },
			new Scheme { Name = "orange", Banner = "piece_banner10", Portal = "", Ward = "orange", Capes = new[] { CapeYellow } },
			new Scheme { Name = "purple", Banner = "piece_banner09", Portal = "#306", Ward = "#306", Capes = new[] { CapeRed, CapeBlue } }
		};

		/// <summary>
		/// The key Light Color keeps a piece's color under, as its text
		/// </summary>
		internal static readonly int ColorKey = "kriona.LightColor".GetStableHashCode();

		/// <summary>
		/// The start of the names of the game's banners
		/// </summary>
		internal const string BannerStart = "piece_banner";

		/// <summary>
		/// The Dvergr pole lantern, and how bright the city's are, as Light Color reads it - twice their own brightness,
		/// in their own color
		/// </summary>
		internal const string PoleLanternPrefab = "piece_dvergr_lantern_pole";
		internal const string PoleLanternLight = "200%";

		/// <summary>
		/// The green scheme's index in Schemes, and the name of the city that always has it
		/// </summary>
		internal const int Green = 2;
		internal const string GreenCity = "Arendelle";

		/// <summary>
		/// Checks whether a city's name is the one that's always green, in any case
		/// </summary>
		/// <param name="name">The city's name, or null</param>
		/// <returns>True when it is</returns>
		internal static bool IsGreenCity(string name)
		{
			return(name != null && string.Equals(name.Trim(), GreenCity, System.StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Picks a color scheme no other city has, at random, or any at random once all are taken - never green while a
		/// city named GreenCity has it
		/// </summary>
		/// <param name="taken">The schemes the other cities have</param>
		/// <param name="pick">Picks a number from 0 up to but not including the one given</param>
		/// <param name="greenHeld">Whether a city named GreenCity holds green</param>
		/// <returns>The scheme's index</returns>
		internal static int Pick(ICollection<int> taken, System.Func<int, int> pick, bool greenHeld = false)
		{
			List<int> open = new List<int>();
			List<int> free = new List<int>();
			for (int i = 0; i < Schemes.Length; i++)
			{
				if (greenHeld && i == Green)
				{
					continue;
				}
				open.Add(i);
				if (!taken.Contains(i))
				{
					free.Add(i);
				}
			}
			return((free.Count > 0) ? free[pick(free.Count)] : open[pick(open.Count)]);
		}

		/// <summary>
		/// Picks a color scheme for a new city, by those the other cities of its kind this game knows of have - a Plains
		/// city's from those none has, and any other's from those the fewest have, so none comes up again until all have
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="own">The city's anchor, left out of the others</param>
		/// <returns>The scheme's index</returns>
		public static int PickNew(CityKind city, ZDO own)
		{
			List<ZDO> anchors = CitySites.OfKind(city);
			anchors.Remove(own);
			if (city != CityKind.Plains)
			{
				return(PickEvenly(anchors.ConvertAll((ZDO anchor) => anchor.GetInt(CityAnchor.ColorKey, -1)), (int count) => Random.Range(0, count)));
			}
			return(PickFor(own, anchors));
		}

		/// <summary>
		/// Picks one of the color schemes the fewest cities have, at random
		/// </summary>
		/// <param name="had">The scheme each other city has</param>
		/// <param name="pick">Picks a number from 0 up to but not including the one given</param>
		/// <returns>The scheme's index</returns>
		internal static int PickEvenly(List<int> had, System.Func<int, int> pick)
		{
			List<int> fewest = new List<int>();
			int least = int.MaxValue;
			for (int i = 0; i < Schemes.Length; i++)
			{
				int count = had.FindAll((int color) => color == i).Count;
				if (count < least)
				{
					least = count;
					fewest.Clear();
				}
				if (count == least)
				{
					fewest.Add(i);
				}
			}
			return(fewest[pick(fewest.Count)]);
		}

		/// <summary>
		/// Picks a color scheme for a Plains city from those the other Plains cities don't have - never green while one
		/// named GreenCity is
		/// </summary>
		/// <param name="own">The city's anchor, left out of the others</param>
		/// <param name="anchors">The anchors of the Plains cities this game knows of</param>
		/// <returns>The scheme's index</returns>
		private static int PickFor(ZDO own, List<ZDO> anchors)
		{
			HashSet<int> taken = new HashSet<int>();
			bool greenHeld = false;
			foreach (ZDO anchor in anchors)
			{
				if (anchor == own)
				{
					continue;
				}
				int color = anchor.GetInt(CityAnchor.ColorKey, -1);
				if (color >= 0)
				{
					taken.Add(color);
				}
				greenHeld |= NamedGreen(anchor);
			}
			return(Pick(taken, (int count) => Random.Range(0, count), greenHeld));
		}

		/// <summary>
		/// Checks whether a city is named GreenCity
		/// </summary>
		/// <param name="anchor">Its anchor's ZDO</param>
		/// <returns>True when it is</returns>
		private static bool NamedGreen(ZDO anchor)
		{
			return(VillageNames.At(anchor, out string name, out string _) && IsGreenCity(name));
		}

		/// <summary>
		/// Checks whether a city's scheme can still be changed - its build not started, since what's built takes the
		/// scheme's colors, and its anchor this game's to change
		/// </summary>
		/// <param name="anchor">Its anchor's ZDO</param>
		/// <returns>True when it can</returns>
		private static bool Changeable(ZDO anchor)
		{
			return(anchor.GetInt(CityAnchor.StageKey) == (int)CityBuilder.Stage.Waiting && !anchor.GetBool(CityAnchor.MarkedKey) && (!anchor.HasOwner() || anchor.IsOwner()));
		}

		/// <summary>
		/// Checks whether a city can be named GreenCity - no other Plains city holds green that can't give it up (see
		/// Changeable)
		/// </summary>
		/// <param name="own">The city's anchor's ZDO</param>
		/// <returns>True when it can</returns>
		internal static bool GreenFree(ZDO own)
		{
			return(!CitySites.OfKind(CityKind.Plains).Exists((ZDO other) => other != own && other.GetInt(CityAnchor.ColorKey, -1) == Green && !Changeable(other)));
		}

		/// <summary>
		/// Settles a Plains city's scheme as it's named, a harbor keeping its own - green for GreenCity, any other
		/// Plains city with green that can still change given another, and for any other name, another scheme in place of
		/// green while a city named GreenCity has it
		/// </summary>
		/// <param name="own">The city's anchor's ZDO, owned by this game</param>
		/// <param name="name">Its name</param>
		internal static void Named(ZDO own, string name)
		{
			if (CityKind.BaseOf(own) != CityKind.Plains)
			{
				return;
			}
			List<ZDO> anchors = CitySites.OfKind(CityKind.Plains);
			if (!anchors.Contains(own))
			{
				anchors.Add(own);
			}
			if (IsGreenCity(name))
			{
				own.Set(CityAnchor.ColorKey, Green);
				foreach (ZDO other in anchors)
				{
					if (other == own || other.GetInt(CityAnchor.ColorKey, -1) != Green || !Changeable(other))
					{
						continue;
					}
					if (!other.HasOwner())
					{
						other.SetOwner(ZDOMan.GetSessionID());
					}
					int color = PickFor(other, anchors);
					other.Set(CityAnchor.ColorKey, color);
					Plugin.Log.LogInfo("City: the city at " + Coords.Of(other.GetPosition()) + " is " + Schemes[color].Name + ", leaving green to " + name);
				}
				Plugin.Log.LogInfo("City: the city at " + Coords.Of(own.GetPosition()) + " is named " + name + ", so it's green");
				return;
			}
			if (own.GetInt(CityAnchor.ColorKey, -1) == Green && anchors.Exists((ZDO other) => other != own && NamedGreen(other)))
			{
				int color = PickFor(own, anchors);
				own.Set(CityAnchor.ColorKey, color);
				Plugin.Log.LogInfo("City: the city at " + Coords.Of(own.GetPosition()) + " is " + Schemes[color].Name + ", leaving green to " + GreenCity);
			}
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
		/// Describes a city's color scheme for its debug info - its name, and the banner its banners are built as and the
		/// colors its portals and wards glow
		/// </summary>
		/// <param name="index">The scheme's index into Schemes as the city's anchor holds it, or -1 when none is picked</param>
		/// <param name="bannerName">Gets a banner's name from its prefab name (see BannerName)</param>
		/// <returns>The line, like "Colors: blue - banners Blue Banner, portals glow #003, wards #008"</returns>
		internal static string Describe(int index, System.Func<string, string> bannerName)
		{
			Scheme scheme = Schemes[Mathf.Clamp(index, 0, Schemes.Length - 1)];
			string picked = ((index < 0 || index >= Schemes.Length) ? " (none picked, so built as " + scheme.Name + ")" : "");
			string portals = ((scheme.Portal.Length > 0) ? scheme.Portal : "their own color");
			string wards = ((scheme.Ward.Length > 0) ? scheme.Ward : "their own color");
			return("Colors: " + scheme.Name + picked + " - banners " + bannerName(scheme.Banner) + ", portals glow " + portals + ", wards " + wards);
		}

		/// <summary>
		/// Gets a banner's name as the game shows it, like "Blue Banner"
		/// </summary>
		/// <param name="prefab">The banner's prefab name</param>
		/// <returns>The name, or the prefab name when the game hasn't the banner loaded</returns>
		internal static string BannerName(string prefab)
		{
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(prefab) : null);
			Piece piece = ((found != null) ? found.GetComponent<Piece>() : null);
			if (piece == null || Localization.instance == null)
			{
				return(prefab);
			}
			return(Localization.instance.Localize(piece.m_name));
		}

		/// <summary>
		/// Gets the banner a design's banner is built as in a city of a scheme
		/// </summary>
		/// <param name="prefab">The design's piece's prefab name</param>
		/// <param name="scheme">The city's scheme</param>
		/// <returns>The banner's prefab name, or the piece's own when it isn't a banner</returns>
		internal static string BannerFor(string prefab, Scheme scheme)
		{
			if (!prefab.StartsWith(BannerStart, System.StringComparison.OrdinalIgnoreCase))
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
			else if (VikingWard.IsWard(prefab))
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

		/// <summary>
		/// Sets the glow of the portal in a village that leads to a city, for Light Color to show
		/// </summary>
		/// <param name="portal">The portal, owned by this client</param>
		/// <param name="color">The city's portals' color, or "" or null to leave the portal its own</param>
		internal static void Glow(GameObject portal, string color)
		{
			ZNetView view = portal.GetComponent<ZNetView>();
			if (view != null && view.GetZDO() != null && !string.IsNullOrEmpty(color))
			{
				view.GetZDO().Set(ColorKey, color);
			}
		}
	}
}
