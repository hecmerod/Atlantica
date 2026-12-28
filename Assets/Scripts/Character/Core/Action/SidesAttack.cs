using System;
using System.Collections.Generic;

[Serializable]
public class SidesAttack : Attack
{
    public override AttackRange Range => AttackRange.Sides;

    protected override string DefaultNameKey => "SidesAttack";

    public override bool Execute(Intent intent)
    {
        if (!base.Execute(intent)) return false;

        Occupancy occupancy = BattleSession.Occupants(intent.Actor.Side().Opposite());
        Character[,] occupants = occupancy.Living;

        List<(Character Character, int Distance)> collateral = AttackResolver.CollateralHits(
            Range, intent.Cell, occupants);

        List<Character> damaged = new List<Character>();
        if (intent.Target != null)
        {
            damaged.Add(intent.Target);
        }

        foreach ((Character character, int _) in collateral)
        {
            Character hit = GuardHelper.Redirect(character, occupancy, BattleSession.Intents);
            if (hit == null || damaged.Contains(hit))
            {
                continue;
            }

            hit.ReceiveDamage(Damage);
            damaged.Add(hit);
        }

        return true;
    }
}