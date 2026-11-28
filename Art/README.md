# Tea & Crosshairs: art

Low-poly, flat-colour models for Milestone 6, built from code in Blender 5.2 and kept here, **outside
`Assets/`**, until the Unity builders use them. Each folder has its own `README.md` (sizes, pivots, part,
material and empty names, where things go in the levels) and a `Preview.png`.

| Folder | What |
|---|---|
| [Safehouse](Safehouse/README.md) | the main-menu room: desk, lamp, journal, radio, kettle, teacup, plant, map board, door, the view from the window |
| [People](People/README.md) | the rigged Person (Humanoid-ready, 8 actions, sockets) and 13 accessories |
| [Vehicles](Vehicles/README.md) | Sedan, SUV, Taxi, SpeedBoat, Helicopter, with named glass, tyres, seat and door empties |
| [Town](Town/README.md) | the 3 m building kit, Level 1 / daily street props, training dummies, the six curiosities |
| [Market](Market/README.md) | Level 2: stalls, fruit, fountain, clock tower, parking garage, metro, lantern, soup pot, flag poles |
| [Harbor](Harbor/README.md) | Level 3: container, cargo ship, gantry crane, lighthouse, warehouse, office cabin, bollard, crate, jetty, breakwater |
| [Hotel](Hotel/README.md) | Level 4: hotel facade with named panes, tables, terrace, string lights, office floor, billboard, park trees |
| [Mountain](Mountain/README.md) | Level 5: police booth, barrier, radio mast, rock ledge, pines, tunnel portal, guard rail, road bed, far peak |
| [Later](Later/README.md) | rough props for Rain District, Embassy and Dam |

## Conventions

- 1 Blender unit = 1 m, scale applied. FBX export: FBX Units Scale, -Z Forward, Y Up, Apply Transform, selected
  objects only. Exception: the rigged Person, which has Apply Transform off (Blender says that option is broken
  with armatures).
- A Blender point (x, y, z) arrives in Unity as (-x, z, -y). Models face Blender -Y = **Unity +Z**, and their
  left is Unity -X. The safehouse props are the exception: they face the safehouse camera (Unity -Z).
- Pivot at the base centre, unless a README says the pivot is the placeholder's root (so the model drops in at
  local 0) or a hinge, hook or wheel centre.
- Plain materials, one per colour zone, with exact names the game can find and recolour. Each README lists the
  sRGB value Unity should use.
- Everything was checked by re-importing FBXs and by preview renders in Blender. **Nothing has been checked in
  Unity yet.**

## Rebuilding

Every folder's `Source/build_<folder>.py` regenerates its `.blend`, `.fbx` and `Preview.png` in a headless
Blender. It never touches a Blender you have open. Shared helpers are in `_Source/tc_kit.py`, and
`_Source/run.ps1` runs a script and prints the summary:

```bash
powershell -File "C:\Users\pc\Desktop\sniper game\Art\_Source\run.ps1" "Art/Town/Source/build_town.py" Kiosk Bench
```

Pass names to rebuild just those, or `preview`; pass nothing to rebuild the whole folder.
