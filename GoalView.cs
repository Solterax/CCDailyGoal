using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace CCDailyGoal;

public sealed partial class Plugin
{
    private void DrawSwitcher(DailyGoal goal, Plan plan)
    {
        Divider();
        if (ordered.Count == 0 || !ordered.Contains(plan)) ordered = goal.OrderedPlans();
        var index = ordered.IndexOf(plan);
        Pair("ACHIEVEMENT", $"{index + 1} / {ordered.Count}", Muted, Muted);
        var full = Width;
        var gap = ImGui.GetStyle().ItemSpacing.X;
        var side = ImGui.GetFrameHeight();
        ImGui.PushStyleColor(ImGuiCol.Text, Colours[Tone.Controls]);
        ImGui.BeginDisabled(ordered.Count < 2);
        if (ImGui.ArrowButton("##previous", ImGuiDir.Left))
            SwitchGoal(goal, ordered[(index + ordered.Count - 1) % ordered.Count]);
        ImGui.EndDisabled();
        ImGui.SameLine();
        ImGui.SetNextItemWidth(full - 2 * (gap + side));
        var n = Choice.Index(plan.AchievementId);
        if (ImGui.BeginCombo("##tracked", n < 0 ? "Goal" : Choice.Options[n].Name))
        {
            foreach (var other in ordered)
            {
                var idx = Choice.Index(other.AchievementId);
                if (idx < 0) continue;
                var date = DateOnly.FromDayNumber(other.EndDay);
                var done = other.Current >= other.Total || unlocked.Contains(other.AchievementId);
                var suffix = done ? "Completed" : date.ToString("dd MMM yyyy");
                if (done) ImGui.PushStyleColor(ImGuiCol.Text, Good);
                if (ImGui.Selectable($"{Choice.Options[idx].Name}  |  {suffix}", other == plan))
                    SwitchGoal(goal, other);
                if (done) ImGui.PopStyleColor();
            }
            ImGui.EndCombo();
        }
        ImGui.SameLine();
        ImGui.BeginDisabled(ordered.Count < 2);
        if (ImGui.ArrowButton("##next", ImGuiDir.Right))
            SwitchGoal(goal, ordered[(index + 1) % ordered.Count]);
        ImGui.EndDisabled();
        ImGui.PopStyleColor();
        DrawGoal(goal, goal.Deadline!);
    }

