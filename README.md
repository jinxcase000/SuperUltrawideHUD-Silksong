# Super Ultrawide HUD (32:9) for Hollow Knight: Silksong

An all-in-one BepInEx mod for **32:9 super-ultrawide screens** (5120x1440,
3840x1080). It makes Silksong render across the whole screen, puts the HUD at
the real screen edge, and spreads the menus across the full width instead of
leaving them squeezed into the middle 16:9 slice.

The full-width view is adapted from p1xel8ted's
[UltrawideFixes](https://github.com/p1xel8ted/UltrawideFixes) - see Credits.

> **Built and tested at 32:9 (5120x1440).** Content offsets scale with the
> aspect ratio, so 21:9 and 24:10 should work, but they are untested. At 16:9
> the mod does nothing.

## What it fixes

- **Full-width view** - removes the 16:9 limit so the game fills the screen,
  fixes black bars at the sides of rooms, and lists your native resolution in
  the game's resolution menu.
- **HUD** - health, silk and currency move out to the real screen edge.
- **Menu frame** - the border, title, tabs and pane arrows move out to the
  screen edges; the black side bars are gone. Changing tabs slides the panes
  across the full width, so the old one doesn't linger at the edge.
- **Inventory** - equipment block on the left, description on the right, item
  grid in the middle. Divider lines hidden.
- **Crest** - three columns: crest and its extra tool slots on the left, tool
  list in the centre, tool description on the right. The Change Crest picker
  arrows sit at the screen edges.
- **Tasks** - list and description spread evenly; the selection cursor follows
  the moved list correctly.
- **Journal** - enemy list left, portrait centre, notes right.
- **Map** - pan arrows at the frame, legend moved out to the right with a
  narrower backing box.
- **Button prompts** - corner prompts (Zoom, Equip Tool, Change Crest...) move
  out toward the frame corners.
- **Shops** - the shop window moves right so it no longer covers Hornet.
- **Title screens** - save slots spread across the screen; the Team Cherry
  logo sits in the real bottom-left corner.
- **Secret areas** - the blackout covers the whole screen, with no strip of
  level showing at the edges.

## Requirements

- Hollow Knight: Silksong (Steam)
- [BepInExPack Silksong](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/BepInExPack_Silksong/)
- [BepInEx Configuration Manager](https://thunderstore.io/c/hollow-knight-silksong/p/jakobhellermann/BepInExConfigurationManager/)
  (for the F1 settings window)
- A 32:9 display

## Install

**Mod manager (r2modman, Gale, Cogfly):** search for "SuperUltrawideHUD" and
install, or use **Install with App** on the
[Thunderstore page](https://thunderstore.io/c/hollow-knight-silksong/p/jinxcase000/SuperUltrawideHUD/).
Dependencies come along automatically.

**Manual:** download the zip from the
[releases page](https://github.com/jinxcase000/SuperUltrawideHUD-Silksong/releases)
and put `SuperUltrawideHUD.dll` in
`<Silksong>/BepInEx/plugins/SuperUltrawideHUD/`.

## Settings

Press **F1** in game. Changes apply immediately. Every fix has its own switch,
grouped by screen. Offsets are in HUD units (a 32:9 screen is about 62 units
wide); negative moves left, positive moves right.

| Section | Setting | Range | Default |
|---|---|---|---|
| 00. ULTRAWIDE | Show Main Resolution Only | On/Off | On |
| | HUD Position | 0 to 100 | 100 |
| | HUD Nudge | -3 to 3 | -0.5 |
| | Field of View | -5 to 25 | 0 |
| | Hero Light | On/Off | On |
| | Reduce Hero Light | On/Off | Off |
| | Vignette | On/Off | On |
| | Vignette Strength | 0 to 1 | 1 |
| | Edge Fix Quality | Off / Automatic / High | High |
| | Edge Detection Sensitivity | 0 to 1 | 0.2 |
| | Splash Screens | On/Off | On |
| | Menu Clutter | On/Off | On |
| 01. MENU FRAME | Wide Frame | On/Off | On |
| | Border Position | 0 to 100 | 100 |
| | Wide Tab Slide | On/Off | On |
| 02. INVENTORY | Wide Layout | On/Off | On |
| | Equipment Offset | -20 to 5 | -10 |
| | Description Offset | -5 to 20 | 10 |
| | Hide Dividers | On/Off | On |
| 03. CREST | Wide Layout | On/Off | On |
| | Crest Block Offset | -20 to 5 | -4.5 |
| | Tool List Offset | -15 to 15 | 0 |
| | Hide Divider | On/Off | On |
| | Extra Slots Position | -10 to 10 | -6.5 |
| | Picker Arrow Position | 0 to 100 | 100 |
| | Picker Arrow Height | -2 to 2 | 0 |
| | Tool Counter Offset | -5 to 10 | 1.5 |
| | Description Offset | -5 to 20 | 9 |
| 04. TASKS | Wide Layout | On/Off | On |
| | List Offset | -20 to 5 | -11.5 |
| | Description Offset | -5 to 20 | 6.5 |
| | Hide Divider | On/Off | On |
| 05. JOURNAL | Wide Layout | On/Off | On |
| | List Offset | -20 to 5 | -10 |
| | Notes Offset | -5 to 20 | 10 |
| | Hide Dividers | On/Off | On |
| 06. MAP | Wide Pan Arrows | On/Off | On |
| | Pan Arrow Position | 0 to 100 | 100 |
| | Legend Box Width | 50 to 100 | 75 |
| | Legend Offset | -10 to 5 | 1.2 |
| 07. BUTTON PROMPTS | Move Prompts Out | On/Off | On |
| | Prompt Position | 0 to 100 | 85 |
| 08. SHOPS | Move Shop Window | On/Off | On |
| | Shop Window Offset | -10 to 20 | 10.5 |
| 09. TITLE SCREENS | Wide Profile Select | On/Off | On |
| | Profile Slot Spread | 100 to 230 | 160 |
| | Studio Logo In Corner | On/Off | On |
| 10. GAMEPLAY | Full-Width Secret Blackout | On/Off | On |
| 99. DEBUG | DebugDump | On/Off | Off |

Position settings use 0 = vanilla 16:9 spot and 100 = screen edge.
`DebugDump` turns on F9 (dump of the open menu's object tree to
`menu_dump.txt`) and F10 (large renderers in view to `scene_dump.txt`), both
next to the DLL.

The settings file is `BepInEx/config/jinxcase000.SuperUltrawideHUD.cfg`.
Settings files from earlier test builds are migrated automatically.

## Using it with UltrawideFixes

You don't need UltrawideFixes any more. If it is installed anyway, this mod
notices, leaves the view and HUD offset to it, and only does the menu layout.
The 00. ULTRAWIDE settings then do nothing.

## Not yet checked at 32:9

Area and boss title cards, Bellway travel, the quest board (wish wall), the
delivery UI and the fishing screens. Reports and screenshots are welcome in
[Issues](https://github.com/jinxcase000/SuperUltrawideHUD-Silksong/issues).

## Building

Needs the .NET SDK 8 or newer, the game, and a BepInEx install.

```
dotnet build src/SuperUltrawideHUD.csproj -c Release `
  -p:GameManaged="C:\path\to\Hollow Knight Silksong\Hollow Knight Silksong_Data\Managed" `
  -p:BepInExCore="C:\path\to\BepInEx\core"
```

`tools/pack.ps1` builds the DLL and writes the Thunderstore zip to `dist/`.

## Credits

- **p1xel8ted** - [UltrawideFixes](https://github.com/p1xel8ted/UltrawideFixes),
  the mod that made Silksong playable at 32:9 in the first place. The whole
  00. ULTRAWIDE part (view, edge fix, HUD offset, FOV, light and vignette
  options) is adapted from it under the GPL-3.0; the files in `src/Ultrawide/`
  say what was changed. Thank you.
- Team Cherry, for Silksong.
- Built with help from Claude (Anthropic).

Also by jinxcase000: [Super Ultrawide HUD for Hollow Knight](https://github.com/jinxcase000/SuperUltrawideHUD).

## License

GPL-3.0 - see [LICENSE](LICENSE).
