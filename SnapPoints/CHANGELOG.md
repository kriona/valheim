# Changelog

## 1.1.2
- Faster snapping while building next to many pieces
- Reading the config file after it's saved no longer writes it back, so a dedicated server sharing the game's config folder can't keep rewriting it
- Added an Enabled setting
- Build pieces from More Vanilla Build Prefabs can be given snap points
- Dvergr Wood Beams snap side by side, either touching or 1m apart like the decks of the Dvergr harbors
- Pieces from Dvergr Build Pieces can be given snap points, and its Dvergr chests, crate, table, banner and large beam snap by default

## 1.1.1
- Support BepInEx Configuration Manager (reported by DB451)

## 1.1.0
- Portals snap side by side by their frames
	- The config file from 1.0.0 already lists the portals as `inherit` - set `portal_wood` and `portal_stone` to `true` in `BepInEx\config\kriona.SnapPoints.cfg` to have them snap

## 1.0.0
- Initial release
