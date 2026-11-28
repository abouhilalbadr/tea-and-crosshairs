# Vehicles (Batch 2)

Sedan, SUV and Taxi (matching `VehicleBuilder`), the SpeedBoat (matching the getaway boat in
`Level3Builder`) and a Helicopter for The Dam. Kept outside `Assets/`.

![Preview](Preview.png)

Every vehicle is several objects, so the game can find the parts by name. Each `.fbx` imports as one root
with these children. Front = Unity +Z (Blender -Y); the vehicle's left = Unity -X. Sizes are in metres in Unity
axes (W × H × D); positions are given in Unity axes relative to the vehicle's root.
Positions were checked by re-importing the FBXs in Blender. **Not yet checked in Unity.**

## Cars: `Sedan`, `SUV`, `Taxi`

| | Sedan | SUV | Taxi |
|---|---|---|---|
| Size | 2.19 × 1.64 × 4.75 | 2.19 × 2.13 × 4.91 (spare wheel) | 2.19 × 1.84 × 4.75 (roof sign) |
| Roof | 1.6 m | 2.0 m | 1.6 m |
| Tris (all objects) | 2484 | 2772 | 3068 |
| Paint default (sRGB) | 0.72, 0.24, 0.22 | 0.20, 0.22, 0.27 | 0.98, 0.80, 0.25 |

Pivot: the ground under the middle of the car (same as the VehicleBuilder root). The body is 2.0 × 1.0 × 4.6
(0.15–1.15 m, plus rounded bumpers) and the sill is at 1.15 m, as in VehicleBuilder.

| Object | What | Position (Unity) | Materials |
|---|---|---|---|
| `Body` | body, roof, pillars, bumpers, lights, mirrors, the seats and dashboard seen through the glass | root | `Paint`, `Trim`, `Lights` (glow), `TailLights` (glow), `Plate`, `Interior`; Taxi adds `TaxiSign` (glow) and `Checker` |
| `Window Left` / `Window Right` | side glass, x ∓0.92, sill to roof, 2.4 long | pivot at the root | `Glass` |
| `Windscreen` / `Rear Window` | raked glass, centre z ≈ +1.08 / -1.48 | pivot at the root | `Glass` |
| `Tyre FL` `Tyre FR` `Tyre RL` `Tyre RR` | r 0.38, 0.26 wide | (∓0.95, 0.38, ±1.45), **pivot at the wheel centre** (spins about local X) | `Tyre`, `Rim`, `Trim` |
| `Seat Driver` | empty (extra: the driver's seat) | (-0.45, -0.17, 0.45) | |
| `Seat Front Right` | empty | (0.45, -0.17, 0.45) | |
| `Seat Rear Left` / `Seat Rear Right` | empties | (∓0.45, -0.17, -0.7) | |
| `Door Left` / `Door Right` | empties, facing the car | (∓1.7, 0, -0.7), looking +X / -X | |

The seats follow VehicleBuilder's rule (the Person's feet go just below the ground, so the head shows at
1.45 m). The Person's **Sit** action keeps the head at standing height, so it works with these as they are.

## `SpeedBoat`

Hull 2.4 wide × 0.8 deep × 7.2 long (bow tip included). With the outboard engine it's 2.4 × 1.93 × 7.79; 1034 tris.
**Pivot: the middle of the hull, like the placeholder** (deck at +0.4, keel at -0.45; drop it at the
`Speedboat (getaway)` root (-81, -0.95, 475) with no offset). White hull, terracotta stripe, teak deck,
helm console, seats, rails, outboard.

| Object | Materials |
|---|---|
| `Body` | `Paint` (hull, 0.96, 0.95, 0.92), `Stripe` (0.86, 0.36, 0.30), `Deck`, `Upholstery`, `Engine`, `Rail`, `Trim`, `Lights` |
| `Windscreen` | `Glass` |
| `Seat Driver` | empty at the helm seat (right side), at (0.45, 0, -0.45): a Person with the Sit action placed here sits on the cushion |

## `Helicopter`

About 12 m from nose to tail fin; 10.4 × 3.42 × 14.5 including the main rotor disc (10.4 m across); 1684 tris.
Pivot: the ground under the main rotor, between the skids.

| Object | What | Pivot (Unity) | Materials |
|---|---|---|---|
| `Body` | cabin, engine housing, tail boom and fin, skids, seats, instrument panel | root | `Paint` (0.95, 0.93, 0.88), `Stripe` (0.30, 0.46, 0.62), `Trim`, `NavRed`, `NavGreen` |
| `Windscreen`, `Window Left`, `Window Right` | curved glass | root | `Glass` |
| `Main Rotor` | 4 blades | hub (0, 3.3, 0.4); spins about local Y | `Rotor` |
| `Tail Rotor` | 2 blades, left side of the tail | hub (-0.28, 2.6, -8.15); spins about local X | `Rotor` |
| `Seat Pilot` / `Seat Passenger` | empties for a Person playing Sit (on the cushions) | (0.45, 0.52, 0.35) / (-0.45, 0.52, 0.35) | |
| `Door Left` / `Door Right` | empties facing the cabin | (∓1.9, 0, 0.2) | |

## `HelicopterKenney`

