using System.Globalization;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace CCDailyGoal;

public sealed partial class Plugin
{
    private bool managing, focusManager;
    private readonly Dictionary<uint, string> draftDates = new();
    private int total, current, startingTotal;
    private string filter = "";
    private uint? editFirst;

    private void SwitchGoal(DailyGoal goal, Plan selected)
    {
        if (selected == goal.Deadline) return;
        goal.SelectPlan(selected);
        pi.SavePluginConfig(config);
        if (selected.Current == null || status.ContainsKey(selected.AchievementId))
            RequestFirst(selected.AchievementId);
    }

    private void DrawSwitcher(DailyGoal goal, Plan plan)
    {
        ImGui.Separator();
        if (ordered.Count == 0 || !ordered.Contains(plan)) ordered = goal.OrderedPlans();
        var index = ordered.IndexOf(plan);
        var size = ImGui.GetFontSize();
        if (ordered.Count > 1)
        {
            ImGui.TextDisabled($"Achievement  {index + 1} / {ordered.Count}");
            if (ImGui.ArrowButton("##previous", ImGuiDir.Left))
                SwitchGoal(goal, ordered[(index + ordered.Count - 1) % ordered.Count]);
            ImGui.SameLine();
            ImGui.SetNextItemWidth(size * 15);
            var choiceIndex = Choice.Index(plan.AchievementId);
            if (ImGui.BeginCombo("##tracked", choiceIndex < 0 ? "Goal" : Choice.Options[choiceIndex].Name))
            {
                foreach (var other in ordered)
                {
                    var n = Choice.Index(other.AchievementId);
                    if (n < 0) continue;
                    var date = DateOnly.FromDayNumber(other.EndDay);
                    var suffix = other.Current >= other.Total ? "Complete" : date.ToString("dd MMM yyyy");
                    if (ImGui.Selectable($"{Choice.Options[n].Name}  |  {suffix}", other == plan))
                        SwitchGoal(goal, other);
                }
                ImGui.EndCombo();
            }
            ImGui.SameLine();
            if (ImGui.ArrowButton("##next", ImGuiDir.Right))
                SwitchGoal(goal, ordered[(index + 1) % ordered.Count]);
        }
        else
        {
            var i = Choice.Index(plan.AchievementId);
            if (i >= 0) ImGui.TextUnformatted(Choice.Options[i].Name);
        }
        DrawPlan(goal.Deadline!, goal);
    }

    private void ManageButton(DailyGoal goal)
    {
        if (ImGui.SmallButton($"Manage goals ({ordered.Count})")) OpenManager(goal);
    }

    private void OpenManager(DailyGoal goal)
    {
        if (managing) { focusManager = true; return; }
        managing = focusManager = true;
        filter = "";
        draftDates.Clear();
        foreach (var plan in goal.OrderedPlans())
            draftDates[plan.AchievementId] = DateOnly.FromDayNumber(plan.EndDay).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        editFirst = goal.Deadline?.AchievementId;
        var custom = goal.FindPlan(0);
        total = custom?.Total ?? 1000;
        startingTotal = current = custom?.Current ?? goal.Count;
    }

    private void DrawManager(DailyGoal goal)
    {
        if (focusManager) ImGui.SetNextWindowFocus();
        var size = ImGui.GetFontSize();
        ImGui.SetNextWindowSize(new Vector2(size * 34, size * 29), ImGuiCond.FirstUseEver);
        var show = ImGui.Begin("CC Daily Goal | Manage goals", ref managing, ImGuiWindowFlags.NoCollapse);
        try
        {
            if (!show) return;
            var live = goal.FindPlan(0)?.Current ?? goal.Count;
            if (startingTotal != live)
            {
                if (current == startingTotal) current = live;
                startingTotal = live;
            }
            ImGui.TextUnformatted($"{draftDates.Count} selected  |  End dates (YYYY-MM-DD)");
            ImGui.SetNextItemWidth(-1);
            ImGui.InputTextWithHint("##find", "Find an achievement", ref filter, 100);
            var dates = new Dictionary<uint, int>();
            var error = "";
            if (ImGui.BeginChild("##options", new Vector2(0, -ImGui.GetFrameHeightWithSpacing() * 2.5f)))
            {
                if (focusManager) ImGui.SetScrollY(0);
                foreach (var item in Choice.Options.OrderByDescending(c => c.Id == editFirst)
                    .ThenByDescending(c => goal.FindPlan(c.Id) != null))
                {
                    if (!item.Name.Contains(filter.Trim(), StringComparison.OrdinalIgnoreCase)) continue;
                    ImGui.PushID((int)item.Id);
                    var selected = draftDates.ContainsKey(item.Id);
                    if (ImGui.Checkbox(item.Name, ref selected))
                    {
                        if (selected) draftDates[item.Id] = DateOnly.FromDayNumber(goal.Day + 29).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                        else draftDates.Remove(item.Id);
                    }
                    if (selected)
                    {
                        ImGui.Indent();
                        var date = draftDates[item.Id];
                        ImGui.SetNextItemWidth(size * 8);
                        if (ImGui.InputText("##date", ref date, 16)) draftDates[item.Id] = date;
                        if (item.Id == 0)
                        {
                            ImGui.SetNextItemWidth(size * 9);
                            ImGui.InputInt("Total target", ref total);
                            ImGui.SetNextItemWidth(size * 9);
                            ImGui.InputInt("Already played", ref current);
                            ImGui.TextDisabled("Include today's matches in this total.");
                        }
                        else
                        {
                            ImGui.SameLine();
                            ImGui.TextUnformatted($"{item.Total:N0} {item.Unit}");
                            DrawReward(item.Id);
                        }
                        ImGui.Unindent();
                    }
                    ImGui.PopID();
                }
            }
            ImGui.EndChild();
            focusManager = false;
            foreach (var (id, value) in draftDates)
            {
                if (!DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var end) ||
                    (end.DayNumber < goal.Day && end.DayNumber != goal.FindPlan(id)?.EndDay))
                {
                    error = $"Check date for {Choice.Options[Choice.Index(id)].Name}";
                    break;
                }
                dates[id] = end.DayNumber;
            }
            if (dates.ContainsKey(0) && (total < 1 || current < 0)) error = "Check your custom match totals.";
            ImGui.TextUnformatted(error.Length > 0 ? error : dates.Count == 0 ? "Saving will stop tracking all goals." : "Each selected goal updates in the background.");
            ImGui.BeginDisabled(error.Length > 0);
            if (ImGui.Button("Save goals"))
            {
                goal.ApplyGoals(dates, total, current);
                if (pending != null && pending != goal.FindPlan(pending.AchievementId)) pending = null;
                due.Clear();
                status.Clear();
                Schedule(0);
                pi.SavePluginConfig(config);
                managing = false;
            }
            ImGui.EndDisabled();
            ImGui.SameLine();
            if (ImGui.Button("Cancel")) managing = false;
            ImGui.SameLine();
            ImGui.TextDisabled(VersionLabel);
        }
        finally { ImGui.End(); }
    }
}
