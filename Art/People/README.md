# People (Batch 1)

The rigged **Person** with 8 actions, and 13 accessories that fit it. Made for the NPC prefab
(`NpcPrefabBuilder`). Kept outside `Assets/`; Milestone 6 wires them in.

![Preview](Preview.png)

Left to right: Idle with Cap and Briefcase, Walk with HardHat, HighVisVest and Clipboard, Run with Backpack
and Cap, Limp with Cane, Smoke with Glasses and Cigarette, RaiseGlass with Tie, Glasses and ChampagneGlass,
holding the Umbrella, Sit with Phone, Fall (last frame).

Each item has a `.blend` and an `.fbx` with the same name. Sizes are in metres in **Unity axes**
(W × H × D). Everything faces Unity +Z (Blender -Y). The character's left is Unity -X.

## Person

| | |
|---|---|
| File | `Person.blend`, `Person.fbx` |
| Size | 1.79 m tall, feet at the origin; T-pose 1.69 m wide, about 0.75 × 1.79 × 0.32 with the arms down |
| Pivot | ground, between the feet |
| Triangles | 2240, one skinned mesh `Person` |
| Materials | `Jacket` (body, arms), `Trousers` (hips, legs), `Skin` (head, neck, hands), `Hair`, `Shoes` |
| Rig | armature object `Rig`, 21 bones, rest pose = T-pose |

The proportions follow the hitboxes in `NpcPrefabBuilder`: head centre 1.62 m (about 0.26 wide), body
centred at 1.15 m (0.46 × 0.68 × 0.30), legs at x ±0.105, arms hanging at about x ±0.3.

