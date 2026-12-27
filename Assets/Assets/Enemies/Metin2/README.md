# Metin2 enemy prefabs in battle

Folders under this path hold monsters imported from Metin2 (FBX rig, diffuse, `clips.json`, optional `job.json`). To use one in the enemy grid you need a battle-ready prefab, an `Enemy` ScriptableObject, battalion slots, and a mapping on `BattleInstantiator`.

Allies and enemies use the same **Mecanim** contract (`Animator` + `Animator Controller`). Fight presentation plays fixed state names on layer 0; clip references on `AllyController` or `EnemyController` supply duration and “has animation” checks. Ally battle prefabs live under `Assets/Assets/Allies/Metin2/`; keep existing `AllySO` assets under `Assets/Assets/Allies/ScriptableObjects/`.

## Folder contents

| File | Purpose |
| --- | --- |
| `<Name>.fbx` | Generic rig; animation clips split from Metin2 GR2 per `clips.json` |
| `<Name>.controller` | Idle loop plus combat states (see below) |
| `<Name>.prefab` | Variant of the FBX prefab with battle components |
| `<Name>_Diffuse.png` | Albedo texture |
| `clips.json` | Source clip names, frame counts, and lengths (generator metadata) |
| `job.json` | Metin2ToUnity import job record |

Re-running the Metin2ToUnity generator overwrites `<Name>.controller` with idle-only states. Re-add `Attack`, `Death`, and `Hit_Front` (and any custom transitions) after regeneration.

## Animator controller (layer 0)

State names are **case-sensitive** and must match what `CharacterController` plays:

| State | Typical clip (`clips.json`) | Notes |
| --- | --- | --- |
| `Idle` | `Idle` | Default state; may loop with `Idle2` / `Idle3` |
| `Attack` | `Attack1` (or `Attack2`) | One shot; no outgoing transitions required; code crossfades back to `Idle` after presentation |
| `Death` | `Death_Front` | One shot; **no** outgoing transitions so the last frame holds |
| `Hit_Front` | `Hit_Front` | One shot; exit-time transition to `Idle`; not on the fight wait |
| `Move` | `Walk` or `Run` (optional) | Authored for consistency; fight move travel still lerps the prefab root |

Do not add Any State transitions into `Attack` or `Death` that would interrupt fight playback. Keep **Apply Root Motion** off on the `Animator`; grid move travel sets world position on the prefab root.

`EnemyController` must reference the **same** `AnimationClip` assets as the `Attack`, `Death`, and `Hit_Front` state motions so presentation timing matches playback.

## Prefab root requirements

On the rig root (same object as the `Animator`):

1. **Animator** — controller assigned, avatar from the FBX, Apply Root Motion disabled.
2. `EnemyController` — `body` left empty for skinned meshes; assign `attackClip`, `deathClip`, `hitClip`, and optionally `moveClip` from FBX sub-assets.
3. `CapsuleCollider` — sized for hover, selection, and character clicks on the root.
4. **No** legacy `Animation` component on battle prefabs.

Do not add `AfflictionController` on the prefab root. `InstantiateBatallion` attaches `CharacterShared` at spawn.

Enemies spawn at **180° Y** rotation. Check scale and facing in a grid cell after first import.

See `bear/Bear.prefab` as the reference layout.

## Enemy ScriptableObject

Create via **Create → Atlantica → Enemy** (or duplicate an existing enemy asset).

- `id` — unique string; runtime `Character.Id` and prefab lookup use this.
- `life`, `speed`, `attack`, `move` — same as other enemies.

Save under `Assets/Assets/Enemies/Metin2<Name>/`.

## Join an enemy battalion

1. Open `Assets/Assets/Batallions/EnemyBatallion.asset` (or another `BatallionSO` used at battle start).
2. Add or edit a member: assign your `Enemy` asset, `row` (0 = front), and `column` on the 3×3 grid (one unit per cell).

## Map prefab on `BattleInstantiator`

In `Assets/Scenes/Battle.unity`, on `BattleInstantiator`, add an entry to `characterPrefabs`:

- **Character** — your `Enemy` ScriptableObject.
- **Prefab** — the `EnemyController` component on your Metin2 prefab (not the root `GameObject`).

`FindPrefab` matches `CharacterSO` to `Character.Id` at spawn time.

## Checklist

- [ ] Controller has `Idle`, `Attack`, `Death`, and `Hit_Front` states with correct motions.
- [ ] Prefab has `EnemyController` clips wired to those motions, including `hitClip`.
- [ ] Root `CapsuleCollider` fits the mesh.
- [ ] `Enemy` SO created with unique `id`.
- [ ] Battalion member row/column set.
- [ ] `BattleInstantiator` character ↔ prefab pair added.
- [ ] Play from **Overworld** → battle: units spawn, idle plays, fight shows attack/death on Bears (or your monster).

Architecture details: `Assets/Scripts/README.md` (helpers, presentation flow).