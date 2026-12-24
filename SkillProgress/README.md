# Skill Progress

Shows a progress bar under the stamina bar while you train a skill (e.g., swimming) so you can see how close you are to the next level.

<img src="images/swim-jump.jpg" alt="Swimming and jumping at the same time" width="750">

## With Viking Villages

With Viking Villages ([Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/VikingVillages/), [Hexium](https://valheim.hexium.gg/mods/Kriona/VikingVillages), [Nexus Mods](https://www.nexusmods.com/valheim/mods/5075)) installed, a Viking who knows you shows a small bar under their health bar for each skill they're training, with the skill's icon. Each fades out a few seconds after they last trained it, the way yours do. Viking Villages' `ShowVikingSkillBars` setting turns it off.

## Configuration

`BepInEx\config\kriona.SkillProgress.cfg` is created on first run, and is read again as soon as it's saved.

- `Enabled` - `false` disables this mod (default `true`)

## Installation

With a mod manager, install Skill Progress from [Thunderstore](https://thunderstore.io/c/valheim/p/Kriona/SkillProgress/) using r2modman or the Thunderstore Mod Manager (which install BepInExPack for Valheim), from [Hexium](https://valheim.hexium.gg/mods/Kriona/SkillProgress) using Gale, or from [Nexus Mods](https://www.nexusmods.com/valheim/mods/4935) using Vortex.

By hand:

1. Install BepInExPack for Valheim from [Thunderstore](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/), [Hexium](https://valheim.hexium.gg/mods/denikson/BepInExPack_Valheim) or [Nexus Mods](https://www.nexusmods.com/valheim/mods/3605)
2. Extract the zip into your Valheim folder, or copy `SkillProgress.dll` into `BepInEx\plugins`

Client-side only - other players and the server don't need it.
