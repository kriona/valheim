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
		/// The ZDO key holding her color, by its index in ValkyrieColors
		/// </summary>
		public static readonly int ColorKey = "fv_valkyrie_color".GetStableHashCode();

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
			int color = ((zdo != null) ? zdo.GetInt(ColorKey, -1) : -1);
			return(ValkyrieColors.IsColor(color) ? color : -1);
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
			nview.GetZDO().Set(ColorKey, Random.Range(0, ValkyrieColors.Targets.Length));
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
