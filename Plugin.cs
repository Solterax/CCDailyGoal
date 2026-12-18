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
    public Dictionary<string, Dictionary<string, int>> CustomThemes { get; set; } = new();
    public string? ActiveThemeName { get; set; }
    public Dictionary<string, int> ThemeColours { get; set; } = new();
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
        IGameInteropProvider interop, IPluginLog log, IDataManager data, IUnlockState unlocks)
    {
        this.pi = pi;
        this.data = data;
        this.unlocks = unlocks;
        this.log = log;
        this.client = client;
        this.player = player;
        this.duties = duties;
        this.commands = commands;
        config = pi.GetPluginConfig() as Configuration ?? new();
        savedTheme = new Theme(config.ThemeColours);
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
        draft = null;
        historyOpen = managing = false;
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

    private void Draw()
    {
        if ((!visible && !historyOpen && !managing && draft == null) || !client.IsLoggedIn || player.ContentId == 0) return;
        var id = player.ContentId;
        var goal = GetGoal(id, DateOnly.FromDateTime(DateTime.Now));
        if (draft != null) DrawAppearance(draft);
        if (historyOpen || managing)
        {
            PushPalette(Colours);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, Unit * .46f);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, Unit * .26f);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Unit * .85f));
            try
            {
                if (historyOpen) DrawHistory(goal);
                if (managing) DrawManager(goal);
            }
            finally
            {
                ImGui.PopStyleVar(3);
                ImGui.PopStyleColor(Palette.Length);
            }
        }
        if (!visible) return;
        DrawOverlay(goal, id, Score.JobRole(player.ClassJob.RowId));
    }

    private void EditDaily(DailyGoal goal, ulong id)
    {
        if (editingCharacter != id || editingDay != goal.Day)
        {
            editingCharacter = id;
            editingDay = goal.Day;
            originalCount = count = goal.Count;
            target = goal.Target;
        }
        else if (originalCount != goal.Count)
        {
            originalCount = count = goal.Count;
        }
        ImGui.SetNextItemWidth(ImGui.GetFontSize() * 8);
        ImGui.InputInt("Daily target", ref target);
        ImGui.SetNextItemWidth(ImGui.GetFontSize() * 8);
        ImGui.InputInt("Played today", ref count);
        ImGui.TextDisabled("Resets at midnight (local time)");

        if (target < 1 || count < 0 || count == int.MaxValue)
            ImGui.TextUnformatted("Enter a positive target and a valid count.");
        else if (Button("Save"))
        {
            goal.Target = target;
            goal.Count = count;
            pi.SavePluginConfig(config);
            settings = false;
        }
        if (target > 0 && count >= 0 && count < int.MaxValue) ImGui.SameLine();
        if (Button("Cancel")) settings = false;
        ImGui.SameLine();
        ImGui.TextDisabled(VersionLabel);
    }
}
