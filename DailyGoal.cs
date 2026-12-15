namespace CCDailyGoal;

public sealed class DailyGoal
{
    public Plan? Deadline { get; set; }
    public int Target { get; set; } = 10;
    public int Count { get; set; }
    public int Kills { get; set; }
    public int Assists { get; set; }
    public Dictionary<string, int> Wins { get; set; } = new();
    public Performance Overall { get; set; } = new();
    public Performance Today { get; set; } = new();
    public Dictionary<string, Performance> ByRole { get; set; } = new();

    internal Performance? Sample(uint achievement)
    {
        var role = Performance.RequiredRole(achievement);
        return role == Role.None ? Overall : ByRole.GetValueOrDefault(role.ToString());
    }

    public int Day { get; set; }

    public bool Refresh(DateOnly today)
    {
        if (Day == today.DayNumber) return false;
        Day = today.DayNumber;
        Count = Kills = Assists = 0;
        Wins.Clear();
        Today = new();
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

    private bool scored;
    private int matchDay;
    public void EnterTerritory() => counted = scored = false;

    internal static bool Eligible(uint territory) =>
        territory is 1032 or 1033 or 1034 or 1116 or 1138 or 1293 or 1357;

    internal bool Record(uint territory, Score score, DailyGoal goal, DateOnly day)
    {
        if (scored || !Eligible(territory) || score.Role == Role.None) return false;
        Complete(territory, false, goal, day);
        // Never credit a late result to the next day.
        if (matchDay != day.DayNumber) return false;
        goal.Kills += score.Kills;
        goal.Assists += score.Assists;
        var key = score.Role.ToString();
        goal.Overall.Add(score);
        goal.Today.Add(score);
        if (!goal.ByRole.TryGetValue(key, out var sample))
            goal.ByRole[key] = sample = new();
        sample.Add(score);
        if (score.Victory) goal.Wins[key] = goal.Wins.GetValueOrDefault(key) + 1;
        scored = true;
        return true;
    }

    public bool Complete(uint territory, bool spectator, DailyGoal goal, DateOnly today)
    {
        if (counted || spectator || territory is not
            (1032 or 1033 or 1034 or 1058 or 1059 or 1060 or 1116 or 1117
             or 1138 or 1139 or 1293 or 1294 or 1357 or 1358)) return false;

        goal.Refresh(today);
        goal.Count++;
        if (goal.Deadline is { AchievementId: 0, Current: int current } plan && current < int.MaxValue)
            plan.Update(current + 1);
        matchDay = today.DayNumber;
        counted = true;
        return true;
    }
}
