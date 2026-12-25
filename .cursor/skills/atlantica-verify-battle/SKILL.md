---
name: atlantica-verify-battle
description: Verify Atlantica battle in Unity via MCP. Use only when the user explicitly asks for Unity MCP or in-Editor verification. Otherwise do not read this skill.
---

# Atlantica verify battle

Project policy: skip this skill and all Unity MCP tools unless the user explicitly requests verification.

When the user does request it, verify the battle loop the change touches. Compile-only is not enough when spawn, input, HUD, targeting, timeline, or fight changed.

## Unity MCP

Only if the user asked: discover the live Unity namespace and tool schemas first. Past sessions used `Unity_GetConsoleLogs` and `Unity_RunCommand`. If Unity MCP is unavailable, say what could not be verified (restore `.cursor/mcp.json` from `mcp.json.disabled` if needed).

## Compile

Read console errors. Stop and fix compile failures before play mode. Snippets: [unity-mcp.md](unity-mcp.md).

## Play from Overworld

Start from `Assets/Scenes/Overworld.unity`. `BattleStarter` must call `BattleSession.Set` before `Battle` loads.

1. Stop play mode first when a clean spawn is required.
2. Open Overworld if needed, then enter play mode.
3. Confirm grids and units spawned.
4. If spawn has not happened, step play mode with `EditorApplication.Step()`.

## Checks

Run only the checks the change owns: hover, select, empty/world click, attack or move targets, timeline, fight, dead-cell clear, next turn.

Confirm helper classes still have no event subscriptions.

## Finish

Exit play mode. Report what was verified, what passed, and any remaining gap.
