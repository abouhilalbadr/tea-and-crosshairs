# Town kit and the old street (Batch 3)

Modular building pieces, the props of Level 1 and the daily street, the training dummies, and the six
curiosities. Kept outside `Assets/`.

![Preview](Preview.png)

One object per file (`<Name>.blend` + `<Name>.fbx`). Sizes are in metres in Unity axes (W × H × D).
Front = Unity +Z (Blender -Y). Materials are plain colours, one per colour zone, with the names shown.

## Building kit (3 m grid)

Pieces are 3 m wide and one storey (3 m) tall; walls are 0.3 m thick. **Pivot: the bottom centre of the
OUTSIDE face.** The wall body goes 0.3 m inwards (Unity -Z) and sills, frames and awnings stick out (+Z). To
build a block, put the pieces along the footprint's edges facing out, one storey every 3 m. Rotate them 90°
for the sides, put a `Corner` on each corner and a roof on top. Six storeys = 18 m (Rooftop A).

| File | Size | Tris | Materials | Notes |
|---|---|---|---|---|
| `Wall` | 3 × 3 × 0.36 | 24 | `Facade`, `Trim` | plain wall with a string course on the floor line |
| `WindowWall` | 3 × 3 × 0.44 | 340 | `Facade`, `Trim`, `Glass`, `Shutter` | 1.1 × 1.5 window, sill at 0.9 m, open shutters |
| `DoorWall` | 3 × 3.05 × 0.6 | 404 | `Facade`, `Trim`, `Glass`, `Door` | 1.2 × 2.4 panelled door, transom, step |
| `ShopFront` | 3 × 3.06 × 1.3 | 368 | `Facade`, `Trim`, `Glass`, `Awning`, `AwningStripe` | 2.6 m shop window, sign board, striped awning |
| `Corner` | 0.46 × 3 × 0.46 | 244 | `Facade`, `Trim` | quoin column, pivot at its centre on the ground; place it on the building's corner |
| `Roof` | 3 × 2.24 × 3.52 | 136 | `Roof` (terracotta), `Trim` | one 30° slope: 3 m along the wall, rising 3 m inwards to a ridge, 0.35 m eaves. Pivot: the eaves line on top of the wall's outside face. Two back to back = a 6 m deep gable (scale Z for other depths) |
| `FlatRoof` | 3 × 0.98 × 3.09 | 36 | `Roof` (grey), `Facade`, `Trim` | 3 × 3 roof slab with a 0.9 m parapet and coping on the outside edge. Pivot: like `Roof` |

Default colours (sRGB): Facade 0.92, 0.76, 0.74 (pink: the game can tint it per building) · Trim 0.96, 0.92, 0.84 ·
Roof 0.72, 0.42, 0.29 · Glass 0.42, 0.52, 0.60 (opaque, glossy) · Shutter 0.55, 0.68, 0.48 · Door 0.42, 0.55, 0.62 ·
Awning 0.86, 0.36, 0.30 · AwningStripe 0.97, 0.93, 0.85. `Shutter`, `Door` and the awning colours are extra
names beyond Facade/Trim/Roof/Glass.

## Street props

Pivot: the base centre on the ground, unless the table says otherwise.

