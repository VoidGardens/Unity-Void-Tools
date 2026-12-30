# Void Tools

A collection of small, focused Unity Editor productivity tools. Most live under the **VoidGardens** editor menu or in component context menus. Grayscale View has its own Editor-only HDRP assembly; the other tools use `VoidTools.asmdef`.

## Requirements
- Unity 2019.1 or newer

## Installation
Drop the `Unity-Void-Tools` folder into your project's `Assets` folder. Everything here is wrapped for the Editor only and will not affect player builds.

## Tools

### Auto Rename
`VoidGardens/Auto Rename` (window) - `VoidGardens/Rename Selection Now` (Ctrl/Cmd+Shift+R) - source: `AutoRenamer.cs`
Normalizes selected Project assets and Hierarchy GameObjects to `Capitalized_Words_With_Underscores`. Splits camelCase/PascalCase and letter/number boundaries, folds spaces/dashes/dots into underscores, and strips filler words like "draft" or "diffuse". Shows a live preview before renaming.

### Clean Name Copier
Inspector header button
Adds a small "N" button to the GameObject Inspector that copies the object's name to the clipboard with `(Clone)` and trailing `(#)` suffixes removed - handy for grabbing the "real" name of a runtime-instantiated object.

### Collection Object Mover
`VoidGardens/Collection Object Mover`
A drag-and-drop window: drop empty "collection" GameObjects into it, then click a collection to reparent your current selection under it. Tracks scene vs. prefab-stage context separately and prunes stale references automatically.

### Copy Full Path
`VoidGardens/Copy Full Path`
Copies the full OS filesystem path of the selected Project asset's *containing folder* to the clipboard - file name and extension are stripped. If a folder itself is selected, its own full path is copied as-is. No need to reveal anything in Explorer/Finder first.

### Prefaber
`VoidGardens/Prefaber/Process Selected`
Prepares one or more selected scene objects to become prefabs: unpacks any prefab/model instance, resets the object's local transform, wraps it in a fresh empty parent (keeping the original name), and renames the object itself with a `_mesh` suffix.

### Quick Screenshot
`VoidGardens/Screenshot/...` (Ctrl/Cmd+Shift+S to capture)
Captures a timestamped PNG screenshot of the Game view while in Play Mode. Configure and reveal the save folder from the same menu (defaults to a `Screenshots` folder next to `Assets`).

### Grayscale View (HDRP 17+, Unity 6)
`VoidGardens/Grayscale/Toggle Grayscale` — **Ctrl/Cmd+Shift+G**, rebindable in Unity's Shortcuts window.

Preview Scene and Game cameras in grayscale in both Edit and Play Mode. Both views are selected by default; the **Scene View** and **Game View** menu checkboxes choose which views the master toggle affects. State survives script reloads and Play Mode transitions for the current Editor session, and starts off after restarting Unity. No scene objects, volume profiles, camera settings, or project settings are changed; the effect is excluded from player builds.

Uses relative luminance of linear sRGB/Rec.709 RGB: `Y = 0.2126 R + 0.7152 G + 0.0722 B`, then lets Unity encode for display. It runs after tone mapping and color grading, so it checks the rendered art's values. Neutral grays and alpha are preserved. This is a luminance-preserving value check, not HSV Value, HSL Lightness, or a simple RGB average. There is no single universal artistic grayscale; perceived brightness also depends on color, surrounding values, and viewing conditions. Reference: [W3C relative luminance](https://www.w3.org/TR/WCAG21/relative-luminance.html).

Requires **Custom Pass** support in the HDRP asset and the camera's Frame Settings. Editor gizmos, window chrome, and Screen Space Overlay UI composited later are not converted. Intended for standard SDR/sRGB output; HDR display output and XR have not been validated. Other render pipelines are not supported. The HDRP-specific assembly is conditionally enabled when HDRP 17+ is installed.

### Select By Material
Context menu on `Renderer` / `Material` components
- **Select Objects With Missing Materials** - finds every renderer in the scene/prefab that has a missing material slot.
- **Select Objects in Scene or Prefab (By Material)** - selects every renderer using a given material.
- **Select Objects in Scene or Prefab (By Main Texture)** - selects every renderer whose material shares the same main texture.

All three show a cancelable progress bar on large scenes.

### Transform Group Manipulator
`VoidGardens/Transform Group Manipulator`
Bulk-edits Position, Rotation, or Scale across the current selection using Add/Subtract/Multiply/Divide/Set operations, with per-axis toggles and local/world space options. Also includes a "Center Parent to Children Bounds" action that recenters a parent's pivot on its children's combined render bounds without moving the children visually.

## License
See `LICENSE.md`.
