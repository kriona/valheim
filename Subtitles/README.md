# Subtitles

Shows subtitles for the sounds around you, like "Wolf howling", "Tree falling" or "Skill increased", in the bottom right corner of the screen.

- An arrow points to where each sound came from - up is ahead of you and down is behind
- The farther away the sound, the smaller its arrow
- Quieter sounds are fainter
- Animals and enemies each have their own color
- Your own actions, like swinging an axe, can be turned off

## Supported Languages

- English

[Want to contribute a translation?](#translating)

## Configuration

`BepInEx\config\kriona.Subtitles.cfg` is created on first run, and changes take effect as soon as the file is saved. You do not need to restart Valheim or rejoin the world.

| Setting | Default | Description |
| --- | --- | --- |
| Enabled | true | `false` turns off the mod |
| FontSize | 18 | Size of the text |
| MaxLines | 6 | Most subtitles to show at once |
| Duration | 4 | Seconds a subtitle stays after its sound |
| MarginRight | 20 | Gap between the subtitles and the right edge of the screen |
| MarginBottom | 100 | Gap between the subtitles and the bottom edge of the screen |
| BackgroundOpacity | 0.5 | How dark the background is, from `0` for none to `1` for black |
| ShowGeneral | true | Show general sounds, like doors and falling trees |
| ShowWildlife | true | Show animals and calm creatures |
| ShowEnemies | true | Show enemies |
| ShowOwnActions | true | Show your own actions, like swinging an axe or eating |
| ShowFootsteps | true | Show creatures walking, wading and swimming |
| MinimumVolume | 0.1 | How loud a sound has to be where you are, from `0` to `1`. Raise it to only show closer sounds |
| HiddenSubtitles | (empty) | Subtitles to never show, as they read on screen, separated by commas, e.g. `Distant thunder, Raven flapping` |
| GeneralColor | #FFFFFF | Color of general sounds |
| WildlifeColor | #A8E0A0 | Color of animals and calm creatures |
| EnemyColor | #FFA070 | Color of enemies |

Colors can be a name (e.g., yellow) or a `#RRGGBB` value.

## Translating

Send me a translation and I'll add it to the mod:

1. Download [Subtitles.pot](https://github.com/kriona/valheim/blob/main/Subtitles/Translations/Subtitles.pot)
2. Translate the file:
	- With [Poedit](https://poedit.net/) (free), open the file, create a new translation from it, and save it with your language's name, e.g. `German.po`
	- With Notepad, rename the file to your language's name, e.g. `German.po`, and type each translation between the quotes after `msgstr`
3. Send it to me on [GitHub](https://github.com/kriona/valheim):
	- If you know how to make a pull request, add your file to `Subtitles/Translations`
	- If you don't, rename your file to `.txt`, then [open an issue](https://github.com/kriona/valheim/issues/new) and attach the file

## Installation

With a mod manager, install Subtitles from [Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/Subtitles/) using r2modman or the Thunderstore Mod Manager (which install BepInExPack for Valheim), or from [Nexus Mods](https://www.nexusmods.com/valheim/mods/5235) using Vortex.

By hand:

1. Install BepInExPack for Valheim from [Thunderstore](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/) or [Nexus Mods](https://www.nexusmods.com/valheim/mods/3605)
2. Extract the zip into your Valheim folder, or copy `Subtitles.dll` into `BepInEx\plugins`

Client-side only - other players and the server don't need it.
