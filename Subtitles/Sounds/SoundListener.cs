using System;
using System.Collections.Generic;
using UnityEngine;

namespace Subtitles
{
	/// <summary>
	/// Turns the sounds the game plays into subtitles, leaving out those the settings hide
	/// </summary>
	internal class SoundListener
	{
		/// <summary>
		/// How close a sound with no known maker is to count as the player's own, in meters - about as far as an axe
		/// reaches
		/// </summary>
		private const float OwnDistance = 4f;

		/// <summary>
		/// How close a sound is to come from the player, with no direction to show, in meters
		/// </summary>
		private const float NoDirectionDistance = 1.5f;

		/// <summary>
		/// How many objects up from a sound to look for the effect it's part of
		/// </summary>
		private const int MaxEffectDepth = 3;

		/// <summary>
		/// The phrase of a creature becoming alert
		/// </summary>
		private const string AlertPhrase = "caption_alerted";

		/// <summary>
		/// What the tokens of creatures' names start with
		/// </summary>
		private const string CreatureStart = "enemy_";

		/// <summary>
		/// The name of the traders' store screen, given as the effect its sounds are inside of in Sounds.txt
		/// </summary>
		private const string StoreEffect = "Store_Screen";

		/// <summary>
		/// How often to check which constant sounds can be heard, in seconds
		/// </summary>
		private const float ConstantInterval = 0.5f;

		private readonly Settings settings;
		private readonly SubtitleList list;
		private readonly TranslationFiles translations;
		private readonly SoundRules rules;
		private readonly CreatureAlerts alerts;
		private readonly CreatureSounds creatures;
		private readonly ConstantSounds constants = new ConstantSounds();

		/// <summary>
		/// The constant sounds that have a subtitle, near or far
		/// </summary>
		private readonly HashSet<ZSFX> looping = new HashSet<ZSFX>();

		private float nextConstants;

		/// <summary>
		/// The subtitle of each name, phrase and creature doing it already put into words, null for one with no text
		/// </summary>
		private readonly Dictionary<(string, string, string), string> composed = new Dictionary<(string, string, string), string>();

		/// <summary>
		/// Creates the listener
		/// </summary>
		/// <param name="settings">The mod's settings</param>
		/// <param name="list">Where the subtitles go</param>
		/// <param name="translations">The subtitles' words</param>
		/// <param name="rules">The rules in Sounds.txt</param>
		/// <param name="alerts">Which creatures have just become alert</param>
		public SoundListener(Settings settings, SubtitleList list, TranslationFiles translations, SoundRules rules, CreatureAlerts alerts)
		{
			this.settings = settings;
			this.list = list;
			this.translations = translations;
			this.rules = rules;
			this.alerts = alerts;
			creatures = new CreatureSounds(KindOf, RuleOf);
		}

		/// <summary>
		/// Forgets the subtitles already put into words, for when the words change
		/// </summary>
		public void ForgetTexts()
		{
			composed.Clear();
		}

		/// <summary>
		/// Shows a sound's subtitle when it can be heard, and keeps a constant sound to show later when it can't yet
		/// </summary>
		/// <param name="sfx">The sound, about to play</param>
		public void Heard(ZSFX sfx)
		{
			if (!settings.ShowSubtitles.Value)
			{
				return;
			}
			Subtitle line = Read(sfx);
			if (sfx.IsLooping())
			{
				Follow(sfx);
				if (line != null)
				{
					constants.Note(line.Text, Time.time);
				}
			}
			Show(line);
		}

		/// <summary>
		/// Shows the subtitles of constant sounds the player has come within earshot of - call it every frame
		/// </summary>
		public void Update()
		{
			if (Time.time < nextConstants)
			{
				return;
			}
			nextConstants = Time.time + ConstantInterval;
			looping.RemoveWhere((ZSFX sfx) => sfx == null);
			foreach (ZSFX sfx in looping)
			{
				if (!sfx.IsPlaying())
				{
					continue;
				}
				Subtitle line = Read(sfx);
				if (line != null && constants.Note(line.Text, Time.time))
				{
					Show(line);
				}
			}
		}

		/// <summary>
		/// Finds the constant sounds that are already playing, for when the mod is turned on
		/// </summary>
		public void FindConstant()
		{
			constants.Clear();
			looping.Clear();
			foreach (IMonoUpdater updater in ZSFX.Instances)
			{
				ZSFX sfx = updater as ZSFX;
				if (sfx != null && sfx.IsLooping())
				{
					Follow(sfx);
				}
			}
		}