| File | Size | Tris | Materials | Notes |
|---|---|---|---|---|
| `WaterTower` | 6.3 × 27.05 × 6.3 | 1440 | `Metal`, `Tank`, `Roof` | Vantage B: the flat deck you stand on is at **26.0 m** (eye 27.7), with a railing; 6 × 6 footprint like the placeholder |
| `BusShelter` | 4.65 × 3.16 × 1.7 | 356 | `Roof`, `Frame`, `Glass` (see-through), `Bench`, `Sign` | roof top at 2.475 m (the cat). Faces +Z; Level 1's shelter faces the street, so yaw -90°, centred on (6.2, 0, 258), back at x 7 |
| `Kiosk` | 2.7 × 2.86 × 2.77 | 320 | `Paint`, `Trim`, `Glass`, `Awning`, `AwningStripe`, `Sign`, `Magazine1–3` | 2.5 × 2.4 × 2 booth; front faces +Z (Level 1: turn it to face the street, yaw +90°) |
| `Bench` | 2.0 × 0.91 × 0.64 | 316 | `Wood`, `Metal` | seat at 0.5 m; long side along X (Level 1's bench runs along Z: yaw 90°) |
| `BakeryFront` | 6 × 4 × 1.67 | 1744 | `Facade`, `Trim`, `Glass`, `Door`, `Bread`, `Sign`, `Awning`, `AwningStripe` | a ground-floor facade for the bakery door; pivot like the kit (outside face) |
| `CourtyardGate` | 4.1 × 4.5 × 1.63 | 680 | `Facade`, `Trim`, `Wood`, `Iron`, `Sign` | 2.6 × 3.2 arched gateway, one gate leaf open; pivot like the kit |
| `StreetLamp` | 0.36 × 4.66 × 0.95 | 306 | `Metal`, `Lamp` (glow) | lantern hangs forward (+Z) at 4.3 m |
| `TreeSmall` / `TreeLarge` | 3.5 × 4.3 × 3.5 / 5.6 × 7.6 × 5.4 | 184 each | `Bark`, `Leaves`, `LeavesLight` | chunky faceted canopy |
| `RooftopLedge` | 4.1 × 1.44 × 0.48 | 770 | `Facade`, `Trim`, `Cup`, `Tea`, `Pot`, `Soil`, `Leaf` | the player's foreground on the rooftop: parapet top at 1.0 m, teacup on the right, potted plant on the left |

## Training range

| File | Size | Tris | Materials | Notes |
|---|---|---|---|---|
| `Dummy` | 0.75 × 1.73 × 0.28 | 964 | `Wood`, `WoodLight`, `Target`, `TargetRing` | the wooden figure, same proportions as the TrainingDummy hitboxes (legs at ±0.12, body 0.46 × 0.6 × 0.26 at 1.15, arms at ±0.31, head 0.26 at 1.6); bullseye on the chest |
| `RailDummy` | 0.75 × 1.8 × 0.4 | 1088 | as Dummy + `Metal` | the dummy on a small trolley (the plate goes 4 cm below its feet, to sit on the rail top) |
| `RailTrack` | 11.08 × 0.16 × 0.42 | 324 | `Metal`, `Sleeper` | **pivot: the RailDummy root**; the track runs from -0.5 to +10.5 along Unity +X, like the placeholder rail. Rail top at 0.1 m |

## Curiosities

These use **the placeholder's curiosity root as pivot** (the positions in `CuriosityBuilder`), so they drop in
at local (0, 0, 0).

| File | Size | Tris | Materials | Notes |
|---|---|---|---|---|
| `Cat` | 0.43 × 0.31 × 0.62 | 748 | `Fur` (ginger), `FurDark`, `FurLight`, `Nose`, `Eye` | curled up asleep, head towards Unity -Z; its underside is 0.145 below the root (the shelter roof) |
| `WashingLine` | 9.12 × 1.61 × 0.14 | 432 | `Rope`, `Peg`, `ShirtPink`, `TowelBlue`, `SockYellow`, `SheetWhite` | rope from the root along Unity +X for 9 m, 0.6 m above the root, sagging; clothes face ±Z |
| `RooftopGarden` | 2.23 × 1.7 × 3.8 | 1216 | `Planter`, `Soil`, `Leaf`, `Tomato`, `Cane`, `Sunflower`, `SunflowerMiddle`, `Chair` | three planters with tomatoes, a sunflower and a small chair; the roof is 0.6 m below the root |
| `Balloon` | 0.55 × 2.05 × 0.56 | 336 | `Balloon`, `BalloonShine`, `String` | root = the balloon's centre; the string reaches 1.7 m down, to the kiosk roof |
| `Pigeons` | 0.22 × 0.27 × 1.57 | 1428 | `Feathers`, `Wing`, `Head`, `Neck`, `Beak`, `Feet` | three in a row along Unity Z, facing -Z; feet 0.15 below the root (the bench seat) |
| `FlyingPigeon` | 0.75 × 0.14 × 0.55 | 700 | as `Pigeons`, plus `WingBar`, `Eye` | from `Source/build_comic.py`, not the Town script. Three objects: the body with `WingL` and `WingR` as children, each wing flat with its pivot at the shoulder (the game flaps them about Unity Z). Faces +Z; pivot = the middle of the body. The game uses it at 0.75 size |
| `Dog` | 0.23 × 0.56 × 0.78 | 1366 | `Fur`, `FurDark`, `FurLight`, `Nose`, `Collar`, `Sausage`, `SausageEnd` | from `Source/build_comic.py`. A small terrier: the body with `LegFL`, `LegFR`, `LegBL`, `LegBR` (pivots at the hips), `Tail` and `Sausages` (a string of four from the mouth, under the chest) as children; the game trots the legs and wags the tail. Faces +Z; pivot on the ground under its middle |
| `Feather` | 0.03 × 0 × 0.09 | 40 | `Feathers`, `Wing` | from `Source/build_comic.py`. One loose feather lying flat, quill at the pivot |
| `ChalkSun` | 5.7 × 0 × 5.7 | 126 | `Chalk`, `ChalkWhite` | flat, face-up: a 3.2 m sun with 8 rays and a smile; 0.5 cm above the ground (2.5 cm below the root) |

## In the game (since 2026-10-29)

- The building kit wraps every greybox house of Level 1 and the daily street (`BuildingKit.Wrap`). The pieces are
  stretched to fit, each building is merged into one mesh in `Assets/_Game/Generated/Buildings/`, and the block
  stays as the invisible collider. The roofs are the flat kind for now: a pitched roof would rise up to 2.2 m above
  the block and could hide the bus shelter from the water tower.
- The street props, the rooftop ledge, the water tower, the bakery front, the courtyard gate, the lamps, the
  trees, the dummies and rail, and the six curiosities are placed by `Level1Builder`, `RangePrefabBuilder`,
  `LevelPrefabBuilder` and `CuriosityBuilder`.
- Pictures: `InUnity_street.png`, `InUnity_bakery.png`, `InUnity_watertower.png`.

## Rebuilding

```bash
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --factory-startup --python "C:\Users\pc\Desktop\sniper game\Art\Town\Source\build_town.py"
```

Add names after `--` to rebuild only those, or `preview`.
