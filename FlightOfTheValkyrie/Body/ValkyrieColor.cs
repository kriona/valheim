using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// A valkyrie's color - picked at random the first time she's loaded, each of ValkyrieColors' as likely, kept in her
	/// ZDO and shown on every client (see ValkyrieColors.Apply). The game's own valkyries, the one who brings players to
	/// the world and the one at its end, have one too (see ValkyrieColorPatch), and are red while the mod is off
	/// </summary>
	internal class ValkyrieColor : MonoBehaviour
	{
		/// <summary>
		/// The ZDO keys holding her color - one of the mod's own by its index in ValkyrieColors, and over it, a color
		/// another mod adds by its ID, so she still has a color without that mod
		/// </summary>
		private static readonly int ColorKey = "fv_valkyrie_color".GetStableHashCode();
		private static readonly int AddedColorKey = "fv_valkyrie_color_id".GetStableHashCode();

		/// <summary>
		/// How often her ZDO is checked for a color she doesn't show yet, in seconds
		/// </summary>
		private const float CheckInterval = 1f;

		/// <summary>
		/// The game's own valkyries' prefabs - the one who brings players to the world and the one at its end - and the
		/// child of each with her animator, armature and body
		/// </summary>
		private static readonly int IntroHash = "Valkyrie".GetStableHashCode();
		private static readonly int EndHash = "Valkyrie_End".GetStableHashCode();
		private const string GameModel = "valkyrie2";

		private ZNetView nview;
		private Transform model;

		/// <summary>
		/// Her renderers' own materials, the color she shows, or -1 before she shows one, and when her ZDO is next checked
		/// </summary>
		private readonly Dictionary<Renderer, Material[]> originals = new Dictionary<Renderer, Material[]>();
		private int shown = -1;
		private float nextCheck;

		/// <summary>
		/// Gets the color a valkyrie's ZDO holds
		/// </summary>
		/// <param name="zdo">Her ZDO</param>
		/// <returns>The color's index, or -1 when she has none yet</returns>
		public static int Get(ZDO zdo)
		{
			return(((zdo != null) ? ValkyrieColors.Resolve(OwnColor(zdo), AddedColor(zdo), ValkyrieColors.Added) : -1));
		}

		/// <summary>
		/// Gets which of the mod's own colors a valkyrie's ZDO holds, which she shows when she has no added color or its
		/// mod isn't installed
		/// </summary>
		/// <param name="zdo">Her ZDO</param>
		/// <returns>The color's index, or -1 when she has none yet</returns>
		public static int OwnColor(ZDO zdo)
		{
			return(zdo.GetInt(ColorKey, -1));
		}

		/// <summary>
		/// Gets the added color a valkyrie's ZDO holds, whether or not the mod that adds it is installed
		/// </summary>
		/// <param name="zdo">Her ZDO</param>
		/// <returns>The color's ID, or "" when she has none</returns>
		public static string AddedColor(ZDO zdo)
		{
			return(zdo.GetString(AddedColorKey));
		}

		/// <summary>
		/// Saves a color in a valkyrie's ZDO - an added one by its ID, over one of the mod's own
		/// </summary>
		/// <param name="zdo">Her ZDO, on the client that owns it</param>
		/// <param name="color">The color's index</param>
		public static void Set(ZDO zdo, int color)
		{
			if (!ValkyrieColors.IsColor(color))
			{
				return;
			}
			bool own = ValkyrieColors.IsOwn(color);
			if (own || !ValkyrieColors.IsOwn(OwnColor(zdo)))
			{
				zdo.Set(ColorKey, (own ? color : Random.Range(0, ValkyrieColors.Targets.Length)));
			}
			zdo.Set(AddedColorKey, (own ? "" : ValkyrieColors.Added.Id(color - ValkyrieColors.Targets.Length)));
		}

		/// <summary>
		/// Gives a ZDO the color another holds, an added one too whose mod isn't installed here
		/// </summary>
		/// <param name="from">The ZDO with the color</param>
		/// <param name="to">The ZDO given it, on the client that owns it</param>
		public static void Copy(ZDO from, ZDO to)
		{
			if (!ValkyrieColors.IsOwn(OwnColor(from)))
			{
				return;
			}
			to.Set(ColorKey, OwnColor(from));
			to.Set(AddedColorKey, AddedColor(from));
		}

		/// <summary>
		/// Checks whether an object is one of the game's own valkyries
		/// </summary>
		/// <param name="zdo">The object's ZDO</param>
		/// <returns>True when it is</returns>
		public static bool IsGameValkyrie(ZDO zdo)
		{
			int prefab = zdo.GetPrefab();
			return(prefab == IntroHash || prefab == EndHash);
		}

		/// <summary>
		/// Checks whether an object is the game's own valkyrie at its end
		/// </summary>
		/// <param name="zdo">The object's ZDO</param>
		/// <returns>True when it is</returns>
		public static bool IsEndValkyrie(ZDO zdo)
		{
			return(zdo.GetPrefab() == EndHash);
		}

		/// <summary>
		/// Finds her model, and on the client that spawns her, picks her color
		/// </summary>
		private void Awake()
		{
			nview = GetComponent<ZNetView>();
			ValkyrieModel posing = GetComponentInChildren<ValkyrieModel>(true);
			model = ((posing != null) ? posing.transform : Utils.FindChild(transform, GameModel));
			Pick();
		}

		/// <summary>
		/// Picks her color on the client that owns her, when she has none yet
		/// </summary>
		private void Pick()
		{
			if (!ModSwitch.IsOn || nview == null || !nview.IsValid() || !nview.IsOwner() || Get(nview.GetZDO()) >= 0)
			{
				return;
			}
			Set(nview.GetZDO(), Random.Range(0, ValkyrieColors.Count));
		}

		/// <summary>
		/// Shows her color once she's awake
		/// </summary>
		private void Start()
		{
			Show();
		}

		/// <summary>
		/// Shows the color her ZDO holds every CheckInterval seconds, once it's there, or when it's changed
		/// </summary>
		private void Update()
		{
			if (Time.time < nextCheck)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			Show();
		}

		/// <summary>
		/// Shows the color her ZDO holds, unless she shows it already, picking one first when she has none - or her own
		/// red while the mod is off
		/// </summary>
		private void Show()
		{
			if (nview == null || !nview.IsValid())
			{
				return;
			}
			if (!ModSwitch.IsOn)
			{
				if (shown >= 0)
				{
					shown = -1;
					ValkyrieColors.Apply(model, originals, ValkyrieColors.Red);
				}
				return;
			}
			Pick();
			int color = Get(nview.GetZDO());
			if (color < 0 || color == shown)
			{
				return;
			}
			shown = color;
			ValkyrieColors.Apply(model, originals, color);
		}
	}
}
