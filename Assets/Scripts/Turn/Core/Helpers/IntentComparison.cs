public static class IntentComparison
{
    public static int Compare(Intent left, Intent right)
    {
        int speed = right.Actor.Speed.CompareTo(left.Actor.Speed);
        if (speed != 0)
        {
            return speed;
        }

        if (left.IsEnemy != right.IsEnemy)
        {
            return left.IsEnemy ? 1 : -1;
        }

        return left.Order.CompareTo(right.Order);
    }
}
