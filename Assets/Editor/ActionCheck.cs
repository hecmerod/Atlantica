using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class ActionCheck {
    [MenuItem("Atlantica/Check Actions")]
    public static void Run() {
        if (EditorApplication.isPlaying) {
            Debug.LogError("Atlantica/Check Actions cannot run in Play mode.");
            return;
        }

        Occupancy previousAllies = BattleSession.AllyOccupants;
        Occupancy previousEnemies = BattleSession.EnemyOccupants;
        try {
            CheckDamage();
            CheckTelegraphedAttack();
            CheckCellAttack();
            CheckColumnAttack();
            CheckBurnAttack();
            CheckHeal();
            CheckSortOrder();
            CheckCharacterAssets();
            Debug.Log("Atlantica/Check Actions finished.");
        } finally {
            BattleSession.AllyOccupants = previousAllies;
            BattleSession.EnemyOccupants = previousEnemies;
            BattleSession.ClearIntents();
            ActionTargets.Clear();
        }
    }

    static void CheckDamage() {
        Enemy front = MakeEnemy("front");
        Enemy mid = MakeEnemy("mid");
        Enemy back = MakeEnemy("back");
        Ally actor = MakeAlly("ally");
        BattleSession.EnemyOccupants = Column(front, mid, back);
        BattleSession.AllyOccupants = Grid3();
        BattleSession.AllyOccupants.All[0, 0] = actor;

        AssertDamage(MakeAttack<SimpleAttack>(7), actor, front, mid, back, 7, 0, 0, "Simple");
        ResetLife(front, mid, back);
        AssertDamage(MakeAttack<Vertical2Attack>(7), actor, front, mid, back, 7, 3, 0, "Vertical2");
        ResetLife(front, mid, back);
        AssertDamage(MakeAttack<Vertical3Attack>(7), actor, front, mid, back, 7, 7, 3, "Vertical3");
    }

    static void CheckTelegraphedAttack() {
        Ally actor = MakeAlly("ally");
        Enemy target = MakeEnemy("target");
        Enemy blocker = MakeEnemy("blocker");
        TelegraphedAttack attack = MakeAttack<TelegraphedAttack>(7);
        BattleSession.AllyOccupants = Grid3();
        BattleSession.AllyOccupants.All[0, 0] = actor;

        BattleSession.EnemyOccupants = Grid3();
        BattleSession.EnemyOccupants.All[0, 0] = target;
        Intent intent = attack.Plan(actor, new GridCell(0, 0));
        BattleSession.EnemyOccupants.All[0, 0] = null;
        BattleSession.EnemyOccupants.All[0, 1] = target;
        bool hitMoved = attack.Execute(intent);
        FailIf(!hitMoved || target.Life.Current != 3, "TelegraphedAttack should hit after a legal move.");

        target.Life.Current = 10;
        BattleSession.EnemyOccupants = Grid3();
        BattleSession.EnemyOccupants.All[0, 0] = target;
        intent = attack.Plan(actor, new GridCell(0, 0));
        FailIf(intent.Target != target, "TelegraphedAttack should track the planned target.");
        BattleSession.EnemyOccupants.All[0, 0] = blocker;
        BattleSession.EnemyOccupants.All[1, 0] = target;
        FailIf(intent.Affected.Count != 0, "TelegraphedAttack should not affect a blocked target.");
        bool hitBlocked = attack.Execute(intent);
        FailIf(hitBlocked || target.Life.Current != 10, "TelegraphedAttack should miss behind a blocker.");

        BattleSession.EnemyOccupants = Grid3();
        BattleSession.EnemyOccupants.All[0, 0] = target;
        intent = attack.Plan(actor, new GridCell(0, 0));
        target.Life.Current = 0;
        bool hitDead = attack.Execute(intent);
        FailIf(hitDead, "TelegraphedAttack should miss a dead target.");
        FailIf(intent.Cell != null, "TelegraphedAttack dead target should have a null Cell.");

        target.Life.Current = 10;
        BattleSession.EnemyOccupants = Grid3();
        BattleSession.EnemyOccupants.All[0, 0] = target;
        intent = attack.Plan(actor, new GridCell(0, 0));
        BattleSession.EnemyOccupants.All[0, 0] = null;
        bool hitGone = attack.Execute(intent);
        FailIf(hitGone, "TelegraphedAttack should miss a target removed from occupancy.");
    }

    static void CheckCellAttack() {
        Ally actor = MakeAlly("ally");
        Enemy planned = MakeEnemy("planned");
        Enemy occupant = MakeEnemy("occupant");
        SimpleAttack attack = MakeAttack<SimpleAttack>(7);
        BattleSession.AllyOccupants = Grid3();
        BattleSession.AllyOccupants.All[0, 0] = actor;
        BattleSession.EnemyOccupants = Grid3();
        BattleSession.EnemyOccupants.All[0, 0] = planned;
        Intent intent = attack.Plan(actor, new GridCell(0, 0));
        BattleSession.EnemyOccupants.All[0, 0] = occupant;
        bool hitNew = attack.Execute(intent);
        FailIf(!hitNew || occupant.Life.Current != 3, "Cell attack should hit the new occupant.");
        FailIf(planned.Life.Current != 10, "Cell attack should leave the original target unharmed.");

        BattleSession.EnemyOccupants.All[0, 0] = planned;
        intent = attack.Plan(actor, new GridCell(0, 0));
        BattleSession.EnemyOccupants.All[0, 0] = null;
        bool hitEmpty = attack.Execute(intent);
        FailIf(hitEmpty, "Cell attack should miss an empty cell.");
    }

    static void CheckColumnAttack() {
        Ally actor = MakeAlly("ally");
        Enemy front = MakeEnemy("front");
        Enemy mid = MakeEnemy("mid");
        ColumnAttack attack = MakeAttack<ColumnAttack>(7);
        BattleSession.AllyOccupants = Grid3();
        BattleSession.AllyOccupants.All[0, 0] = actor;
        BattleSession.EnemyOccupants = Column(front, mid, null);
        Intent intent = attack.Plan(actor, new GridCell(2, 0));
        bool hitFront = attack.Execute(intent);
        FailIf(!hitFront || front.Life.Current != 3, "ColumnAttack should hit the front occupant.");
        FailIf(mid.Life.Current != 10, "ColumnAttack should not hit deeper occupants first.");

        front.Life.Current = 0;
        bool hitMid = attack.Execute(intent);
        FailIf(!hitMid || mid.Life.Current != 3, "ColumnAttack should hit the next occupant in the column.");
    }

    static void CheckBurnAttack() {
        Ally actor = MakeAlly("ally");
        Enemy target = MakeEnemy("target");
        BurnAttack attack = MakeBurnAttack(4, 2);
        BattleSession.AllyOccupants = Grid3();
        BattleSession.AllyOccupants.All[0, 0] = actor;
        BattleSession.EnemyOccupants = Grid3();
        BattleSession.EnemyOccupants.All[0, 0] = target;
        Intent intent = attack.Plan(actor, new GridCell(0, 0));
        BattleSession.EnemyOccupants.All[0, 0] = null;
        bool missed = attack.Execute(intent);
        FailIf(missed, "BurnAttack should miss an empty cell.");
        FailIf(target.Afflictions.Count != 0, "BurnAttack miss should apply no affliction.");

        BattleSession.EnemyOccupants.All[0, 0] = target;
        intent = attack.Plan(actor, new GridCell(0, 0));
        bool hit = attack.Execute(intent);
        FailIf(!hit || target.Life.Current != 10, "BurnAttack should not deal damage on hit.");
        FailIf(
            target.Afflictions.Count != 1
            || target.Afflictions[0].Type != AfflictionType.Burn
            || target.Afflictions[0].Turns != 2
            || target.Afflictions[0].Value != 4,
            "BurnAttack should apply Burn with Turns 2 and Value 4."
        );

        target.TickAfflictions();
        FailIf(target.Life.Current != 6, "First Burn tick should deal Value damage.");
        FailIf(
            target.Afflictions.Count != 1 || target.Afflictions[0].Turns != 1,
            "First Burn tick should leave Turns 1."
        );

        target.TickAfflictions();
        FailIf(target.Life.Current != 2, "Second Burn tick should deal Value damage.");
        FailIf(target.Afflictions.Count != 0, "Burn should expire after its last tick.");

        Enemy refresh = MakeEnemy("refresh");
        BattleSession.EnemyOccupants.All[0, 0] = refresh;
        MakeBurnAttack(2, 4).Execute(MakeBurnAttack(2, 4).Plan(actor, new GridCell(0, 0)));
        MakeBurnAttack(5, 7).Execute(MakeBurnAttack(5, 7).Plan(actor, new GridCell(0, 0)));
        FailIf(refresh.Life.Current != 10, "Refreshing Burn should not deal damage.");
        FailIf(
            refresh.Afflictions.Count != 1
            || refresh.Afflictions[0].Type != AfflictionType.Burn
            || refresh.Afflictions[0].Turns != 5
            || refresh.Afflictions[0].Value != 7,
            "Same-type Burn should refresh Turns and Value."
        );

        Enemy kill = MakeEnemy("kill");
        kill.Life.Current = 3;
        kill.ApplyAffliction(AfflictionType.Burn, 1, 5);
        BattleSession.EnemyOccupants.All[0, 0] = kill;
        kill.TickAfflictions();
        FailIf(kill.IsAlive, "Burn tick should kill when Value exceeds remaining life.");
        BattleSession.RegisterDeathsFromOccupancy();
    }

    static void CheckHeal() {
        Ally actor = MakeAlly("healer");
        Ally ally = MakeAlly("ally");
        Enemy enemy = MakeEnemy("enemy");
        Heal heal = MakeHeal(5);
        BattleSession.AllyOccupants = Grid3();
        BattleSession.EnemyOccupants = Grid3();
        BattleSession.AllyOccupants.All[0, 0] = actor;
        BattleSession.AllyOccupants.All[0, 1] = ally;
        BattleSession.EnemyOccupants.All[0, 0] = enemy;

        Intent allyIntent = heal.Plan(actor, new GridCell(0, 0), BattleSide.Ally);
        FailIf(allyIntent.Target != actor, "Heal should pick the ally occupant at (0,0).");
        Intent enemyIntent = heal.Plan(actor, new GridCell(0, 0), BattleSide.Enemy);
        FailIf(enemyIntent.Target != enemy, "Heal should pick the enemy occupant at (0,0).");

        Intent self = heal.Plan(actor, new GridCell(0, 0), BattleSide.Ally);
        FailIf(self.Target != actor, "Heal should target the actor.");
        actor.Life.Current = 6;
        bool healedSelf = heal.Execute(self);
        FailIf(!healedSelf || actor.Life.Current != 10, "Heal should restore the actor.");
        actor.Life.Current = 10;

        Intent follow = heal.Plan(actor, new GridCell(0, 1), BattleSide.Ally);
        BattleSession.AllyOccupants.All[0, 1] = null;
        BattleSession.AllyOccupants.All[1, 1] = ally;
        FailIf(
            follow.Target != ally || !follow.Cell.Equals(new GridCell(1, 1)),
            "Heal should follow the planned target after a move."
        );
        BattleSession.AllyOccupants.All[1, 1] = null;
        BattleSession.AllyOccupants.All[0, 1] = ally;

        Intent deadIntent = heal.Plan(actor, new GridCell(0, 1), BattleSide.Ally);
        ally.Life.Current = 0;
        FailIf(heal.CanExecute(deadIntent) || deadIntent.Target != null, "Heal should miss a dead target.");
        FailIf(deadIntent.Cell != null, "Heal dead target should have a null Cell.");
        bool missedDead = heal.Execute(deadIntent);
        FailIf(missedDead, "Heal should not execute on a dead target.");
        ally.Life.Current = 10;

        Intent empty = heal.Plan(actor, new GridCell(2, 2), BattleSide.Ally);
        FailIf(empty.Target != null, "Heal should miss an empty cell.");
        FailIf(heal.Execute(empty), "Heal should not execute on an empty cell.");

        actor.Life.Current = 12;
        actor.Life.MaxValue = 14;
        Heal clamp = MakeHeal(5);
        clamp.Execute(clamp.Plan(actor, new GridCell(0, 0), BattleSide.Ally));
        FailIf(actor.Life.Current != 14, "Heal should clamp to MaxValue.");
        actor.Life.Current = 10;
        actor.Life.MaxValue = 10;

        List<GridCell> legal = heal.LegalCells(actor);
        FailIf(
            legal.Count != 3
            || !legal.Contains(new GridCell(0, 0))
            || !legal.Contains(new GridCell(0, 1)),
            "Heal LegalCells should include every living occupant on both grids."
        );

        ActionTargets.Show(actor, heal, legal);
        FailIf(
            !ActionTargets.Contains(new GridCell(0, 0), BattleSide.Ally)
            || !ActionTargets.Contains(new GridCell(0, 0), BattleSide.Enemy),
            "Heal Contains should accept a living occupant on either side."
        );
        FailIf(
            ActionTargets.Contains(new GridCell(2, 2), BattleSide.Ally),
            "Heal Contains should reject a cell with no living occupant."
        );
        FailIf(heal.TargetsEnemyGrid(actor), "Ally Heal should not target the enemy grid.");
        ActionTargets.Clear();
    }

    static void CheckSortOrder() {
        Ally first = MakeAlly("first", 5);
        Enemy enemy = MakeEnemy("enemy", 5);
        Ally second = MakeAlly("second", 5);
        BattleSession.SetIntents(new Intent[] {
            new IdleIntent(first),
            new IdleIntent(enemy),
            new IdleIntent(second),
        });
        FailIf(
            BattleSession.Intents.Count != 3
            || BattleSession.Intents[0].Actor != first
            || BattleSession.Intents[1].Actor != second
            || BattleSession.Intents[2].Actor != enemy,
            "Equal speed should keep allies first, then insertion order."
        );
    }

    static void CheckCharacterAssets() {
        string[] guids = AssetDatabase.FindAssets("t:CharacterSO");
        foreach (string guid in guids) {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            CharacterSO character = AssetDatabase.LoadAssetAtPath<CharacterSO>(path);
            if (character == null) {
                continue;
            }

            IReadOnlyList<Action> actions = character.Actions;
            FailIf(actions == null || actions.Count == 0, $"{path} has an empty action list.");
            if (actions == null) {
                continue;
            }

            for (int i = 0; i < actions.Count; i++) {
                Action action = actions[i];
                FailIf(action == null, $"{path} action {i} is null.");
                if (action is Attack attack) {
                    Debug.Log($"{character.Id}[{i}] {action.GetType().Name} {attack.Mode} {attack.Damage}");
                } else if (action != null) {
                    Debug.Log($"{character.Id}[{i}] {action.GetType().Name}");
                }
            }
        }
    }

    static void AssertDamage(
        Attack attack,
        Character actor,
        Enemy front,
        Enemy mid,
        Enemy back,
        int frontDamage,
        int midDamage,
        int backDamage,
        string label
    ) {
        attack.Execute(attack.Plan(actor, new GridCell(0, 0)));
        FailIf(10 - front.Life.Current != frontDamage, $"{label} front damage.");
        FailIf(10 - mid.Life.Current != midDamage, $"{label} mid damage.");
        FailIf(10 - back.Life.Current != backDamage, $"{label} back damage.");
    }

    static T MakeAttack<T>(int damage) where T : Attack, new() {
        T attack = new T();
        JsonUtility.FromJsonOverwrite(
            $"{{\"mode\":0,\"damage\":{damage}}}",
            attack
        );
        return attack;
    }

    static Heal MakeHeal(int amount) {
        Heal heal = new Heal();
        JsonUtility.FromJsonOverwrite($"{{\"amount\":{amount}}}", heal);
        return heal;
    }

    static BurnAttack MakeBurnAttack(int damage, int turns) {
        BurnAttack attack = new BurnAttack();
        JsonUtility.FromJsonOverwrite(
            $"{{\"mode\":0,\"damage\":{damage},\"turns\":{turns}}}",
            attack
        );
        return attack;
    }

    static Ally MakeAlly(string id, int speed = 1) =>
        new Ally {
            Id = id,
            Speed = speed,
            Life = new Life { Current = 10, MaxValue = 10 },
        };

    static Enemy MakeEnemy(string id, int speed = 1) =>
        new Enemy {
            Id = id,
            Speed = speed,
            Life = new Life { Current = 10, MaxValue = 10 },
        };

    static Occupancy Grid3() => new Occupancy(3, 3);

    static Occupancy Column(Character front, Character mid, Character back) {
        Occupancy occupancy = Grid3();
        Character[,] occupants = occupancy.All;
        occupants[0, 0] = front;
        occupants[1, 0] = mid;
        occupants[2, 0] = back;
        return occupancy;
    }

    static void ResetLife(params Character[] characters) {
        foreach (Character character in characters) {
            character.Life.Current = 10;
        }
    }

    static void FailIf(bool condition, string message) {
        if (!condition) {
            return;
        }

        Debug.LogError("Atlantica/Check Actions: " + message);
        Debug.Assert(false, message);
    }
}
