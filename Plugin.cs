using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Configuration;
using Dalamud.Game.Command;
using Dalamud.Game.DutyState;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace CCDailyGoal;

public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;
    public Dictionary<ulong, DailyGoal> Characters { get; set; } = new();
}

public sealed partial class Plugin : IDalamudPlugin
{
    private static readonly string VersionLabel = $"v{typeof(Plugin).Assembly.GetName().Version!.ToString(3)}";
    private const string Command = "/ccgoal";
    private readonly IDalamudPluginInterface pi;
    private readonly IClientState client;
    private readonly IPlayerState player;
    private readonly IDutyState duties;
    private readonly ICommandManager commands;
    private readonly Configuration config;
    private readonly MatchTracker tracker = new();
    private bool visible = true;
    private bool? nextCollapsed = false;
    private bool settings;
    private int target;
    private int count;
    private int originalCount;
    private int editingDay;
    private ulong editingCharacter;

    public Plugin(IDalamudPluginInterface pi, IClientState client, IPlayerState player,
        IDutyState duties, ICommandManager commands, IFramework framework, IGameGui gui,
        IGameInteropProvider interop, IPluginLog log, IDataManager data)
    {
        this.pi = pi;
        this.data = data;
        this.log = log;
        this.client = client;
        this.player = player;
        this.duties = duties;
        this.commands = commands;
        config = pi.GetPluginConfig() as Configuration ?? new();
        this.framework = framework;
        this.gui = gui;
        StartResults(interop);
        framework.Update += Tick;
        client.Login += Login;
        client.TerritoryChanged += Changed;
        duties.DutyCompleted += Completed;
        pi.UiBuilder.Draw += Draw;
        pi.UiBuilder.OpenConfigUi += Open;
        pi.UiBuilder.OpenMainUi += Open;
        commands.AddHandler(Command, new CommandInfo((_, _) => Open())
            { HelpMessage = "Show CC Daily Goal and edit your daily target or today's count." });
    }

    public void Dispose()
    {
        resultHook?.Dispose();
        framework.Update -= Tick;
        commands.RemoveHandler(Command);
        client.Login -= Login;
        client.TerritoryChanged -= Changed;
        duties.DutyCompleted -= Completed;
        pi.UiBuilder.Draw -= Draw;
        pi.UiBuilder.OpenConfigUi -= Open;
        pi.UiBuilder.OpenMainUi -= Open;
    }

    private void Login()
    {
        historyOpen = false;
        missingRow = false;
        active = 0;
        tracker.EnterTerritory();
        visible = true;
        nextCollapsed = false;
        settings = false;
    }

    private void Changed(uint territory) => tracker.EnterTerritory();

    private DailyGoal GetGoal(ulong id, DateOnly day)
    {
        if (!config.Characters.TryGetValue(id, out var goal))
            config.Characters[id] = goal = new();
        if (goal.Refresh(day)) pi.SavePluginConfig(config);
        return goal;
    }

    private unsafe void Completed(IDutyStateEventArgs args)
    {
        var id = player.ContentId;
        if (!client.IsLoggedIn || id == 0) return;
        var territory = args.TerritoryType.RowId;
        var agent = AgentPvPSpectator.Instance();
        var spectator = territory is 1058 or 1059 or 1060 or 1117 or 1139 or 1294 or 1358
            && agent != null && agent->IsAgentActive();
        var day = DateOnly.FromDateTime(DateTime.Now);
        if (tracker.Complete(territory, spectator, GetGoal(id, day), day))
        {
            pi.SavePluginConfig(config);
            Schedule(5000);
        }
    }

    private void Open()
    {
        visible = settings = true;
        nextCollapsed = false;
        editingCharacter = 0;
    }

    private static void DrawBar(int current, int target)
    {
        var (fraction, color) = GoalBar.Style(current, target);
        ImGui.PushStyleColor(ImGuiCol.PlotHistogram, color);
        ImGui.PushStyleColor(ImGuiCol.FrameBg, new Vector4(color.X * .26f, color.Y * .26f, color.Z * .26f, 1f));
        try
        {
            var size = ImGui.GetFontSize();
            ImGui.ProgressBar(fraction, new Vector2(size * 13, size * .48f), "");
        }
        finally { ImGui.PopStyleColor(2); }
    }

