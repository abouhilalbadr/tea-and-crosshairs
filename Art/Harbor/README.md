# Harbor Docks (Batch 5)

Props for Level 3 (`Level3Builder`). Kept outside `Assets/`.

![Preview](Preview.png)

One `.blend` + `.fbx` per item. Sizes are in metres in Unity axes (W × H × D). Front = Unity +Z
(Blender -Y). Pivot: the base centre unless the table says otherwise.

| File | Size | Tris | Materials | Notes |
|---|---|---|---|---|
| `ShippingContainer` | **6.1 × 2.6 × 2.44** exactly | 924 | `Paint` (recolour), `Trim` (frame, castings), `Bars` (locking bars) | long side along Unity X like `ContainerBlock`; corrugated sides, doors at the +X end; stacks every 2.6 m |
| `CargoShip` | 100.5 × 24.2 × 21.6 (hull 100 × 16, with deck cranes) | 1390 | `Hull`, `Boot` (below the waterline), `HullStripe`, `Deck`, `DeckHouse`, `Window`, `Funnel`, `FunnelBand`, `Trim`, `Hatch`, `Crane` | **pivot: the hull's centre at sea level** = the level's (40, 0, 478); the hull spans y -3…5 like the placeholder, deck at 5 m (deck cargo goes there), bow at Unity -X (west). Deck house 14 × 9 × 13 at the stern (+X, 5–14 m), funnel 14–21 m (smoke at 21.3), two deck cranes, hatches, gangway down to the quay |
| `GantryCrane` | 26.3 × 34.5 × 86 | 1130 | `Paint` (yellow), `Steel`, `Cab`, `Glass`, `Cable`, `Hook` | **pivot: the crane's centre** = (CraneX 346, 0, 454): legs at x ±10 / z ±7 (30 m), cross beams at 30.5, an 80 m boom at 31.5 out over the water (+Z), a trolley and machinery house. The cab hangs west of the legs (local x -15…-12) with its **open front facing Unity -X** (glass sides); **cab floor at 27.2 m** (eye 29). Two objects: `Crane`, and `Hook` = the cable and hook with its pivot at the cable top (local (0, 30.9, 51)), 14 m cable, for WindSway |
| `Lighthouse` | 11 × 33.45 × 11 | 1816 | `White`, `Red`, `Steel`, `Lamp` (glow), `Door`, `Window` | **pivot: LighthouseFoot** (the island top is 0.3 above it, as in the level). White tower 28 m with a red band at 16–20 m, door facing +Z; **gallery floor at 28.4 m** (11 m across, railing; vantage eye 30.1 at 4.6 m out); glass lamp room, red roof |
| `Warehouse` | 46.8 × 10.3 × 21.5 | 1628 | `Paint` (recolour), `Roof`, `Door`, `Trim`, `Skylight`, `Sign` | made as Warehouse West (46 × 10 × 20); scale X/Y for Middle (54 × 9) and East (43 × 11). Two roller doors, a door and a sign on the +Z side (towards the quay) |
| `OfficeCabin` | 8.2 × 3.2 × 4.85 | 272 | `Paint`, `Trim`, `Door`, `Glass`, `Steel`, `Sign` | 8 × 3 × 3.5 cabin, door on the +Z side like the placeholder, windows, step, AC unit |
| `Bollard` | 0.6 × 0.62 × 0.6 | 188 | `Steel`, `Paint` | mooring bollard (placeholder 0.5 × 0.6) |
| `Crate` | 1.24 × 0.8 × 1.3 | 240 | `Wood`, `WoodDark`, `Stencil` | 1.2 × 0.8 × 1.2 crate (Brandt's) |
| `Jetty` | 3.7 × 3.6 × 14.2 | 852 | `Wood`, `WoodDark`, `Steel`, `Rope` | 3 × 14 plank deck: **pivot: the middle of the deck surface** (top at 0, like the placeholder's top), piles down to -3.6, cleats, a ladder at the sea end |
| `BreakwaterRock` | 7.1 × 2.7 × 10.7 | 292 | `Rock`, `RockLight` | a 10 m piece of rocky breakwater (6 m wide like the placeholder); top about +0.6, bottom -1.5. Repeat it along the breakwater's line (Unity Z), turning some pieces for variety |

## Colours (sRGB)

Container Paint 0.72, 0.28, 0.24 (the level's: red / blue 0.28, 0.45, 0.65 / green 0.35, 0.55, 0.40 / teal 0.30, 0.58, 0.60 /
rust 0.70, 0.45, 0.25) · Trim 0.30, 0.30, 0.32 · Hull 0.26, 0.36, 0.48 · Boot 0.62, 0.26, 0.22 · HullStripe and Funnel
0.86, 0.36, 0.30 · DeckHouse 0.94, 0.92, 0.86 · Deck 0.45, 0.55, 0.48 · Crane yellow 0.93, 0.72, 0.22 · Steel 0.36, 0.38, 0.42 ·
Cab 0.92, 0.88, 0.78 · Lighthouse White 0.96, 0.95, 0.92 · Lamp 0.98, 0.90, 0.60 (emissive) · Warehouse Paint 0.55, 0.66, 0.76
(the level's others: sand 0.86, 0.80, 0.66 / rust 0.72, 0.48, 0.36) · Roof 0.60, 0.60, 0.60 · OfficeCabin Paint 0.92, 0.88, 0.78 ·
Wood 0.78, 0.62, 0.42 (crate) / 0.60, 0.44, 0.30 (jetty) · Rock 0.55, 0.52, 0.48.

## In the game (since 2026-10-29)

`Level3Builder` (and the daily contract at the docks, which shares its `BuildDocks`):
- **Over the hidden greybox blocks (their colliders keep blocking):** the warehouses (stretched to each one's size and
  painted its colour), the office cabin, the crates, the bollards, the jetty, the cargo ship, the gantry crane and the
  lighthouse.
- **Containers:** every container is a `ShippingContainer` grown 2× in every direction (12.2 × 5.2 × 4.9 m, the
  user's pick from `Container_size_comparison.png`), in its block's colours. Each block's models are merged into one
  mesh in `Generated/Harbor`. The quay blocks, the terminal blocks and the ship's deck cargo have fewer, bigger
  containers covering about the same ground.
- **The crane's hook:** it is the swinging hook (`WindSway`).
- **Flags:** they use the Market flag poles.
- **Rocks:** the lighthouse island is a bed of `BreakwaterRock` pieces, and pieces line the breakwater out to it.
- **Eyes:** 29.0 m (cab floor 27.2) and 30.1 m (gallery 28.4). The container stack is now three big containers high,
  so its eye went from 14.7 to 17.3 m (top 15.6). All three still see Brandt's spot.

**The land around it:** `Level3Builder.BuildSurroundings` uses the shared `TownFill`.
- **Along the coast it's all port:** concrete port land west and east of the docks (stopping short of the quay), with
  rows of warehouses and container yards. There are no trees by the sea.
- **Warehouses:** 146 in all, east of the yard, on the port land either side, and in two rows behind the yard.
- **The container yard:** packed with blocks six deep either side of the stack's clear lane. 2,688 containers in all;
  179 fps in the editor.
- **Town:** a harbour town of 58 Town-kit houses beyond; woods only inland, behind it (`Generated/Woods/L03_*`).
- Every building was checked against the views from all three vantage points to the quay and the terminal; none
  needed lowering.

## Rebuilding

```bash
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --factory-startup --python "C:\Users\pc\Desktop\sniper game\Art\Harbor\Source\build_harbor.py"
```
