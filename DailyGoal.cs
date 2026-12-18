namespace CCDailyGoal;

public sealed class MatchEntry
{
    public DateTime Finished { get; set; }
    public uint Territory { get; set; }
    public string RoleName { get; set; } = "";
    public bool? Victory { get; set; }
    public int Kills { get; set; }
    public int Assists { get; set; }
    public int Seconds { get; set; }
}

public sealed class DailyGoal
{
    // Keep the selected plan at the original config key for existing characters.
    public Plan? Deadline { get; set; }
    public List<Plan> OtherPlans { get; set; } = new();

    internal Plan? FindPlan(uint id) => Deadline?.AchievementId == id
        ? Deadline : OtherPlans.Find(p => p.AchievementId == id);

    internal bool IsCompleted(uint id, HashSet<uint> unlocked)
    {
        if (id == 0) return false;
        if (unlocked.Contains(id)) return true;
        var plan = FindPlan(id);
        return plan != null && plan.Current >= plan.Total;
    }

    internal List<Plan> OrderedPlans()
    {
        var list = new List<Plan>(OtherPlans);
        if (Deadline != null) list.Add(Deadline);
        list.Sort((a, b) =>
        {
            var completed = (a.Current >= a.Total).CompareTo(b.Current >= b.Total);
            return completed != 0 ? completed : Choice.Index(a.AchievementId).CompareTo(Choice.Index(b.AchievementId));
        });
        return list;
    }

    internal void SelectPlan(Plan selected)
    {
        if (selected == Deadline || !OtherPlans.Remove(selected)) return;
        if (Deadline != null) OtherPlans.Add(Deadline);
        Deadline = selected;
    }

    internal void ApplyGoals(Dictionary<uint, int> dates, int total, int current)
    {
        var keep = new List<Plan>();
        foreach (var item in Choice.Options)
        {
            if (!dates.TryGetValue(item.Id, out var end)) continue;
            var plan = FindPlan(item.Id) ?? new Plan { AchievementId = item.Id };
            plan.EndDay = end;
            plan.Total = item.Id == 0 ? total : item.Total;
            if (item.Id == 0 && current != plan.Current)
            {
                plan.StartOfDay = Math.Max(0, current - Count);
                plan.Update(current);
            }
            keep.Add(plan);
        }
        var selected = Deadline != null && keep.Contains(Deadline) ? Deadline
            : keep.FirstOrDefault(p => !(p.Current >= p.Total)) ?? keep.FirstOrDefault();
        Deadline = selected;
        if (selected != null) keep.Remove(selected);
        OtherPlans = keep;
    }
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

    // The active plan can change repeatedly without losing earlier game readings.
    public Dictionary<uint, int> AchievementStarts { get; set; } = new();

    internal int EarnedToday(Choice item)
    {
        var role = Performance.RequiredRole(item.Id);
        if (role != Role.None) return Wins.GetValueOrDefault(role.ToString());
        if (item.Id == 0) return Count;
        if (item.Unit == "KOs") return Kills;
        if (item.Unit == "assists") return Assists;
        if (item.Unit == "wins") return Wins.Values.Sum();
        if (item.Unit != "matches") return 0;

        // Played today includes custom matches, which award no achievement credit.
        var earned = Count;
        for (int i = History.Count - 1; i >= 0; i--)
        {
            var match = History[i];
            if (DateOnly.FromDateTime(match.Finished).DayNumber != Day) break;
            if (!MatchTracker.Eligible(match.Territory)) earned--;
        }
        return Math.Max(0, earned);
    }

    internal void SyncAchievement(Plan plan, int value)
    {
        var id = plan.AchievementId;
        if (!AchievementStarts.TryGetValue(id, out var start))
        {
            var item = Array.Find(Choice.Options, x => x.Id == id);
            var prior = Math.Max(0, value - (item == null ? 0 : EarnedToday(item)));
            start = Math.Min(plan.StartOfDay ?? value, prior);
            AchievementStarts[id] = start;
        }
        plan.StartOfDay = start;
        plan.Update(value);
    }

    public int Day { get; set; }
    public int ThroughYesterday { get; set; }
    internal int Streak => ThroughYesterday + (Count >= Target ? 1 : 0);
    public List<MatchEntry> History { get; set; } = new();
    internal const int HistoryLimit = 500;

    public bool Refresh(DateOnly today)
    {
        if (Day == today.DayNumber) return false;
        ThroughYesterday = Day > 0 && today.DayNumber == Day + 1 && Count >= Target ? Streak : 0;
        Day = today.DayNumber;
        Count = Kills = Assists = 0;
        Wins.Clear();
        AchievementStarts.Clear();
        Today = new();
        if (Deadline != null) Deadline.StartOfDay = Deadline.Current;
        foreach (var plan in OtherPlans) plan.StartOfDay = plan.Current;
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
    private MatchEntry? entry;
    public void EnterTerritory()
    {
        counted = scored = false;
        entry = null;
    }

    internal static bool Eligible(uint territory) =>
        territory is 1032 or 1033 or 1034 or 1116 or 1138 or 1293 or 1357;

    internal bool Record(uint territory, Score score, DailyGoal goal, DateOnly day)
    {
        if (scored || !Eligible(territory) || score.Role == Role.None) return false;
        Complete(territory, false, goal, day);
        if (entry == null || entry.Territory != territory || goal.History.LastOrDefault() != entry) return false;
        entry.RoleName = Score.Label(score.Role);
        entry.Victory = score.Victory;
        entry.Kills = score.Kills;
        entry.Assists = score.Assists;
        entry.Seconds = score.Seconds;
        scored = true;
        if (DateOnly.FromDateTime(entry.Finished) != day)
        {
            // A delayed scoreboard can enrich yesterday without changing today.
            goal.Overall.Add(score);
            AddRoleSample(goal, score);
            return true;
        }
        goal.Kills += score.Kills;
        goal.Assists += score.Assists;
        var key = score.Role.ToString();
        goal.Overall.Add(score);
        goal.Today.Add(score);
        AddRoleSample(goal, score);
        if (score.Victory) goal.Wins[key] = goal.Wins.GetValueOrDefault(key) + 1;
        return true;
    }

    private static void AddRoleSample(DailyGoal goal, Score score)
    {
        var key = score.Role.ToString();
        if (!goal.ByRole.TryGetValue(key, out var sample))
            goal.ByRole[key] = sample = new();
        sample.Add(score);
    }

    public bool Complete(uint territory, bool spectator, DailyGoal goal, DateOnly today)
    {
        if (counted || spectator || territory is not
            (1032 or 1033 or 1034 or 1058 or 1059 or 1060 or 1116 or 1117
             or 1138 or 1139 or 1293 or 1294 or 1357 or 1358)) return false;

        goal.Refresh(today);
        goal.Count++;
        if (goal.FindPlan(0) is { Current: int current } plan && current < int.MaxValue)
            plan.Update(current + 1);
        entry = new MatchEntry { Territory = territory, Finished = today.ToDateTime(TimeOnly.FromDateTime(DateTime.Now)) };
        goal.History.Add(entry);
        if (goal.History.Count > DailyGoal.HistoryLimit) goal.History.RemoveAt(0);
        counted = true;
        return true;
    }
}