    private void Draw()
    {
        if ((!visible && !historyOpen) || !client.IsLoggedIn || player.ContentId == 0) return;
        var id = player.ContentId;
        var goal = GetGoal(id, DateOnly.FromDateTime(DateTime.Now));
        if (historyOpen) DrawHistory(goal);
        if (!visible) return;
        ImGui.SetNextWindowPos(new Vector2(40, 180), ImGuiCond.FirstUseEver);
        ImGui.SetNextWindowBgAlpha(0.9f);
        if (nextCollapsed is bool collapsed)
        {
            ImGui.SetNextWindowCollapsed(collapsed, ImGuiCond.Always);
            nextCollapsed = null;
        }
        var caption = $"CC Daily Goal | Streak {goal.Streak}";
        ImGui.SetNextWindowSizeConstraints(new Vector2(ImGui.CalcTextSize(caption).X + ImGui.GetFrameHeight() * 3, 0), new Vector2(float.MaxValue));
        var show = ImGui.Begin(caption + "###CC Daily Goal", ref visible, ImGuiWindowFlags.AlwaysAutoResize);
        try
        {
            // The title bar remains interactive even when Begin skips the contents.
            if (ImGui.IsMouseClicked(ImGuiMouseButton.Right) && ImGui.IsWindowHovered())
            {
                var offset = ImGui.GetMousePos() - ImGui.GetWindowPos();
                if (offset.X >= 0 && offset.X < ImGui.GetWindowWidth() &&
                    offset.Y >= 0 && offset.Y < ImGui.GetFrameHeight())
                    nextCollapsed = !ImGui.IsWindowCollapsed();
                else if (show) Open();
            }
            if (!show) return;
            var (met, status) = goal.Progress();
            var color = met ? new Vector4(.38f, 1, .56f, 1) : new Vector4(1, .38f, .38f, 1);
            ImGui.TextColored(color, $"{goal.Count} / {goal.Target} matches today");
            ImGui.TextColored(color, status);
            DrawBar(goal.Count, goal.Target);
            if (!met && goal.Overall.Forecast(goal.Target - goal.Count, "matches") is { } daily)
                ImGui.TextUnformatted($"Daily goal  ~{daily.Duration} left");
            DrawStats(goal);
            DrawPerformance(goal);
            if (goal.Deadline is { } plan) DrawPlan(plan, goal);

            if (!settings)
            {
                if (ImGui.SmallButton("Settings")) Open();
                ImGui.SameLine();
                if (ImGui.SmallButton("Match history")) ToggleHistory();
                return;
            }

            ImGui.Separator();
            if (editingCharacter != id || editingDay != goal.Day)
            {
                editingCharacter = id;
                editingDay = goal.Day;
                originalCount = count = goal.Count;
                target = goal.Target;
                LoadPlan(goal);
            }
            else if (originalCount != goal.Count)
            {
                originalCount = count = goal.Count;
                if (goal.Deadline is { AchievementId: 0, Current: int updated })
                    current = updated;
            }
            ImGui.SetNextItemWidth(ImGui.GetFontSize() * 8);
            ImGui.InputInt("Daily target", ref target);
            ImGui.SetNextItemWidth(ImGui.GetFontSize() * 8);
            ImGui.InputInt("Played today", ref count);
            ImGui.TextDisabled("Resets at midnight (local time)");
            var valid = PlanSettings(goal, out var endDay);
            if (target < 1 || count < 0 || count == int.MaxValue)
                ImGui.TextUnformatted("Enter a positive target and a valid count.");
            else if (valid && ImGui.Button("Save"))
            {
                goal.Target = target;
                goal.Count = count;
                SavePlan(goal, endDay);
                pi.SavePluginConfig(config);
                settings = false;
            }
            if (valid && target > 0 && count >= 0 && count < int.MaxValue) ImGui.SameLine();
            if (ImGui.Button("Cancel")) settings = false;
            ImGui.SameLine();
            ImGui.TextDisabled(VersionLabel);
            ImGui.SameLine();
            if (ImGui.SmallButton("Match history")) ToggleHistory();
        }
        finally { ImGui.End(); }
    }
}
