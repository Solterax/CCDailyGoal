using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace CCDailyGoal;

public sealed partial class Plugin
{
    private bool details;
    private float overlayContentHeight;
    private Theme savedTheme;
    private Theme? draft;
    private Theme Colours => draft ?? savedTheme;
    private Vector4 Gold => Colours[Tone.Reward];
    private Vector4 Ink => Colours[Tone.Text];
    private Vector4 Muted => Colours[Tone.Muted];
    private Vector4 Good => Colours[Tone.Met];
    private Vector4 Bad => Colours[Tone.Remaining];

    private static readonly (ImGuiCol Key, Tone Value)[] Palette =
    [
        (ImGuiCol.WindowBg, Tone.Surface), (ImGuiCol.PopupBg, Tone.Surface),
        (ImGuiCol.TitleBg, Tone.Bar), (ImGuiCol.TitleBgActive, Tone.Bar), (ImGuiCol.TitleBgCollapsed, Tone.Bar),
        (ImGuiCol.Text, Tone.Text), (ImGuiCol.TextDisabled, Tone.Muted),
        (ImGuiCol.Button, Tone.Button), (ImGuiCol.ButtonHovered, Tone.Hover), (ImGuiCol.ButtonActive, Tone.Bar),
        (ImGuiCol.FrameBg, Tone.Button), (ImGuiCol.FrameBgHovered, Tone.Hover), (ImGuiCol.FrameBgActive, Tone.Bar),
        (ImGuiCol.Header, Tone.Bar), (ImGuiCol.HeaderHovered, Tone.Hover), (ImGuiCol.HeaderActive, Tone.Bar),
        (ImGuiCol.Border, Tone.Divider), (ImGuiCol.Separator, Tone.Divider)
    ];

    private static void PushPalette(Theme theme)
    {
        foreach (var (key, tone) in Palette) ImGui.PushStyleColor(key, theme[tone]);
    }

    private bool Button(string label, bool small = false)
    {
        ImGui.PushStyleColor(ImGuiCol.Text, Colours[Tone.Controls]);
        try { return small ? ImGui.SmallButton(label) : ImGui.Button(label); }
        finally { ImGui.PopStyleColor(); }
    }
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

    private void Bar(int current, int target)
    {
        var (fraction, color) = GoalBar.Style(current, target, Colours);
        var pos = ImGui.GetCursorScreenPos();
        var size = new Vector2(Width, MathF.Round(Unit * .48f));
        var draw = ImGui.GetWindowDrawList();
        draw.AddRectFilled(pos, pos + size, ImGui.GetColorU32(Colours[Tone.Track]), 2);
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
        PushPalette(Colours);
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
            // ImGui rounds the auto-fit height down. A fraction of a pixel can trigger a full scrollbar.
            var availableHeight = ImGui.GetMainViewport().WorkSize.Y - 2 * style.DisplaySafeAreaPadding.Y;
            if (overlayContentHeight <= MathF.Floor(availableHeight) + 1)
                flags |= ImGuiWindowFlags.NoScrollbar;

            ImGui.PushStyleColor(ImGuiCol.Text, Colours[Tone.Heading]);
            var show = ImGui.Begin("CC Daily Goal###CC Daily Goal", ref visible, flags);
            ImGui.PopStyleColor();
            try
            {
                var origin = ImGui.GetWindowPos();
                var height = ImGui.GetFrameHeight();
                var streak = $"Streak {goal.Streak}";
                var draw = ImGui.GetWindowDrawList();
                draw.PushClipRectFullScreen();
                draw.AddText(origin + new Vector2(ImGui.GetWindowWidth() - height - s * .6f - ImGui.CalcTextSize(streak).X,
                    (height - s) / 2), ImGui.GetColorU32(Colours[Tone.Streak]), streak);
                draw.PopClipRect();
                var offset = ImGui.GetMousePos() - origin;
                if (ImGui.IsMouseClicked(ImGuiMouseButton.Right) && ImGui.IsWindowHovered() &&
                    offset.X >= 0 && offset.X < ImGui.GetWindowWidth() && offset.Y >= 0 && offset.Y < height)
                    nextCollapsed = !ImGui.IsWindowCollapsed();
                if (show)
                {
                    DrawBody(goal, id, role);
                    overlayContentHeight = ImGui.GetCursorPosY() - style.ItemSpacing.Y + style.WindowPadding.Y;
                }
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
        if (Button("Appearance")) OpenAppearance();
        if (ImGui.TreeNode("Today's role wins"))
        {
            foreach (var r in Enum.GetValues<Role>())
                if (r != Role.None) Pair(Score.Label(r), goal.Wins.GetValueOrDefault(r.ToString()).ToString(), Ink, Muted);
            ImGui.TreePop();
        }
        EditDaily(goal, id);
    }
}
