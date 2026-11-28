# Grand Hotel (Batch 6)

Props for Level 4 (`Level4Builder`). Kept outside `Assets/`.

![Preview](Preview.png)

One `.blend` + `.fbx` per item. Sizes are in metres in Unity axes (W × H × D). As in every batch, each model's
front faces its own +Z (Blender -Y); the table says how to turn it where the level faces another way.

| File | Size | Tris | Materials | Place in Level 4 |
|---|---|---|---|---|
| `HotelFacade` | 61 × 25.8 × 43 | 3332 | `Stone`, `StoneTrim`, `Trim`, `Door`, `Brass`, `Canopy`, `Carpet`, `WindowBand`, `Railing`, `Roof`, `Sign`, `SignLetter`, `Glass` | at **(0, 0, 300), turned 180°** (its front then faces the avenue, -Z). Pivot: the bottom centre of the post line |
| `RoundTable` | 2.9 × 1.05 × 2.75 | 1588 | `Linen`, `TableLeg`, `Vase`, `Flowers`, `FlowersPink`, `Plate`, `Chair`, `Cushion` | at each Round Table's (x, 0, z); 1.8 m table, cloth to the floor, flowers, six place settings and chairs |
| `HeadTable` | 8.06 × 1.12 × 1.16 | 1592 | `Linen`, `Ribbon` (tie blue), `Vase`, `Flowers`, `FlowersPink`, `Bottle`, `Foil`, `Plate` | at (0, 0, 304.4); 8 × 0.76 × 1.1, cloth to the floor, flowers and champagne; no chairs (the toast spot is behind it) |
| `TerracePlanter` | 14.06 × 1.09 × 0.86 | 812 | `Planter`, `PlanterTrim`, `Hedge`, `Flowers`, `FlowersPink` | 14 × 0.8 × 0.8 box (hedge on top up to 1.09): South (37, 0, 301.3); East front/back (50.3, 0, 309 / 327) turned 90° |
| `BistroTable` | 1.84 × 1.0 × 0.9 | 580 | `Linen`, `Metal`, `Vase`, `FlowersPink`, `Cushion` | at (36, 0, 306) and (36, 0, 324); 0.9 m table with two chairs |
| `StringLights` | 16.4 × 3.6 × 0.36 | 820 | `Post`, `Wire`, `Bulb` (glow) | across the terrace, e.g. at (40, 0, 318) along X; wire 3.5 m at the posts, 2.9 m in the middle; the four sway lanterns (Market `Lantern`) can hang from it at 3.2 m |
| `OfficeTowerFloor` | 30 × 4.6 × 34 | 2460 | `Floor`, `Ceiling`, `Concrete`, `TowerGlass`, `Desk`, `Screen`, `Chair`, `Cabinet`, `Pot`, `Plant`, `Lamp` (glow) | **pivot: the middle of the floor at floor level = (-70, 36, 37)**, no turn: back and side walls, the north face (+Z, at z 53.8) with tinted panels either side of the one open 6 m window (sill 0.9, header from 3.4), desks and chairs, the level's desk at (-67, 36, 49). The tower above and below stays a simple block |
| `Billboard` | 15.06 × 8.64 × 4.99 | 612 | `Steel`, `Board`, `Picture`, `ArtSun`, `ArtCup`, `ArtSteam`, `ArtText`, `Lamp` | **pivot: the roof under the post line = (264, 16, 318), turned -90°** so the picture faces west: two 8 m posts, the 15 × 5 board 3–8 m above the roof (a teacup-and-sun poster), the 3 m catwalk in front (top 0.2 m above the roof, x 261.3–264.3), floodlights |
| `ParkTree` / `ParkTreeTall` | 4.0 × 8.1 × 3.6 / 4.0 × 10.1 × 3.6 | 124 each | `Trunk`, `Leaves`, `LeavesLight` | trunk 5 / 7 m with a round faceted crown at trunk + 1.2, like the placeholder park trees |

## HotelFacade in detail

