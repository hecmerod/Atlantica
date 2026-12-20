# Atlantica agents

Battle work follows `Assets/Scripts/README.md`. That file is the architecture contract.

## Workflow

1. Small localized fixes: send the implementer only.
2. Non-trivial features, refactors, new inputs, helpers, events, or occupancy changes: architect, then implementer.
3. The parent does not re-read the full README after a subagent already used it.
4. After code changes, follow `atlantica-verify-battle`.
5. If the architecture changes, update `Assets/Scripts/README.md` in the same change.

Do not commit unless asked.
