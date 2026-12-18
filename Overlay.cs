using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace CCDailyGoal;

public sealed partial class Plugin
{
    private bool details;
    private static readonly Vector4 Gold = new(1f, .84f, .50f, 1);
    private static readonly Vector4 Ink = new(.94f, .95f, .98f, 1);
    private static readonly Vector4 Muted = new(.70f, .76f, .83f, 1);
    private static readonly Vector4 Good = new(.46f, .90f, .65f, 1);
    private static readonly Vector4 Bad = new(1f, .53f, .52f, 1);
    private static readonly Vector4 Surface = new(.098f, .118f, .15f, 1);
    private static readonly Vector4 Control = new(.19f, .24f, .31f, 1);
    private static readonly Vector4 Hover = new(.25f, .36f, .49f, 1);
    private static readonly Vector4 Blue = new(.16f, .30f, .47f, 1);

    private static readonly (ImGuiCol Key, Vector4 Value)[] Palette =
    [
        (ImGuiCol.WindowBg, Surface), (ImGuiCol.PopupBg, Surface),
        (ImGuiCol.TitleBg, Blue), (ImGuiCol.TitleBgActive, Blue), (ImGuiCol.TitleBgCollapsed, Blue),
        (ImGuiCol.Text, Ink), (ImGuiCol.TextDisabled, Muted),
        (ImGuiCol.Button, Control), (ImGuiCol.ButtonHovered, Hover), (ImGuiCol.ButtonActive, Blue),
        (ImGuiCol.FrameBg, Control), (ImGuiCol.FrameBgHovered, Hover), (ImGuiCol.FrameBgActive, Blue),
        (ImGuiCol.Header, Blue), (ImGuiCol.HeaderHovered, Hover), (ImGuiCol.HeaderActive, Blue),
        (ImGuiCol.Border, new(.26f,.30f,.36f,1)), (ImGuiCol.Separator, new(.26f,.30f,.36f,1))
    ];

