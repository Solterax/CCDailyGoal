using Dalamud.Bindings.ImGui;

namespace CCDailyGoal;

public sealed partial class Plugin
{
    private void DrawPerformance(DailyGoal goal)
    {
        ImGui.Separator();
        if (goal.Overall.Games == 0)
        {
            ImGui.TextDisabled("Estimates start after a scored match");
            return;
        }
        DrawAverages(goal.Overall, "All tracked");
        if (settings)
        {
            if (goal.Today.Games > 0) DrawAverages(goal.Today, "Today");
            ImGui.TextDisabled("Play time excludes queues and breaks.");
        }
    }

    private static void DrawAverages(Performance sample, string label)
    {
        var seconds = (long)Math.Round(sample.Average);
        var length = sample.Timed == 0 ? "--:--" : $"{seconds / 60}:{seconds % 60:00}";
        ImGui.TextDisabled($"{label}  |  {sample.Games:N0} games");
        ImGui.TextUnformatted($"Avg {length}  |  Win rate {sample.WinRate:P1}");
        ImGui.TextUnformatted($"{sample.KillsPerMatch:F2} kills  |  {sample.AssistsPerMatch:F2} assists / match");
    }

    private static void DrawEstimate(DailyGoal goal, Choice choice, int left, int todayLeft)
    {
        var sample = goal.Sample(choice.Id);
        var role = Performance.RequiredRole(choice.Id);
        if (role != Role.None && sample != null)
            ImGui.TextDisabled($"{Score.Label(role)}  |  {sample.WinRate:P1} wins in {sample.Games:N0} games");
        if (sample?.Forecast(left, choice.Unit) is not { } total)
        {
            var need = sample == null ? $"a {Score.Label(role)} match"
                : sample.Timed == 0 ? "a timed match"
                : choice.Unit == "KOs" ? "a kill" : choice.Unit == "assists" ? "an assist" : "a win";
            ImGui.TextDisabled($"Estimate needs {need}");
            return;
        }
        ImGui.TextUnformatted($"Play time left  ~{total.Matches:N0} games  |  {total.Duration}");
        if (todayLeft > 0 && sample.Forecast(todayLeft, choice.Unit) is { } today)
            ImGui.TextUnformatted($"For today  ~{today.Matches:N0} games  |  {today.Duration}");
    }
}
