# OCB Density Hoe Mod - 7 Days to Die (V3.4) Addon

Harmony MOD (EAC needs to be off) that adds a Farming Hoe for
terrain leveling. Beside the obvious use case, it has an
alternate action that levels terrain with solid cube blocks
and shapes, so you get a clean transition. It will consider
only the 4 directly adjacent blocks. If you perform the
actions while crouching down, it will also include the
4 additional corner blocks (leveling a 3x3 grid).

Needs to be installed client and server side. And both need
EAC (Easy Anti-Cheat) to be turned off! There is no server-side
only version of this mod as it contains custom code.

Mod is not tested with or made compatible with overhaul mods like
Undead Legacy, Darkness Falls, Afterlife or The Asylum (a warning
is logged if one of them is detected). Older compatibility variants
can be recovered from the git history.

[![GitHub CI Compile Status][4]][3]

Model is from Black-Lio via CGTrader (Royalty Free No Ai License):  
https://www.cgtrader.com/free-3d-models/industrial/tool/farm-tools-pack

## Download and Install

End-Users are encouraged to download my mods from [NexusMods][5].  
Every download there helps me to buy stuff for mod development.

Otherwise please use one of the [official releases][2] here.  
Only clone or download the repo if you know what you do!

## Changelog

### Version 0.8.0

- Use SDK-style MSBuild; derive versions from ModInfo.xml and rebuild on changes
- Update density hoe code and rendering for 7 Days to Die V3.4
- Update V3.4 XML configs and fix hoe ToolCategory
- Fill missing localization translations
- Guard previews and avoid per-frame material instances
- Validate hoe requests server-side, reject replays, and skip unchanged updates
- Update XML patcher v8 with strict conditions and bounded includes
- Improve terrain density averaging precision
- Hold Shift during Fill Density to reduce nearby block density

### Version 0.6.1

- Add compatibility for Asylum Overhaul

### Version 0.6.0

- Update for 7D2D V2.0 (b295)

### Version 0.5.2

- Add Afterlife compatibility

### Version 0.5.1

- Fix XML-Patcher for V1 compatibility
- Verified compatibility with V1.0 (b333)

### Version 0.5.0

- First compatibility with V1.0 (exp)
- Bumped unity version to 2022.3.29f1

### Version 0.4.0

- Add custom hoe item model
- Commit config from DF beta

### Version 0.3.1

- First Darkness Falls A21 compatibility
- Fixes and improves some item stats

### Version 0.3.0

- Update compatibility for 7D2D A21.0(b313)
- Unlocks in A21 at repair tool level 10

### Version 0.2.0

- Adds initial Darkness Falls compatibility
- Enables farm plots to be aligned with terrain too
- Limits max density for blocks to not bury them under

### Version 0.1.3

- Fix translation issue with UL schematic
- Fix group-filter for item to show under tools

### Version 0.1.2

- Add initial Undead Legacy compatibility

### Version 0.1.1

- Changed leveling algorithm
- Added translations via DeepL

### Version 0.1.0

- Initial version

[1]: https://github.com/OCB7D2D/OcbDensityHoe
[2]: https://github.com/OCB7D2D/OcbDensityHoe/releases
[3]: https://github.com/OCB7D2D/OcbDensityHoe/actions/workflows/ci.yml
[4]: https://github.com/OCB7D2D/OcbDensityHoe/actions/workflows/ci.yml/badge.svg
[5]: https://www.nexusmods.com/7daystodie/mods/2806