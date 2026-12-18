using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;

namespace CCDailyGoal;

public sealed partial class Plugin
{
    private readonly IDataManager data;
    private readonly Dictionary<uint, string> rewards = new();
    private readonly Dictionary<uint, string> arenas = new();
    private bool historyOpen;
    private bool focusHistory;
    private int page;
    private const int PageSize = 10;

    private string RewardName(uint id)
    {
        if (id == 0) return "";
        if (!rewards.TryGetValue(id, out var label))
        {
            label = "No title reward";
            if (data.GetExcelSheet<Achievement>().TryGetRow(id, out var row) &&
                row.Title.RowId != 0 && row.Title.ValueNullable is { } title)
            {
                var names = new[] { title.Masculine.ExtractText(), title.Feminine.ExtractText() }
                    .Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToArray();
                if (names.Length > 0) label = string.Join(" / ", names);
            }
            rewards[id] = label;
        }
        return label;
    }

    private void DrawReward(uint id)
    {
        ImGui.TextColored(Gold, RewardName(id));
    }

    private string Arena(uint territory)
    {
        if (!arenas.TryGetValue(territory, out var name))
        {
            name = data.GetExcelSheet<TerritoryType>().TryGetRow(territory, out var zone)
                ? zone.PlaceName.Value.Name.ExtractText() : $"Arena {territory}";
            arenas[territory] = name;
        }
        return name;
    }

    private void ToggleHistory()
    {
        historyOpen = !historyOpen;
        focusHistory = historyOpen;
        if (historyOpen) page = 0;
    }

    private void DrawHistory(DailyGoal goal)
    {
        if (focusHistory) ImGui.SetNextWindowFocus();
        focusHistory = false;
        var show = ImGui.Begin("CC Daily Goal | Match history", ref historyOpen,
            ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoCollapse);
        try
        {
            if (!show) return;
            var all = goal.Overall;
            if (all.Games > 0)
                ImGui.TextUnformatted($"All tracked  |  {all.Games:N0} scored  |  {all.Wins:N0} wins  |  {all.Kills:N0} kills  |  {all.Assists:N0} assists");
            var list = goal.History;
            if (list.Count == 0)
            {
                ImGui.TextDisabled("Individual results start with your next match.");
                return;
            }
            var pages = (list.Count + PageSize - 1) / PageSize;
            page = Math.Clamp(page, 0, pages - 1);
            if (ImGui.BeginTable("Results", 7, ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInnerH |
                ImGuiTableFlags.SizingFixedFit))
            {
                try
                {
                    ImGui.TableSetupColumn("Local time");
                    ImGui.TableSetupColumn("Arena");
                    ImGui.TableSetupColumn("Role");
                    ImGui.TableSetupColumn("Result");
                    ImGui.TableSetupColumn("Kills");
                    ImGui.TableSetupColumn("Assists");
                    ImGui.TableSetupColumn("Length");
                    ImGui.TableHeadersRow();
                    var start = list.Count - 1 - page * PageSize;
                    for (int i = start; i >= 0 && i > start - PageSize; i--)
                    {
                        var match = list[i];
                        ImGui.TableNextRow();
                        Cell(match.Finished.ToString("dd MMM yyyy HH:mm"));
                        Cell(Arena(match.Territory));
                        Cell(match.Victory.HasValue ? match.RoleName : "-");
                        Cell(match.Victory switch { true => "Win", false => "Loss",
                            null => MatchTracker.Eligible(match.Territory) ? "Unscored" : "Custom" });
                        Cell(match.Victory.HasValue ? match.Kills.ToString() : "-");
                        Cell(match.Victory.HasValue ? match.Assists.ToString() : "-");
                        Cell(match.Seconds > 0 ? $"{match.Seconds / 60}:{match.Seconds % 60:00}" : "-");
                    }
                }
                finally { ImGui.EndTable(); }
            }
            ImGui.BeginDisabled(page == 0);
            if (ImGui.SmallButton("Newer")) page--;
            ImGui.EndDisabled();
            ImGui.SameLine();
            ImGui.TextUnformatted($"Page {page + 1} of {pages}");
            ImGui.SameLine();
            ImGui.BeginDisabled(page >= pages - 1);
            if (ImGui.SmallButton("Older")) page++;
            ImGui.EndDisabled();
            ImGui.SameLine();
            ImGui.TextDisabled($"Last {list.Count} matches  |  Up to {DailyGoal.HistoryLimit} saved");
        }
        finally { ImGui.End(); }
    }

    private static void Cell(string value)
    {
        ImGui.TableNextColumn();
        ImGui.TextUnformatted(value);
    }
}