		/// <summary>
		/// Keeps a constant sound to check on, when it has a subtitle
		/// </summary>
		/// <param name="sfx">The sound</param>
		private void Follow(ZSFX sfx)
		{
			SoundRule rule = FindRule(sfx.transform, Utils.GetPrefabName(sfx.gameObject));
			bool captioned = ((rule?.Phrase != null) || !string.IsNullOrEmpty(sfx.m_closedCaptionToken));
			if (captioned && (rule == null || !rule.Hidden))
			{
				looping.Add(sfx);
			}
		}

		/// <summary>
		/// Works out the subtitle of one of the interface's sounds, which come from nowhere in the world
		/// </summary>
		/// <param name="sfx">The sound</param>
		/// <returns>The subtitle, or null when it isn't one of the interface's or the settings hide it</returns>
		private Subtitle ReadInterface(ZSFX sfx)
		{
			string sound = Utils.GetPrefabName(sfx.gameObject);
			SoundRule rule = FindRule(sfx.transform, sound);
			if (rule == null || !rule.FromInterface || (rule.Own && !settings.ShowOwnActions.Value))
			{
				return(null);
			}
			SubtitleKind kind = (rule.Kind ?? SubtitleKind.General);
			float volume = SoundVolume.At(sfx, sfx.transform.position);
			if (!settings.Shows(kind) || volume < settings.MinimumVolume.Value)
			{
				return(null);
			}
			string text = Compose(rule.Name, rule.Phrase);
			if (text == null || settings.IsHidden(text, sound))
			{
				return(null);
			}
			return(new Subtitle(text, kind, sfx.transform.position, false, volume));
		}

		/// <summary>
		/// Checks whether the traders' store screen made a sound, which it creates at its own place on the screen
		/// </summary>
		/// <param name="transform">The sound's transform</param>
		/// <returns>True when it did</returns>
		private static bool IsFromStore(Transform transform)
		{
			return(StoreGui.IsVisible() && transform.position == StoreGui.instance.transform.position);
		}

		/// <summary>
		/// Remembers a creature that's about to be gone, whose dying sound is still to come
		/// </summary>
		/// <param name="creature">The creature</param>
		public void Remember(Character creature)
		{
			creatures.Remember(creature);
		}

		/// <summary>
		/// Adds other mods' rules
		/// </summary>
		/// <param name="text">The contents of a mod's Sounds.txt</param>
		/// <param name="complain">Called with what's wrong with each line that can't be read</param>
		public void AddMod(string text, Action<string> complain)
		{
			rules.AddMod(text, complain);
		}

		/// <summary>
		/// Gets the token of a creature's name
		/// </summary>
		/// <param name="creature">The creature</param>
		/// <returns>The token without its $, plain words marked as such, or null when it has no name</returns>
		private string NameOf(Character creature)
		{
			return(NameOf(Utils.GetPrefabName(creature.gameObject), creature.m_name, RuleOf(creature)));
		}

		/// <summary>
		/// Gets the token of a creature's name, put in the name another mod gives creatures with one of its components
		/// </summary>
		/// <param name="prefab">Its prefab's name</param>
		/// <param name="name">Its name as the game has it</param>
		/// <param name="rule">What the other mod says about its subtitles, or null</param>
		/// <returns>The token without its $, plain words marked as such, or null when it has no name</returns>
		private string NameOf(string prefab, string name, SoundRule rule)
		{
			string token = rules.NameOf(prefab, name);
			if (token == null || rule?.Phrase == null || rules.HasName(prefab))
			{
				return(token);
			}
			return(rules.Resolve(rule.Phrase) + SubtitleTexts.Around + rules.Resolve(token));
		}

		/// <summary>
		/// Finds what another mod says about a creature's subtitles by one of its components
		/// </summary>
		/// <param name="creature">The creature</param>
		/// <returns>The rule, or null when there's none</returns>
		private SoundRule RuleOf(Character creature)
		{
			if (!rules.HasComponents)
			{
				return(null);
			}
			foreach (MonoBehaviour component in creature.GetComponents<MonoBehaviour>())
			{
				SoundRule rule = ((component == null) ? null : rules.FindComponent(component.GetType().FullName));
				if (rule != null)
				{
					return(rule);
				}
			}
			return(null);
		}

		/// <summary>
		/// Puts the name of the creature that made a sound in its subtitle, in place of the one the sound is named after,
		/// and doesn't call it an enemy when it's friendly
		/// </summary>
		/// <param name="sfx">The sound</param>
		/// <param name="name">The token of the creature the sound is named after</param>
		/// <param name="kind">The subtitle's kind</param>
		private void NameMaker(ZSFX sfx, ref string name, ref SubtitleKind kind)
		{
			string token = rules.Resolve(name);
			bool hostile = (kind == SubtitleKind.Enemy || kind == SubtitleKind.Boss);
			CreatureSounds.Maker maker = creatures.Find(sfx, token);
			if (maker == null)
			{
				if (hostile && creatures.AllFriendly(token))
				{
					kind = SubtitleKind.Wildlife;
				}
				return;
			}
			name = (NameOf(maker.Prefab, maker.Name, maker.Rule) ?? name);
			if (hostile || maker.Rule?.Kind != null)
			{
				kind = maker.Kind;
			}
		}

