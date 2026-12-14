namespace CCDailyGoal;

public sealed class DailyGoal
{
    public Plan? Deadline { get; set; }
    public int Target { get; set; } = 10;
    public int Count { get; set; }
    public int Day { get; set; }

    public bool Refresh(DateOnly today)
    {
        if (Day == today.DayNumber) return false;
        Day = today.DayNumber;
        Count = 0;
        if (Deadline != null) Deadline.StartOfDay = Deadline.Current;
        return true;
    }

    public (bool Met, string Status) Progress() => Count >= Target
        ? (true, $"Goal met  |  +{Count - Target} extra")
        : (false, $"{Target - Count} remaining");
}

internal sealed class MatchTracker
{
    private bool counted;

    public void EnterTerritory() => counted = false;

    public bool Complete(uint territory, bool spectator, DailyGoal goal, DateOnly today)
    {
        if (counted || spectator || territory is not
            (1032 or 1033 or 1034 or 1058 or 1059 or 1060 or 1116 or 1117
             or 1138 or 1139 or 1293 or 1294 or 1357 or 1358)) return false;

        goal.Refresh(today);
        goal.Count++;
        if (goal.Deadline is { AchievementId: 0, Current: int current } plan && current < int.MaxValue)
            plan.Update(current + 1);
        counted = true;
        return true;
    }
}
