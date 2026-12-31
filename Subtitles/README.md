# Subtitles

Shows subtitles for the sounds around you, like "Wolf howling", "Tree falling" or "Skill increased".

- An arrow points to where each sound came from - up is ahead of you and down is behind
- The farther away the sound, the smaller its arrow
- Quieter sounds are fainter
- When the same sound comes from all around you, only the closest two are shown
- Animals and enemies each have their own color
- Your own actions, like swinging an axe, can be turned off
- Choose where on the screen they show
- Turn subtitles on or off in the game's audio or accessibility settings

## Screenshots

### What's up, Gjall?

<img src="icon.png" alt="What's up, Gjall?" width="256">

### Which way to the skeleton war?

<img src="images/skeleton_war.jpg" alt="Which way to the skeleton war?" width="256">

## Supported Languages

- English

[Want to contribute a translation?](#translating)

## Game Fixes

- Other players' trinkets get quieter with distance. Without the fix, you hear them at full volume even from far away

## Configuration

`BepInEx\config\kriona.Subtitles.cfg` is created on first run, and changes take effect as soon as the file is saved. You do not need to restart Valheim or rejoin the world.

### Display

| Setting | Default | Description |
| --- | --- | --- |
| Enabled | true | `false` turns off the mod |
| ShowSubtitles | true | Show subtitles, the same option as in the game's settings |
| ForceLanguage | Auto | Language to show subtitles in, whatever language the game is in. `Auto` uses the game's language |
| Location | BottomRight | Where to show the subtitles in a world: `BottomRight`, `BottomLeft` (to the right of your food and health), `TopLeft` (under the inventory), `UnderMap` or `UnderEffects` (under your status effects) |
| OffsetX | 0 | Moves the subtitles toward the middle of the screen from the left or right, or toward the edge when negative |
| OffsetY | 0 | Moves the subtitles toward the middle of the screen from the top or bottom, or toward the edge when negative |
| FontSize | 18 | Size of the text |
| MaxLines | 6 | Most subtitles to show at once |
| Duration | 4 | Seconds a subtitle stays after its sound |
| BackgroundOpacity | 0.85 | How dark the background is, from `0` for none to `1` for black |
| GeneralColor | #FFFFFF | Color of general sounds |
| WildlifeColor | #A8E0A0 | Color of animals and calm creatures |
| EnemyColor | #FFA070 | Color of enemies |

Colors can be a name (e.g., yellow) or a `#RRGGBB` value.

### Sounds

| Setting | Default | Description |
| --- | --- | --- |
| ShowGeneral | true | Show general sounds, like doors and falling trees |
| ShowWildlife | true | Show animals and calm creatures |
| ShowEnemies | true | Show enemies |
| ShowOwnActions | true | Show your own actions, like swinging an axe or eating |
| ShowFootsteps | true | Show creatures walking, wading and swimming |
| MinimumVolume | 0.1 | How loud a sound has to be where you are, from `0` to `1`. Raise it to only show closer sounds |
| HiddenSubtitles | (empty) | Subtitles to never show, as they read on screen, separated by commas, e.g. `Distant thunder, Raven flapping` |

## Translating

Send me a translation and I'll add it to the mod:

1. Download [Subtitles.pot](https://github.com/kriona/valheim/blob/main/Subtitles/Translations/Subtitles.pot)
2. Translate the file:
	- With [Poedit](https://poedit.net/) (free), open the file, create a new translation from it, and save it with your language's name, e.g. `German.po`
	- With Notepad, rename the file to your language's name, e.g. `German.po`, and type each translation between the quotes after `msgstr`
3. Send it to me on [GitHub](https://github.com/kriona/valheim):
	- If you know how to make a pull request, add your file to `Subtitles/Translations`
	- If you don't, rename your file to `.txt`, then [open an issue](https://github.com/kriona/valheim/issues/new) and attach the file

## For Mod Authors

If your mod adds a sound, fill in its `ZSFX` captions the way the game does. `m_closedCaptionToken` is who makes the sound, like `$enemy_deer`, and `m_secondaryCaptionToken` is what it's doing, like `$caption_sighing`. Both also take plain words.

If your mod adds a creature that uses another creature's sounds, Subtitles shows your creature's `m_name`.

For anything else, add a folder named `Subtitles` to your mod, either embedded in your DLL (`<EmbeddedResource Include="Subtitles\*" />`) or beside it. All of its files are optional:

- `Sounds.txt` says which subtitle a sound gets. It can also name your creatures, or change the name and color of any creature your mod adds a component to. [Subtitles' own](https://github.com/kriona/valheim/blob/main/Subtitles/Sounds/Sounds.txt) explains the format
- `Subtitles.pot` holds your English texts, in the format of [Subtitles' own](https://github.com/kriona/valheim/blob/main/Subtitles/Translations/Subtitles.pot)
```
creature MyTroll = $mymod_troll
sfx_mymod_roar = enemy $mymod_troll $caption_roaring
sfx_mymod_portal = general $mymod_portal_humming
```

Start your tokens with your mod's name so they don't clash with another mod's.

## Installation

With a mod manager, install Subtitles from [Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/Subtitles/) using r2modman or the Thunderstore Mod Manager (which install BepInExPack for Valheim), from [Hexium](https://valheim.hexium.gg/mods/Kriona/Subtitles) using Gale, or from [Nexus Mods](https://www.nexusmods.com/valheim/mods/5235) using Vortex.

By hand:

1. Install BepInExPack for Valheim from [Thunderstore](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/), [Hexium](https://valheim.hexium.gg/mods/denikson/BepInExPack_Valheim) or [Nexus Mods](https://www.nexusmods.com/valheim/mods/3605)
2. Extract the zip into your Valheim folder, or copy `Subtitles.dll` into `BepInEx\plugins`

Client-side only - other players and the server don't need it.