		/// <summary>
		/// Adds a line to the subtitles
		/// </summary>
		/// <param name="line">The line, or null for none</param>
		private void Show(Subtitle line)
		{
			if (line != null)
			{
				Player player = Player.m_localPlayer;
				Vector3 ears = ((player == null) ? Vector3.zero : player.GetHeadPoint());
				list.Add(line, ears, Time.unscaledTime, settings.MaxLines.Value);
			}
		}

		/// <summary>
		/// Works out a sound's subtitle
		/// </summary>
		/// <param name="sfx">The sound</param>
		/// <returns>The subtitle, or null when it has none, the settings hide it or the player can't hear it</returns>
		private Subtitle Read(ZSFX sfx)
		{
			Player player = Player.m_localPlayer;
			if (player == null)
			{
				return((FejdStartup.instance == null) ? null : ReadInterface(sfx));
			}
			string sound = Utils.GetPrefabName(sfx.gameObject);
			SoundRule rule = FindRule(sfx.transform, sound);
			StepSounds.Step step = StepSounds.Find(sfx);
			if (step != null)
			{
				// The rule for a step's sound is for a player taking it, or for only one of the creatures that share it
				rule = null;
				if (!settings.ShowFootsteps.Value || step.Creature == null || NameOf(step.Creature) == null)
				{
					return(null);
				}
			}
			if (rule != null && rule.FromInterface)
			{
				return(ReadInterface(sfx));
			}
			if (rule != null && rule.Hidden)
			{
				return(null);
			}
			string name = rule?.Name;
			string phrase = rule?.Phrase;
			if (phrase == null)
			{
				ReadGameTokens(sfx, out name, out phrase);
			}
			else if (phrase == EquipSounds.AnyPhrase && IsOwn(sfx, player, rule))
			{
				phrase = EquipSounds.OwnPhrase;
			}
			if (name == RavenSounds.SharedName)
			{
				RavenSounds.Correct(sfx.transform.position, ref name, ref phrase);
			}
			phrase = DoorSounds.Correct(sfx.transform.position, phrase);
			SubtitleKind kind = (rule?.Kind ?? (SubtitleKind)(int)sfx.m_captionType);
			if (step != null)
			{
				name = NameOf(step.Creature);
				phrase = step.Phrase;
				kind = KindOf(step.Creature);
			}
			else if (phrase != AlertPhrase)
			{
				Character alerted = alerts.Find(sfx);
				if (alerted != null && NameOf(alerted) != null)
				{
					name = NameOf(alerted);
					phrase = AlertPhrase;
					kind = KindOf(alerted);
				}
				else if (name != null && rules.Resolve(name).StartsWith(CreatureStart))
				{
					NameMaker(sfx, ref name, ref kind);
				}
			}
			else if (name != null)
			{
				NameMaker(sfx, ref name, ref kind);
			}
			// Creatures share the sounds of players' weapons
			CreatureSounds.Maker attacker = ((rule != null && rule.Own && phrase != AlertPhrase) ? creatures.Attacker(sfx) : null);
			string creature = ((attacker == null) ? null : NameOf(attacker.Prefab, attacker.Name, attacker.Rule));
			if (attacker != null)
			{
				kind = attacker.Kind;
			}
			if (phrase == null || !settings.Shows(kind))
			{
				return(null);
			}
			Vector3 ears = player.GetHeadPoint();
			float volume = SoundVolume.At(sfx, ears);
			if (volume <= 0f || volume < settings.MinimumVolume.Value)
			{
				return(null);
			}
			bool own = (rule != null && rule.Own && IsOwn(sfx, player, rule));
			if (own && !settings.ShowOwnActions.Value)
			{
				return(null);
			}
			string text = Compose(name, phrase, creature);
			if (text == null || settings.IsHidden(text, sound))
			{
				return(null);
			}
			Vector3 offset = sfx.transform.position - ears;
			offset.y = 0f;
			bool hasDirection = !own && sfx.m_audioSource.spatialBlend > 0f && offset.magnitude > NoDirectionDistance;
			return(new Subtitle(text, kind, sfx.transform.position, hasDirection, volume, step != null));
		}