**Bones** (Mixamo names without the `mixamorig:` prefix, so Unity's Humanoid auto-maps them):
`Hips` (root) › `Spine` › `Chest` › `Neck` › `Head`; `LeftShoulder` › `LeftArm` › `LeftForeArm` › `LeftHand`
(and Right); `LeftUpLeg` › `LeftLeg` › `LeftFoot` › `LeftToeBase` (and Right).

**Sockets**: empties parented to bones, exported with the Person. To wear an accessory, make it a child of
its socket with local position (0, 0, 0) and rotation (0, 0, 0):

| Socket | Bone | Rest position (Unity) | Used by |
|---|---|---|---|
| `Socket Head` | Head | (0, 1.625, 0), axes like the Person's | Cap, HardHat, Glasses |
| `Socket Chest` | Chest | (0, 1.2, 0), axes like the Person's | Tie, Backpack, HighVisVest |
| `Socket RightHand` | RightHand | (0.33, 0.86, 0.03) in Idle | Clipboard, Umbrella, Briefcase, Cane, Cigarette, ChampagneGlass, Phone |
| `Socket LeftHand` | LeftHand | (-0.33, 0.86, 0.03) in Idle | any hand item (they're made for the right hand, so they come out mirrored) |

**All four sockets line up with the character in Idle:** local +Y = up and +Z = forward, in Unity. This was
measured straight from Person.fbx's own node data, converted into Unity's axes, without the Blender importer.
The hand items are made to be held by a hanging hand. The poses were checked by re-importing the FBXs,
parenting each accessory to its socket with an identity local transform, and playing the clips:

- **Idle, Walk, Limp:** the Cane, Briefcase and Clipboard hang straight down from the hand, and the cane tip is
  on the ground.
- **RaiseGlass:** the hand keeps its Idle orientation, so the ChampagneGlass stands upright all through the
  toast; its rim is at 1.67 m at the top.
- **Smoke:** at each puff the hand turns towards the mouth, so the Cigarette's filter is at the lips and the
  lit end points out to the right.
- **Umbrella:** stands upright in a hanging hand, with the canopy above the head (rim 1.05 m above the hand).

**Actions** (30 fps, in place, no root motion; the FBX takes are named `Rig|<Action>`):

| Action | Frames | Loop | Notes |
|---|---|---|---|
| Idle | 72 | yes | breathing, small sway and head turn |
| Walk | 32 | yes | about 1.4 m/s stride (NavMesh speed 1.4) |
| Run | 20 | yes | leaning forward, elbows bent |
| Limp | 40 | yes | favours the left leg: short stiff stride, dips and leans while on it |
| Smoke | 150 | yes | standing, right hand to the mouth (turned so the cigarette's filter is at the lips), exhales; left hand across the belly |
| RaiseGlass | 120 | yes | right hand raises a toast to head height, a small clink, back down; the hand stays level so the glass stays upright |
| Sit | 60 | yes | car seat pose: hips stay at standing height, so the head stays at 1.62 m and the existing `Seat …` markers (feet below the ground) still work; hands on the thighs |
| Fall | 45 | no | knees buckle, falls backwards, lies on its back |

Unity import: Rig → Animation Type **Humanoid**, Avatar "Create From This Model" (the rest pose is already a
T-pose); tick Loop Time on the looping clips. **Apply Transform was left off for this file only**: Blender
documents it as broken with armatures and animation. So the FBX keeps the usual -90° X conversion on its root,
which Humanoid import handles. Sizes and the sockets were checked by re-importing the FBX in Blender.
**Not yet checked in Unity.**

## Accessories

Pivot = the socket point. Sizes are in the socket's axes.

| File | Socket | Size (W × H × D) | Tris | Materials | Worn |
|---|---|---|---|---|---|
| `Cap` | Head | 0.31 × 0.16 × 0.43 | 276 | `Cap` | on the head, peak forward |
| `HardHat` | Head | 0.38 × 0.15 × 0.43 | 300 | `HardHat` | on the head |
| `Glasses` | Head | 0.26 × 0.07 × 0.17 | 482 | `Glasses`, `Lens` | on the face; tint `Lens` dark for sunglasses |
| `Tie` | Chest | 0.07 × 0.36 × 0.06 | 60 | `Tie` | knot at the collar |
| `Backpack` | Chest | 0.32 × 0.52 × 0.53 | 382 | `Backpack`, `BackpackTrim` (straps, handle) | on the back |
| `HighVisVest` | Chest | 0.50 × 0.54 × 0.35 | 448 | `HighVisVest`, `VestStripe` | over the jacket (an open shell) |
| `Clipboard` | RightHand | 0.02 × 0.32 × 0.23 | 100 | `Clipboard`, `Paper`, `ClipMetal` | carried at the side, gripped by its top edge |
| `Umbrella` | RightHand | 1.00 × 1.42 × 1.00 | 234 | `Umbrella` (canopy), `UmbrellaHandle` | open and upright; canopy 1.05–1.26 m above the hand |
| `Briefcase` | RightHand | 0.10 × 0.37 × 0.43 | 294 | `Briefcase` (silver), `BriefcaseHandle` | hangs below the hand |
| `Cane` | RightHand | 0.03 × 0.86 × 0.24 | 208 | `Cane`, `CaneTip` | hangs from the hand, tip on the ground (good with Limp) |
| `Cigarette` | RightHand | 0.09 × 0.01 × 0.03 | 76 | `Cigarette`, `CigaretteFilter`, `CigaretteTip` (glowing) | across the fingertips; at the lips during Smoke's puffs |
| `ChampagneGlass` | RightHand | 0.06 × 0.23 × 0.06 | 220 | `ChampagneGlass` (see-through), `Champagne` | upright in the hand (RaiseGlass) |
| `Phone` | RightHand | 0.08 × 0.09 × 0.13 | 56 | `Phone`, `PhoneScreen` (slight glow) | in the palm, screen up |

## Colours (sRGB, as a Unity `Color`)

Person defaults (the game recolours these): Jacket 0.47, 0.60, 0.74 · Trousers 0.36, 0.33, 0.42 ·
Skin 0.93, 0.76, 0.62 · Hair 0.40, 0.27, 0.18 · Shoes 0.30, 0.22, 0.18.

Accessories: Cap 0.33, 0.42, 0.55 · HardHat 0.98, 0.78, 0.22 · Glasses 0.12, 0.12, 0.14 · Lens 0.55, 0.65, 0.72 (alpha 0.45) ·
Tie 0.70, 0.25, 0.22 · Backpack 0.85, 0.55, 0.30 · BackpackTrim 0.36, 0.30, 0.26 · HighVisVest 0.86, 0.95, 0.28 ·
VestStripe 0.85, 0.86, 0.86 · Clipboard 0.62, 0.45, 0.30 · Paper 0.97, 0.95, 0.90 · ClipMetal 0.70, 0.71, 0.73 ·
Umbrella 0.80, 0.36, 0.33 · UmbrellaHandle 0.45, 0.30, 0.20 · Briefcase 0.78, 0.79, 0.81 (metallic) ·
BriefcaseHandle 0.20, 0.19, 0.20 · Cane 0.36, 0.24, 0.17 · CaneTip 0.15, 0.14, 0.14 · Cigarette 0.96, 0.95, 0.92 ·
CigaretteFilter 0.89, 0.63, 0.31 · CigaretteTip 1.0, 0.45, 0.15 (emissive) · ChampagneGlass 0.85, 0.92, 0.95 (alpha 0.35) ·
Champagne 0.95, 0.82, 0.45 · Phone 0.16, 0.16, 0.18 · PhoneScreen 0.60, 0.78, 0.92 (emissive).

## Rebuilding

Run `Source/build_people.py` in a headless Blender. Pass names after `--` to build only some
(`Person`, an accessory name, `preview`); with none it builds everything and the preview:

```bash
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --factory-startup --python "C:\Users\pc\Desktop\sniper game\Art\People\Source\build_people.py"
```
