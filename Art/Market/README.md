# Market Square (Batch 4)

Props for Level 2 (`Level2Builder`) and the wind props (`WindPropsBuilder`). Kept outside `Assets/`.

![Preview](Preview.png)

One `.blend` + `.fbx` per item. Sizes are in metres in Unity axes (W × H × D). Front = Unity +Z
(Blender -Y). Pivot: the base centre unless the table says otherwise.

| File | Size | Tris | Materials | Notes |
|---|---|---|---|---|
| `MarketStall` | 3.7 × 2.69 × 2.45 | 824 | `Canopy` (recolour per stall), `CanopyStripe`, `Wood`, `WoodDark`, `Crate` | counter 3.2 × 1.0 × 1.4 (top at 1.0 m), posts at x ±1.5 / z ±0.6, striped canopy 3.6 × 2.2 at 2.55 m shifted 0.2 m to the front, scalloped valance; two lantern hooks at (±1.2, 2.5, 1.2). Pivot = the stall's `at` point |
| `FruitCrates` | 2.8 × 0.31 × 0.63 | 1512 | `Crate`, `Orange`, `Apple`, `Pear`, `Sign` | three crates on the counter (at local (-1 / 0 / 1, 1.0, 0.2)). **Pivot = the fruit stall's root**, so put it on the stall at (0, 0, 0) |
| `Fountain` | 8.1 × 2.55 × 8.1 | 1420 | `Stone`, `Water`, `Spray` (see-through) | basin 8 m across, rim at 0.92 m (too high to step in), water at 0.86 m, a column, the bowl at about 1.95–2.08 m, eight little streams |
| `ClockTower` | 8.6 × 25.3 × 8.6 | 2884 | `Stone`, `StoneTrim`, `Window`, `ClockFace`, `ClockHands`, `Floor`, `Roof` | 8 × 24 m tower; clocks on all four sides at 20 m (3 m across); **the floor where the player stands is at 24.0 m** (eye 25.7) behind a 0.9 m parapet with merlons; a hatch |
| `ParkingGarage` | 30.1 × 14.65 × 40.05 | 1464 | `Concrete`, `ConcreteDark`, `Railing`, `Paint` (bay lines), `Sign`, `SignLetter` | four open decks every 3 m; **the roof deck is at 12.0 m** with a 1 m parapet, matching the vantage eye at 13.7; columns, ramps, a stair tower with a "P" sign |
| `MetroEntrance` | 5.4 × 6.1 × 5.1 | 506 | `Concrete`, `Trim`, `Step`, `Shadow`, `Sign`, `SignLetter` | low walls on both sides and at the back (+Z, like the placeholder), stairs going down 3 m towards the back, an "M" sign on posts at 2.6 m. **Pivot = MetroSpot.** The ground needs a 4.6 × 4 m hole between the walls for the stairs to show |
| `Lantern` | 0.24 × 0.84 × 0.23 | 320 | `Metal`, `LanternGlass` (glow) | **pivot = the hook** (for WindSway): 0.5 m string, lantern centred 0.65 m below |
| `SoupPot` | 0.58 × 0.65 × 0.55 | 812 | `Pot`, `Soup`, `Ladle`, `Veg` | pot 0.5 across, 0.36 tall, with lid aside and a ladle. Pivot = pot bottom: Level 2's pot (centre at 1.18 m) → place at (10.6, 1.0, 190) |
| `FlagPole` | 1.51 × 9.12 × 0.22 | 380 | `Pole`, `Finial`, `Cloth` | 9 m pole (the square's flagpoles) |
| `FlagPoleShort` | 1.51 × 4.12 × 0.22 | 380 | as FlagPole | 4 m pole (clock tower, metro: scale or reuse) |

**Flag poles** have two objects: `Pole`, and `Cloth` = the flag, 1.4 × 0.84 m with a gentle wave. Its pivot sits on
the pole at (0, height - 0.05, 0), and the cloth hangs along +X from there with its top edge at the pivot, exactly
like the "Flag (turns with the wind)" pivot in WindPropsBuilder. WindFlag can turn and lift it as it does now.

## Colours (sRGB)

Canopy 0.86, 0.36, 0.32 (the level's others: orange 0.95, 0.62, 0.25 · blue 0.40, 0.60, 0.82 · cream 0.96, 0.92, 0.80) ·
CanopyStripe 0.97, 0.93, 0.85 · Wood 0.66, 0.47, 0.33 · WoodDark 0.55, 0.38, 0.27 · Crate 0.78, 0.62, 0.42 ·
Orange 0.98, 0.58, 0.15 · Apple 0.80, 0.20, 0.18 · Pear 0.68, 0.80, 0.30 · Stone (fountain) 0.86, 0.82, 0.74 ·
Water 0.45, 0.66, 0.78 · Stone (tower) 0.86, 0.78, 0.64 · StoneTrim 0.95, 0.90, 0.80 · ClockFace 0.98, 0.96, 0.90 ·
Concrete 0.80, 0.78, 0.74 · ConcreteDark 0.68, 0.66, 0.62 · Sign (metro, garage) 0.25, 0.40, 0.70 / 0.30, 0.45, 0.72 ·
LanternGlass 0.98, 0.84, 0.45 (emissive) · Pot 0.30, 0.30, 0.32 · Soup 0.90, 0.62, 0.30 · Pole 0.55, 0.52, 0.48 ·
Cloth 0.40, 0.60, 0.82.

## In the game (since 2026-10-29)

`Level2Builder` (and the daily contract at the market, which shares its `BuildTown`):
- **Over the hidden blocks (their colliders keep blocking):** the clock tower and the parking garage. The eyes stay at
  25.7 m on the tower's 24.0 m floor and 13.7 m on the garage's 12.0 m roof deck.
- **Clock tower merlons:** the ones on the north and east parapets are taken down to the coping (a copy of the mesh in
  `Generated/Market/ClockTower_OpenView`), because at 25.7 m they hid parts of the square.
- **Stalls and props:** the stalls in their canopy colours, with lanterns on the hooks, the fruit crates, the soup pot
  and the fountain.
- **Flags:** every flag uses `FlagPole`/`FlagPoleShort` through `WindPropsBuilder.DressInModels`, its cloth still on
  the turning pivot.
- **Metro entrance:** it has a real stairwell. The cobbles and the grass leave a 4.6 × 4 m hole, and an invisible
  37° ramp under the steps lets people walk down; the metro exit sits halfway down.
- **Houses:** every house around the square is dressed in the Town kit (`BuildingKit.Wrap`), with shop fronts facing
  the square.

**The town around it:** `Level2Builder.BuildSurroundings` uses the shared `TownFill`, the same code as Level 1.
- 78 houses along back streets on every side and along the road up from the vantage points. 3 were lowered and 7 left
  out to keep every part of the square in view from both eyes.
- About 5,400 trees in woods out to a 900 × 1000 m grass ground, merged into `Generated/Woods/L02_*`.
- 113 fps in the editor.
- Pictures: `InUnity_tower_view.png`, `InUnity_garage_view.png`, `InUnity_town_overview.png`.

## Rebuilding

```bash
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --factory-startup --python "C:\Users\pc\Desktop\sniper game\Art\Market\Source\build_market.py"
```
