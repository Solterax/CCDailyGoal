using CCDailyGoal;
using System.Text.Json;

int checks = 0;
void Check(bool ok)
{
    if (!ok) throw new Exception($"Failed check {checks + 1}");
    checks++;
}
var day = new DateOnly(2026, 12, 31);
var goal = new DailyGoal {Target = 2};
var tracker = new MatchTracker();
Check(goal.Refresh(day));
Check(!tracker.Complete(791, false, goal, day));
Check(!tracker.Complete(1058, true, goal, day));
Check(tracker.Complete(1032, false, goal, day));
Check(goal.Progress() == (false, "1 remaining"));
Check(!tracker.Complete(1032, false, goal, day));
tracker.EnterTerritory();
Check(tracker.Complete(1032, false, goal, day));
Check(goal.Progress() == (true, "Goal met  |  +0 extra"));
tracker.EnterTerritory();
Check(tracker.Complete(1358, false, goal, day));
Check(goal.Progress() == (true, "Goal met  |  +1 extra"));
var saved = JsonSerializer.Deserialize<DailyGoal>(JsonSerializer.Serialize(goal));
Check(!saved.Refresh(day) && saved.Count == 3);
Check(saved.Refresh(day.AddDays(1)) && saved.Count == 0 && saved.Target == 2);
tracker.EnterTerritory();
Check(tracker.Complete(1357, false, goal, day.AddDays(1)) && goal.Count == 1);
Console.WriteLine($"{checks} checks passed.");
