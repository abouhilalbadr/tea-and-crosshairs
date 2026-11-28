# Later levels: Rain District, Embassy, Dam (Batch 8)

Props for levels that aren't built yet, so the sizes are sensible real-world ones rather than matched to a
builder. Adjust them when the levels exist. Kept outside `Assets/`.

![Preview](Preview.png)

One `.blend` + `.fbx` per item. Sizes are in metres in Unity axes (W × H × D). Front = Unity +Z
(Blender -Y). Pivot: the base centre unless the table says otherwise.

## Rain District

| File | Size | Tris | Materials | Notes |
|---|---|---|---|---|
| `NeonSignCup` | 1.8 × 1.5 × 0.37 | 344 | `Frame`, `Neon` (emissive pink) | a steaming teacup in neon tubes on a dark backing. **Pivot: on the wall face behind the sign's centre**: the back of the brackets is at z 0 and the sign stands out to z +0.37, so it mounts flush on a wall |
| `NeonSignArrow` | 2.4 × 1.0 × 0.41 | 480 | `Frame`, `Neon`, `NeonDots` (emissive cyan) | an arrow pointing left with a row of dots; pivot like NeonSignCup (out to z +0.41) |
| `NeonSignOpen` | 2.0 × 0.8 × 0.38 | 460 | `Frame`, `Neon`, `NeonDots` | a rounded bar sign with three square "letters"; pivot like NeonSignCup |
| `CafeAwning` | 4.1 × 1.0 × 1.71 | 600 | `Awning`, `AwningStripe`, `Frame`, `Sign` | 4 m striped awning sloping out 1.6 m from 3.0 m, brackets, scalloped valance, a hanging sign. **Pivot: the wall's foot under its centre** |
| `ApartmentBalcony` | 3.0 × 1.3 × 1.35 | 672 | `Slab`, `Railing`, `Planter`, `Flowers`, `Leaves`, `Chair` | 3 × 1.2 balcony, railing 1.0 m, flower box, chair and table. **Pivot: the wall face at the slab's top centre** (place at each floor level, 3 m apart) |
| `SignGantry` | 15 × 7.6 × 1.07 | 664 | `Steel`, `Concrete`, `Sign` (blue), `SignText` | two 7.5 m posts 14 m apart, a truss at 6.4–7.2 m and two sign panels facing +Z, over a 12 m road |

## Embassy

| File | Size | Tris | Materials | Notes |
|---|---|---|---|---|
| `Gazebo` | 5.4 × 5.1 × 5.4 | 472 | `Stone`, `Wood` (white), `Roof` (sage) | octagonal, 4.4 m across, two steps, open at the front, a bench inside |
| `BellTower` | 4.6 × 22.9 × 4.6 | 668 | `Stone`, `StoneTrim`, `Window`, `Floor`, `Bell`, `Wood`, `Roof`, `Metal`, `Clock` | 4 × 4 m tower; **belfry floor at 13.9 m** (open arches all round, a bronze bell); clocks at 11 m; pyramid roof to 22 m with a cross |
| `RooftopGarden2` | 8 × 3.1 × 8 | 1092 | `Deck`, `Planter`, `Leaves`, `LeavesLight`, `Wood`, `Cushion`, `Pot` | 8 × 8 roof garden: raised beds, a pergola with a vine, two loungers, potted trees, on decking |
| `GardenHedge` | 4.0 × 1.55 × 1.16 | 268 | `Hedge`, `HedgeLight` | a 4 m clipped hedge, 1.6 m tall, 1 m thick; join sections along X |

## Dam

| File | Size | Tris | Materials | Notes |
|---|---|---|---|---|
| `DamWall` | 20 × 45.1 × 14.6 | 160 | `Concrete`, `ConcreteDark`, `ConcreteLight`, `Road`, `Metal`, `Lamp`, `Stain` | a 20 m section of a gravity dam: 14 m thick at the foot, **crest road at 40 m** (5 m wide) between parapets, lamp posts. The air face is the front (+Z); the water side (-Z) has a water-line stain. Join sections along X |
| `Helipad` | 18.4 × 4.2 × 16 | 700 | `Concrete`, `Pad`, `Ring`, `Paint`, `Lights` (glow), `Metal`, `Windsock` | a 16 m pad on a 1 m deck (surface at 1.0 m), yellow ring, white H, 12 edge lights, a windsock. The Helicopter (Vehicles) fits it |
| `SpillwayTower` | 8.8 × 31.4 × 14.4 | 832 | `Concrete`, `ConcreteDark`, `ConcreteLight`, `Dark`, `Roof`, `Door`, `Metal` | 8 m intake tower 26 m tall (mostly under water) with intake openings, a cap house to 31.4 m and a footbridge stub (+Z) |
| `Railing` | 4.06 × 1.13 × 0.16 | 92 | `Metal` | a 4 m, 1.1 m railing with two posts; join sections along X |

## In the game (since 2026-10-29)

**Rain District** (`Level6Builder`, shared with Daily_Rain): every building is in the Town kit, each with its windows
either warmly lit or dark. NeonSignCup/Arrow/Open hang on the facades in their colours. The café has the CafeAwning
(stretched to 10 × 3.2 m) and two BistroTables. Railing models line the canal, and ApartmentBalconies run up the block,
yours stretched to 6 × 2 m. The SignGantry glows neon pink on the rooftop, and its parapet leaves a gap at the catwalk.
The canal uses the stylised water, dark, with the sky reflection turned down (`_Fresnel` 0.12).

**Embassy Gala** (`Level7Builder`, shared with Daily_Gala): the embassy and the city are in the Town kit. The Gazebo
opens towards the handover. HeadTable is the buffet, with RoundTables, low GardenHedges and StringLights carrying the
swaying lanterns. The BellTower's belfry is at 13.9 m. There are four RooftopGarden2s on the rooftop, and a booth at the
gate. The tower crane is still plain yellow shapes (no model).

**The Dam** (`Level8Builder`, shared with Daily_Dam): DamWall sections along the crest, with their solid parapets cut
away so the thin railings match what bullets pass through, plus Railing models. The SpillwayTower's deck is at the
50 m roof. The Helipad has a Kenney truck as the fuel bowser. The canyon walls, hills, cliffs and ridge outcrop are
crags made in code (`CragBuilder`, with `roughness`). The river and reservoir use the stylised water.

All seven eye heights are unchanged, checked by a ray down. Each level runs at 3–4 ms a frame in the editor.
Pictures: `InUnity_rain_*`, `InUnity_gala_*`, `InUnity_dam_*`.

## Rebuilding

```bash
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --factory-startup --python "C:\Users\pc\Desktop\sniper game\Art\Later\Source\build_later.py"
```
