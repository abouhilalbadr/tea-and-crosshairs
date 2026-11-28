# Safehouse art, batch 1

Low-poly models for the safehouse room (the main menu), made for Milestone 6. They are kept here
on purpose, **outside `Assets/`**: the Unity builders will pick them up in Milestone 6.

![Preview](Preview.png)

`Preview.png` shows every model placed at its placeholder position, seen from the safehouse camera
(a quick Blender render with greybox walls; the walls are not exported).

## Files

Each model has a `.blend` (one scene, one mesh object) and an `.fbx` with the same name.
Sizes are in metres, in **Unity axes** (width X × height Y × depth Z).

| File | Size (W × H × D) | Tris | Pivot | Unity position of the placeholder it replaces |
|---|---|---|---|---|
| `Desk` | 2.60 × 0.77 × 0.91 | 640 | floor, centre of the desk | `Furniture/Desk` parts, centre (0, 0, 1.25) |
| `DeskLamp` | 0.28 × 0.51 × 0.28 | 888 | base centre | `Furniture/Desk Lamp` (-1.05, 0.77, 1.5) |
| `Journal` | 0.36 × 0.06 × 0.52 | 220 | base centre of the book | `Journal` root (-0.55, 0.77, 1.1), Y rotation 12° |
| `Radio` | 0.42 × 0.39 × 0.20 | 1000 | base centre | `Radio` root (0.1, 0.77, 1.45) |
| `Kettle` | 0.33 × 0.23 × 0.22 | 888 | base centre | `Kettle` root (0.68, 0.77, 1.18) |
| `Teacup` | 0.15 × 0.07 × 0.14 | 822 | base centre (bottom of the saucer) | `Furniture/Teacup` (0.98, 0.77, 0.98) |
| `Plant` | 0.28 × 0.31 × 0.28 | 500 | base centre of the pot | `Furniture/Plant` (1.12, 0.77, 1.52) |
| `MapBoard` | 1.42 × 0.96 × 0.06 | 1972 | **centre of the board, 3 cm in front of the wall** | `Map` root (-0.6, 1.72, 1.97) |
| `Door` | 1.08 × 2.14 × 0.14 | 884 | floor, centre of the door slab | `Door` root (-2.05, 0, 1.98) |
| `WindowView` | about 555 × 88 × 500 | 7898 | **the room's origin** (0, 0, 0) | the `View From The Window` group (0, 0, 0) |

So each model drops in as a child of its placeholder root at local position (0, 0, 0) and rotation
(0, 0, 0). The desk, lamp, teacup and plant have no root object yet; place them at the positions above.

Notes per model:

- **Desk**: 0.06 m top at 0.71–0.77 m, legs at x ±1.22 / z ±0.39 like the placeholder; two drawers face the camera.
- **DeskLamp**: shade 0.27 m wide at 0.345–0.505 m; a small bulb sits at local (0, 0.335, 0) just under the
  shade. The `Desk Lamp Light` is currently at local (0, 0.28, -0.15), which still works.
