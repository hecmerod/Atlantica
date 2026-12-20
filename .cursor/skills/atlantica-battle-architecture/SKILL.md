---
name: atlantica-battle-architecture
description: Fit Atlantica battle changes to Assets/Scripts/README.md. Use when editing Assets/Scripts, events, helpers, occupancy, HUD, fight, player input, or a new character.
---

# Atlantica battle architecture

Read `Assets/Scripts/README.md` first. Do not invent a new pattern.

When adding an event, copy an existing class:

- State: `Assets/Scripts/Battle/Presentation/Events/CharacterSelection.cs`
- Click with consume: `Assets/Scripts/Battle/Presentation/Events/CellClick.cs`
- Parameterless: `Assets/Scripts/Battle/Presentation/Events/AttackClick.cs`
- Preview: `Assets/Scripts/Battle/Presentation/Events/IntentPreview.cs`

If the architecture changed, update `Assets/Scripts/README.md` in the same change.
