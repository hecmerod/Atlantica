# Metin2 ally prefabs in battle

Battle prefabs live in `warrior/`, `lancer/`, `archer/`, `healer/`, `tank/`, and `witch/`. Keep existing `AllySO` assets under `Assets/Assets/Allies/ScriptableObjects/` and existing battalion members. Do not map or treat sibling `*.asset` files next to the FBX as `AllySO`; those are importer `EnemySO` artifacts.

The Mecanim contract matches enemies: `AllyController` on the prefab root, `Animator` with `Idle`, `Attack`, `Death`, and `Hit_Front` on layer 0, clips on `AllyController` (including `hitClip`), root `CapsuleCollider`, Apply Root Motion off. The tank also has layer-0 `Guard` (Skill_Geomgyeong) and `guardClip` on `AllyController`; other allies leave `guardClip` null. The witch has layer-0 `Summon` (Skill_Gwigeom) and `summonClip` for the summon action. The healer has layer-0 `Heal` (Skill_Byeorak) and `healClip` for heal. Do not add Any State transitions into `Attack`, `Death`, or `Guard`. Do not add a `Move` state for fight presentation. Spawn Y = 0.

See `Assets/Assets/Enemies/Metin2/README.md` and `Assets/Scripts/README.md`.