- **Journal**: book 0.36 × 0.44 m, 0.064 m thick, spine on the camera's left; the sage ribbon runs over the
  front edge onto the desk (that's why the depth is 0.52).
- **Radio**: body 0.42 × 0.24 × 0.18 like the placeholder; the antenna (up to 0.39 m) and carry handle add height.
- **Kettle**: body 0.21 m wide, spout on the camera's left; the spout tip is at about local (-0.17, 0.15, 0),
  so the `Steam` emitter at (-0.17, 0.17, 0) stays right.
- **MapBoard**: back of the board at local z +0.03 (on the wall). Pastel town map with a river, park, roads,
  4 red pins joined by red string, and 3 pinned paper notes. The "Level 1" pin is the one on the honey town
  square at about local (0.30, -0.07, -0.01).
- **Door**: slab 0.9 × 2.05 × 0.06 like the placeholder, two raised panels, brass knob on the camera's right at
  1.0 m, plus a trim casing (the casing's back is on the wall face, local z +0.02).
- **WindowView**: rows of pastel houses with terracotta roofs a few storeys below the window (about 40–150 m
  away), a bell tower, cypresses, round trees and hills, on a 500 m ground whose top is at y = -12. It
  replaces everything in `View From The Window`, including `Town Ground`. No sky: the Unity skybox shows
  through the top of the window.

## Axes and export settings

- Modelled at 1 Blender unit = 1 m, scale applied (all objects have scale 1).
- FBX export: Apply Scalings **FBX Units Scale**, Forward **-Z Forward**, Up **Y Up**, **Apply Transform** on,
  selected mesh only, smoothing "Face".
- In Blender each model's front (the side the safehouse camera sees) faces **+Y**; with these settings that
  becomes **Unity -Z**, toward the camera. Unity's right (+X) is Blender's -X.
- Checked by re-importing three FBXs in Blender: scale 1, sizes as above, Y-up mesh data.
- **In the game since 2026-10-29**: copied to `Assets/_Game/Models/Safehouse/` and placed by
  `SafehouseBuilder` (menu SniperGame > Build Safehouse). Checked in Unity: sizes as above, the door knob on
  the right, the drawers facing the camera. `InUnity.png` is the result.
- Unity import: Scale Factor 1, Convert Units on, no extra rotation needed.

## Materials

Plain colours only, no textures, one material per colour named `TC_<Colour>`. The sRGB values below are
what a Unity `Color` should use, if the builders recreate the materials with their own `Mat()`
helper (usually simpler than the FBX-imported materials).

| Material | sRGB | Used on |
|---|---|---|
| TC_Wood | 0.66, 0.47, 0.33 | desk top, drawers |
| TC_WoodDark | 0.50, 0.34, 0.25 | desk legs, door slab, kettle handle, tree trunks |
| TC_Trim | 0.55, 0.38, 0.27 | map frame, door panels and casing |
| TC_Cream | 0.97, 0.93, 0.85 | lamp shade, radio face, teacup, kettle knob, note, tower band |
| TC_Pages | 0.95, 0.90, 0.78 | journal pages |
| TC_Paper | 0.90, 0.84, 0.70 | map paper |
| TC_Honey | 0.89, 0.63, 0.31 | lamp, knobs, brass, journal band/label, radio dial and handle, town square |
| TC_Terracotta | 0.78, 0.42, 0.30 | kettle, plant pot |
| TC_Leather | 0.58, 0.30, 0.24 | journal cover |
| TC_Sage | 0.55, 0.68, 0.48 | journal ribbon, leaves, shutters |
| TC_Leaf / TC_LeafLight | 0.45, 0.62, 0.38 / 0.62, 0.74, 0.47 | plant leaves, trees, map trees |
| TC_Mint | 0.66, 0.82, 0.74 | radio body |
| TC_Ink | 0.36, 0.30, 0.26 | radio slats/knobs/antenna, pin needles, writing on notes, hinges |
| TC_Soil | 0.38, 0.27, 0.20 | plant soil |
| TC_Tea | 0.62, 0.38, 0.18 | tea in the cup |
| TC_Bulb | 1.00, 0.90, 0.66 | lamp bulb (emissive in Blender; make it emissive in Unity too if wanted) |
| TC_Cork | 0.80, 0.64, 0.45 | map board |
| TC_MapWater / TC_MapRoad / TC_MapPark | 0.42, 0.60, 0.78 / 0.70, 0.57, 0.44 / 0.55, 0.70, 0.45 | map |
| TC_PinRed / TC_String | 0.78, 0.27, 0.22 / 0.70, 0.22, 0.20 | map pins and string, radio needle |
| TC_NoteGreen | 0.80, 0.87, 0.72 | a map note |
| TC_Pink / TC_Butter / TC_MintPastel / TC_Sky / TC_Stone | 0.92, 0.76, 0.74 / 0.95, 0.88, 0.66 / 0.74, 0.86, 0.78 / 0.74, 0.82, 0.90 / 0.86, 0.80, 0.70 | house walls, map blocks, chimneys, tower |
| TC_Roof / TC_RoofLight / TC_RoofDark | 0.72, 0.42, 0.29 / 0.80, 0.52, 0.36 / 0.64, 0.36, 0.26 | town roofs (RoofLight also on map blocks) |
| TC_Window | 0.40, 0.36, 0.40 | town windows, tower openings |
| TC_Ground / TC_Hill / TC_HillFar | 0.56, 0.68, 0.44 / 0.60, 0.70, 0.50 / 0.72, 0.76, 0.64 | town ground and hills |

## Rebuilding

Everything is built from code: `Source/build_safehouse_art.py`. To rewrite every `.blend`, `.fbx` and
`Preview.png`, run it in a separate headless Blender (about 15 s; it doesn't touch a Blender you have open):

```bash
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --factory-startup --python "C:\Users\pc\Desktop\sniper game\Art\Safehouse\Source\build_safehouse_art.py"
```

Then delete the `.blend1` backup copies it leaves. Running the script from Blender's Text Editor only builds
the models (each in its own scene) for looking at; it doesn't save. Saving from the live Blender session
crashed Blender 5.2 twice: once in `bpy.data.libraries.write` with a Scene, and once in an FBX export from a
scene that wasn't the one shown. So each model is now saved with `save_as_mainfile` in its own fresh file,
with a selection-only FBX export.
