# HidMenu

[日本語](README.ja.md)

A Unity Editor tool for hiding and restoring menu items in the Unity menu bar.

## Overview

- **Unity Version:** 6000.0.67f1

The HidMenu window UI is in Japanese only. Button names below are given in Japanese with an English gloss.

## Features

- **Hide menu items** — Hides or restores individual menu items or groups such as `Tools`.
- **Menu search** — Filters the list by menu name or path.
- **Menu reload** — Reflects newly added menu items in the list.
- **Save settings** — Stores hidden menus and groups locally.
- **Automatic reapplication** — Reapplies hidden settings after assembly reloads or returning to Edit Mode.
- **Protected menu group** — Excludes `nur_ieren` from the list and hiding targets.

## How to use

1. Copy the files in this repository to `Assets/nur_ieren/HidMenu` in your Unity project.
2. Open `nur_ieren > HidMenu` from the Unity menu bar.
3. Uncheck the `表示` (Show) toggle for a top-level menu to hide every item in that group.
4. Click `適用` (Apply) to save and apply the visibility settings.

   - While a group is hidden, the individual toggles inside it cannot be changed. Show the group again first if you need to change individual items.
   - `全て表示` (Show All) clears every hidden setting and, on its own, saves the settings and restores the menus (including the script reload needed to rebuild them). You do not need to click `適用` afterwards.
   - Use the search field to filter menu items by name or path.
   - After adding new scripts or tools, click `再読込` (Reload) to update the menu list.
   - Newly hidden items are removed immediately.
   - When restoring previously hidden items, Unity reloads scripts so it can rebuild the menu structure.
   - The `nur_ieren` menu group is not displayed and cannot be hidden.

## How it works

Unity does not provide an official public API for hiding registered menu items. This tool uses reflection to invoke Unity's internal `Menu.RemoveMenuItem` method.

The tool collects menu paths registered through `[MenuItem]` attributes, groups them by their top-level menu names, and removes the selected paths from the currently registered menu structure.

Since menu removal only affects the menus currently in memory, Unity may recreate them during domain reloads or other editor events.

To handle this, the tool automatically reapplies the saved settings:

- **Editor startup:** Applies all saved hidden settings after initialization.
- **Assembly reload:** Reapplies hidden settings after Unity rebuilds its assemblies and menus.
- **Project changes:** Starts the reapplication process when the project changes, such as after asset imports.
- **Returning to Edit Mode:** Reapplies hidden settings when exiting Play Mode and returning to Edit Mode.
- **Repeated application:** After these events, the tool attempts to remove hidden menu items once per second for 10 seconds to catch menus that are rebuilt asynchronously or in multiple stages.

The settings file is stored outside `Assets/`, so saving visibility settings does not trigger asset reimports.

## Important notes

- This tool changes the visibility of Unity Editor menu items only. It does not delete or modify the tools, scripts, or assets associated with them.
- Only menus registered through `[MenuItem]` attributes are collected. Internal Unity menu items such as `File > New Scene` are not supported.
- Validation menu items, `CONTEXT/` menu items, internal menu paths, and menu paths without a `/` are excluded from the list.
- The `nur_ieren` menu group is protected and cannot be hidden.
- Menu removal relies on Unity's internal `Menu.RemoveMenuItem` method. Changes to Unity's internal implementation may affect compatibility with other Unity versions.
- Hidden menu items may briefly reappear after a reload or import while Unity rebuilds its menu structure.
- Menu items with shortcut notation are displayed without their shortcut keys. Not every shortcut-based menu item has been verified to disappear correctly.
- Settings are stored locally in `UserSettings/`. Consider excluding this folder from version control if you do not want to share menu visibility settings with other project users.

## Author

- nur_ieren
- vor_ges

## License

This project is distributed under the [PolyForm Noncommercial License 1.0.0](https://polyformproject.org/licenses/noncommercial/1.0.0) (SPDX: `PolyForm-Noncommercial-1.0.0`).

- Noncommercial use, modification, and redistribution are permitted for personal use, hobbies, research, educational institutions, nonprofit organizations, and public institutions.
- Commercial use, including use for business purposes by companies, is not permitted.
- When redistributing this software, you must include a copy of the license terms (or the URL above) and the following `Required Notice` line.
- This is a source-available license, not an open-source license as defined by the Open Source Initiative (OSI).

`Required Notice: Copyright (C) 2026 vor_ges and nur_ieren`