    private static float Unit => ImGui.GetFontSize();
    private static float Width => ImGui.GetContentRegionAvail().X;
    private static void Right(float width)
    {
        if (ImGui.GetItemRectMax().X + ImGui.GetStyle().ItemSpacing.X <= ImGui.GetCursorScreenPos().X + Width - width)
            ImGui.SameLine();
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Math.Max(0, Width - width));
    }

    private static void Pair(string left, string right, Vector4 a, Vector4 b)
    {
        ImGui.TextColored(a, left);
        Right(ImGui.CalcTextSize(right).X);
        ImGui.TextColored(b, right);
    }

    private static void Bar(int current, int target)
    {
        var (fraction, color) = GoalBar.Style(current, target);
        var pos = ImGui.GetCursorScreenPos();
        var size = new Vector2(Width, MathF.Round(Unit * .48f));
        var draw = ImGui.GetWindowDrawList();
        draw.AddRectFilled(pos, pos + size, ImGui.GetColorU32(Control), 2);
        if (fraction > 0) draw.AddRectFilled(pos, pos + new Vector2(size.X * fraction, size.Y), ImGui.GetColorU32(color), 2);
        ImGui.Dummy(size);
    }

    private static void Divider()
    {
        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();
    }

    private void DrawOverlay(DailyGoal goal, ulong id, Role role)
    {
        var s = Unit;
        foreach (var (key, value) in Palette) ImGui.PushStyleColor(key, value);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(s, s * .78f));
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(s * .55f, s * .4f));
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(s * .42f, s * .44f));
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, s * .26f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, s * .46f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowTitleAlign, new Vector2(0,.5f));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 1f);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0f);
        var style = ImGui.GetStyle();
        var oldSide = style.WindowMenuButtonPosition;
        style.WindowMenuButtonPosition = ImGuiDir.Left;
        try
        {
            ImGui.SetNextWindowPos(new Vector2(40, 180), ImGuiCond.FirstUseEver);
            ImGui.SetNextWindowBgAlpha(1);
            if (nextCollapsed is bool collapsed)
            {
                ImGui.SetNextWindowCollapsed(collapsed, ImGuiCond.Always);
                nextCollapsed = null;
            }
            var width = MathF.Max(25.5f * s, ImGui.CalcTextSize("Manage goals (54)    Avg 12:00  |  100% wins").X + s * 6);
            ImGui.SetNextWindowSizeConstraints(new Vector2(width, 0), new Vector2(width, float.MaxValue));
            var flags = ImGuiWindowFlags.AlwaysAutoResize;
            if (!settings && !details && ImGui.GetIO().DisplaySize.Y > s * 30)
                flags |= ImGuiWindowFlags.NoScrollbar;
            var show = ImGui.Begin("CC Daily Goal###CC Daily Goal", ref visible, flags);
            try
            {
                var origin = ImGui.GetWindowPos();
                var height = ImGui.GetFrameHeight();
                var streak = $"Streak {goal.Streak}";
                var draw = ImGui.GetWindowDrawList();
                draw.PushClipRectFullScreen();
                draw.AddText(origin + new Vector2(ImGui.GetWindowWidth() - height - s * .6f - ImGui.CalcTextSize(streak).X,
                    (height - s) / 2), ImGui.GetColorU32(Gold), streak);
                draw.PopClipRect();
                var offset = ImGui.GetMousePos() - origin;
                if (ImGui.IsMouseClicked(ImGuiMouseButton.Right) && ImGui.IsWindowHovered() &&
                    offset.X >= 0 && offset.X < ImGui.GetWindowWidth() && offset.Y >= 0 && offset.Y < height)
                    nextCollapsed = !ImGui.IsWindowCollapsed();
                if (show) DrawBody(goal, id, role);
            }
            finally { ImGui.End(); }
        }
        finally
        {
            style.WindowMenuButtonPosition = oldSide;
            ImGui.PopStyleVar(8);
            ImGui.PopStyleColor(Palette.Length);
        }
    }

    private void DrawBody(DailyGoal goal, ulong id, Role role)
    {
        var met = goal.Count >= goal.Target;
        Pair($"{goal.Count:N0} / {goal.Target:N0} matches today",
             met ? $"+{goal.Count - goal.Target:N0} extra" : $"{goal.Target - goal.Count:N0} remaining",
             Ink, met ? Good : Bad);
        Bar(goal.Count, goal.Target);
        var wins = role == Role.None ? goal.Wins.Values.Sum() : goal.Wins.GetValueOrDefault(role.ToString());
        var roleName = role == Role.None ? "All roles" : Score.Label(role);
        Pair($"{goal.Kills} kills  ·  {goal.Assists} assists", $"{roleName}  ·  {wins} wins", Muted, Muted);
        if (resultHook == null) ImGui.TextColored(Bad, "Scoreboard tracking unavailable");
        else if (missingRow) ImGui.TextColored(Bad, "Last scoreboard unreadable");
        if (goal.Deadline is { } plan) DrawSwitcher(goal, plan);
        Divider();
        Footer(goal);
        if (details)
        {
            if (!met && goal.Overall.Forecast(goal.Target - goal.Count, "matches") is { } daily)
                ImGui.TextUnformatted($"Daily goal  ~{daily.Duration} left");
            DrawPerformance(goal);
            if (goal.Deadline is { Current: not null } activePlan && Choice.Index(activePlan.AchievementId) >= 0)
            {
                var p = activePlan.Calculate(goal.Day);
                var item = Choice.Options[Choice.Index(activePlan.AchievementId)];
                if (p.Days > 0) ImGui.TextUnformatted($"{p.Pace:N0} {item.Unit}/day");
                if (p.Left > 0) DrawEstimate(goal, item, p.Left, p.TodayLeft);
            }
        }
        if (!settings) return;
        Divider();
        if (ImGui.TreeNode("Today's role wins"))
        {
            foreach (var r in Enum.GetValues<Role>())
                if (r != Role.None) Pair(Score.Label(r), goal.Wins.GetValueOrDefault(r.ToString()).ToString(), Ink, Muted);
            ImGui.TreePop();
        }
        EditDaily(goal, id);
    }
}
