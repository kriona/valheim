using System.Collections.Generic;
using Kriona.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CreatureMarker
{
	/// <summary>
	/// Colored arrows above marked creatures, pinned to the screen edge and pointing at them when they are off-screen,
	/// with an optional name label behind each arrow, and a red ! after the name of a creature that leaves players alone
	/// until provoked and has been, or of a friendly one of the Dvergr's and Vikings' faction that's alerted
	/// </summary>
	/// <remarks>
	/// The markers live in a canvas of their own under the enemy HUD root, so they hide along with the health bars,
	/// but sort above the HUD canvas so an arrow pinned to the screen edge isn't hidden behind the minimap. The enemy
	/// HUD root is given a canvas sorted just above the markers', so the game's own names, health bars and alert icons
	/// draw over them, and so are the hammer's build menu and the HUD's health and food, forsaken power and status
	/// effects. Markers drawn over each other go by how far their creatures are from the camera, the nearest on top,
	/// with a talking creature's counted as nearest of all
	/// </remarks>
	public class MarkerHud
	{
		/// <summary>
		/// Above the HUD canvas holding the minimap (400) and below the top left messages (500), the inventory and
		/// every other screen opened over the game
		/// </summary>
		private const int SortingOrder = 450;

		/// <summary>
		/// The health and food, forsaken power and status effects', just above the markers' and below the enemy HUD's
		/// </summary>
		private const int HudPanelSortingOrder = 452;

		/// <summary>
		/// The enemy HUD's, just above the markers' and below Viking Villages' speech (460)
		/// </summary>
		private const int GameHudSortingOrder = 455;

		/// <summary>
		/// The enemy HUD's while the big map or the black loading screen shows, just below the game's HUD (400), whose
		/// canvas holds both, so the names and health bars are covered by them
		/// </summary>
		private const int GameHudCoveredOrder = 399;

		/// <summary>
		/// The hammer's build menu's, above the markers' and Viking Villages' speech, and below the top left messages
		/// </summary>
		private const int BuildMenuSortingOrder = 470;
		private const float HeadOffset = 0.4f;
		private const float EdgeMargin = 40f;
		private const float BobSpeed = 5f;
		private const float LabelGap = 2f;
		private const float LabelFontSize = 16f;
		private const float GameHudGap = 4f;

		/// <summary>
		/// How many meters higher than the player a target has to be for its arrow to be pinned to the top half of the
		/// screen, so uneven ground doesn't count as higher
		/// </summary>
		private const float HigherMargin = 1f;
		private static readonly Vector2 ArrowSize = new Vector2(24f, 32f);
		internal static readonly Color OutlineColor = ArrowSprite.OutlineColor;

		/// <summary>
		/// The red ! after the name of a creature that's been provoked or alerted - its text, size, the box it's centered in and how
		/// far it stands from the name, in canvas units, and its color
		/// </summary>
		private const string AlarmText = "!";
		private const float AlarmFontSize = 26f;
		private static readonly Vector2 AlarmSize = new Vector2(12f, 30f);
		private const float AlarmGap = 2f;
		private static readonly Color AlarmColor = new Color(1f, 0.15f, 0.15f, 1f);

		/// <summary>
		/// One creature's, fish's or bird's arrow and name label
		/// </summary>
		/// <remarks>
		/// The label is a sibling of the arrow so it stays upright when the arrow rotates at the screen edge
		/// </remarks>
		private class Marker
		{
			public Image arrow;
			public TextMeshProUGUI label;

			/// <summary>
			/// The red ! after the name, or beside the arrow while the label shows nothing, shown while the creature has
			/// been provoked, or is friendly, of the Dvergr's and Vikings' faction and alerted, unless the game's own !
			/// shows above it
			/// </summary>
			public TextMeshProUGUI alarm;
			public Object source;

			/// <summary>
			/// The name token the name was looked up from, since the traders and pets seen through one portal share it as
			/// their source
			/// </summary>
			public string nameToken;

			/// <summary>
			/// The target's localized name, followed by the stack size for a stack of items or how many items share it for
			/// a group, looked up when the marker is given a new target or either of those changes
			/// </summary>
			public string name;

			/// <summary>
			/// The stack size and the group's size in the name
			/// </summary>
			public int count;
			public int grouped;

			/// <summary>
			/// The name, level, star color and distance in the label's text, so the text is only rebuilt when one of
			/// them changes
			/// </summary>
			/// <remarks>
			/// The name is null when names are hidden, the level is 0 when levels are hidden and the distance is -1
			/// when distances are hidden, so a distance of -2 means the text hasn't been set
			/// </remarks>
			public string shownName;
			public int shownLevel;
			public bool shownFish;
			public Color shownColor;
			public int shownDistance = -2;

			/// <summary>
			/// The label's text measured in canvas units, when the text is set, since TMP lays the text out again each
			/// time it is measured
			/// </summary>
			public Vector2 labelSize;
		}

		private readonly List<Marker> markers = new List<Marker>();

		/// <summary>
		/// The creature whose marker each grouped creature shared last frame, its own when it was first of its group or
		/// on its own, so it stays with that group (see CreatureGroups)
		/// </summary>
		private readonly Dictionary<Object, Object> groupedWith = new Dictionary<Object, Object>();

		/// <summary>
		/// Reused while grouping each frame - the creatures that can be grouped, by their places in the marked list,
		/// where their arrows land, their kinds and where in these lists the first of their last group is, each one's
		/// place in these lists by its creature, each group's target by its first creature, and the targets shown
		/// </summary>
		private readonly List<int> groupCandidates = new List<int>();
		private readonly List<Vector2> groupPoints = new List<Vector2>();
		private readonly List<int> groupKinds = new List<int>();
		private readonly List<int> groupPrevious = new List<int>();
		private readonly Dictionary<Object, int> candidateOf = new Dictionary<Object, int>();
		private readonly Dictionary<Object, Target> groupTargets = new Dictionary<Object, Target>();
		private readonly List<Target> shownTargets = new List<Target>();

		/// <summary>
		/// The mask cutting the markers seen through each portal to its opening, by portal
		/// </summary>
		private readonly Dictionary<Object, OpeningMask> masks = new Dictionary<Object, OpeningMask>();

		/// <summary>
		/// The masks shaped this frame, so the others can be hidden
		/// </summary>
		private readonly HashSet<OpeningMask> masksShaped = new HashSet<OpeningMask>();

		/// <summary>
		/// Reused for the portals whose masks are removed once the portal is gone
		/// </summary>
		private readonly List<Object> masksGone = new List<Object>();

		/// <summary>
		/// Reused for an opening's outline on screen
		/// </summary>
		private readonly List<Vector2> openingPoints = new List<Vector2>();
		private GameObject root;

		/// <summary>
		/// The markers' canvas under the enemy HUD root
		/// </summary>
		private RectTransform layer;
		private Sprite sprite;

		/// <summary>
		/// The star shown for each of a creature's stars, set up when the first label is created
		/// </summary>
		private readonly LevelStars stars = new LevelStars();

		/// <summary>
		/// Reused when measuring the game's own HUD above a creature
		/// </summary>
		private readonly List<Graphic> graphics = new List<Graphic>();
		private readonly Vector3[] corners = new Vector3[4];

		/// <summary>
		/// The markers shown this frame and how near each counts for drawing over the others (see LayerKey), and the
		/// markers in the order they were last drawn in, farthest first
		/// </summary>
		private readonly List<Marker> shown = new List<Marker>();
		private readonly List<float> shownKeys = new List<float>();
		private readonly List<int> order = new List<int>();
		private readonly List<Marker> drawn = new List<Marker>();

		/// <summary>
		/// Whether a marker has moved to another parent since the markers were last put in order, which puts it last
		/// </summary>
		private bool reparented;

		/// <summary>
		/// The canvas given to the enemy HUD root, or null when the root had one of its own, and the root's canvas sorted
		/// above the markers either way
		/// </summary>
		private Canvas gameHudCanvas;
		private Canvas raisedGameHud;

		/// <summary>
		/// The sorting the root's own canvas had before it was sorted above the markers, put back when they're removed
		/// </summary>
		private bool gameHudOverrideSorting;
		private int gameHudSortingOrder;

		/// <summary>
		/// The HUD whose build menu and panels were sorted above the markers, and the canvases and raycasters given to
		/// the build menu and to the panels
		/// </summary>
		private Hud raisedHud;
		private readonly List<Component> buildMenuParts = new List<Component>();
		private readonly List<Component> hudPanelParts = new List<Component>();

		/// <summary>
		/// Shows an arrow for each marked creature, fish and bird when Show On Screen is on and hides the spare ones,
		/// showing none while the large map or the loading screen is shown since they would be drawn over it
		/// </summary>
		/// <param name="marked">The living marked creatures and the marked fish and birds within range</param>
		/// <param name="player">The local player</param>
		public void Update(List<Target> marked, Player player)
		{
			EnemyHud enemyHud = EnemyHud.instance;
			Camera camera = Utils.GetMainCamera();
			if (enemyHud == null || camera == null)
			{
				return;
			}
			if (root != enemyHud.m_hudRoot)
			{
				// The markers were destroyed along with the previous HUD root
				root = enemyHud.m_hudRoot;
				markers.Clear();
				masks.Clear();
				drawn.Clear();
				RaiseGameHud();
				layer = CreateLayer();
			}
			if (Hud.instance != null && Hud.instance != raisedHud)
			{
				RaiseHud(Hud.instance);
			}
			SortParts(buildMenuParts, BuildMenuSortingOrder);
			int used = 0;
			shown.Clear();
			shownKeys.Clear();
			bool largeMap = (Minimap.instance != null && Minimap.instance.m_mode == Minimap.MapMode.Large);
			bool loading = IsLoadingScreenShown();
			SortGameHud(largeMap || loading);
			SortHudPanels(largeMap || loading);
			if (CreatureConfig.ShowOnScreen && !largeMap && !loading)
			{
				bool showName = CreatureConfig.ShowName;
				bool showDistance = CreatureConfig.ShowDistance;
				bool showLevel = CreatureConfig.ShowLevel;
				bool showLabel = (showName || showDistance || showLevel);
				float farDistanceSquared = CreatureConfig.FarDistance * CreatureConfig.FarDistance;
				Vector3 farScale = Vector3.one * CreatureConfig.FarScale;
				Vector3 playerPosition = player.transform.position;
				foreach (Target target in GroupCreatures(marked, enemyHud, camera, playerPosition))
				{
					Marker marker = GetMarker(used, enemyHud);
					used++;
					Transform parent = layer;
					if (target.throughPortal)
					{
						OpeningMask mask = GetOpeningMask(target.source, camera);
						if (mask == null)
						{
							SetActive(marker.arrow.gameObject, false);
							SetActive(marker.label.gameObject, false);
							SetActive(marker.alarm.gameObject, false);
							continue;
						}
						parent = mask.transform;
					}
					else if (PortalNpcs.IsHiddenByView(target.top, camera.transform.position, target.source))
					{
						SetActive(marker.arrow.gameObject, false);
						SetActive(marker.label.gameObject, false);
						SetActive(marker.alarm.gameObject, false);
						continue;
					}
					if (marker.arrow.transform.parent != parent)
					{
						marker.arrow.transform.SetParent(parent, false);
						marker.label.transform.SetParent(parent, false);
						marker.alarm.transform.SetParent(parent, false);
						reparented = true;
					}
					float distanceSquared = Vector3.SqrMagnitude(target.position - playerPosition);
					Vector3 scale = ((distanceSquared > farDistanceSquared) ? farScale : Vector3.one);
					// The label and the ! are scaled along with the arrow, so placing them can go by the arrow's scale alone
					marker.arrow.rectTransform.localScale = scale;
					marker.label.rectTransform.localScale = scale;
					marker.alarm.rectTransform.localScale = scale;
					marker.arrow.color = target.color;
					// While the game's HUD shows the name and level above an on-screen creature, the arrow sits above it and
					// the label leaves them out - an arrow pinned to the screen edge is away from the HUD, so it keeps them
					GameObject chatText = (target.chatText ? target.source as GameObject : null);
					float gameHudHeight = (target.chatText ? GetHeightAbove(chatText) : GetGameHudHeight(enemyHud, target.source));
					Rect? dialog = GetDialogRect(target.source);
					shown.Add(marker);
					shownKeys.Add(LayerKey(Vector3.SqrMagnitude(target.position - camera.transform.position), dialog.HasValue));
					bool higher = (target.position.y > playerPosition.y + HigherMargin);
					Vector2 pointing;
					bool onScreen;
					if (gameHudHeight >= 0f)
					{
						pointing = Place(marker.arrow.rectTransform, camera, target.top, gameHudHeight + GameHudGap, dialog, scale.x, higher, out onScreen);
					}
					else
					{
						pointing = Place(marker.arrow.rectTransform, camera, target.top + Vector3.up * HeadOffset, 0f, dialog, scale.x, higher, out onScreen);
					}
					// The game's own ! above an on-screen creature stands in for the marker's, so only one shows
					bool gameAlarm = (onScreen && gameHudHeight >= 0f && ShowsGameAlarm(enemyHud, target.source));
					SetActive(marker.alarm.gameObject, (target.provoked || target.alerted) && !gameAlarm);
					// A ping's or shout's text is moved behind the arrow when it's pinned to the screen edge, so it always
					// shows the sender
					float textBehind = 0f;
					if (target.chatText && !onScreen)
					{
						textBehind = PlaceChatText(marker, chatText, pointing);
					}
					bool underGameHud = ((gameHudHeight >= 0f && onScreen) || target.chatText);
					bool showText = (underGameHud ? showDistance : showLabel);
					SetActive(marker.label.gameObject, showText);
					if (showText)
					{
						if (marker.source != target.source || marker.nameToken != target.nameToken || marker.count != target.count || marker.grouped != target.grouped)
						{
							marker.source = target.source;
							marker.nameToken = target.nameToken;
							marker.count = target.count;
							marker.grouped = target.grouped;
							marker.name = Localization.instance.Localize(target.nameToken);
							if (target.grouped > 1)
							{
								marker.name += " (x" + target.grouped + ")";
							}
							else if (target.count > 1)
							{
								// The game shows a stack's size the same way when it lies on the ground
								marker.name += " x" + target.count;
							}
						}
						int distance = (showDistance ? Mathf.RoundToInt(Mathf.Sqrt(distanceSquared)) : -1);
						// A speech bubble that already names the creature, like a Viking Villages Viking's, leaves the name out too
						bool named = (dialog.HasValue && BubbleNames(target.source, marker.name));
						string name = ((showName && !underGameHud && !named) ? (onScreen ? marker.name : FirstLine(marker.name)) : null);
						int level = ((showLevel && !underGameHud) ? target.level : 0);
						SetLabelText(marker, name, level, target.fish, target.color, distance);
						marker.label.color = target.color;
						PlaceLabel(marker, pointing, textBehind);
					}
					if (marker.alarm.gameObject.activeSelf)
					{
						PlaceAlarm(marker);
					}
				}
			}
			PutInOrder();
			HideFrom(used);
			HideUnusedMasks();
		}

		/// <summary>
		/// Hides every marker and puts the game's names, health bars and HUD panels behind the loading screen, until the
		/// next Update
		/// </summary>
		public void Hide()
		{
			// The markers are destroyed along with the HUD root their canvas is under
			if (layer == null)
			{
				return;
			}
			HideFrom(0);
			SortGameHud(true);
			SortHudPanels(true);
		}

		/// <summary>
		/// Hides the markers from an index on
		/// </summary>
		/// <param name="first">The index of the first marker hidden</param>
		private void HideFrom(int first)
		{
			for (int i = first; i < markers.Count; i++)
			{
				markers[i].source = null;
				markers[i].shownName = null;
				markers[i].shownDistance = -2;
				SetActive(markers[i].arrow.gameObject, false);
				SetActive(markers[i].label.gameObject, false);
				SetActive(markers[i].alarm.gameObject, false);
			}
		}

		/// <summary>
		/// Lists the targets to show on screen, with the creatures past Creature Group Distance whose arrows land close
		/// together - of the same kind, color and level, of the same profession for Viking Villages' city Vikings whose
		/// profession the player knows (see CityVikings.ShownProfession), zombies only with zombies, and
		/// either on screen or pinned to its edge - sharing one marker at their middle, named after their kind with the
		/// stars they share and how many there are, like Viking (x5) or Zombie Viking (x3) (see CreatureGroups and
		/// ZombieNames). Players, ping
		/// and shout texts, what's seen through a portal, creatures that have a red !, are talking or have the game's own
		/// name showing above them, and Viking Villages' wandering traders and their guards (see TraderParties) keep markers
		/// of their own. Each target keeps its place in the list, a group taking its
		/// first creature's
		/// </summary>
		/// <param name="marked">The marked targets</param>
		/// <param name="enemyHud">The enemy HUD, for whether the game shows a creature's name</param>
		/// <param name="camera">The main camera</param>
		/// <param name="playerPosition">Where the local player is</param>
		/// <returns>The targets to show, marked itself when creatures aren't grouped</returns>
		private List<Target> GroupCreatures(List<Target> marked, EnemyHud enemyHud, Camera camera, Vector3 playerPosition)
		{
			float beyond = CreatureConfig.CreatureGroupDistance;
			if (beyond <= 0f)
			{
				groupedWith.Clear();
				return(marked);
			}
			float beyondSquared = beyond * beyond;
			Vector2 screenSize = new Vector2(Screen.width, Screen.height);
			groupCandidates.Clear();
			groupPoints.Clear();
			groupKinds.Clear();
			groupPrevious.Clear();
			candidateOf.Clear();
			for (int i = 0; i < marked.Count; i++)
			{
				Target target = marked[i];
				Character character = target.source as Character;
				if (character == null || character is Player || target.provoked || target.alerted || target.throughPortal || target.chatText || Vector3.SqrMagnitude(target.position - playerPosition) <= beyondSquared || TraderParties.InParty(character))
				{
					continue;
				}
				if (GetDialogRect(target.source).HasValue || GetGameHudHeight(enemyHud, target.source) >= 0f)
				{
					continue;
				}
				Vector3 screen = camera.WorldToScreenPointScaled(target.top);
				bool onScreen = ScreenEdge.OnScreen(screen, screenSize);
				Vector2 point = (onScreen ? (Vector2)screen : ScreenEdge.Pin(screen, screenSize, EdgeMargin, target.position.y > playerPosition.y + HigherMargin, out Vector2 _));
				int prefab = ((character.m_nview != null && character.m_nview.IsValid()) ? character.m_nview.GetZDO().GetPrefab() : character.m_name.GetStableHashCode());
				int profession = CityVikings.ShownProfession(character);
				candidateOf[target.source] = groupCandidates.Count;
				groupCandidates.Add(i);
				groupPoints.Add(point);
				groupKinds.Add(CreatureGroups.Kind(prefab, target.color.GetHashCode(), target.level, profession, CreatureConfig.IsZombie(character), onScreen));
			}
			foreach (int i in groupCandidates)
			{
				int previous = -1;
				if (groupedWith.TryGetValue(marked[i].source, out Object first) && first != null && candidateOf.TryGetValue(first, out int place))
				{
					previous = place;
				}
				groupPrevious.Add(previous);
			}
			float scale = Screen.height / CreatureGroups.ReferenceHeight;
			List<List<int>> groups = CreatureGroups.Group(groupPoints, groupKinds, groupPrevious, CreatureGroups.JoinReach * scale, CreatureGroups.LeaveReach * scale);
			groupedWith.Clear();
			groupTargets.Clear();
			foreach (List<int> group in groups)
			{
				Target first = marked[groupCandidates[group[0]]];
				Vector3 position = Vector3.zero;
				Vector3 top = Vector3.zero;
				foreach (int member in group)
				{
					Target target = marked[groupCandidates[member]];
					groupedWith[target.source] = first.source;
					position += target.position;
					top += target.top;
				}
				if (group.Count > 1)
				{
					first.position = position / group.Count;
					first.top = top / group.Count;
					Character kind = (Character)first.source;
					first.nameToken = ZombieNames.Name(kind.m_name, CreatureConfig.IsZombie(kind), ZombieNames.Word());
					first.grouped = group.Count;
				}
				groupTargets[first.source] = first;
			}
			shownTargets.Clear();
			for (int i = 0; i < marked.Count; i++)
			{
				if (!candidateOf.ContainsKey(marked[i].source))
				{
					shownTargets.Add(marked[i]);
				}
				else if (groupTargets.TryGetValue(marked[i].source, out Target group))
				{
					shownTargets.Add(group);
				}
			}
			return(shownTargets);
		}

		/// <summary>
		/// The mask cutting the markers seen through a portal to its opening, shaped to where the opening is on screen
		/// the first time it is asked for in a frame
		/// </summary>
		/// <param name="portal">The portal</param>
		/// <param name="camera">The main camera</param>
		/// <returns>The mask, or null when the opening can't be placed on screen</returns>
		private OpeningMask GetOpeningMask(Object portal, Camera camera)
		{
			if (masks.TryGetValue(portal, out OpeningMask mask) && masksShaped.Contains(mask))
			{
				return(mask);
			}
			if (!PortalNpcs.GetOpeningOnScreen(portal as Transform, camera, openingPoints, out Vector2 center))
			{
				return(null);
			}
			if (mask == null)
			{
				mask = OpeningMask.Create(layer);
				masks[portal] = mask;
			}
			SetActive(mask.gameObject, true);
			mask.SetShape(openingPoints, center);
			masksShaped.Add(mask);
			return(mask);
		}

		/// <summary>
		/// Hides the masks of portals with no markers this frame and removes those of portals that are gone
		/// </summary>
		private void HideUnusedMasks()
		{
			foreach (KeyValuePair<Object, OpeningMask> entry in masks)
			{
				if (entry.Key == null)
				{
					masksGone.Add(entry.Key);
				}
				else if (!masksShaped.Contains(entry.Value))
				{
					SetActive(entry.Value.gameObject, false);
				}
			}
			foreach (Object portal in masksGone)
			{
				OpeningMask mask = masks[portal];
				// Markers left under the mask are out of use, and go back to the canvas so they aren't destroyed with it
				foreach (Marker marker in markers)
				{
					if (marker.arrow.transform.parent == mask.transform)
					{
						marker.arrow.transform.SetParent(layer, false);
						marker.label.transform.SetParent(layer, false);
						marker.alarm.transform.SetParent(layer, false);
						reparented = true;
					}
				}
				Object.Destroy(mask.gameObject);
				masks.Remove(portal);
			}
			masksGone.Clear();
			masksShaped.Clear();
		}

		/// <summary>
		/// Draws the markers shown this frame over each other by how near their creatures are (see LayerKey), the
		/// farthest first, moving them only when the order has changed, since moving them has the canvas sort them again
		/// </summary>
		/// <remarks>
		/// Markers seen through a portal are put in order within the portal's mask, which draws under the rest
		/// </remarks>
		private void PutInOrder()
		{
			DrawOrder(shownKeys, order);
			bool same = (!reparented && order.Count == drawn.Count);
			for (int i = 0; same && i < order.Count; i++)
			{
				same = (drawn[i] == shown[order[i]]);
			}
			if (same)
			{
				return;
			}
			reparented = false;
			drawn.Clear();
			foreach (int index in order)
			{
				Marker marker = shown[index];
				marker.arrow.transform.SetAsLastSibling();
				marker.label.transform.SetAsLastSibling();
				marker.alarm.transform.SetAsLastSibling();
				drawn.Add(marker);
			}
		}

		/// <summary>
		/// Works out how near a marker counts for drawing over the others - its creature's distance from the camera
		/// squared, or nearer than anything while the creature is talking, so its marker stays with its speech bubble
		/// </summary>
		/// <param name="distanceSquared">The creature's distance from the camera, squared</param>
		/// <param name="talking">Whether the creature has a speech bubble showing</param>
		/// <returns>The key, lower for nearer</returns>
		internal static float LayerKey(float distanceSquared, bool talking)
		{
			return(talking ? -1f : distanceSquared);
		}

		/// <summary>
		/// Lists the order markers are drawn in, the farthest first so the nearest are drawn over it - markers as near
		/// as each other keep the order they're listed in, so they don't swap places from frame to frame
		/// </summary>
		/// <param name="keys">How near each marker counts (see LayerKey)</param>
		/// <param name="order">Set to the markers' indexes in the order they're drawn in</param>
		internal static void DrawOrder(List<float> keys, List<int> order)
		{
			order.Clear();
			for (int i = 0; i < keys.Count; i++)
			{
				order.Add(i);
			}
			order.Sort((int a, int b) =>
			{
				int byKey = keys[b].CompareTo(keys[a]);
				return((byKey != 0) ? byKey : a.CompareTo(b));
			});
		}

		/// <summary>
		/// Sorts the enemy HUD root above the markers' canvas, giving it a canvas of its own, so the game's names, health
		/// bars and alert icons draw over the markers
		/// </summary>
		private void RaiseGameHud()
		{
			gameHudCanvas = null;
			Canvas canvas = root.GetComponent<Canvas>();
			if (canvas == null)
			{
				canvas = root.AddComponent<Canvas>();
				gameHudCanvas = canvas;
			}
			else
			{
				gameHudOverrideSorting = canvas.overrideSorting;
				gameHudSortingOrder = canvas.sortingOrder;
			}
			canvas.overrideSorting = true;
			canvas.sortingOrder = GameHudSortingOrder;
			raisedGameHud = canvas;
		}

		/// <summary>
		/// Sorts the enemy HUD above the markers, or while the big map or the loading screen shows, just behind them, so
		/// the game's names and health bars don't show over the map
		/// </summary>
		/// <param name="covered">Whether the big map or the loading screen shows</param>
		private void SortGameHud(bool covered)
		{
			int wanted = (covered ? GameHudCoveredOrder : GameHudSortingOrder);
			if (raisedGameHud != null && raisedGameHud.sortingOrder != wanted)
			{
				raisedGameHud.sortingOrder = wanted;
			}
		}

		/// <summary>
		/// Gives canvases to the hammer's build menu - the piece list the hammer opens (BuildUi), the game's older piece
		/// list, and the selected piece's requirements - and to the HUD's health and food, forsaken power and status
		/// effects, so they can be sorted above the markers
		/// </summary>
		/// <param name="hud">The game's HUD</param>
		private void RaiseHud(Hud hud)
		{
			// The previous HUD's parts were destroyed along with it
			buildMenuParts.Clear();
			hudPanelParts.Clear();
			raisedHud = hud;
			AddCanvas(hud.m_buildUi, buildMenuParts);
			AddCanvas((hud.m_buildHud != null) ? hud.m_buildHud.transform : null, buildMenuParts);
			AddCanvas((hud.m_pieceSelectionWindow != null) ? hud.m_pieceSelectionWindow.transform : null, buildMenuParts);
			AddCanvas(hud.m_healthPanel, hudPanelParts);
			AddCanvas(hud.m_gpRoot, hudPanelParts);
			AddCanvas(hud.m_statusEffectListRoot, hudPanelParts);
		}

		/// <summary>
		/// Gives a piece of the HUD its own canvas and a raycaster, without which its buttons would take no clicks. One
		/// that has a canvas already is left alone
		/// </summary>
		/// <param name="piece">A component on the piece, or null when the HUD doesn't have it</param>
		/// <param name="parts">The list the canvas and raycaster are added to</param>
		private static void AddCanvas(Component piece, List<Component> parts)
		{
			if (piece == null || piece.GetComponent<Canvas>() != null)
			{
				return;
			}
			parts.Add(piece.gameObject.AddComponent<Canvas>());
			parts.Add(piece.gameObject.AddComponent<GraphicRaycaster>());
		}

		/// <summary>
		/// Sorts each canvas that's shown at an order, when it isn't already. Call it every frame
		/// </summary>
		/// <remarks>
		/// Unity drops the override sorting a nested canvas was given while inactive once it is shown, which leaves it
		/// sorted with the HUD, below the markers. A value set while the canvas is shown keeps
		/// </remarks>
		/// <param name="parts">The canvases, and their raycasters, which are skipped</param>
		/// <param name="sortingOrder">The order</param>
		private static void SortParts(List<Component> parts, int sortingOrder)
		{
			foreach (Component part in parts)
			{
				Canvas canvas = part as Canvas;
				if (canvas == null || !canvas.isActiveAndEnabled)
				{
					continue;
				}
				if (!canvas.overrideSorting || canvas.sortingOrder != sortingOrder)
				{
					canvas.overrideSorting = true;
					canvas.sortingOrder = sortingOrder;
				}
			}
		}

		/// <summary>
		/// Sorts the health and food, forsaken power and status effects above the markers, or while the big map or the
		/// loading screen shows, in their own places in the HUD, which draws both over them
		/// </summary>
		/// <param name="covered">Whether the big map or the loading screen shows</param>
		private void SortHudPanels(bool covered)
		{
			if (!covered)
			{
				SortParts(hudPanelParts, HudPanelSortingOrder);
				return;
			}
			foreach (Component part in hudPanelParts)
			{
				Canvas canvas = part as Canvas;
				if (canvas != null && canvas.overrideSorting)
				{
					canvas.overrideSorting = false;
				}
			}
		}

		/// <summary>
		/// Removes the canvases and raycasters given to pieces of the HUD
		/// </summary>
		/// <param name="parts">The canvases and raycasters, each canvas before its raycaster</param>
		private static void RemoveParts(List<Component> parts)
		{
			// Each raycaster goes before its canvas, which it needs, so the canvas can be removed
			for (int i = parts.Count - 1; i >= 0; i--)
			{
				if (parts[i] != null)
				{
					Object.DestroyImmediate(parts[i]);
				}
			}
			parts.Clear();
		}

		/// <summary>
		/// Whether the game's black loading screen is shown, as it is while teleporting, sleeping or dead, or the game is
		/// logging out or quitting
		/// </summary>
		/// <remarks>
		/// The loading screen is part of the HUD canvas, which the markers' canvas sorts above. Logging out turns it on in
		/// the HUD's LateUpdate, which can run after the markers are placed, and the start scene loads before another
		/// frame is drawn, so the frame drawn then stays on screen while it loads
		/// </remarks>
		/// <returns>True when the loading screen is shown, even while it is fading in or out, or the game is shutting down</returns>
		private static bool IsLoadingScreenShown()
		{
			if (Game.instance != null && Game.instance.IsShuttingDown())
			{
				return(true);
			}
			Hud hud = Hud.instance;
			return(hud != null && hud.m_loadingScreen != null && hud.m_loadingScreen.gameObject.activeSelf);
		}

		/// <summary>
		/// Removes the markers' canvas along with the markers, the canvases given to the enemy HUD root, the build
		/// menu and the HUD's panels, the generated sprite and the star sprite asset
		/// </summary>
		public void Destroy()
		{
			stars.Destroy();
			if (layer != null)
			{
				Object.Destroy(layer.gameObject);
			}
			if (gameHudCanvas != null)
			{
				Object.Destroy(gameHudCanvas);
				gameHudCanvas = null;
			}
			else if (raisedGameHud != null)
			{
				raisedGameHud.overrideSorting = gameHudOverrideSorting;
				raisedGameHud.sortingOrder = gameHudSortingOrder;
			}
			raisedGameHud = null;
			RemoveParts(buildMenuParts);
			RemoveParts(hudPanelParts);
			raisedHud = null;
			markers.Clear();
			masks.Clear();
			drawn.Clear();
			if (sprite != null)
			{
				Object.Destroy(sprite.texture);
				Object.Destroy(sprite);
			}
		}

		/// <summary>
		/// Puts the arrow's tip just above the target, or on the screen edge in the target's direction when it is off-screen
		/// </summary>
		/// <param name="arrow">The arrow to move</param>
		/// <param name="camera">The main camera</param>
		/// <param name="target">World point the arrow points at</param>
		/// <param name="lift">How many screen pixels above the target an on-screen arrow's tip sits</param>
		/// <param name="dialog">The screen rectangle of the target's speech bubble, which an on-screen arrow sits above
		/// when the bubble would cover it, or null when the target isn't talking</param>
		/// <param name="size">The marker's scale, which shrinks the bob along with the arrow</param>
		/// <param name="higher">Whether the target is higher than the player, which lets an off-screen arrow be pinned to
		/// the top half of the screen - otherwise it is mirrored into the bottom half, on the same side</param>
		/// <param name="onScreen">Set to whether the target is on screen, rather than the arrow pinned to the edge</param>
		/// <returns>The screen direction the arrow points in, as a unit vector</returns>
		private static Vector2 Place(RectTransform arrow, Camera camera, Vector3 target, float lift, Rect? dialog, float size, bool higher, out bool onScreen)
		{
			Vector3 screen = camera.WorldToScreenPointScaled(target);
			Vector2 screenSize = new Vector2(Screen.width, Screen.height);
			onScreen = ScreenEdge.OnScreen(screen, screenSize);
			if (onScreen)
			{
				float tip = screen.y + lift;
				if (dialog.HasValue)
				{
					Rect bubble = dialog.Value;
					float halfArrow = ArrowSize.x * 0.5f * arrow.lossyScale.x;
					if (bubble.yMax > tip && screen.x + halfArrow > bubble.xMin && screen.x - halfArrow < bubble.xMax)
					{
						tip = bubble.yMax + GameHudGap;
					}
				}
				arrow.position = new Vector3(screen.x, tip + Bob(size), 0f);
				arrow.localRotation = Quaternion.identity;
				return(Vector2.down);
			}
			Vector2 edge = ScreenEdge.Pin(screen, screenSize, EdgeMargin, higher, out Vector2 direction);
			arrow.position = new Vector3(edge.x, edge.y, 0f);
			arrow.localRotation = Quaternion.Euler(0f, 0f, ScreenEdge.Angle(direction));
			return(direction);
		}

		/// <summary>
		/// How far an on-screen arrow is bobbed up right now
		/// </summary>
		/// <param name="size">The marker's scale, which shrinks the bob along with the arrow</param>
		/// <returns>The height, in screen pixels</returns>
		private static float Bob(float size)
		{
			return(Mathf.Abs(Mathf.Sin(Time.time * BobSpeed)) * CreatureConfig.BobHeight * size);
		}

		/// <summary>
		/// Measures the screen space a marker's label takes
		/// </summary>
		/// <param name="marker">The marker, its label placed</param>
		/// <returns>The space, in screen pixels</returns>
		private static Rect LabelSpace(Marker marker)
		{
			Vector2 size = marker.labelSize * marker.label.rectTransform.lossyScale.x;
			Vector3 center = marker.label.rectTransform.position;
			return(new Rect(center.x - size.x * 0.5f, center.y - size.y * 0.5f, size.x, size.y));
		}

		/// <summary>
		/// How far the top of the game's own name, stars and health bar sits above the creature's top point, in screen
		/// pixels, while the game shows them above the creature
		/// </summary>
		/// <remarks>
		/// The game places its HUD at the creature's top point, so measuring from the HUD's own position gives a height
		/// that holds whether the game has moved it yet this frame or not. Bosses are left out since their bar sits at
		/// the top of the screen
		/// </remarks>
		/// <param name="enemyHud">The enemy HUD</param>
		/// <param name="source">The marked Character, Trader, Petable, Fish, RandomFlyingBird, Leviathan, Odin, Raven, Valkyrie, SpawnArea, Pickable, PickableItem, ItemDrop, Container, TeleportWorld, TombStone or Teleport</param>
		/// <returns>The height, or -1 when the game isn't showing a name above the target</returns>
		private float GetGameHudHeight(EnemyHud enemyHud, Object source)
		{
			Character character = source as Character;
			if (character == null || character.IsBoss() || !enemyHud.m_huds.TryGetValue(character, out EnemyHud.HudData data))
			{
				return(-1f);
			}
			if (data.m_isMount || data.m_gui == null || !data.m_gui.activeSelf || data.m_name == null || !data.m_name.gameObject.activeInHierarchy)
			{
				return(-1f);
			}
			return(GetHeightAbove(data.m_gui));
		}

		/// <summary>
		/// Checks whether the game is showing its own ! above a creature's name
		/// </summary>
		/// <param name="enemyHud">The enemy HUD</param>
		/// <param name="source">The marked target</param>
		/// <returns>True when the game's ! is showing</returns>
		private static bool ShowsGameAlarm(EnemyHud enemyHud, Object source)
		{
			Character character = source as Character;
			if (character == null || !enemyHud.m_huds.TryGetValue(character, out EnemyHud.HudData data))
			{
				return(false);
			}
			return(data.m_alerted != null && data.m_alerted.gameObject.activeInHierarchy);
		}

		/// <summary>
		/// How far the top of a piece of the game's screen space UI, like a creature's health bar or a ping's text, sits
		/// above the UI object's own position, which the game puts at the world point it shows the UI above
		/// </summary>
		/// <param name="gui">The UI object, or null</param>
		/// <returns>The height in screen pixels, or -1 when the UI object is missing or hidden</returns>
		private float GetHeightAbove(GameObject gui)
		{
			if (gui == null || !gui.activeInHierarchy)
			{
				return(-1f);
			}
			float bottom = gui.transform.position.y;
			float top = bottom;
			if (GetGraphicsBounds(gui, out Rect bounds))
			{
				top = Mathf.Max(top, bounds.yMax);
			}
			return(top - bottom);
		}

		/// <summary>
		/// The screen rectangle of the speech bubble the game shows over a target that is talking, like a trader
		/// greeting the player
		/// </summary>
		/// <param name="source">The marked Character, Trader, Petable, Fish, RandomFlyingBird, Leviathan, Odin, Raven, Valkyrie, SpawnArea, Pickable, PickableItem, ItemDrop, Container, TeleportWorld, TombStone or Teleport</param>
		/// <returns>The bubble's rectangle in screen pixels, or null when the target has no bubble showing</returns>
		private Rect? GetDialogRect(Object source)
		{
			Chat chat = Chat.instance;
			Component component = source as Component;
			if (chat == null || component == null || chat.m_npcTexts.Count == 0)
			{
				return(null);
			}
			Chat.NpcText npcText = chat.FindNpcText(component.gameObject);
			if (npcText == null || npcText.m_gui == null || !npcText.m_gui.activeInHierarchy || !npcText.IsVisible())
			{
				return(null);
			}
			if (!GetGraphicsBounds(npcText.m_gui, out Rect bounds))
			{
				return(null);
			}
			return(bounds);
		}

		/// <summary>
		/// Checks whether a creature's speech bubble already names it - in its topic, as a trader's does, or on the
		/// first line of its text, as a Viking Villages Viking's does while its health bar doesn't show
		/// </summary>
		/// <param name="source">The creature</param>
		/// <param name="name">The name its label would show</param>
		/// <returns>True when the bubble names it</returns>
		private static bool BubbleNames(Object source, string name)
		{
			Chat chat = Chat.instance;
			Component component = source as Component;
			if (chat == null || component == null || string.IsNullOrEmpty(name))
			{
				return(false);
			}
			Chat.NpcText npcText = chat.FindNpcText(component.gameObject);
			if (npcText == null)
			{
				return(false);
			}
			bool topic = (npcText.m_topicField != null && npcText.m_topicField.gameObject.activeInHierarchy && NamesSpeaker(npcText.m_topicField.text, name));
			return(topic || (npcText.m_textField != null && NamesSpeaker(npcText.m_textField.text, name)));
		}

		/// <summary>
		/// Checks whether a bubble's text starts with a speaker's name on a line of its own, its rich text tags left out
		/// </summary>
		/// <param name="text">The text, or null</param>
		/// <param name="name">The name</param>
		/// <returns>True when its first line is the name</returns>
		internal static bool NamesSpeaker(string text, string name)
		{
			if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(name))
			{
				return(false);
			}
			string plain = System.Text.RegularExpressions.Regex.Replace(text, "<[^>]*>", "");
			return(FirstLine(plain, out string _).Trim() == FirstLine(name, out string _).Trim());
		}

		/// <summary>
		/// Measures the visible graphics under a screen space UI object, going by the letters themselves for text
		/// </summary>
		/// <param name="root">The UI object to measure</param>
		/// <param name="bounds">Set to the rectangle around the graphics in screen pixels</param>
		/// <returns>False when nothing under the object is visible</returns>
		private bool GetGraphicsBounds(GameObject root, out Rect bounds)
		{
			Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
			Vector2 max = new Vector2(float.MinValue, float.MinValue);
			bool found = false;
			root.GetComponentsInChildren(false, graphics);
			foreach (Graphic graphic in graphics)
			{
				if (graphic.color.a <= 0f)
				{
					continue;
				}
				if (graphic is TMP_Text text)
				{
					// The text's rect can be taller than the letters, so measure the letters themselves
					if (string.IsNullOrEmpty(text.text))
					{
						continue;
					}
					Bounds letters = text.textBounds;
					Vector2 lower = text.rectTransform.TransformPoint(letters.min);
					Vector2 upper = text.rectTransform.TransformPoint(letters.max);
					min = Vector2.Min(min, lower);
					max = Vector2.Max(max, upper);
				}
				else
				{
					graphic.rectTransform.GetWorldCorners(corners);
					min = Vector2.Min(min, corners[0]);
					max = Vector2.Max(max, corners[2]);
				}
				found = true;
			}
			graphics.Clear();
			bounds = (found ? Rect.MinMaxRect(min.x, min.y, max.x, max.y) : default(Rect));
			return(found);
		}

		/// <summary>
		/// Gets the first line of a name, for the label of a creature off-screen, which leaves out what another mod shows
		/// under its name, like a Viking Villages Viking's job
		/// </summary>
		/// <param name="name">The name</param>
		/// <returns>Its first line</returns>
		internal static string FirstLine(string name)
		{
			int end = name.IndexOf('\n');
			return((end < 0) ? name : name.Substring(0, end));
		}

		/// <summary>
		/// Sets the label to the name, then the level, then the distance in brackets when there is text before it -
		/// like "Greydwarf ⭐⭐ (5m)", "Perch[3]" or "5m" - rebuilding the text only when one of them has changed. A name
		/// of more than one line, like a creature's from another mod with more under its name, gets the level and the
		/// distance after its first line
		/// </summary>
		/// <param name="marker">The marker whose label to set</param>
		/// <param name="name">The name to show, or null to leave it out</param>
		/// <param name="level">The level to show, or 0 to leave it out</param>
		/// <param name="fish">Whether the level is a fish's, shown as a number instead of stars</param>
		/// <param name="color">The marker color, which fills the stars</param>
		/// <param name="distance">The distance in meters to show, or -1 to leave it out</param>
		private void SetLabelText(Marker marker, string name, int level, bool fish, Color color, int distance)
		{
			if (name == marker.shownName && level == marker.shownLevel && fish == marker.shownFish && color == marker.shownColor && distance == marker.shownDistance)
			{
				return;
			}
			marker.shownName = name;
			marker.shownLevel = level;
			marker.shownFish = fish;
			marker.shownColor = color;
			marker.shownDistance = distance;
			string text = FirstLine(name ?? "", out string rest);
			if (level > 1)
			{
				if (fish)
				{
					// The game shows a fish's level the same way when it lies on the ground
					text += "[" + level + "]";
				}
				else
				{
					if (text.Length > 0)
					{
						text += " ";
					}
					string star = stars.GetStar(color);
					for (int i = 1; i < level; i++)
					{
						text += star;
					}
				}
			}
			if (distance >= 0)
			{
				text = ((text.Length > 0) ? text + " (" + distance + "m)" : distance + "m");
			}
			marker.label.text = text + rest;
			marker.labelSize = marker.label.GetPreferredValues();
			marker.label.rectTransform.sizeDelta = marker.labelSize;
		}

		/// <summary>
		/// Splits a name at the end of its first line
		/// </summary>
		/// <param name="name">The name</param>
		/// <param name="rest">Set to the rest of it from the line break on, or "" for a name of one line</param>
		/// <returns>Its first line</returns>
		internal static string FirstLine(string name, out string rest)
		{
			int lineEnd = name.IndexOf('\n');
			if (lineEnd < 0)
			{
				rest = "";
				return(name);
			}
			rest = name.Substring(lineEnd);
			return(name.Substring(0, lineEnd));
		}

		/// <summary>
		/// Centers the label just behind the arrow's tail, or behind the game's text when it was moved there first, kept
		/// inside the screen
		/// </summary>
		/// <param name="marker">The marker whose arrow has already been placed</param>
		/// <param name="pointing">The screen direction the arrow points in, as a unit vector</param>
		/// <param name="textBehind">How far the game's text placed behind the arrow reaches back from it, gap included,
		/// in screen pixels, or 0 when there is none</param>
		private static void PlaceLabel(Marker marker, Vector2 pointing, float textBehind)
		{
			RectTransform arrow = marker.arrow.rectTransform;
			RectTransform label = marker.label.rectTransform;
			// Sizes are in canvas units, positions in screen pixels
			float scale = arrow.lossyScale.x;
			Vector2 halfSize = marker.labelSize * scale * 0.5f;
			Vector2 center = ScreenEdge.Behind(arrow.position, pointing, (ArrowSize.y + LabelGap) * scale + textBehind, halfSize, new Vector2(Screen.width, Screen.height));
			label.position = new Vector3(center.x, center.y, 0f);
		}

		/// <summary>
		/// Moves the game's text over a ping or shout to just behind its arrow pinned to the screen edge, where the
		/// marker's own label would go, and holds it there for the rest of the frame (see ChatTexts)
		/// </summary>
		/// <param name="marker">The marker whose arrow has already been placed</param>
		/// <param name="text">The game's text, or null</param>
		/// <param name="pointing">The screen direction the arrow points in, as a unit vector</param>
		/// <returns>How far the text reaches back from the arrow, along with the gap after it, in screen pixels, or 0 when
		/// the text isn't shown</returns>
		private float PlaceChatText(Marker marker, GameObject text, Vector2 pointing)
		{
			if (text == null || !text.activeInHierarchy || !GetGraphicsBounds(text, out Rect bounds))
			{
				return(0f);
			}
			RectTransform arrow = marker.arrow.rectTransform;
			float scale = arrow.lossyScale.x;
			Vector2 center = ScreenEdge.Behind(arrow.position, pointing, (ArrowSize.y + LabelGap) * scale, bounds.size * 0.5f, new Vector2(Screen.width, Screen.height));
			// The letters sit off the text's own position, so the move is by how far their middle has to go
			Vector2 shift = center - bounds.center;
			Vector3 position = text.transform.position + new Vector3(shift.x, shift.y, 0f);
			text.transform.position = position;
			ChatTexts.Hold(text, position);
			return(Mathf.Abs(pointing.x) * bounds.width + Mathf.Abs(pointing.y) * bounds.height + LabelGap);
		}

		/// <summary>
		/// Returns the pooled marker at the index, creating it if needed, with its arrow active
		/// </summary>
		/// <param name="index">Pool index</param>
		/// <param name="enemyHud">The enemy HUD, for the label font</param>
		/// <returns>The marker</returns>
		private Marker GetMarker(int index, EnemyHud enemyHud)
		{
			if (index >= markers.Count)
			{
				Marker created = new Marker();
				created.arrow = CreateArrow();
				created.label = CreateLabel(enemyHud);
				created.alarm = CreateAlarm(enemyHud);
				markers.Add(created);
			}
			Marker marker = markers[index];
			SetActive(marker.arrow.gameObject, true);
			return(marker);
		}

		/// <summary>
		/// Sets a GameObject's active state when it differs
		/// </summary>
		/// <param name="go">The object</param>
		/// <param name="active">Whether it should be active</param>
		internal static void SetActive(GameObject go, bool active)
		{
			if (go.activeSelf != active)
			{
				go.SetActive(active);
			}
		}

		/// <summary>
		/// Creates the markers' canvas under the enemy HUD root, filling it and sorted above the HUD
		/// </summary>
		/// <returns>The canvas's transform</returns>
		private RectTransform CreateLayer()
		{
			GameObject go = new GameObject("CreatureMarkers", typeof(RectTransform));
			go.transform.SetParent(root.transform, false);
			RectTransform rect = (RectTransform)go.transform;
			rect.anchorMin = Vector2.zero;
			rect.anchorMax = Vector2.one;
			rect.offsetMin = Vector2.zero;
			rect.offsetMax = Vector2.zero;
			Canvas canvas = go.AddComponent<Canvas>();
			canvas.overrideSorting = true;
			canvas.sortingOrder = SortingOrder;
			return(rect);
		}

		/// <summary>
		/// Creates a centered name label in the markers' canvas, styled like the health bars' names
		/// </summary>
		/// <param name="enemyHud">The enemy HUD whose name text supplies the font</param>
		/// <returns>The label</returns>
		private TextMeshProUGUI CreateLabel(EnemyHud enemyHud)
		{
			GameObject go = new GameObject("CreatureMarkerLabel", typeof(RectTransform));
			go.transform.SetParent(layer, false);
			go.SetActive(false);
			TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
			TMP_Text template = GetNameTemplate(enemyHud);
			if (template != null)
			{
				label.font = template.font;
				label.fontSharedMaterial = template.fontSharedMaterial;
			}
			stars.Create(enemyHud, label.font, LabelFontSize);
			if (stars.Asset != null)
			{
				label.spriteAsset = stars.Asset;
			}
			label.fontSize = LabelFontSize;
			label.alignment = TextAlignmentOptions.Center;
			label.textWrappingMode = TextWrappingModes.NoWrap;
			label.raycastTarget = false;
			label.rectTransform.pivot = new Vector2(0.5f, 0.5f);
			return(label);
		}

		/// <summary>
		/// Creates the red ! shown beside a provoked or alerted creature's arrow in the markers' canvas, hidden, in the health bars'
		/// font
		/// </summary>
		/// <param name="enemyHud">The enemy HUD whose name text supplies the font</param>
		/// <returns>The !</returns>
		private TextMeshProUGUI CreateAlarm(EnemyHud enemyHud)
		{
			GameObject go = new GameObject("CreatureMarkerAlarm", typeof(RectTransform));
			go.transform.SetParent(layer, false);
			go.SetActive(false);
			TextMeshProUGUI alarm = go.AddComponent<TextMeshProUGUI>();
			TMP_Text template = GetNameTemplate(enemyHud);
			if (template != null)
			{
				alarm.font = template.font;
				alarm.fontSharedMaterial = template.fontSharedMaterial;
			}
			alarm.text = AlarmText;
			alarm.fontSize = AlarmFontSize;
			alarm.fontStyle = FontStyles.Bold;
			alarm.color = AlarmColor;
			alarm.alignment = TextAlignmentOptions.Center;
			alarm.textWrappingMode = TextWrappingModes.NoWrap;
			alarm.raycastTarget = false;
			alarm.rectTransform.pivot = new Vector2(0.5f, 0.5f);
			alarm.rectTransform.sizeDelta = AlarmSize;
			return(alarm);
		}

		/// <summary>
		/// Puts a marker's ! just after its label, wherever the label ended up, or beside its arrow when the label shows
		/// nothing (see AlarmSpot)
		/// </summary>
		/// <param name="marker">The marker, its arrow and label placed</param>
		private void PlaceAlarm(Marker marker)
		{
			RectTransform arrow = marker.arrow.rectTransform;
			float scale = arrow.lossyScale.x;
			Rect beside;
			if (HasLabel(marker))
			{
				beside = LabelSpace(marker);
			}
			else
			{
				arrow.GetWorldCorners(corners);
				Vector2 min = corners[0];
				Vector2 max = corners[0];
				for (int i = 1; i < corners.Length; i++)
				{
					min = Vector2.Min(min, corners[i]);
					max = Vector2.Max(max, corners[i]);
				}
				beside = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
			}
			Vector2 spot = AlarmSpot(beside, AlarmSize * scale * 0.5f, AlarmGap * scale, Screen.width);
			marker.alarm.rectTransform.position = new Vector3(spot.x, spot.y, 0f);
		}

		/// <summary>
		/// Checks whether a marker's label is shown with something in it
		/// </summary>
		/// <param name="marker">The marker</param>
		/// <returns>True when it is</returns>
		private static bool HasLabel(Marker marker)
		{
			return(marker.label.gameObject.activeSelf && !string.IsNullOrEmpty(marker.label.text) && marker.labelSize.x > 0f);
		}

		/// <summary>
		/// Works out where the ! goes beside an arrow - just after it on the right, level with its middle, or on its left
		/// when there's no room on the screen to its right, as there isn't for an arrow pinned to the right edge
		/// </summary>
		/// <param name="arrow">The arrow's box on screen, however it's turned, in screen pixels</param>
		/// <param name="half">Half the !'s size, in screen pixels</param>
		/// <param name="gap">How far the ! stands from the arrow, in screen pixels</param>
		/// <param name="screenWidth">The screen's width, in pixels</param>
		/// <returns>The !'s middle, in screen pixels</returns>
		internal static Vector2 AlarmSpot(Rect arrow, Vector2 half, float gap, float screenWidth)
		{
			float x = arrow.xMax + gap + half.x;
			if (x + half.x > screenWidth)
			{
				x = arrow.xMin - gap - half.x;
			}
			return(new Vector2(x, arrow.center.y));
		}

		/// <summary>
		/// The name text on the enemy HUD's health bar template, or the player HUD's health text when it can't be found
		/// </summary>
		/// <param name="enemyHud">The enemy HUD</param>
		/// <returns>The text to copy the font from, or null</returns>
		private static TMP_Text GetNameTemplate(EnemyHud enemyHud)
		{
			Transform name = enemyHud.m_baseHud.transform.Find("Name");
			if (name != null && name.TryGetComponent(out TMP_Text text))
			{
				return(text);
			}
			if (Hud.instance != null)
			{
				return(Hud.instance.m_healthText);
			}
			return(null);
		}

		/// <summary>
		/// Creates an arrow image in the markers' canvas with its pivot on the tip
		/// </summary>
		/// <returns>The arrow's image</returns>
		private Image CreateArrow()
		{
			GameObject go = new GameObject("CreatureMarkerArrow", typeof(RectTransform));
			go.transform.SetParent(layer, false);
			Image image = go.AddComponent<Image>();
			image.sprite = GetSprite();
			image.raycastTarget = false;
			RectTransform rect = image.rectTransform;
			rect.pivot = new Vector2(0.5f, 0f);
			rect.sizeDelta = ArrowSize;
			return(image);
		}

		/// <summary>
		/// Draws the arrow (see ArrowSprite) the first time it is needed
		/// </summary>
		/// <returns>The arrow sprite</returns>
		private Sprite GetSprite()
		{
			if (sprite == null)
			{
				sprite = ArrowSprite.Create();
			}
			return(sprite);
		}
	}
}