- **Ground floor:** 16 stone posts (0.3 × 0.4 × 5) every 4 m from x -30 to 30, a lintel 60 × 0.5 at 4.75 m, a plinth.
- **Glass:** the 14 panes are separate objects named exactly as in the level, **`Window 1` … `Window 10`,
  `Window 12` … `Window 15`**. Each is 3.7 × 4.5 × 0.06 with material `Glass` (see-through), and its pivot is at its
  own centre (2.25 m up). Because the model is turned 180°, each pane's x in this file equals its x in the
  level, so `Window 1` is at x -28.
- **Entrance bay (x 12):** double doors with brass handles, a fanlight, steps, a carpet, and a 6 × 8 canopy at
  4.4 m on two brass posts out to 8 m.
- **Upper floors:** the stone body 60 × 20.5 × 35 (5–25.5 m), five rows of 14 windows (`WindowBand`) at 8, 12,
  16, 20 and 24 m with sills, a few balconies, a cornice, the roof, and a name board over the ground floor.
  These replace "Hotel Upper Floors" and the "Window Band" strips.

## Colours (sRGB)

Stone 0.92, 0.88, 0.80 · StoneTrim 0.97, 0.94, 0.88 · Trim 0.62, 0.50, 0.38 · Canopy and Carpet 0.62, 0.30, 0.30 ·
WindowBand 0.36, 0.46, 0.56 · Glass 0.70, 0.84, 0.92 (alpha 0.22) · Linen 0.97, 0.96, 0.93 · Ribbon 0.20, 0.35, 0.70 ·
Hedge 0.36, 0.55, 0.34 · TowerGlass 0.50, 0.62, 0.72 · Concrete 0.80, 0.78, 0.74 · Board 0.96, 0.80, 0.36 ·
Picture 0.30, 0.55, 0.75 · Steel 0.36, 0.38, 0.42 · Trunk 0.45, 0.34, 0.26 · Leaves 0.44, 0.62, 0.38.

## In the game (since 2026-10-29)

`Level4Builder` (and the daily contract at the hotel, which shares its `BuildCity`):
- **HotelFacade** stands over the front posts, the lintel, the canopy and the upper floors. Their blocks keep their
  colliders, and the hall's walls are unchanged.
- **Glass:** the model's 14 named panes are moved under the level's `GlassPane`s, so a shot slows, deflects and
  breaks them as before (`Level4Tests` checks this).
- **Inside the hall:** HeadTable and the nine RoundTables.
- **On the terrace:** three TerracePlanters, two BistroTables, and StringLights with the four swaying Market lanterns.
- **OfficeTowerFloor** sits on the 10th floor; the floors above and below stay tinted blocks.
- **Billboard** faces west on its roof; you lie on its catwalk.
- **The park:** `ParkBuilder` builds it in code.
  - **Ground:** a flat-shaded lawn with gentle bumps (none at the edges) and three winding dirt paths.
  - **Pond:** an irregular pond with a darker bed under the water and a ragged dirt bank. Small harbour rocks stand
    along the bank, with reeds at the water's edge.
  - **Water:** the `SniperGame/Stylized Water` shader (`Assets/_Game/Shaders/StylizedWater.shader`), see-through and
    rippling, with sun glints and a foamy rim.
  - **Trees:** in 3–7-tree clusters of mixed kinds, sizes and turns, each kept out of both views. Their trunks stop
    bullets.
  - **Plants:** procedural bushes, grass tufts and flower patches (pink, yellow, white, lilac) at the trees' feet,
    round the pond, along the paths and over the lawn.
  - Meshes are in `Generated/Park/L04_*`; pictures are `InUnity_park_*.png`.
- **Office tower:** the floors above and below the office have a glass curtain wall (frames every storey,
  mullions, a lobby, a roof with plant rooms).
- **The city around it:** 431 more Town-kit houses fill the city ground on every side (2 lowered, 11 left out to keep
  the views), with woods beyond. The filler houses switch to plain blocks when small on screen (LODGroup), but keep
  their windows through the scope. About 6 ms a frame in the editor.
- **The city:** every building is in the Town kit. The billboard's building has no parapet, so nothing sits in front
  of you.
- **Eyes:** unchanged at 37.7 m (office floor 36.0) and 17.7 m (catwalk 16.2). 233 fps in the editor.
- **Pictures:** `InUnity_*.png`.

## Rebuilding

```bash
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --factory-startup --python "C:\Users\pc\Desktop\sniper game\Art\Hotel\Source\build_hotel.py"
```