    private void DrawGoal(DailyGoal goal, Plan plan)
    {
        var key = plan.AchievementId;
        var index = Choice.Index(key);
        if (index < 0) return;
        var item = Choice.Options[index];
        if (key != 0)
        {
            var name = RewardName(key);
            if (name != "No title reward")
            {
                var d = ImGui.GetWindowDrawList();
                var a = ImGui.GetCursorScreenPos();
                var s = Unit;
                var c = ImGui.GetColorU32(Gold);
                Vector2 P(float x, float y) => a + new Vector2(x, y) * s;
                d.AddTriangleFilled(P(.04f,.29f), P(.19f,.72f), P(.62f,.72f), c);
                d.AddTriangleFilled(P(.17f,.72f), P(.5f,.09f), P(.83f,.72f), c);
                d.AddTriangleFilled(P(.38f,.72f), P(.81f,.72f), P(.96f,.29f), c);
                d.AddRectFilled(P(.18f,.79f), P(.82f,.89f), c);
                ImGui.Dummy(new Vector2(s));
                ImGui.SameLine();
            }
            ImGui.PushTextWrapPos(0);
            ImGui.TextColored(Gold, name);
            ImGui.PopTextWrapPos();
            ImGui.Spacing();
        }
        var earned = goal.EarnedToday(item);
        if (plan.Current is int value)
        {
            var progress = plan.Calculate(goal.Day);
            var pct = Math.Min(100d, value * 100d / plan.Total);
            Pair($"{value:N0} / {plan.Total:N0} {item.Unit}", $"{pct:F1}%", Ink, Muted);
            Bar(value, plan.Total);
            var remaining = progress.Left == 0 ? (key == 0 ? $"Complete  +{value - plan.Total:N0} extra" : "Completed") : $"{progress.Left:N0} left";
            var days = progress.Days switch { 0 => "Deadline passed", 1 => "Ends today", _ => $"{progress.Days:N0} days left" };
            Pair(remaining, days, progress.Left == 0 ? Good : Muted, Muted);
            ImGui.Spacing();
            var start = plan.StartOfDay ?? value;
            earned = Math.Max(earned, value - start);
            var quota = progress.Days > 0 ? (int)Math.Ceiling(Math.Max(0, plan.Total - start) / (double)progress.Days) : 0;
            if (quota > 0)
            {
                var left = progress.TodayLeft;
                Pair($"Today   {earned:N0} / {quota:N0}", left > 0 ? $"{left:N0} more" : "On pace", Ink, left > 0 ? Bad : Good);
                var time = goal.Sample(key)?.Forecast(left, item.Unit);
                ImGui.TextDisabled(left == 0 ? "Today's goal reached" : time is { } t
                    ? $"About {t.Duration} of play left today" : "Waiting for a play time estimate");
            }
            else ImGui.TextUnformatted($"Today   {earned:N0} {item.Unit}");
        }
        else Pair($"Today   {earned:N0} {item.Unit}", "Awaiting progress", Ink, Muted);
        ImGui.Spacing();
        ImGui.AlignTextToFramePadding();
        ImGui.TextDisabled("Target date");
        var dateText = DateOnly.FromDayNumber(plan.EndDay).ToString("dd MMM yyyy");
        var dateWidth = ImGui.CalcTextSize(dateText).X + ImGui.GetStyle().FramePadding.X * 2 + Unit * 1.4f;
        Right(dateWidth);
        var pos = ImGui.GetCursorScreenPos();
        if (ImGui.Button("##editDate", new Vector2(dateWidth, ImGui.GetFrameHeight()))) OpenManager(goal);
        var dl = ImGui.GetWindowDrawList();
        var textPos = pos + ImGui.GetStyle().FramePadding;
        dl.AddText(textPos, ImGui.GetColorU32(Colours[Tone.Controls]), dateText);
        var corner = textPos + new Vector2(dateWidth - ImGui.GetStyle().FramePadding.X * 2 - Unit * .83f, Unit * .18f);
        var cal = ImGui.GetColorU32(Muted);
        dl.AddRect(corner, corner + new Vector2(.8f, .72f) * Unit, cal, 1);
        dl.AddLine(corner + new Vector2(0, .22f) * Unit, corner + new Vector2(.8f, .22f) * Unit, cal);
        for (int i = 0; i < 2; i++)
        {
            var x = .18f + i * .44f;
            dl.AddLine(corner + new Vector2(x, -.12f) * Unit, corner + new Vector2(x, .12f) * Unit, cal, 1.5f);
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Edit target date");
        if (key == 0) return;
        var sync = status.GetValueOrDefault(key, "");
        if (details || sync is "Sync unavailable" or "Waiting for achievement window")
        {
            if (Button("Refresh", true)) RequestFirst(key);
            if (sync.Length > 0) { ImGui.SameLine(); ImGui.TextDisabled(sync); }
        }
    }

    private bool ToolIcon(bool gear)
    {
        var size = ImGui.GetFrameHeight();
        var origin = ImGui.GetCursorScreenPos();
        var hit = ImGui.InvisibleButton(gear ? "##settings" : "##history", new Vector2(size));
        var hover = ImGui.IsItemHovered();
        if (hover) ImGui.SetTooltip(gear ? "Settings" : "Match history");
        var d = ImGui.GetWindowDrawList();
        var mid = origin + new Vector2(size / 2);
        var col = ImGui.GetColorU32(hover ? Ink : Muted);
        var line = MathF.Max(1.3f, size * .055f);
        d.AddCircle(mid, size * (gear ? .20f : .26f), col, 24, line);
        if (gear)
        {
            d.AddCircleFilled(mid, size * .066f, col);
            for (var i = 0; i < 8; i++)
            {
                var dir = new Vector2(MathF.Cos(i * MathF.PI / 4), MathF.Sin(i * MathF.PI / 4)) * size;
                d.AddLine(mid + dir * .18f, mid + dir * .29f, col, line * 1.65f);
            }
        }
        else
        {
            d.AddLine(mid, mid - new Vector2(0, size * .17f), col, line);
            d.AddLine(mid, mid + new Vector2(size * .12f, size * .07f), col, line);
        }
        return hit;
    }

    private void Footer(DailyGoal goal)
    {
        if (Button($"Manage goals ({ordered.Count})"))
        {
            if (managing) managing = false;
            else OpenManager(goal);
        }
        ImGui.SameLine();
        if (ToolIcon(true))
        {
            if (settings) settings = false;
            else Open();
        }
        ImGui.SameLine();
        if (ToolIcon(false)) ToggleHistory();
        var stats = goal.Overall;
        var secs = (long)Math.Round(stats.Average);
        var text = stats.Timed == 0 ? "Match stats" : $"Avg {secs / 60}:{secs % 60:00}  ·  {stats.WinRate:0.#%} wins";
        Right(ImGui.CalcTextSize(text).X);
        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(details ? Ink : Muted, text);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(details ? "Hide details" : "Show averages, estimates and refresh");
        if (ImGui.IsItemClicked()) details = !details;
    }
}
