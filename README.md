<p align="center">
  <img src="Branding/TeaAndCrosshairs-LogoKit/png/tea-and-crosshairs-horizontal-color-1600.png" alt="Tea &amp; Crosshairs" width="460">
</p>

<p align="center">
  <a href="https://abouhilalbadr.github.io/tea-and-crosshairs-website/"><b>Website</b></a>
  &nbsp;·&nbsp;
  <a href="https://github.com/abouhilalbadr/tea-and-crosshairs-website/releases/latest"><b>Download for Windows</b></a>
</p>

A cozy, low-poly sniper game for Windows, made in Unity 6. You watch a town through a scope, wait for the
target's still moment, and take one careful shot. Nothing ever fails: if the target gets away, the town calms
down and his routine starts again. It is built to be played for a short while each day, not to be won.

<p align="center">
  <a href="https://github.com/abouhilalbadr/tea-and-crosshairs/releases/download/videos-2026-11/trailer-1080p.mp4">
    <img src="Branding/Video/trailer-poster.jpg" alt="Watch the trailer (1 minute 14 seconds)" width="760">
  </a>
</p>

**The trailer** (1 min 14 s) and **one whole contract, uncut** (1 min 32 s) are on the
[releases page](https://github.com/abouhilalbadr/tea-and-crosshairs/releases/tag/videos-2026-11). GitHub does not
play a video kept in a repository's files, so the picture above opens the 1080p trailer file itself.

![The Market Square](Branding/Screenshots/hero_L02_MarketSquare.png)

| | |
|---|---|
| ![The Mountain Pass](Branding/Screenshots/hero_L05_MountainPass.png) | ![The Harbor Docks](Branding/Screenshots/hero_L03_HarborDocks.png) |
| ![A pigeon takes the shot](Branding/Screenshots/moment_pigeon.png) | ![A dog runs off with the sausages](Branding/Screenshots/moment_dog.png) |

Every picture is taken from the running game; all of them are in `Branding/Screenshots/`.

## What is in the game

- **Eight story chapters**, one new one per day: Rooftop Training, Market Square, Harbor Docks, Grand Hotel,
  Mountain Pass, Rain District, Embassy Gala, The Dam.
- **A daily contract** in one of the places you have already finished, with a different target each day.
- **A safehouse** between contracts: the town map, your journal, the radio, settings.
- **Real ballistics**: bullet drop, drag, wind with gusts, breath hold, a mil-dot scope, a bullet-cam on long shots.
- **A town that reacts**: people walk their routes, chat, sit on benches, hear shots at the speed of sound,
  look, flee and come back. Guards can catch the glint of your scope. Windows break; car bodies stop bullets.
- **Comic moments** now and then (about one contract in five), which never cost anything: a pigeon flies through
  a shot, the target bends down for a coin, a near miss takes his hat, a dog runs off with a string of sausages.
- **Three difficulties**: Calm, Normal and Focus (Focus adds a timer).
- Mouse and keyboard or a controller; the dossier at the start of each contract shows the buttons for the
  device in your hands.

## What you need

- **Unity 6000.3.27f1** with Windows build support (Universal Render Pipeline 17.3).
- Blender 5.2, only if you want to rebuild the models in `Art/` from their scripts.
- Inno Setup 6.7, only to pack the installer (expected in `Tools/InnoSetup/`, which is not in this repository).

## Important: this repository is the code base, not the whole project folder

To keep it small, these are **not** here:

| Left out | Size | How to get it back |
|---|---|---|
| `Assets/_Game/Generated/` (merged buildings, woods and scenery) | 8.4 GB | Written by the builders: see below |
| `Branding/Video/*.mp4` (trailer, gameplay) | 1.2 GB | 1080p copies and the 4K trailer are on the releases page; recorded with *SniperGame > Video* |
| `Builds/` (the game and its installer) | 4.4 GB | *SniperGame > Build* |
| `Library/`, `Temp/`, `Logs/`, `UserSettings/` | | Unity makes them when the project opens |
| `Tools/InnoSetup`, `Tools/Python310`, `Tools/models`, … | 3 GB | Installed tools, not written here |

Because the generated meshes are missing, a fresh clone opens with the levels lacking their buildings and woods.
To make them again, run from Unity's menu bar, in this order:

1. *SniperGame > Build Safehouse*, then *Build Level 1* … *Build Level 8*, *Build Daily Street*, *Build Daily Locations*
2. *SniperGame > Setup > Fill Bare Places*
3. *SniperGame > Setup > Mountain Pass Scenery*
4. *SniperGame > Setup > Mend Clothes And Faces In Built Scenes*
5. *SniperGame > Setup > Police Uniforms In Built Scenes*
6. *SniperGame > Setup > Car Glass In Built Scenes*
7. *SniperGame > Setup > Build Comic Moments*

This rebuild from an empty `Generated` folder has not been tried end to end; the scenes in this repository were
built step by step on the original machine, which keeps the complete project.

## Where things are

| Folder | What it holds |
|---|---|
| `Assets/_Game/Scripts/` | The game: `Core`, `Input`, `Player`, `Weapons`, `Combat`, `NPC`, `Vehicles`, `Mission`, `World`, `Audio`, `UI`, `Safehouse` |
| `Assets/_Game/Scripts/Editor/` | Everything that builds the game from code: level builders, the people dresser, scenery, the release build |
| `Assets/_Game/Tests/PlayMode/` | About 200 play mode tests (Window > General > Test Runner) |
| `Assets/_Game/Scenes/` | The safehouse, the eight levels, the daily places, the practice range, four test scenes |
| `Assets/_Game/Models/`, `Audio/`, `UI/`, `Resources/` | Models, sounds, fonts, prefabs loaded by name |
| `Art/` | The Blender sources: one Python script per folder builds every model headless (`Art/README.md`) |
| `Branding/` | The logo kit and screenshots taken from the running game |
| `Docs/Plan/` | The design plan, milestone by milestone |
| `Tools/Installer/` | The Inno Setup script and the installer's pictures |
| `Website/` | The game's website (see below) |

## The website

**https://abouhilalbadr.github.io/tea-and-crosshairs-website/**

One page: the trailer, the eight places, a contract step by step, the odd surprises, and the download.

- The `Website/` folder here is a link (a Git submodule) to the site's own public repository,
  [tea-and-crosshairs-website](https://github.com/abouhilalbadr/tea-and-crosshairs-website), which GitHub Pages
  serves. This repository stays private; that one is public because the free plan only serves public ones.
- After cloning this repository, `git submodule update --init` fetches the site's files into `Website/`.
- To change the site: edit `Website/index.html`, commit and push inside `Website/`, then commit the `Website`
  entry here so this repository points at the new version.
- The Windows installer that the site's button downloads is on that repository's
  [releases page](https://github.com/abouhilalbadr/tea-and-crosshairs-website/releases/latest), as one zip.

## Playing and testing in the Editor

Open `Assets/_Game/Scenes/Safehouse.unity` and press Play.

To try everything at once, switch on **Test mode** on the Help page of Settings: every chapter is open, and every
contract has a comic moment, each kind in turn, with a note saying what to do to see it. It does not change the save.

Saves, the journal and settings live in `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Tea _ Crosshairs`.

## Building the Windows game and installer

1. *SniperGame > Build > Windows Game* (writes `Builds/TeaAndCrosshairs/`)
2. *SniperGame > Build > Windows Installer* (writes `Builds/Installer/TeaAndCrosshairs-Setup.exe` and its `.bin` part)

The built game checks its own speed with `TeaAndCrosshairs.exe -speedcheck` (results in `speedcheck.csv` next to it).

## Credits and licences

- People: Quaternius character models (CC0).
- Cars and boats: Kenney Car Kit and Watercraft Kit (CC0); licence files in `Art/Downloads/`.
- Sounds and music: listed one by one, with sources and licences, in `Assets/_Game/Audio/CREDITS.md`.
- Fonts: Fredoka and Nunito (SIL Open Font License).
- Everything else (buildings, props, scenery, the logo) is made for this game, mostly from the scripts in `Art/`.

The game's own code and art are not released under an open licence: all rights reserved.
