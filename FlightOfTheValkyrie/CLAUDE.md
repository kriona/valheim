# Flight of the Valkyrie

## Docs
- Everything about the valkyries - how they're found, tamed, ridden, flown and fight, every line they say (`ValkyrieLines`) and their names - is in `README.md`, so a change to them goes there. It says what a valkyrie does, not how she differs from the Fallen Valkyrie or the Asksvin she's built from, which readers don't need
- What she does only with Viking Villages - its travelers' valkyries, roosting in its villages, its Vikings riding her and shouting at her - is detailed in Viking Villages' docs: its `LOGIC.md` "With Flight of the Valkyrie" section, and the Vikings' own lines and the traveler events in its `DIALOG.md` and `EVENTS.md`. The README's "With Viking Villages" only sums it up in a few words and links there

## Code
- The code sits in folders by feature - `Body`, `Flight`, `Riding`, `Travel`, `Combat`, `Talk`, `Pack`, `Menu`, `Ending`, `Commands` and `Integration` - with only `Plugin.cs` beside the docs
- She works without Viking Villages and Zombie Apocalypse: she asks Viking Villages about its villages and travelers through `VillageLink`, and both mods reach her through `Integration\Link`, which they call through their `ValkyrieLink` - so a `Link` method is never removed or changed once released
- Viking Villages finds her by her prefab, `VikingValkyrie`, which never changes since the world's ZDOs hold it