		/// <summary>
		/// Gets the kind of subtitle a creature's alerts and steps have
		/// </summary>
		/// <param name="creature">The creature</param>
		/// <returns>Boss for a boss, the kind another mod gives it, Wildlife for one that's friendly or only runs away, and
		/// Enemy for the rest</returns>
		private SubtitleKind KindOf(Character creature)
		{
			if (creature.IsBoss())
			{
				return(SubtitleKind.Boss);
			}
			SubtitleKind? given = RuleOf(creature)?.Kind;
			if (given.HasValue)
			{
				return(given.Value);
			}
			return((creature.GetBaseAI() is AnimalAI || !BaseAI.IsEnemy(Player.m_localPlayer, creature)) ? SubtitleKind.Wildlife : SubtitleKind.Enemy);
		}

		/// <summary>
		/// Finds the rule for a sound, one for the sound inside its effect before one for the sound alone
		/// </summary>
		/// <param name="transform">The sound's transform</param>
		/// <param name="sound">The sound's name</param>
		/// <returns>The rule, or null when it has none</returns>
		private SoundRule FindRule(Transform transform, string sound)
		{
			Transform parent = transform.parent;
			for (int i = 0; i < MaxEffectDepth && parent != null; i++)
			{
				SoundRule rule = rules.Find(Utils.GetPrefabName(parent.gameObject) + "/" + sound);
				if (rule != null)
				{
					return(rule);
				}
				parent = parent.parent;
			}
			if (IsFromStore(transform))
			{
				SoundRule rule = rules.Find(StoreEffect + "/" + sound);
				if (rule != null)
				{
					return(rule);
				}
			}
			return(rules.Find(sound));
		}

		/// <summary>
		/// Reads the name and phrase the game gives a sound
		/// </summary>
		/// <param name="sfx">The sound</param>
		/// <param name="name">Set to the name's token, or null when the phrase stands alone</param>
		/// <param name="phrase">Set to the phrase's token, or null when the sound has no caption</param>
		private static void ReadGameTokens(ZSFX sfx, out string name, out string phrase)
		{
			name = null;
			phrase = Token(sfx.m_closedCaptionToken);
			string second = Token(sfx.m_secondaryCaptionToken);
			if (phrase != null && second != null)
			{
				name = phrase;
				phrase = second;
			}
		}

		/// <summary>
		/// Reads one of a sound's captions
		/// </summary>
		/// <param name="caption">The caption, a token or a mod's plain words</param>
		/// <returns>The token without its $, plain words marked as such, or null for none</returns>
		internal static string Token(string caption)
		{
			if (string.IsNullOrEmpty(caption))
			{
				return(null);
			}
			return((caption[0] == '$') ? caption.Substring(1) : SubtitleTexts.Plain + caption);
		}

		/// <summary>
		/// Puts a subtitle into words, remembering them for the next time
		/// </summary>
		/// <param name="name">The name's token, or null</param>
		/// <param name="phrase">The phrase's token</param>
		/// <param name="creature">The token of the creature to say is doing it, or null</param>
		/// <returns>The subtitle, or null when there's no text for it</returns>
		private string Compose(string name, string phrase, string creature = null)
		{
			(string, string, string) key = (name, phrase, creature);
			if (!composed.TryGetValue(key, out string text))
			{
				string nameToken = ((name == null) ? null : rules.Resolve(name));
				string phraseToken = rules.Resolve(phrase);
				text = ((creature == null) ? translations.Texts.Compose(nameToken, phraseToken) : translations.Texts.ComposeFor(rules.Resolve(creature), nameToken, phraseToken));
				composed[key] = text;
			}
			return(text);
		}

		/// <summary>
		/// Checks whether the player made a sound - by who the game says made it, or by how close it is when it doesn't
		/// say, following ZSFX.IsPlayerCreator
		/// </summary>
		/// <param name="sfx">The sound</param>
		/// <param name="player">The local player</param>
		/// <param name="rule">The sound's rule</param>
		/// <returns>True when it's the player's</returns>
		private static bool IsOwn(ZSFX sfx, Player player, SoundRule rule)
		{
			ZDOID id = player.GetZDOID();
			if (sfx.m_sfxCreator != ZDOID.None)
			{
				return(sfx.m_sfxCreator == id);
			}
			ZNetView view = sfx.GetComponentInParent<ZNetView>();
			if (view != null && view.IsValid())
			{
				long user = view.GetZDO().GetLong(ZDOVars.s_ownerZDOUserId, 0L);
				if (user != 0L)
				{
					return(user == id.UserID && view.GetZDO().GetLong(ZDOVars.s_ownerZDOId, 0L) == id.ID);
				}
				// An object's ID starts with the ID of the game that created it, as the player's own does
				if (rule.FromOwnGame && view.GetZDO().m_uid.UserID != id.UserID)
				{
					return(false);
				}
				if (rule.Anywhere)
				{
					return(true);
				}
			}
			return(Vector3.Distance(sfx.transform.position, player.GetCenterPoint()) < OwnDistance);
		}
	}
}
