using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CraftingSearch.Search
{
	/// <summary>
	/// The search box above the crafting panel's recipe list, which filters the list to the recipes whose names hold
	/// its text
	/// </summary>
	/// <remarks>
	/// The box is a copy of the build menu's search field, so it looks like the game's own, put where the top of the
	/// recipe list was, with the list's top moved down to make room. The game rebuilds the list in
	/// InventoryGui.UpdateRecipeList, where SearchPatches hands it the recipes that match (see Filter). While the box is
	/// being typed in, SearchPatches finds every game key and button not pressed, since the game still reads them with
	/// the inventory open - E and Tab close it, the number keys use the hotbar and WASD walk. It also has the player take
	/// no input and clears the buttons that close the inventory, the way the game handles its build menu's search field,
	/// so the keys are held back even where another mod's patches read them another way
	/// </remarks>
	internal static class SearchBox
	{
		/// <summary>
		/// The box's height
		/// </summary>
		private const float Height = 34f;

		/// <summary>
		/// How far the top of the recipe list moves down for the box - its height and a gap below it
		/// </summary>
		private const float Shift = Height + 4f;

		/// <summary>
		/// The message centered in the recipe list when no recipe matches the search, and its color
		/// </summary>
		private const string NoMatchesText = "No recipes found";
		private static readonly Color NoMatchesColor = new Color(0.7f, 0.7f, 0.7f, 1f);

		/// <summary>
		/// The box, null until the inventory has loaded and after the mod is turned off
		/// </summary>
		private static TMP_InputField searchField;

		/// <summary>
		/// The message saying no recipe matches the search, hidden while some do or the box is empty
		/// </summary>
		private static TextMeshProUGUI noMatches;

		/// <summary>
		/// The recipe list whose top was moved down for the box
		/// </summary>
		private static RectTransform shiftedList;

		/// <summary>
		/// The inventory whose recipe list was moved
		/// </summary>
		private static InventoryGui shiftedGui;

		/// <summary>
		/// An inventory the box couldn't be made for, which isn't tried again
		/// </summary>
		private static InventoryGui failedGui;

		/// <summary>
		/// The last frame the box was seen being typed in
		/// </summary>
		private static int focusedFrame = -10;

		/// <summary>
		/// Whether the log has been warned that the box's text changed while it didn't count as typed in (see OnTyped)
		/// </summary>
		private static bool warnedNotTyping;

		/// <summary>
		/// The names of the recipe being matched
		/// </summary>
		private static readonly List<string> names = new List<string>();

		/// <summary>
		/// Whether the box is being typed in, or was in the frame before - so a key that leaves it, like Escape or Enter,
		/// doesn't also close the inventory, whether the game reads it before the box lets go or after
		/// </summary>
		public static bool Typing
		{
			get
			{
				if (searchField == null)
				{
					return(false);
				}
				if (searchField.isFocused)
				{
					focusedFrame = Time.frameCount;
					return(true);
				}
				return(Time.frameCount - focusedFrame <= 1);
			}
		}

		/// <summary>
		/// Makes the box once the inventory has loaded, and again for each world joined, since the inventory comes with
		/// the game's scene
		/// </summary>
		public static void Update()
		{
			InventoryGui gui = InventoryGui.instance;
			if (searchField == null && gui != null && gui != failedGui && Hud.instance != null)
			{
				Create(gui);
			}
		}

		/// <summary>
		/// Checks whether the search key would put the cursor in the box now - the inventory is open, the box isn't being
		/// typed in already and nothing else is taking typing
		/// </summary>
		/// <returns>True when it would</returns>
		public static bool CanFocus()
		{
			return(searchField != null && searchField.gameObject.activeInHierarchy && InventoryGui.IsVisible() && !Typing && (Chat.instance == null || !Chat.instance.HasFocus()) && !Console.IsVisible() && !TextInput.IsVisible() && !Menu.IsVisible());
		}

		/// <summary>
		/// Puts the cursor in the box
		/// </summary>
		public static void Focus()
		{
			searchField.Select();
			searchField.ActivateInputField();
		}

		/// <summary>
		/// Takes the recipes that don't match the box's text out of the list the game is about to show, and says so in
		/// the list when none match
		/// </summary>
		/// <param name="recipes">The recipes the game lists, which it gathers again before each rebuild</param>
		public static void Filter(List<Recipe> recipes)
		{
			if (searchField == null)
			{
				return;
			}
			string term = RecipeFilter.Normalize(searchField.text);
			if (term.Length == 0)
			{
				ShowNoMatches(false);
				return;
			}
			recipes.RemoveAll(recipe => !Matches(recipe, term));
			ShowNoMatches(recipes.Count == 0);
		}

		/// <summary>
		/// Shows or hides the message saying no recipe matches the search
		/// </summary>
		/// <param name="shown">Whether to show it</param>
		private static void ShowNoMatches(bool shown)
		{
			if (noMatches != null && noMatches.gameObject.activeSelf != shown)
			{
				noMatches.gameObject.SetActive(shown);
			}
		}

		/// <summary>
		/// Lets go of the box when the inventory closes, and empties it unless searches are kept
		/// </summary>
		public static void OnInventoryHidden()
		{
			if (searchField == null)
			{
				return;
			}
			if (searchField.isFocused)
			{
				searchField.DeactivateInputField();
			}
			if (!Plugin.KeepSearch.Value && searchField.text.Length > 0)
			{
				searchField.SetTextWithoutNotify("");
			}
		}

		/// <summary>
		/// Lists the recipes again for the box's new text, and warns once in the log when the text changed while the box
		/// didn't count as typed in, since the game's keys then reach the player and the inventory
		/// </summary>
		private static void OnTyped()
		{
			if (!Typing && !warnedNotTyping)
			{
				warnedNotTyping = true;
				Plugin.Log.LogWarning("The search box's text changed while it wasn't counted as typed in, so the game's keys weren't held back");
			}
			Refresh();
		}

		/// <summary>
		/// Lists the recipes again for the box's text, when the inventory is open
		/// </summary>
		public static void Refresh()
		{
			InventoryGui gui = InventoryGui.instance;
			if (gui != null && InventoryGui.IsVisible() && Player.m_localPlayer != null)
			{
				gui.UpdateCraftingPanel(true);
			}
		}

		/// <summary>
		/// Takes the box away and gives the recipe list back its room, listing every recipe again
		/// </summary>
		public static void Remove()
		{
			if (searchField != null)
			{
				Object.Destroy(searchField.gameObject);
			}
			searchField = null;
			if (noMatches != null)
			{
				Object.Destroy(noMatches.gameObject);
			}
			noMatches = null;
			if (shiftedList != null)
			{
				shiftedList.offsetMax += new Vector2(0f, Shift);
			}
			if (shiftedGui != null)
			{
				shiftedGui.m_recipeListBaseSize += Shift;
			}
			shiftedList = null;
			shiftedGui = null;
			failedGui = null;
			Refresh();
		}

		/// <summary>
		/// Makes the box from the build menu's search field, puts it where the top of the recipe list was and moves the
		/// list's top down below it
		/// </summary>
		/// <param name="gui">The inventory</param>
		private static void Create(InventoryGui gui)
		{
			TMP_InputField template = ((Hud.instance.m_buildUi != null) ? Hud.instance.m_buildUi.m_searchField : null);
			RectTransform list = gui.m_recipeListRoot.parent as RectTransform;
			if (template == null || list == null)
			{
				failedGui = gui;
				Plugin.Log.LogWarning("Couldn't find the build menu's search field or the recipe list to put the search box by");
				return;
			}
			GameObject box = Object.Instantiate(template.gameObject, list.parent, false);
			box.name = "CraftingSearch";
			Transform hint = box.transform.Find("SearchBarHint");
			if (hint != null)
			{
				Object.Destroy(hint.gameObject);
			}
			foreach (Localize localize in box.GetComponentsInChildren<Localize>(true))
			{
				Object.Destroy(localize);
			}
			RectTransform rect = (RectTransform)box.transform;
			Vector2 corner = new Vector2(list.anchorMin.x, list.anchorMax.y);
			rect.anchorMin = corner;
			rect.anchorMax = corner;
			rect.pivot = new Vector2(0f, 1f);
			rect.anchoredPosition = new Vector2(list.offsetMin.x, list.offsetMax.y);
			rect.sizeDelta = new Vector2(gui.m_recipeListRoot.rect.width, Height);
			list.offsetMax -= new Vector2(0f, Shift);
			gui.m_recipeListBaseSize -= Shift;
			shiftedList = list;
			shiftedGui = gui;

			searchField = box.GetComponent<TMP_InputField>();
			// The copy keeps any listeners saved with the build menu's field, so it starts with events of its own
			searchField.onValueChanged = new TMP_InputField.OnChangeEvent();
			searchField.onEndEdit = new TMP_InputField.SubmitEvent();
			searchField.onSubmit = new TMP_InputField.SubmitEvent();
			searchField.onSelect = new TMP_InputField.SelectionEvent();
			searchField.onDeselect = new TMP_InputField.SelectionEvent();
			searchField.SetTextWithoutNotify("");
			searchField.lineType = TMP_InputField.LineType.SingleLine;
			searchField.restoreOriginalTextOnEscape = false;
			searchField.navigation = new Navigation { mode = Navigation.Mode.None };
			if (searchField.placeholder is TMP_Text placeholder)
			{
				placeholder.text = Localization.instance.Localize("$menu_filter");
			}
			searchField.onValueChanged.AddListener(_ => OnTyped());
			noMatches = MakeNoMatches(list, searchField.textComponent);
			Refresh();
		}

		/// <summary>
		/// Makes the message saying no recipe matches the search, centered in the recipe list in the search box's font,
		/// left out of the list's layout, letting clicks through and hidden until a search finds nothing
		/// </summary>
		/// <param name="list">The recipe list</param>
		/// <param name="style">The text to copy the font of</param>
		/// <returns>The message</returns>
		private static TextMeshProUGUI MakeNoMatches(RectTransform list, TMP_Text style)
		{
			GameObject go = new GameObject("CraftingSearchNoMatches", typeof(RectTransform));
			go.transform.SetParent(list, false);
			RectTransform rect = (RectTransform)go.transform;
			rect.anchorMin = Vector2.zero;
			rect.anchorMax = Vector2.one;
			rect.offsetMin = Vector2.zero;
			rect.offsetMax = Vector2.zero;
			go.AddComponent<LayoutElement>().ignoreLayout = true;
			TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
			if (style != null)
			{
				text.font = style.font;
				text.fontSharedMaterial = style.fontSharedMaterial;
				text.fontSize = (style.enableAutoSizing ? style.fontSizeMax : style.fontSize);
			}
			text.color = NoMatchesColor;
			text.alignment = TextAlignmentOptions.Center;
			text.raycastTarget = false;
			text.text = NoMatchesText;
			go.SetActive(false);
			return(text);
		}

		/// <summary>
		/// Checks whether a recipe matches the search text - by the item it makes, or one of its materials when those
		/// are searched too
		/// </summary>
		/// <param name="recipe">The recipe</param>
		/// <param name="term">The search text, normalized</param>
		/// <returns>True when it does</returns>
		private static bool Matches(Recipe recipe, string term)
		{
			names.Clear();
			if (recipe.m_item != null)
			{
				names.Add(Localization.instance.Localize(recipe.m_item.m_itemData.m_shared.m_name));
			}
			if (Plugin.SearchMaterials.Value && recipe.m_resources != null)
			{
				foreach (Piece.Requirement requirement in recipe.m_resources)
				{
					if (requirement.m_resItem != null)
					{
						names.Add(Localization.instance.Localize(requirement.m_resItem.m_itemData.m_shared.m_name));
					}
				}
			}
			return(RecipeFilter.Matches(term, names));
		}
	}
}
