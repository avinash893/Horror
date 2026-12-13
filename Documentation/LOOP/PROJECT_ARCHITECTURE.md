# THE NIGHT SHIFT — Project Architecture & Technical Specification

- **Project Engine**: Unity 6 (Version `6000.5.10f1`)
- **Render Pipeline**: High Definition Render Pipeline (HDRP)
- **Target Platform**: Windows Standalone x64
- **Project Location**: `C:\Users\avina\Desktop\cGames\Horror`
- **Orchestration / Skill**: Antigravity `/loop` & Multi-Account Studio
- **Genre**: 1980s / 1990s Analog Psychological Horror

---

## 1. Directory Structure Standards
```
Horror/
├── Assets/
│   ├── Generated/
│   │   ├── Models/            # Production FBX & GLB exports from Blender 5.1
│   │   ├── Materials/         # HDRP Lit materials (PBR)
│   │   └── Prefabs/           # Unity Prefabs with colliders & static flags
│   ├── Scenes/                # Production game scenes (SampleScene, Horror_Axe, MainMenu)
│   ├── Editor/                # AutoStartMcpBridge & BuildScript automation
│   └── THE_NIGHT_SHIFT_ASSETS/# Verified multi-agent pipeline assets
├── Documentation/
│   └── LOOP/                  # Permanent /loop audit, queue, ledger, and references
└── Packages/                  # Unity Package Manifest (Unity MCP, AI Navigation, PostProcessing)
```

---

## 2. Integrated Tooling & Subsystems
- **Blender 5.1 CLI / MCP**: Path `C:\Program Files\Blender Foundation\Blender 5.1\blender.exe`
- **Unity MCP Bridge**: `com.coplaydev.unity-mcp` on port 8080/Editor bridge
- **Gemini Web Interface**: Browser-driven visual reference generator
- **Target Hardware**: NVIDIA RTX 5060 Laptop (8GB VRAM), 16GB DDR5 RAM, AMD Ryzen 7 250
