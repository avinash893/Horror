# Outbreak: Four Days to Extraction

A 4-day survival horror game built in **Unity (Built-in Render Pipeline)** with **C#**. Survive four escalating waves in the quarantined valley, craft Molotov cocktails to break through infected sector barricades, evade Fast Runners inside hiding lockers, and reach the Northern Lake Extraction Boat.

---

## Project Structure

```text
├── Assets/
│   ├── Audio/
│   │   ├── Dialogue/       # Captain walkie-talkie & Recruit voiceovers + SFX
│   │   └── Music/          # Ambient horror tracks
│   ├── Editor/             # Unity Editor build, UI overhaul & headless QA tools
│   ├── Models/AAA/         # Custom Blender PBR props (hide lockers, signs, chain gate)
│   ├── Resources/          # Runtime-loaded explosion VFX prefabs
│   ├── Scenes/             # Build scenes: MainMenu, HorrorScene, EndScreen
│   ├── Scripts/            # Core gameplay, AI, survival day loop & UI C# scripts
│   ├── ThirdParty/         # Asset store packs & base HorrorSurvivalKit environment
│   ├── UI/                 # Active UI sprites, TMP shadow materials & minimap assets
│   └── VFX/                # Procedural fire & smoke particle prefabs
├── Docs/                   # Cover art & documentation media
├── Packages/               # Unity package manifest
├── ProjectSettings/        # Unity project & build settings
└── Tools/                  # Python Blender prop builder & dialogue audio generator
```

---

## Build Scenes
1. `Assets/Scenes/MainMenu.unity`
2. `Assets/Scenes/HorrorScene.unity`
3. `Assets/Scenes/EndScreen.unity`

---

## Controls
| Action | Input |
|---|---|
| Move / Sprint | `W A S D` / `Left Shift` |
| Attack / Aim | `Left Click` / `Right Click` |
| Interact / Hide / Pickup | `E` |
| Craft Molotov | `M` |
| Inventory | `I` |
| Field Log / Objectives | `Tab` |
| Toggle Subtitles | `C` |
| Pause | `Esc` |
