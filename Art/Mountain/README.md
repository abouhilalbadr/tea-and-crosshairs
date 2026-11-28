# Mountain Pass (Batch 7)

Props for Level 5 (`Level5Builder`). Kept outside `Assets/`.

![Preview](Preview.png)

One `.blend` + `.fbx` per item. Sizes are in metres in Unity axes (W × H × D). Front = Unity +Z
(Blender -Y). Pivot: the base centre unless the table says otherwise.

| File | Size | Tris | Materials | Notes |
|---|---|---|---|---|
| `PoliceBooth` | 3.0 × 3.05 × 2.73 | 296 | `Paint`, `Roof` (blue), `Glass`, `Door`, `Trim`, `Sign`, `SignLetter`, `Light` (glow) | 2.6 × 2.6 × 2.2 booth with the 3 × 2.6 roof (top 2.85) and a beacon; door, window and counter on the front. In Level 5 the door faces the road (-Z): at (-4, RoadY, 365.2), **turned 180°** |
| `Barrier` | 0.5 × 1.2 × 8.0 | 604 | `Post`, `Trim`, `Arm`, `ArmStripe` | two objects: `Post` (0.4 × 1.2 × 0.4) and **`Arm`, pivot at the hinge (0, 1.0, 0)**, lying lowered along +Z for 7 m, red and white, with a counterweight. Raise it by turning `Arm` -90° about its local X. In Level 5: at (6, RoadY, 364.6), turned 180° so the arm crosses the road |
| `RadioMast` | 10 × 76.35 × 10.06 | 2464 | `Concrete`, `Door`, `Steel`, `Beacon` (glow), `Dish` | at the mast foot (250, 0, 80): concrete base 10 × 4 × 10, four legs at ±2 m with lattice bracing, a ladder, **the platform at 55.0 m** (6 × 6 with a railing; eye 56.7), the aerial up to 76 m with a red beacon, two dishes |
| `RockLedge` | 30 × 42 × 24 | 1036 | `Rock`, `RockLight`, `Grass` | **pivot: the base centre = (-100, 0, -150)**: a 24 × 38 × 18 rock pillar wrapped in boulders; **flat top at 38.0 m** (eye 39.7, 1.5 m from the north edge), grass tufts and a small cairn on top. Boulders stick out up to 3 m and sink a little into the ground |
| `PineTree` / `PineTreeLarge` | 2.7 × 7.1 × 2.7 / 4.3 × 11.2 × 4.2 | 92 each | `Trunk`, `Pine`, `PineLight` | three stacked cones on a trunk, like the placeholder pines (5–10 m) |
| `TunnelPortal` | 12.4 × 8.4 × 9.3 | 400 | `Concrete`, `ConcreteTrim`, `Dark`, `Road`, `Lamp` (glow), `Sign` | a 12 × 8 headwall with a 7 × 5.5 arched mouth, dark inside for 8 m. **Pivot: the middle of the road at the mouth.** West tunnel: at (-163.9, RoadY(300), 300) turned +90°; east tunnel: at (149.9, RoadY(360), 360) turned -90° |
| `GuardRail` | 4.0 × 0.95 × 0.3 | 96 | `Steel`, `Post`, `Reflector` (glow) | a 4 m W-beam section on two posts; join sections end to end along X |
| `RoadBed` | 10 × 8.05 × 11.5 | 108 | `Bed`, `Road`, `Gravel`, `Line` | a 10 m piece of road along X. **Pivot: the road centre at road level.** 7 m asphalt with a dashed centre line and edge lines, 3.5 m gravel shoulder on the valley side (-Z) and 1 m on the hill side, the bed 8 m deep. It spans z -7…4.5 like the level's beds |
| `FarPeak` | 300 × 250 × 260 | 512 | `FarRock`, `Snow` | a big faceted peak with a snowy top (above 150 m) and a shoulder ridge, for the horizon (the placeholder's peaks are 230–300 m) |

## Colours (sRGB)

Booth Paint 0.92, 0.92, 0.88 · Roof and Door 0.26, 0.36, 0.58 · Arm 0.86, 0.30, 0.26 · ArmStripe 0.97, 0.96, 0.92 ·
Steel 0.36, 0.38, 0.42 · Concrete (mast) 0.55, 0.52, 0.48 · Rock 0.55, 0.52, 0.48 · RockLight 0.64, 0.61, 0.56 ·
Pine 0.30, 0.46, 0.32 · Trunk 0.45, 0.34, 0.26 · Concrete (portal) 0.72, 0.70, 0.66 · Dark 0.08, 0.08, 0.09 ·
Road 0.36, 0.36, 0.38 · Bed 0.62, 0.56, 0.48 · FarRock 0.62, 0.66, 0.72 · Snow 0.95, 0.96, 0.98.

## In the game (since 2026-10-29)

`Level5Builder` (and the daily place at the pass, which shares it):
- **Road:** RoadBed pieces along the three rows, one merged mesh in `Generated/Mountain/L05_Road`, with GuardRails
  on the valley side except along the checkpoint shoulder.
- **Tunnels:** a TunnelPortal at each mouth, set into a crag made in code (`CragBuilder`) over the old tunnel block,
  10 m back from the road.
- **Your rock ledge:** a natural crag made in code instead of the RockLedge model. It has uneven rock strata, a scree
  slope at the foot, and a grassy top at exactly 38.0 m over the block.
- **Hairpin bends:** a curved road with lines, gravel and an earth bed (`CragBuilder.Road`), with guard rails round the
  outside. The plain grey road tiles are gone, so every row shows its markings.
- **Checkpoint:** the PoliceBooth, and the Barrier with its arm turned up so the convoy can pass.
- **Your positions:** RadioMast (eye 56.7 on the 55.0 platform) and RockLedge (eye 39.7 on the 38.0 top), checked by
  a ray down.
- **Pines:** about 6,800 in the valley and 3,000 on the mountainside, in clumps and meadows. Each is checked against
  both eyes' lines to the three rows and the checkpoint, and merged (`L05_Pines_*`).
- **Far peaks:** eight FarPeaks along the horizon.
- **River:** the stylised water.
- **Flags:** the Market flag poles.
- **Speed:** 2.8 ms a frame in the editor.
- **Pictures:** `InUnity_*.png`.

## Rebuilding

```bash
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --factory-startup --python "C:\Users\pc\Desktop\sniper game\Art\Mountain\Source\build_mountain.py"
```
