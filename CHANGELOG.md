# Changelog
## 1.3.0
- The panel starts hidden. Open **Customize mission** and click **Mission presets** next to **Close** to show or hide it. Closing the dialog hides both the panel and editor. The floating shortcut has been removed.
- **F9** toggles the panel only inside that dialog. Auto-apply still works on mission selection, even with the panel hidden.
- Applying a preset refreshes the game's settings tabs. Reopening the dialog uses the current mission copy.
- Updated for Nuclear Option 0.35.3. Existing presets keep their wind spread in degrees. New presets also save cloud variation. Older presets leave the mission's cloud variation unchanged.

## 1.2.0
- **New interface** in the ORTIZ Ops style (same as FieldCommand): flat dark panel, orange accent, highlighted selected preset, cleaner editor. Accent colour: F1 → *0. Interface* → *Accent colour* (orange / cyan / lime).
## 1.1.0
- **English interface** (default) with a **Russian** option: the panel, editor and messages are translated. Switch with the *Language* button in the panel or F1 → *0. Language*.
- Existing presets and settings are kept.
## 1.0.2
- Fixed for game version 0.34.6: the mod stopped working because the game renamed its mission picker (`MissionsPicker` → `MissionPicker`). Presets, auto-apply and the editor work again.
## 1.0.1
- Renamed to **ORTIZ Ops - MissionPresets** (DLL `ORTIZ-Ops-MissionPresets.dll`). Presets and settings are kept.
## 1.0.0
- First public release (GUID `ortiz.missionpresets`).
