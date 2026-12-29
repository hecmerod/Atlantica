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
            CheckSidesAttack();
            CheckTelegraphedAttack();
            CheckCellAttack();
            CheckColumnAttack();
            CheckBurnAttack();
            CheckHeal();
            CheckGuard();
            CheckSummon();
            CheckDoom();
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
        BattleSession.AllyOccupants.Place(0, 0, actor);

        AssertDamage(MakeAttack<SimpleAttack>(7), actor, front, mid, back, 7, 0, 0, "Simple");
        ResetLife(front, mid, back);
        AssertDamage(MakeAttack<Vertical2Attack>(7), actor, front, mid, back, 7, 3, 0, "Vertical2");
        ResetLife(front, mid, back);
        AssertDamage(MakeAttack<Vertical3Attack>(7), actor, front, mid, back, 7, 7, 3, "Vertical3");
        ResetLife(front, mid, back);
        AssertDamage(MakeAttack<SidesAttack>(7), actor, front, mid, back, 7, 0, 0, "SidesAttack column");
    }

    static void CheckSidesAttack() {
        Ally actor = MakeAlly("ally");
        Enemy left = MakeEnemy("left");
        Enemy mid = MakeEnemy("mid");
        Enemy right = MakeEnemy("right");
        Enemy behindLeft = MakeEnemy("behindLeft");
        Enemy behindMid = MakeEnemy("behindMid");
        Enemy behindRight = MakeEnemy("behindRight");
        SidesAttack attack = MakeAttack<SidesAttack>(7);
        BattleSession.AllyOccupants = Grid3();
        BattleSession.AllyOccupants.Place(0, 0, actor);
        BattleSession.EnemyOccupants = Grid3();
        BattleSession.EnemyOccupants.Place(0, 0, left);
        BattleSession.EnemyOccupants.Place(0, 1, mid);
        BattleSession.EnemyOccupants.Place(0, 2, right);
        BattleSession.EnemyOccupants.Place(1, 0, behindLeft);
        BattleSession.EnemyOccupants.Place(1, 1, behindMid);
        BattleSession.EnemyOccupants.Place(1, 2, behindRight);

        Intent middle = attack.Plan(actor, new GridCell(0, 1));
        FailIf(
            middle.Affected.Count != 3
            || middle.Affected[0] != mid
            || middle.Affected[1] != left
            || middle.Affected[2] != right,
            "SidesAttack Affected should list redirected unique main, left, then right."
        );
        bool hitMiddle = attack.Execute(middle);
        FailIf(
            !hitMiddle
            || mid.Life.Current != 3
            || left.Life.Current != 3
            || right.Life.Current != 3
            || behindLeft.Life.Current != 10
            || behindMid.Life.Current != 10
            || behindRight.Life.Current != 10,
            "SidesAttack on a full row middle should deal full Damage to main, left, and right."
        );
        ResetLife(left, mid, right, behindLeft, behindMid, behindRight);

        Intent firstColumn = attack.Plan(actor, new GridCell(0, 0));
        bool hitFirst = attack.Execute(firstColumn);
        FailIf(
            !hitFirst
            || left.Life.Current != 3
            || mid.Life.Current != 3
            || right.Life.Current != 10,
            "SidesAttack on column 0 should hit main and right only."
        );
        ResetLife(left, mid, right);

        Intent lastColumn = attack.Plan(actor, new GridCell(0, 2));
        bool hitLast = attack.Execute(lastColumn);
        FailIf(
            !hitLast
            || right.Life.Current != 3
            || mid.Life.Current != 3
            || left.Life.Current != 10,
            "SidesAttack on the last column should hit main and left only."
        );
        ResetLife(left, mid, right);

        BattleSession.EnemyOccupants.Place(0, 0, null);
        Intent emptyLeft = attack.Plan(actor, new GridCell(0, 1));
        bool hitEmptyLeft = attack.Execute(emptyLeft);
        FailIf(
            !hitEmptyLeft
            || mid.Life.Current != 3
            || right.Life.Current != 3
            || left.Life.Current != 10,
            "SidesAttack should skip an empty left side."
        );
        BattleSession.EnemyOccupants.Place(0, 0, left);
        ResetLife(left, mid, right);

        BattleSession.EnemyOccupants.Place(0, 1, null);
        Intent emptyMain = attack.Plan(actor, new GridCell(0, 1));
        bool missedEmpty = attack.Execute(emptyMain);
        FailIf(
            missedEmpty
            || left.Life.Current != 10
            || right.Life.Current != 10
            || mid.Life.Current != 10,
            "SidesAttack should miss an empty planned cell and leave occupied sides unharmed."
        );
        BattleSession.EnemyOccupants.Place(0, 1, mid);

        Enemy emptyMainGuard = MakeEnemy("emptyMainGuard");
        Guard emptyMainGuardAction = new Guard();
        BattleSession.EnemyOccupants.Place(0, 1, emptyMainGuard);
        BattleSession.EnemyOccupants.Place(1, 1, null);
        Intent emptyMainGuardIntent = emptyMainGuardAction.Plan(emptyMainGuard, new GridCell(0, 1));
        BattleSession.SetIntents(new Intent[] { emptyMainGuardIntent });
        FailIf(!emptyMainGuardAction.Execute(emptyMainGuardIntent), "SidesAttack empty-main Guard should execute.");
        Intent emptyMainBehindGuard = attack.Plan(actor, new GridCell(1, 1));
        FailIf(
            emptyMainBehindGuard.Target != emptyMainGuard,
            "SidesAttack on empty main behind a guardian should target the guardian."
        );
        bool hitEmptyMainGuard = attack.Execute(emptyMainBehindGuard);
        FailIf(
            !hitEmptyMainGuard
            || emptyMainGuard.Life.Current != 3
            || left.Life.Current != 10
            || right.Life.Current != 10
            || behindLeft.Life.Current != 10
            || behindRight.Life.Current != 10,
            "SidesAttack on empty main behind a guardian should damage the guardian and leave sides unharmed."
        );
        BattleSession.EnemyOccupants.Place(0, 1, mid);
        BattleSession.EnemyOccupants.Place(1, 1, behindMid);
        ResetLife(left, mid, right, behindLeft, behindMid, behindRight);
        BattleSession.ClearIntents();

        left.Life.Current = 0;
        Intent deadLeft = attack.Plan(actor, new GridCell(0, 1));
        bool hitDeadLeft = attack.Execute(deadLeft);
        FailIf(
            !hitDeadLeft
            || mid.Life.Current != 3
            || right.Life.Current != 3
            || left.Life.Current != 0,
            "SidesAttack should skip a dead side occupant."
        );
        left.Life.Current = 10;
        ResetLife(mid, right);

        Enemy tank = MakeEnemy("tank");
        Enemy sideGuard = MakeEnemy("sideGuard");
        Guard guard = new Guard();
        BattleSession.EnemyOccupants = Grid3();
        BattleSession.EnemyOccupants.Place(0, 1, tank);
        BattleSession.EnemyOccupants.Place(1, 0, left);
        BattleSession.EnemyOccupants.Place(1, 1, mid);
        BattleSession.EnemyOccupants.Place(1, 2, right);
        Intent tankGuard = guard.Plan(tank, new GridCell(0, 1));
        BattleSession.SetIntents(new Intent[] { tankGuard });
        FailIf(!guard.Execute(tankGuard), "SidesAttack Guard in the target column should execute.");
        Intent guardedMiddle = attack.Plan(actor, new GridCell(1, 1));
        FailIf(
            guardedMiddle.Target != tank
            || guardedMiddle.Affected.Count != 3
            || guardedMiddle.Affected[0] != tank
            || guardedMiddle.Affected[1] != left
            || guardedMiddle.Affected[2] != right,
            "SidesAttack Affected should redirect the main hit to the target-column guardian."
        );
        bool hitGuardedMiddle = attack.Execute(guardedMiddle);
        FailIf(
            !hitGuardedMiddle
            || tank.Life.Current != 3
            || mid.Life.Current != 10
            || left.Life.Current != 3
            || right.Life.Current != 3,
            "SidesAttack Guard in the target column should damage the guardian once and still hit side columns."
        );
        ResetLife(tank, left, mid, right);

        BattleSession.EnemyOccupants.Place(0, 0, sideGuard);
        Intent sideGuardIntent = guard.Plan(sideGuard, new GridCell(0, 0));
        BattleSession.SetIntents(new Intent[] { tankGuard, sideGuardIntent });
        FailIf(!guard.Execute(sideGuardIntent), "SidesAttack Guard in a side column should execute.");
        Intent guardedSide = attack.Plan(actor, new GridCell(1, 1));
        FailIf(
            guardedSide.Affected.Count != 3
            || guardedSide.Affected[0] != tank
            || guardedSide.Affected[1] != sideGuard
            || guardedSide.Affected[2] != right,
            "SidesAttack Affected should redirect a side hit to that side column's guardian."
        );
        bool hitGuardedSide = attack.Execute(guardedSide);
        FailIf(
            !hitGuardedSide
            || tank.Life.Current != 3
            || sideGuard.Life.Current != 3
            || left.Life.Current != 10
            || mid.Life.Current != 10
            || right.Life.Current != 3,
            "SidesAttack side Guard should take that side's damage; skip if the guardian was already damaged."
        );
        ResetLife(tank, sideGuard, left, mid, right);

        BattleSession.ClearIntents();
    }

    static void CheckTelegraphedAttack() {
        Ally actor = MakeAlly("ally");
        Enemy target = MakeEnemy("target");
        Enemy blocker = MakeEnemy("blocker");
        TelegraphedAttack attack = MakeAttack<TelegraphedAttack>(7);
        BattleSession.AllyOccupants = Grid3();
        BattleSession.AllyOccupants.Place(0, 0, actor);

        BattleSession.EnemyOccupants = Grid3();
        BattleSession.EnemyOccupants.Place(0, 0, target);
        Intent intent = attack.Plan(actor, new GridCell(0, 0));
        BattleSession.EnemyOccupants.Place(0, 0, null);
        BattleSession.EnemyOccupants.Place(0, 1, target);
        bool hitMoved = attack.Execute(intent);
        FailIf(!hitMoved || target.Life.Current != 3, "TelegraphedAttack should hit after a legal move.");

        target.Life.Current = 10;
        BattleSession.EnemyOccupants = Grid3();
        BattleSession.EnemyOccupants.Place(0, 0, target);
        intent = attack.Plan(actor, new GridCell(0, 0));
        FailIf(intent.Target != target, "TelegraphedAttack should track the planned target.");
        BattleSession.EnemyOccupants.Place(0, 0, blocker);
        BattleSession.EnemyOccupants.Place(1, 0, target);
        FailIf(intent.Affected.Count != 0, "TelegraphedAttack should not affect a blocked target.");
        bool hitBlocked = attack.Execute(intent);
        FailIf(hitBlocked || target.Life.Current != 10, "TelegraphedAttack should miss behind a blocker.");

        BattleSession.EnemyOccupants = Grid3();
        BattleSession.EnemyOccupants.Place(0, 0, target);
        intent = attack.Plan(actor, new GridCell(0, 0));
        target.Life.Current = 0;
        bool hitDead = attack.Execute(intent);
        FailIf(hitDead, "TelegraphedAttack should miss a dead target.");
        FailIf(intent.Cell != null, "TelegraphedAttack dead target should have a null Cell.");

        target.Life.Current = 10;
        BattleSession.EnemyOccupants = Grid3();
        BattleSession.EnemyOccupants.Place(0, 0, target);
        intent = attack.Plan(actor, new GridCell(0, 0));
        BattleSession.EnemyOccupants.Place(0, 0, null);
        bool hitGone = attack.Execute(intent);
        FailIf(hitGone, "TelegraphedAttack should miss a target removed from occupancy.");

        Enemy tank = MakeEnemy("tank");
        Guard guard = new Guard();
        BattleSession.EnemyOccupants = Grid3();
        BattleSession.EnemyOccupants.Place(0, 0, tank);
        BattleSession.EnemyOccupants.Place(1, 0, target);
        Intent tankGuard = guard.Plan(tank, new GridCell(0, 0));
        BattleSession.SetIntents(new Intent[] { tankGuard });
        FailIf(!guard.Execute(tankGuard), "TelegraphedAttack Guard in front of the stored target should execute.");
        intent = attack.Plan(actor, new GridCell(1, 0));
        target.Life.Current = 0;
        FailIf(intent.Cell != null, "TelegraphedAttack dead target should have a null Cell.");
        FailIf(intent.Target != tank, "TelegraphedAttack dead target behind a guarding tank should target the tank.");
        bool hitDeadBehindGuard = attack.Execute(intent);
        FailIf(
            !hitDeadBehindGuard || tank.Life.Current != 3 || target.Life.Current != 0,
            "TelegraphedAttack should hit the guarding tank when the stored target dies."
        );
        FailIf(intent.Cell != null, "TelegraphedAttack dead target Cell should stay null after intercept.");
        BattleSession.ClearIntents();
    }

    static void CheckCellAttack() {
        Ally actor = MakeAlly("ally");
        Enemy planned = MakeEnemy("planned");
        Enemy occupant = MakeEnemy("occupant");
        SimpleAttack attack = MakeAttack<SimpleAttack>(7);
        BattleSession.AllyOccupants = Grid3();
        BattleSession.AllyOccupants.Place(0, 0, actor);
        BattleSession.EnemyOccupants = Grid3();
        BattleSession.EnemyOccupants.Place(0, 0, planned);
        Intent intent = attack.Plan(actor, new GridCell(0, 0));
        BattleSession.EnemyOccupants.Place(0, 0, occupant);
        bool hitNew = attack.Execute(intent);
        FailIf(!hitNew || occupant.Life.Current != 3, "Cell attack should hit the new occupant.");
        FailIf(planned.Life.Current != 10, "Cell attack should leave the original target unharmed.");

        BattleSession.EnemyOccupants.Place(0, 0, planned);
        intent = attack.Plan(actor, new GridCell(0, 0));
        BattleSession.EnemyOccupants.Place(0, 0, null);
        bool hitEmpty = attack.Execute(intent);
        FailIf(hitEmpty, "Cell attack should miss an empty cell.");
    }

    static void CheckColumnAttack() {
        Ally actor = MakeAlly("ally");
        Enemy front = MakeEnemy("front");
        Enemy mid = MakeEnemy("mid");
        ColumnAttack attack = MakeAttack<ColumnAttack>(7);
        BattleSession.AllyOccupants = Grid3();
        BattleSession.AllyOccupants.Place(0, 0, actor);
        BattleSession.EnemyOccupants = Column(front, mid, null);
        Intent intent = attack.Plan(actor, new GridCell(2, 0));
        bool hitFront = attack.Execute(intent);
        FailIf(!hitFront || front.Life.Current != 3, "ColumnAttack should hit the front occupant.");
        FailIf(mid.Life.Current != 10, "ColumnAttack should not hit deeper occupants first.");

        front.Life.Current = 0;
        bool hitMid = attack.Execute(intent);
        FailIf(!hitMid || mid.Life.Current != 3, "ColumnAttack should hit the next occupant in the column.");

        BattleSession.EnemyOccupants = Grid3();
        intent = attack.Plan(actor, new GridCell(0, 1));
        FailIf(attack.CanExecute(intent) || intent.Affected.Count != 0, "ColumnAttack empty column should stay a miss.");
        bool hitEmptyColumn = attack.Execute(intent);
        FailIf(hitEmptyColumn, "ColumnAttack should miss an empty column.");
    }

    static void CheckBurnAttack() {
        Ally actor = MakeAlly("ally");
        Enemy target = MakeEnemy("target");
        BurnAttack attack = MakeBurnAttack(4, 2);
        BattleSession.AllyOccupants = Grid3();
        BattleSession.AllyOccupants.Place(0, 0, actor);
        BattleSession.EnemyOccupants = Grid3();
        BattleSession.EnemyOccupants.Place(0, 0, target);
        Intent intent = attack.Plan(actor, new GridCell(0, 0));
        BattleSession.EnemyOccupants.Place(0, 0, null);
        bool missed = attack.Execute(intent);
        FailIf(missed, "BurnAttack should miss an empty cell.");
        FailIf(target.Afflictions.Count != 0, "BurnAttack miss should apply no affliction.");

        BattleSession.EnemyOccupants.Place(0, 0, target);
        intent = attack.Plan(actor, new GridCell(0, 0));
        bool hit = attack.Execute(intent);
        FailIf(!hit || target.Life.Current != 10, "BurnAttack should not deal damage on hit.");
        FailIf(
            target.Afflictions.Count != 1
            || target.Afflictions[0] is not Burn hitBurn
            || hitBurn.Turns != 2
            || hitBurn.Value != 4,
            "BurnAttack should apply Burn with Turns 2 and Value 4."
        );

        target.TickAfflictions(AfflictionTick.PreBattle);
        FailIf(target.Life.Current != 6, "First Burn tick should deal Value damage.");
        FailIf(
            target.Afflictions.Count != 1 || target.Afflictions[0].Turns != 1,
            "First Burn tick should leave Turns 1."
        );

        target.TickAfflictions(AfflictionTick.PreBattle);
        FailIf(target.Life.Current != 2, "Second Burn tick should deal Value damage.");
        FailIf(target.Afflictions.Count != 0, "Burn should expire after its last tick.");

        Enemy refresh = MakeEnemy("refresh");
        BattleSession.EnemyOccupants.Place(0, 0, refresh);
        MakeBurnAttack(2, 4).Execute(MakeBurnAttack(2, 4).Plan(actor, new GridCell(0, 0)));
        MakeBurnAttack(5, 7).Execute(MakeBurnAttack(5, 7).Plan(actor, new GridCell(0, 0)));
        FailIf(refresh.Life.Current != 10, "Refreshing Burn should not deal damage.");
        FailIf(
            refresh.Afflictions.Count != 1
            || refresh.Afflictions[0] is not Burn refreshedBurn
            || refreshedBurn.Turns != 5
            || refreshedBurn.Value != 7,
            "Same-type Burn should refresh Turns and Value."
        );

        Enemy kill = MakeEnemy("kill");
        kill.Life.Current = 3;
        kill.ApplyAffliction(new Burn { Turns = 1, Value = 5 });
        BattleSession.EnemyOccupants.Place(0, 0, kill);
        kill.TickAfflictions(AfflictionTick.PreBattle);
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
        BattleSession.AllyOccupants.Place(0, 0, actor);
        BattleSession.AllyOccupants.Place(0, 1, ally);
        BattleSession.EnemyOccupants.Place(0, 0, enemy);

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
        BattleSession.AllyOccupants.Place(0, 1, null);
        BattleSession.AllyOccupants.Place(1, 1, ally);
        FailIf(
            follow.Target != ally || !follow.Cell.Equals(new GridCell(1, 1)),
            "Heal should follow the planned target after a move."
        );
        BattleSession.AllyOccupants.Place(1, 1, null);
        BattleSession.AllyOccupants.Place(0, 1, ally);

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

    static void CheckGuard() {
        Ally actor = MakeAlly("ally");
        Enemy tank = MakeEnemy("tank");
        Enemy archer = MakeEnemy("archer");
        Enemy back = MakeEnemy("back");
        Guard guard = new Guard();
        BattleSession.AllyOccupants = Grid3();
        BattleSession.AllyOccupants.Place(0, 0, actor);
        BattleSession.EnemyOccupants = Grid3();
        BattleSession.EnemyOccupants.Place(0, 0, tank);
        BattleSession.EnemyOccupants.Place(1, 0, archer);
        BattleSession.EnemyOccupants.Place(2, 0, back);

        Intent guardIntent = guard.Plan(tank, new GridCell(0, 0));
        FailIf(guardIntent is not GuardIntent, "Guard should plan GuardIntent.");
        FailIf(guardIntent.Target != tank, "GuardIntent should target the tank.");
        List<GridCell> legal = guard.LegalCells(tank);
        FailIf(
            legal.Count != 1 || !legal[0].Equals(new GridCell(0, 0)),
            "Guard LegalCells should be the actor's own cell."
        );
        BattleSession.SetIntents(new Intent[] { guardIntent });
        FailIf(!guard.CanExecute(guardIntent), "Living tank Guard should be executable.");

        SimpleAttack attack = MakeAttack<SimpleAttack>(7);
        BattleSession.EnemyOccupants.Place(1, 0, null);
        Intent emptyBefore = attack.Plan(actor, new GridCell(1, 0));
        bool hitEmptyBefore = attack.Execute(emptyBefore);
        FailIf(
            hitEmptyBefore || tank.Life.Current != 10,
            "Planned Guard that has not executed should not intercept an empty same-column cell."
        );
        BattleSession.EnemyOccupants.Place(1, 0, archer);

        Intent strikeBefore = attack.Plan(actor, new GridCell(1, 0));
        FailIf(strikeBefore.Target != archer, "SimpleAttack on (1,0) before Guard.Execute should target the archer.");
        bool hitBefore = attack.Execute(strikeBefore);
        FailIf(
            !hitBefore || archer.Life.Current != 3 || tank.Life.Current != 10,
            "SimpleAttack on (1,0) before Guard.Execute should damage the archer not the tank."
        );
        ResetLife(tank, archer, back);

        FailIf(!guard.Execute(guardIntent), "Living tank Guard.Execute should succeed.");

        Intent strike = attack.Plan(actor, new GridCell(1, 0));
        FailIf(strike.Target != tank, "SimpleAttack on the archer behind the tank should target the tank.");
        bool hit = attack.Execute(strike);
        FailIf(
            !hit || tank.Life.Current != 3 || archer.Life.Current != 10,
            "SimpleAttack on the archer behind the tank should damage the tank."
        );
        ResetLife(tank, archer, back);

        tank.Life.Current = 0;
        Intent deadStrike = attack.Plan(actor, new GridCell(1, 0));
        bool hitDeadTank = attack.Execute(deadStrike);
        FailIf(
            !hitDeadTank || archer.Life.Current != 3 || tank.Life.Current != 0,
            "Dead tank Guard should not intercept."
        );
        ResetLife(archer, back);

        BattleSession.EnemyOccupants.Place(1, 0, null);
        Intent emptyDeadGuard = attack.Plan(actor, new GridCell(1, 0));
        bool hitEmptyDeadGuard = attack.Execute(emptyDeadGuard);
        FailIf(
            hitEmptyDeadGuard || tank.Life.Current != 0,
            "Dead guardian should not intercept an empty same-column cell."
        );
        tank.Life.Current = 10;
        BattleSession.EnemyOccupants.Place(1, 0, archer);
        ResetLife(tank, archer, back);

        Enemy other = MakeEnemy("other");
        BattleSession.EnemyOccupants.Place(1, 1, other);
        Intent otherColumn = attack.Plan(actor, new GridCell(1, 1));
        bool hitOther = attack.Execute(otherColumn);
        FailIf(
            !hitOther || other.Life.Current != 3 || tank.Life.Current != 10,
            "Guard should not intercept another column."
        );
        BattleSession.EnemyOccupants.Place(1, 1, null);
        ResetLife(tank, archer, back, other);

        Intent empty = attack.Plan(actor, new GridCell(2, 1));
        bool hitEmpty = attack.Execute(empty);
        FailIf(hitEmpty || tank.Life.Current != 10, "Empty cell should miss and not hit the tank.");

        Intent frontEmpty = attack.Plan(actor, new GridCell(0, 1));
        bool hitFrontEmpty = attack.Execute(frontEmpty);
        FailIf(hitFrontEmpty || tank.Life.Current != 10, "Front-row empty cell with no one in front should miss.");

        BattleSession.EnemyOccupants.Place(1, 0, null);
        Intent emptyBehind = attack.Plan(actor, new GridCell(1, 0));
        FailIf(emptyBehind.Target != tank, "SimpleAttack on empty (1,0) behind a guarding tank should target the tank.");
        bool hitEmptyBehind = attack.Execute(emptyBehind);
        FailIf(
            !hitEmptyBehind || tank.Life.Current != 3 || archer.Life.Current != 10,
            "SimpleAttack on empty (1,0) behind a guarding tank should damage the tank."
        );
        ResetLife(tank, archer, back);

        archer.Life.Current = 0;
        BattleSession.EnemyOccupants.Place(1, 0, archer);
        Intent deadBehind = attack.Plan(actor, new GridCell(1, 0));
        bool hitDeadBehind = attack.Execute(deadBehind);
        FailIf(
            !hitDeadBehind || tank.Life.Current != 3 || archer.Life.Current != 0,
            "SimpleAttack should hit the guarding tank when the occupant of (1,0) dies."
        );
        archer.Life.Current = 10;
        ResetLife(tank, back);

        BattleSession.EnemyOccupants.Place(1, 0, null);
        BattleSession.EnemyOccupants.Place(1, 1, archer);
        Intent leftBehind = attack.Plan(actor, new GridCell(1, 0));
        bool hitLeftBehind = attack.Execute(leftBehind);
        FailIf(
            !hitLeftBehind || tank.Life.Current != 3 || archer.Life.Current != 10,
            "SimpleAttack should hit the guarding tank when the occupant leaves (1,0)."
        );
        BattleSession.EnemyOccupants.Place(1, 1, null);
        BattleSession.EnemyOccupants.Place(1, 0, archer);
        ResetLife(tank, archer, back);

        Vertical3Attack vertical = MakeAttack<Vertical3Attack>(7);
        Intent pierce = vertical.Plan(actor, new GridCell(1, 0));
        FailIf(
            pierce.Affected.Count != 1 || pierce.Affected[0] != tank,
            "Vertical3 Affected should uniquely redirect to the tank."
        );
        bool hitPierce = vertical.Execute(pierce);
        FailIf(
            !hitPierce
            || tank.Life.Current != 3
            || archer.Life.Current != 10
            || back.Life.Current != 10,
            "Vertical3 should apply main damage once on the tank and skip redirected collateral."
        );
        ResetLife(tank, archer, back);

        BattleSession.EnemyOccupants.Place(1, 0, null);
        Intent emptyPierce = vertical.Plan(actor, new GridCell(1, 0));
        FailIf(
            emptyPierce.Target != tank
            || emptyPierce.Affected.Count != 1
            || emptyPierce.Affected[0] != tank,
            "Vertical3 on empty main behind a guardian should target only the guardian."
        );
        bool hitEmptyPierce = vertical.Execute(emptyPierce);
        FailIf(
            !hitEmptyPierce
            || tank.Life.Current != 3
            || archer.Life.Current != 10
            || back.Life.Current != 10,
            "Vertical3 on empty main behind a guardian should damage the guardian and leave units behind unharmed."
        );
        BattleSession.EnemyOccupants.Place(1, 0, archer);
        ResetLife(tank, archer, back);

        ColumnAttack column = MakeAttack<ColumnAttack>(7);
        Intent columnIntent = column.Plan(actor, new GridCell(2, 0));
        FailIf(columnIntent.Affected.Count != 1 || columnIntent.Affected[0] != tank,
            "ColumnAttack Affected should stay the frontmost living occupant.");
        bool hitFront = column.Execute(columnIntent);
        FailIf(
            !hitFront || tank.Life.Current != 3 || archer.Life.Current != 10,
            "ColumnAttack should still hit the frontmost living occupant."
        );
        ResetLife(tank, archer, back);

        TelegraphedAttack telegraphed = MakeAttack<TelegraphedAttack>(7);
        Intent tracked = telegraphed.Plan(actor, new GridCell(1, 0));
        FailIf(
            !telegraphed.CanExecute(tracked)
            || tracked.Target != tank
            || tracked.Affected.Count != 1
            || tracked.Affected[0] != tank,
            "TelegraphedAttack behind a guarding tank should target the tank."
        );
        bool hitTracked = telegraphed.Execute(tracked);
        FailIf(
            !hitTracked || tank.Life.Current != 3 || archer.Life.Current != 10,
            "TelegraphedAttack behind a guarding tank should damage the tank and leave the archer unharmed."
        );
        ResetLife(tank, archer, back);

        Enemy blocker = MakeEnemy("blocker");
        tank.Guarding = false;
        BattleSession.EnemyOccupants.Place(0, 0, blocker);
        BattleSession.EnemyOccupants.Place(1, 0, tank);
        Intent blocked = telegraphed.Plan(actor, new GridCell(1, 0));
        FailIf(blocked.Affected.Count != 0, "TelegraphedAttack behind a non-guarding blocker should stay illegal.");
        bool hitBlocked = telegraphed.Execute(blocked);
        FailIf(
            hitBlocked || tank.Life.Current != 10 || blocker.Life.Current != 10,
            "TelegraphedAttack should miss behind a non-guarding blocker."
        );
        tank.Guarding = true;
        BattleSession.EnemyOccupants.Place(0, 0, tank);
        BattleSession.EnemyOccupants.Place(1, 0, archer);
        ResetLife(tank, archer, back);

        BurnAttack burn = MakeBurnAttack(4, 2);
        Intent burnIntent = burn.Plan(actor, new GridCell(1, 0));
        bool burned = burn.Execute(burnIntent);
        FailIf(!burned || tank.Life.Current != 10, "BurnAttack should apply no execute damage.");
        FailIf(
            tank.Afflictions.Count != 1
            || tank.Afflictions[0] is not Burn
            || archer.Afflictions.Count != 0,
            "BurnAttack should apply Burn on the guardian only."
        );

        BattleSession.EnemyOccupants.Place(1, 0, null);
        Intent emptyBurn = burn.Plan(actor, new GridCell(1, 0));
        bool burnedEmpty = burn.Execute(emptyBurn);
        FailIf(!burnedEmpty || tank.Life.Current != 10, "BurnAttack on empty (1,0) behind a guarding tank should apply no execute damage.");
        FailIf(
            tank.Afflictions.Count != 1
            || tank.Afflictions[0] is not Burn
            || archer.Afflictions.Count != 0,
            "BurnAttack on empty (1,0) behind a guarding tank should apply Burn to the tank only."
        );
        BattleSession.EnemyOccupants.Place(1, 0, archer);

        BatallionSO allies = AssetDatabase.LoadAssetAtPath<BatallionSO>(
            "Assets/Assets/Batallions/Allies/AllyBatallion.asset"
        );
        BatallionSO enemies = AssetDatabase.LoadAssetAtPath<BatallionSO>(
            "Assets/Assets/Batallions/Enemies/EnemyBatallion.asset"
        );
        FailIf(allies == null || enemies == null, "Guard Brain needs battalion assets.");
        BattleSession.Set(allies, enemies);
        FailIf(
            BattleSession.Enemies == null || BattleSession.Enemies.Characters.Count == 0,
            "Guard Brain needs living enemies."
        );
        foreach (Character enemy in BattleSession.Enemies.Characters) {
            enemy.Actions = new Action[] { new Guard() };
        }

        foreach (Intent intent in Brain.Decide()) {
            FailIf(intent is GuardIntent, "Brain should never plan GuardIntent.");
        }
    }

    static void CheckSummon() {
        CharacterSO skeletonSoldier = AssetDatabase.LoadAssetAtPath<CharacterSO>(
            "Assets/Assets/Enemies/Metin2/skeletonSoldier/SkeletonSoldier.asset"
        );
        FailIf(skeletonSoldier == null, "Summon needs SkeletonSoldier.asset.");
        BatallionSO allies = AssetDatabase.LoadAssetAtPath<BatallionSO>(
            "Assets/Assets/Batallions/Allies/AllyBatallion.asset"
        );
        BatallionSO enemies = AssetDatabase.LoadAssetAtPath<BatallionSO>(
            "Assets/Assets/Batallions/Enemies/EnemyBatallion.asset"
        );
        FailIf(allies == null || enemies == null, "Summon needs battalion assets.");
        BattleSession.Set(allies, enemies);

        Ally actor = MakeAlly("witch");
        Ally partner = MakeAlly("partner");
        Ally corpse = MakeAlly("corpse");
        corpse.Life.Current = 0;
        Summon summon = MakeSummon(SummonMonster.SkeletonSoldier);
        BattleSession.AllyOccupants = Grid3();
        BattleSession.EnemyOccupants = Grid3();
        BattleSession.AllyOccupants.Place(0, 0, actor);
        BattleSession.AllyOccupants.Place(0, 1, partner);
        BattleSession.AllyOccupants.Place(1, 1, corpse);

        Intent planned = summon.Plan(actor, new GridCell(2, 2));
        FailIf(planned is not SummonIntent, "Summon should plan SummonIntent.");
        FailIf(summon.TargetsEnemyGrid(actor), "Ally Summon should not target the enemy grid.");
        FailIf(planned.Target != null, "Summon Target should be null before Execute.");
        FailIf(planned.Affected.Count != 0, "Summon Affected should be empty before Execute.");

        List<GridCell> legal = summon.LegalCells(actor);
        FailIf(
            legal.Contains(new GridCell(0, 0))
            || legal.Contains(new GridCell(0, 1))
            || legal.Contains(new GridCell(1, 1))
            || !legal.Contains(new GridCell(2, 2)),
            "Summon LegalCells should be empty All cells only."
        );

        int rosterBefore = BattleSession.Allies.Characters.Count;
        bool summoned = summon.Execute(planned);
        Character occupant = OccupiedByHelper.Get(
            BattleSession.AllyOccupants.All,
            2,
            2
        );
        FailIf(
            !summoned
            || occupant == null
            || occupant is not Summoned
            || occupant.Id != skeletonSoldier.Id
            || BattleSession.Allies.Characters.Count != rosterBefore + 1
            || !BattleSession.Allies.Characters.Contains(occupant),
            "Summon Execute should Place a Summoned with source.Id on Allies.Characters."
        );
        FailIf(summon.CanExecute(planned), "Summon CanExecute should be false after Place.");
        FailIf(
            planned.Target != occupant || planned.Affected.Count != 1 || planned.Affected[0] != occupant,
            "Summon Target and Affected should be the summoned unit after Place."
        );

        Intent occupied = summon.Plan(actor, new GridCell(0, 1));
        int rosterOccupied = BattleSession.Allies.Characters.Count;
        FailIf(
            summon.CanExecute(occupied) || summon.Execute(occupied)
            || BattleSession.Allies.Characters.Count != rosterOccupied,
            "Summon on an occupied cell should fail and leave the roster unchanged."
        );

        Summon noSource = MakeSummon((SummonMonster)(-1));
        Intent empty = noSource.Plan(actor, new GridCell(2, 1));
        int rosterNull = BattleSession.Allies.Characters.Count;
        FailIf(
            noSource.CanExecute(empty) || noSource.Execute(empty)
            || BattleSession.Allies.Characters.Count != rosterNull,
            "Summon with a null source should fail and leave the roster unchanged."
        );

        actor.Life.Current = 0;
        Intent deadActor = summon.Plan(actor, new GridCell(2, 1));
        int rosterDead = BattleSession.Allies.Characters.Count;
        FailIf(
            summon.CanExecute(deadActor) || summon.Execute(deadActor)
            || BattleSession.Allies.Characters.Count != rosterDead,
            "Dead actor Summon should fail and leave the roster unchanged."
        );
        actor.Life.Current = 10;

        FailIf(
            BattleSession.Enemies == null || BattleSession.Enemies.Characters.Count == 0,
            "Summon Brain needs living enemies."
        );
        foreach (Character enemy in BattleSession.Enemies.Characters) {
            enemy.Actions = new Action[] { MakeSummon(SummonMonster.SkeletonSoldier) };
        }

        foreach (Intent intent in Brain.Decide()) {
            FailIf(intent is SummonIntent, "Brain should never plan SummonIntent.");
        }
    }

    static void CheckDoom() {
        CharacterSO skeletonSoldier = AssetDatabase.LoadAssetAtPath<CharacterSO>(
            "Assets/Assets/Enemies/Metin2/skeletonSoldier/SkeletonSoldier.asset"
        );
        FailIf(skeletonSoldier == null, "Doom needs SkeletonSoldier.asset.");
        BatallionSO allies = AssetDatabase.LoadAssetAtPath<BatallionSO>(
            "Assets/Assets/Batallions/Allies/AllyBatallion.asset"
        );
        BatallionSO enemies = AssetDatabase.LoadAssetAtPath<BatallionSO>(
            "Assets/Assets/Batallions/Enemies/EnemyBatallion.asset"
        );
        FailIf(allies == null || enemies == null, "Doom needs battalion assets.");
        BattleSession.Set(allies, enemies);

        Ally actor = MakeAlly("witch");
        Summon summon = MakeSummon(SummonMonster.SkeletonSoldier);
        FailIf(summon.Turns != 3, "Summon Turns should default to 3.");
        BattleSession.AllyOccupants = Grid3();
        BattleSession.EnemyOccupants = Grid3();
        BattleSession.AllyOccupants.Place(0, 0, actor);

        Intent planned = summon.Plan(actor, new GridCell(2, 2));
        bool summoned = summon.Execute(planned);
        Character occupant = OccupiedByHelper.Get(
            BattleSession.AllyOccupants.All,
            2,
            2
        );
        FailIf(
            !summoned
            || occupant is not Summoned
            || occupant.Afflictions.Count != 1
            || occupant.Afflictions[0] is not Doom spawnDoom
            || spawnDoom.Turns != 3
            || occupant.Life.Current != occupant.Life.MaxValue,
            "Summon Execute should Place a Summoned with Doom Turns 3 and not tick that frame."
        );

        int life = occupant.Life.Current;
        occupant.TickAfflictions(AfflictionTick.PostBattle);
        FailIf(
            !occupant.IsAlive
            || occupant.Life.Current != life
            || occupant.Afflictions.Count != 1
            || occupant.Afflictions[0] is not Doom { Turns: 3 },
            "First PostBattle after summon should skip Doom tick."
        );

        occupant.TickAfflictions(AfflictionTick.PostBattle);
        occupant.TickAfflictions(AfflictionTick.PostBattle);
        FailIf(
            !occupant.IsAlive
            || occupant.Life.Current != life
            || occupant.Afflictions.Count != 1
            || occupant.Afflictions[0] is not Doom midDoom
            || midDoom.Turns != 1,
            "Doom PostBattle ticks 2 and 3 should leave the summoned unit alive with unchanged life."
        );

        occupant.TickAfflictions(AfflictionTick.PostBattle);
        FailIf(occupant.IsAlive || occupant.Afflictions.Count != 0, "Doom tick 3 should kill.");
        BattleSession.RegisterDeathsFromOccupancy();

        Enemy refresh = MakeEnemy("refreshDoom");
        refresh.ApplyAffliction(new Doom { Turns = 2 });
        refresh.ApplyAffliction(new Doom { Turns = 7 });
        FailIf(
            refresh.Afflictions.Count != 1
            || refresh.Afflictions[0] is not Doom refreshedDoom
            || refreshedDoom.Turns != 7
            || refresh.Life.Current != 10,
            "Same-type Doom should refresh Turns."
        );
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

    static Summon MakeSummon(SummonMonster monster, int turns = 3) {
        Summon summon = new Summon();
        JsonUtility.FromJsonOverwrite($"{{\"monster\":{(int)monster},\"turns\":{turns}}}", summon);
        return summon;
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
        occupancy.Place(0, 0, front);
        occupancy.Place(1, 0, mid);
        occupancy.Place(2, 0, back);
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
