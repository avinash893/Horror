# Autonomous Architectural & Design Decisions (`LOOP_DECISIONS.md`)

- **DECISION-001 [2026-11-15 03:00]**: Selected `SampleScene.unity` as the primary integration canvas for the night security office and adjacent breakroom.
- **DECISION-002 [2026-11-15 03:02]**: Enforced strict multi-view visual reference generation before any 3D Blender geometry authoring.
- **DECISION-003 [2026-11-15 03:04]**: Rejected first-pass coffee machine mesh due to sharp 1-segment drip tray edges; required 10mm 3-segment bevel and roughness increase to 0.45.
- **DECISION-004 [2026-11-15 03:06]**: Configured BoxCollider with metric dimensions `[0.45, 0.65, 0.50]` and grounded pivot at `(0, 0, 0)`.
