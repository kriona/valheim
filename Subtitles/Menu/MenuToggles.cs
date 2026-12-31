using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Subtitles
{
	/// <summary>
	/// The options in the game's audio and accessibility settings that turn the subtitles on and off, which always match
	/// each other and are saved with the rest of the game's settings
	/// </summary>
	internal class MenuToggles
	{
		private const string LabelToken = "menu_subtitles";

		private readonly TranslationFiles translations;
		private readonly Func<bool> isShown;
		private readonly Action<bool> show;

		/// <summary>
		/// The option in the audio settings, null when the settings aren't open
		/// </summary>
		public Toggle Audio { get; private set; }

		/// <summary>
		/// The option in the accessibility settings, null when the settings aren't open
		/// </summary>
		public Toggle Accessibility { get; private set; }

		/// <summary>
		/// Creates the options, which are put in the settings each time they open
		/// </summary>
		/// <param name="translations">The subtitles' words</param>
		/// <param name="isShown">Checks whether the subtitles are on</param>
		/// <param name="show">Turns the subtitles on or off</param>
		public MenuToggles(TranslationFiles translations, Func<bool> isShown, Action<bool> show)
		{
			this.translations = translations;
			this.isShown = isShown;
			this.show = show;
		}

		/// <summary>
		/// Adds the option to the audio settings
		/// </summary>
		/// <param name="sample">The option to put it after</param>
		public void AddAudio(Toggle sample)
		{
			Audio = Create(sample);
			Audio.onValueChanged.AddListener((bool on) => Match(Accessibility, on));
		}

		/// <summary>
		/// Adds the option to the accessibility settings
		/// </summary>
		/// <param name="sample">The option to put it after</param>
		public void AddAccessibility(Toggle sample)
		{
			Accessibility = Create(sample);
			Accessibility.onValueChanged.AddListener((bool on) => Match(Audio, on));
		}

		/// <summary>
		/// Turns the subtitles on or off as an option has it
		/// </summary>
		/// <param name="toggle">The option, or null when it isn't there</param>
		public void Save(Toggle toggle)
		{
			if (toggle != null)
			{
				show(toggle.isOn);
			}
		}

		/// <summary>
		/// Creates an option from a copy of one of the game's
		/// </summary>
		/// <param name="sample">The game's option, which it's put after</param>
		/// <returns>The option</returns>
		private Toggle Create(Toggle sample)
		{
			Toggle toggle = UnityEngine.Object.Instantiate(sample, sample.transform.parent, false);
			toggle.name = "Subtitles";
			toggle.transform.SetSiblingIndex(sample.transform.GetSiblingIndex() + 1);
			// The copy comes with the game's listeners, which change the option it's a copy of
			toggle.onValueChanged = new Toggle.ToggleEvent();
			toggle.SetIsOnWithoutNotify(isShown());
			toggle.GetComponentInChildren<TMP_Text>(true).text = Label(translations.MenuText(LabelToken), translations.UnsupportedLanguage);
			return(toggle);
		}

		/// <summary>
		/// Puts the option's label into words, with a line below it when the game's language has no translation and
		/// the player hasn't chosen another
		/// </summary>
		/// <remarks>
		/// The line is always in English, since it only shows for languages without a translation. Its smaller text fits
		/// the longest language names in the label's width
		/// </remarks>
		/// <param name="name">The option's name</param>
		/// <param name="unsupported">The English name of the language without a translation, or null for no line</param>
		/// <returns>The label</returns>
		internal static string Label(string name, string unsupported)
		{
			return((unsupported == null) ? name : name + "\n<size=85%>(English - " + unsupported + " is not supported)</size>");
		}

		/// <summary>
		/// Sets one option as the other was
		/// </summary>
		/// <param name="other">The option to set, or null when it isn't there</param>
		/// <param name="on">Whether it's on</param>
		private static void Match(Toggle other, bool on)
		{
			if (other != null)
			{
				other.SetIsOnWithoutNotify(on);
			}
		}
	}
}