The dam helicopter remade in the style of Kenney's Car Kit, to sit with the Kenney cars and boat: chunky toy
shapes, soft bevels, a white body with a blue stripe, dark skids and trim, blue fin and blade tips.

![Next to the Car Kit police car, fitted to 4.6 m as in the game](HelicopterKenney_Preview.png)

- Files: `HelicopterKenney.blend`, `HelicopterKenney.fbx`, and a copy at
  `Assets/_Game/Models/Vehicles/Kenney/HelicopterKenney.fbx`. The copy references `Textures/colormap.png`
  relatively, so it shares the Car Kit's colour sheet.
- Size: 10.4 × 3.81 × 14.5 with the rotor disc (10.4 m across); about 11.3 m from nose to tail fin. 2212 tris.
- Cabin: 2.2 wide, 4.0 long, 0.6–2.6 m high, centred at (0, 1.6, 0.4). That fills Level 8's collider box
  (2.4 × 2.0 × 4.2 at the same centre).
- **One material, `colormap`:** each face samples one cell of Kenney's 16 × 4 colour sheet (cells as column, row
  from the bottom). White (12,1), blue stripe (7,0), dark trim (5,1), grey (7,1), landing light (3,0),
  red light (5,0). Glass is (1,3), the light blue; the near-white (1,0) disappeared against the white body.

Same parts, pivots and empties as `Helicopter`, so Level 8's code works unchanged. Checked by re-importing the
FBX in Blender; all positions are in Unity axes.

| Object | What | Pivot (Unity) |
|---|---|---|
| `Body` | cabin, belly, engine housing, mast, tail boom, fin, stabiliser, skids, seats and dash seen through the glass | root: the ground under the main rotor, between the skids |
| `Windscreen`, `Window Left`, `Window Right` | glass panels (light-blue colormap cell) | root |
| `Main Rotor` | 4 blades, blue tips | hub (0, 3.3, 0.4); spins about local Y |
| `Tail Rotor` | 2 blades, left side of the tail | hub (-0.28, 2.6, -8.15); spins about local X |
| `Seat Pilot` / `Seat Passenger` | empties | (0.45, 0.52, 0.35) / (-0.45, 0.52, 0.35) |
| `Door Left` / `Door Right` | empties facing the cabin | (∓1.9, 0, 0.2) |

Rebuild: `Source/build_helicopter_kenney.py` (headless, like the others; `-- preview` for the picture only).

## Shared colours (sRGB)

Trim 0.18, 0.18, 0.20 · Glass 0.55, 0.68, 0.78 (alpha 0.35) · Lights 1.0, 0.95, 0.80 (emissive) ·
TailLights 0.85, 0.22, 0.18 (emissive) · Tyre 0.13, 0.13, 0.14 · Rim 0.78, 0.78, 0.80 (metallic) · Plate 0.95, 0.93, 0.86 ·
Interior 0.33, 0.29, 0.28 · TaxiSign 1.0, 0.93, 0.70 (emissive) · Checker 0.15, 0.15, 0.16 · Deck 0.72, 0.52, 0.34 ·
Upholstery 0.95, 0.90, 0.80 · Engine 0.36, 0.38, 0.42 · Rail 0.80, 0.81, 0.83 (metallic) · Rotor 0.22, 0.22, 0.24.

## In the game

**Cars (since 2026-10-29, second try):** the cars in the game are no longer these. They're from
[Kenney's Car Kit](https://kenney.nl/assets/car-kit) (CC0; the download is in `Art/Downloads/KenneyCarKit`, and the
sedan, suv, taxi, police, van and a few others are copied to `Assets/_Game/Models/Vehicles/Kenney`).
- `KenneyCar.Dress` stretches the kit car to the greybox size (2 × 1.6 × 4.6 m for the sedan, 1.9 m tall for the SUV,
  1.8 m for the taxi with its sign). The wheels move with the stretch but stay round.
- It splits the kit's single mesh into the kit colours, a paint part in our colour, and four see-through windows. The
  split meshes are saved in `Generated/Vehicles`.
- `VehicleBuilder` moves the invisible tyres and windows onto the kit's wheels and glass, so what you see is what you
  shoot. It also puts the seats just behind the windscreen.
- The Sedan, SUV and Taxi in this folder stay as spares.

**Boat (since 2026-10-29):** the docks getaway boat is Kenney's `boat-speed-j` (Watercraft Kit, CC0;
`Art/Downloads/KenneyWatercraftKit`). Level3Builder scales it to the hull (1.34 × 1.34 × 1.83). Picture:
`InUnity_kenney_boat.png`.

**Helicopter (since 2026-10-29):** the Dam uses `HelicopterKenney` (above), placed by Level8Builder; its own
`Main Rotor` and `Tail Rotor` are the ones that spin. Picture: `InUnity_kenney_helicopter.png`. The older
`Helicopter`, `SpeedBoat`, Sedan, SUV and Taxi in this folder are spares now.

## Rebuilding

```bash
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --factory-startup --python "C:\Users\pc\Desktop\sniper game\Art\Vehicles\Source\build_vehicles.py"
```

Add `-- Sedan Taxi` (any names) to rebuild only those, or `-- preview` for the picture.
