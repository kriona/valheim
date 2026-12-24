# Recent Logins

Lists your most recent logins in the top-right corner of the main menu. Click a card to log back in.

- A character shows once for each world they've played, so the same character can be listed several times
- A red X allows you to remove a login from the list
- A border around each card shows how far the character has progressed (by the latest boss they've killed)
- You can give a character, world or server its own border color (see [Name Colors](#name-colors))
- With Kriona Dev Tools ([Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/KrionaDevTools/), [Hexium](https://valheim.hexium.gg/mods/Kriona/KrionaDevTools), [Nexus Mods](https://www.nexusmods.com/valheim/mods/5244)), if you run `zz_dev`, the card will say "(Dev Mode)", and logging in runs `zz_dev` again
	- The game's `nospawn` is remembered the same way, as "(No Spawn)"

The list is kept in `RecentLogins.json` in Valheim's save folder, beside the folders holding your characters and worlds, so every mod manager profile shares it.

Optional: turn on `QuickStart` to skip the logos and the intro cinematic when Valheim starts. Joining a server from an invite or with `+connect` still goes directly to the server.

<img src="images/recent-logins.jpg" alt="Your most recent logins" width="323">

## Configuration

`BepInEx\config\kriona.RecentLogins.cfg` is created on first run, and changes take effect as soon as the file is saved. You do not need to restart Valheim.

| Setting | Default | Description |
| --- | --- | --- |
| Enabled | true | `false` turns off everything the mod does, so the list doesn't show and new logins aren't added to it. Deleted worlds and characters still come off it |
| Count | 4 | Number of recent logins to show (1-20) |
| QuickStart | false | Skip the logos and the intro cinematic when Valheim starts, so the main menu fades in as soon as the game has loaded |
| Position | TopRight | Corner of the main menu the list sits in - `TopRight`, `TopLeft`, `BottomRight` or `BottomLeft`. It runs down from a top corner and up from a bottom one |
| FontSize | 20 | Size of the text on each card (8-60). The "Recent Logins" title takes the size of the main menu's buttons |
| Margin | 20 | Gap between the list and the edges of the screen (0-500) |
| ShowBossBorder | true | Put a border around each card in a color showing the latest boss the character has killed |
| NoneOrEikthyrColor | 90EE90FF | Border color, as `RRGGBBAA` in hex, for a character who has killed no boss, or only Eikthyr (light green) |
| ElderColor | 8B5A2BFF | Border color when the latest boss killed is The Elder, in the Black Forest (brown) |
| BonemassColor | 2E9E3EFF | Border color when the latest boss killed is Bonemass, in the Swamp (green) |
| ModerColor | FFFFFFFF | Border color when the latest boss killed is Moder, in the Mountains (white) |
| YagluthColor | D9C09AFF | Border color when the latest boss killed is Yagluth, in the Plains (light tan) |
| QueenColor | 9B59D0FF | Border color when the latest boss killed is The Queen, in the Mistlands (purple) |
| FaderColor | D33A2CFF | Border color for a character who has killed Fader, in the Ashlands (red) |

### Name Colors

The `[Name Colors]` section at the end of the config file gives the cards of a character, world or server a border color in place of the boss's, one line each:

```
Color = Kriona #00FF00
Color = Alice's World #FFFFFF
Color = Kriona, 127.0.0.1:2456 #C896FF
```

- A line names a character, a world, a server or a server's address
- List several names split by commas to color only the cards with all of them, like Kriona on the server at 127.0.0.1:2456
- The color is `RRGGBB` in hex, or `RRGGBBAA` with its alpha
- When a card matches more than one line, like Kriona in Alice's World above, the line further down wins

## Installation

With a mod manager, install Recent Logins from [Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/RecentLogins/) using r2modman or the Thunderstore Mod Manager (which install BepInExPack for Valheim), from [Hexium](https://valheim.hexium.gg/mods/Kriona/RecentLogins) using Gale, or from [Nexus Mods](https://www.nexusmods.com/valheim/mods/5155) using Vortex.

By hand:

1. Install BepInExPack for Valheim from [Thunderstore](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/), [Hexium](https://valheim.hexium.gg/mods/denikson/BepInExPack_Valheim) or [Nexus Mods](https://www.nexusmods.com/valheim/mods/3605)
2. Extract the zip into your Valheim folder, or copy `RecentLogins.dll` into `BepInEx\plugins`

Client-side only - other players and the server don't need it.
