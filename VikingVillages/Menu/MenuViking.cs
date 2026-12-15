using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A Viking sitting by the main menu's fire - one of the Meadows' Vikings, their looks rolled the way a village's
	/// are (see VikingGear.RollData) and dressed in one of the Meadows' armor sets, sitting on a sitting log on the far
	/// side of the fire from the player's character, facing it. A new one is rolled each time the main menu's scene
	/// loads
	/// </summary>
	/// <remarks>
	/// No world is loaded on the main menu, so the Viking is the player's prefab made the way the menu makes the
	/// player's character (see FejdStartup.SetupCharacterPreview), and the sitting log is the hammer's piece with its
	/// game parts taken off, leaving only how it looks
	/// </remarks>
	internal static class MenuViking
	{
		/// <summary>
		/// The main menu's fire, by its name in the menu's scene
		/// </summary>
		private const string FireName = "MenuFire";

		/// <summary>
		/// The sitting log's prefab, the hammer that builds it, and its children shown only once it's worn, broken or
		/// destroyed, which its WearNTear hides
		/// </summary>
		private const string LogPrefab = "piece_logbench01";
		private const string Hammer = "Hammer";
		private static readonly string[] HiddenParts = { "Worn", "Broken", "Destruction" };

		/// <summary>
		/// How far from the fire's middle the sitting log's middle stands, across the ground, in meters
		/// </summary>
		internal const float LogDistance = 2.3f;

		/// <summary>
		/// How far above the ground under the sitting log the ground is looked for from, and how far below it, in meters
		/// </summary>
		private const float GroundAbove = 3f;
		private const float GroundBelow = 6f;

		/// <summary>
		/// The menu's scene the Viking sits in, by its main menu, and the Viking, the sitting log, and the pose they sit
		/// in
		/// </summary>
		private static FejdStartup seatedFor;
		private static GameObject viking;
		private static GameObject log;
		private static Animator animator;
		private static string pose;

		/// <summary>
		/// Seats a Viking by the fire once the main menu's scene has loaded, and keeps them sitting - call it from the
		/// plugin's Update
		/// </summary>
		public static void Update()
		{
			FejdStartup menu = FejdStartup.instance;
			if (menu == null)
			{
				seatedFor = null;
				return;
			}
			if (seatedFor != menu)
			{
				seatedFor = menu;
				Seat(menu);
			}
			// The animator's bool is set each frame, as a chair's sitter's is, since nothing else holds the pose
			if (animator != null && pose != null)
			{
				animator.SetBool(pose, true);
			}
		}

		/// <summary>
		/// Gets the Viking sitting by the main menu's fire
		/// </summary>
		/// <returns>The Viking, or null when none sits there</returns>
		internal static GameObject Seated()
		{
			return((viking != null ? viking : null));
		}

		/// <summary>
		/// Hands the Viking over to a valkyrie who's grabbed them - they stop sitting, and are no longer this mod's to
		/// keep sitting or take away, leaving their sitting log empty
		/// </summary>
		/// <returns>The Viking, or null when none sits there</returns>
		internal static GameObject Take()
		{
			GameObject taken = Seated();
			if (taken == null)
			{
				return(null);
			}
			if (animator != null && pose != null)
			{
				animator.SetBool(pose, false);
			}
			viking = null;
			animator = null;
			pose = null;
			return(taken);
		}

		/// <summary>
		/// Takes the Viking and their sitting log away, and forgets the menu they sat in, so a Viking sits there again
		/// once the mod's back on
		/// </summary>
		public static void Stop()
		{
			if (viking != null)
			{
				Object.Destroy(viking);
			}
			if (log != null)
			{
				Object.Destroy(log);
			}
			viking = null;
			log = null;
			animator = null;
			pose = null;
			seatedFor = null;
		}

		/// <summary>
		/// Puts the sitting log on the ground on the far side of the fire from the player's character, facing the fire,
		/// and seats a new Viking on one of its seats at random
		/// </summary>
		/// <param name="menu">The main menu</param>
		private static void Seat(FejdStartup menu)
		{
			Stop();
			seatedFor = menu;
			GameObject fire = GameObject.Find(FireName);
			GameObject prefab = LogPiece();
			if (fire == null || menu.m_characterPreviewPoint == null || menu.m_playerPrefab == null || prefab == null)
			{
				Plugin.Log.LogInfo("No Viking sits by the main menu's fire - found " + ((fire != null) ? "" : "no fire, ") + ((prefab != null) ? "" : "no sitting log, ") + "the character's spot " + (menu.m_characterPreviewPoint != null));
				return;
			}
			Vector3 firePosition = fire.transform.position;
			Vector3 spot = LogSpot(firePosition, menu.m_characterPreviewPoint.position);
			spot.y = GroundAt(spot, firePosition.y);
			Vector3 away = spot - firePosition;
			away.y = 0f;
			log = Strip(prefab, spot, Quaternion.LookRotation(away.normalized), out Chair[] seats);
			if (seats.Length == 0)
			{
				return;
			}
			Chair seat = seats[Random.Range(0, seats.Length)];
			pose = seat.m_attachAnimation;
			Transform attach = ((seat.m_attachPoint != null) ? seat.m_attachPoint : seat.transform);
			viking = MakeViking(menu.m_playerPrefab, attach.position, attach.rotation);
			foreach (Chair each in seats)
			{
				Object.Destroy(each);
			}
		}

		/// <summary>
		/// Finds the sitting log among the pieces the hammer builds
		/// </summary>
		/// <returns>Its prefab, or null when there's no hammer or it isn't among them</returns>
		private static GameObject LogPiece()
		{
			GameObject hammer = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(Hammer) : null);
			ItemDrop drop = ((hammer != null) ? hammer.GetComponent<ItemDrop>() : null);
			PieceTable pieces = ((drop != null) ? drop.m_itemData.m_shared.m_buildPieces : null);
			if (pieces == null)
			{
				return(null);
			}
			return(pieces.m_pieces.Find((GameObject piece) => piece != null && piece.name == LogPrefab));
		}

		/// <summary>
		/// Makes a copy of the sitting log with only how it looks - its game parts taken off before they wake, as new as
		/// it's built - keeping its seats' Chair parts until the Viking is seated
		/// </summary>
		/// <param name="prefab">The sitting log's prefab</param>
		/// <param name="position">Where it stands</param>
		/// <param name="rotation">Which way it's turned</param>
		/// <param name="seats">Set to its seats</param>
		/// <returns>The copy</returns>
		private static GameObject Strip(GameObject prefab, Vector3 position, Quaternion rotation, out Chair[] seats)
		{
			GameObject holder = new GameObject("MenuLogHolder");
			holder.SetActive(false);
			GameObject copy = Object.Instantiate(prefab, holder.transform);
			copy.name = "MenuSittingLog";
			foreach (MonoBehaviour part in copy.GetComponentsInChildren<MonoBehaviour>(true))
			{
				if (!(part is Chair))
				{
					Object.DestroyImmediate(part);
				}
			}
			foreach (string name in HiddenParts)
			{
				Transform hidden = copy.transform.Find(name);
				if (hidden != null)
				{
					hidden.gameObject.SetActive(false);
				}
			}
			seats = copy.GetComponentsInChildren<Chair>(true);
			foreach (Chair seat in seats)
			{
				seat.enabled = false;
			}
			copy.transform.SetParent(null, false);
			copy.transform.SetPositionAndRotation(position, rotation);
			Object.Destroy(holder);
			return(copy);
		}

		/// <summary>
		/// Makes a Viking of the Meadows sitting at a seat - the player's prefab made the way the main menu makes the
		/// player's character, with a Meadows Viking's rolled looks and one of the Meadows' armor sets at random on
		/// </summary>
		/// <param name="playerPrefab">The main menu's player prefab</param>
		/// <param name="position">Where they sit</param>
		/// <param name="rotation">Which way they face</param>
		/// <returns>The Viking</returns>
		private static GameObject MakeViking(GameObject playerPrefab, Vector3 position, Quaternion rotation)
		{
			ZNetView.m_forceDisableInit = true;
			GameObject made;
			try
			{
				made = Object.Instantiate(playerPrefab, position, rotation);
			}
			finally
			{
				ZNetView.m_forceDisableInit = false;
			}
			made.name = "MenuViking";
			Object.Destroy(made.GetComponent<Rigidbody>());
			foreach (Animator each in made.GetComponentsInChildren<Animator>())
			{
				each.updateMode = AnimatorUpdateMode.Normal;
			}
			animator = made.GetComponentInChildren<Animator>();
			Player body = made.GetComponent<Player>();
			if (body == null)
			{
				return(made);
			}
			VikingData data = VikingGear.RollData(0);
			body.SetPlayerModel(data.Model);
			body.SetSkinColor(data.SkinColor);
			body.SetHairColor(data.HairColor);
			body.SetHair(data.Hair);
			body.SetBeard(data.Beard);
			ArmorSet[] sets = VikingGear.Get(0).Armor;
			ArmorSet set = sets[Random.Range(0, sets.Length)];
			foreach (string item in new[] { set.Chest, set.Legs, set.Helmet, set.Cape })
			{
				Wear(body, item);
			}
			return(made);
		}

		/// <summary>
		/// Puts a piece of armor on the Viking
		/// </summary>
		/// <param name="body">The Viking</param>
		/// <param name="item">The armor's item name, or null for none</param>
		private static void Wear(Player body, string item)
		{
			if (string.IsNullOrEmpty(item))
			{
				return;
			}
			ItemDrop.ItemData worn = body.GetInventory().AddItem(item, 1, 1, 0, 0L, "", false);
			if (worn != null)
			{
				body.EquipItem(worn, false);
			}
		}

		/// <summary>
		/// Finds the height of the ground under a spot, falling back to a height when nothing is found under it
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="fallback">The height when there's no ground under it</param>
		/// <returns>The height</returns>
		private static float GroundAt(Vector3 spot, float fallback)
		{
			Vector3 from = new Vector3(spot.x, fallback + GroundAbove, spot.z);
			if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, GroundAbove + GroundBelow, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
			{
				return(hit.point.y);
			}
			return(fallback);
		}

		/// <summary>
		/// Works out where the sitting log's middle stands - LogDistance from the fire's middle across the ground, on the
		/// far side of the fire from the player's character, at the fire's height
		/// </summary>
		/// <param name="fire">Where the fire stands</param>
		/// <param name="character">Where the player's character stands</param>
		/// <returns>The spot</returns>
		internal static Vector3 LogSpot(Vector3 fire, Vector3 character)
		{
			Vector3 away = fire - character;
			away.y = 0f;
			if (away.sqrMagnitude < 0.0001f)
			{
				away = Vector3.forward;
			}
			return(fire + away.normalized * LogDistance);
		}
	}
}
