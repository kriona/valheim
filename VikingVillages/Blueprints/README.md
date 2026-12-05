# Blueprints

The `.blueprint` files here are the designs the mod builds with, in two folders:

- `Villages` - house designs that village farms are built with. Half of a farm's farmhouses, picked at random, are built from one of these instead
- `Cities` - the city's buildings, walls and gate (see [Buildings](../CITIES.md#buildings) in CITIES.md). Cities aren't built yet, so these are only read and checked

The build embeds every `.blueprint` file in both folders in `VikingVillages.dll`, and the mod reads them from there, so a new or changed design takes a rebuild. The `.png` beside each is PlanBuild's picture of it and isn't embedded.

The files are in PlanBuild's format, which PlanBuild and Infinity Hammer both save and load.

## Setting Up

1. Install PlanBuild (it needs Jötunn) for a test world - a client with PlanBuild can't join a server without it
2. In `BepInEx\config\marcopogo.PlanBuild.cfg`, turn off "Add player prefix to file name", so a design saves as `farmhouse_small.blueprint` rather than `<Player>_farmhouse_small.blueprint`
3. Copy the blueprints from `BepInEx\config\PlanBuild\blueprints` to the `Villages` or `Cities` folder here

## Seeing What's Made

- PlanBuild's blueprint list (End key) or the Blueprints tab on its Blueprint Rune
- The `kri_vv_blueprints` console command, which lists the village houses and then the city buildings built into the DLL, each with its pieces, size, doors, beds and chests, and anything wrong with it - unknown prefabs, pieces that aren't building pieces, and for a village house, no door (not used) or no bed

## Making a Design

- Build with the game's own pieces only, on flat ground, furniture and all - beds, chests, a table and chairs, a workbench. A design comes with its own furniture rather than being furnished
- Give a village house at least one door, which it's turned to face the bonfire by - one with no door isn't used
- Put PlanBuild's center marker on the ground at the doorway, so placing it again to edit lines up the same way. The mod lays a design out around the middle of its pieces with its lowest piece on the ground, wherever its center was
- Select it with the Blueprint Rune and save it with a short name
- Copy it to `Villages` or `Cities`, rebuild the mod, and run `kri_vv_blueprints` in game to check it

## Changing a Design

1. Place it from the Blueprint Rune, holding Ctrl to build it straight away (admins can, or a server that allows direct building)
2. Change it with the hammer
3. Select it and save it again under the same name
4. Copy it over the old file here and rebuild the mod

## How a Village House Is Built

- It stands in the farmhouses' ring around the bonfire, on ground that rises and falls no more than a meter under it, at the height of the highest of it
- Its pieces start undamaged, and the Vikings repair and rebuild them like the rest of their village
- It counts as a farmhouse - Vikings live in it, and it counts toward the village's 3 core houses
