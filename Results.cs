using Dalamud.Bindings.ImGui;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;

namespace CCDailyGoal;

public sealed partial class Plugin
{
    private delegate void MatchResult(nint sender, nint results, nint context, uint flags);
    private Hook<MatchResult>? resultHook;
    private readonly IPluginLog log;
    private bool missingRow;

    private void StartResults(IGameInteropProvider interop)
    {
        // Participant results only. The spectator window uses a different callback.
        const string signature = "40 55 53 56 57 41 54 41 55 41 56 41 57 48 8D AC 24 ?? ?? ?? ?? 48 81 EC ?? ?? ?? ?? 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 85 ?? ?? ?? ?? 0F B6 42";
        try
        {
            resultHook = interop.HookFromSignature<MatchResult>(signature, OnResults);
            resultHook.Enable();
        }
        catch (Exception ex)
        {
            resultHook?.Dispose();
            resultHook = null;
            log.Warning(ex, "Daily scoreboard tracking is unavailable.");
        }
    }

    private unsafe void OnResults(nint sender, nint results, nint context, uint flags)
    {
        var original = resultHook!.Original;
        try
        {
            var id = player.ContentId;
            var territory = client.TerritoryType;
            if (client.IsLoggedIn && id != 0 && results != 0 && MatchTracker.Eligible(territory))
            {
                var score = Score.Read(new ReadOnlySpan<byte>((void*)results, Score.Length),
                    id, player.CharacterName, player.HomeWorld.RowId);
                missingRow = score == null;
                if (score.HasValue)
                {
                    var day = DateOnly.FromDateTime(DateTime.Now);
                    if (tracker.Record(territory, score.Value, GetGoal(id, day), day))
                    {
                        pi.SavePluginConfig(config);
                        Schedule(5000);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            missingRow = true;
            log.Warning(ex, "Could not read the local match result.");
        }
        finally { original(sender, results, context, flags); }
    }

    private void DrawStats(DailyGoal goal)
    {
        var role = Score.JobRole(player.ClassJob.RowId);
        ImGui.TextUnformatted($"Kills  {goal.Kills:N0}    |    Assists  {goal.Assists:N0}");
        var wins = goal.Wins.GetValueOrDefault(role.ToString());
        ImGui.TextUnformatted(role == Role.None
            ? $"All roles  |  {goal.Wins.Values.Sum():N0} wins"
            : $"{Score.Label(role)}  |  {wins:N0} wins today");
        if (resultHook == null) ImGui.TextDisabled("Scoreboard tracking unavailable");
        else if (missingRow) ImGui.TextDisabled("Last scoreboard unreadable");
        if (!settings || !ImGui.TreeNode("Today's role wins")) return;
        foreach (var category in Enum.GetValues<Role>())
        {
            if (category == Role.None) continue;
            ImGui.TextUnformatted($"{Score.Label(category)}  |  {goal.Wins.GetValueOrDefault(category.ToString())}");
        }
        ImGui.TextDisabled("Casual and ranked matches only");
        ImGui.TreePop();
    }
}
