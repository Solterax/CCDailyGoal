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
            var searchChanged = ImGui.InputTextWithHint("##find", "Find an achievement or title", ref filter, 100);
            var query = filter.Trim();
            var dates = new Dictionary<uint, int>();
            var error = "";
            if (ImGui.BeginChild("##options", new Vector2(0, -ImGui.GetFrameHeightWithSpacing() * 2.5f)))
            {
                if (focusManager || searchChanged) ImGui.SetScrollY(0);
                foreach (var item in Choice.Options.OrderByDescending(c => c.Id == editFirst)
                    .ThenByDescending(c => goal.FindPlan(c.Id) != null))
                {
                    var title = RewardName(item.Id);
                    if (title == "No title reward") title = "";
                    if (!item.Name.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                        !title.Contains(query, StringComparison.OrdinalIgnoreCase)) continue;
                    ImGui.PushID((int)item.Id);
                    var selected = draftDates.ContainsKey(item.Id);
                    if (ImGui.Checkbox(item.Name, ref selected))
                    {
                        if (selected) draftDates[item.Id] = DateOnly.FromDayNumber(goal.Day + 29).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                        else draftDates.Remove(item.Id);
                    }
                    if (title.Length > 0)
                    {
                        var suffix = "- " + title;
                        var indent = ImGui.GetFrameHeight() + ImGui.GetStyle().ItemInnerSpacing.X;
                        var inline = ImGui.GetItemRectMax().X + ImGui.GetStyle().ItemInnerSpacing.X +
                            ImGui.CalcTextSize(suffix).X <= ImGui.GetCursorScreenPos().X + ImGui.GetContentRegionAvail().X;
                        if (inline) ImGui.SameLine(0, ImGui.GetStyle().ItemInnerSpacing.X);
                        else ImGui.Indent(indent);
                        ImGui.PushTextWrapPos(0);
                        ImGui.TextColored(Gold, inline ? suffix : title);
                        ImGui.PopTextWrapPos();
                        if (!inline) ImGui.Unindent(indent);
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
