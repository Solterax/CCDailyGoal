using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.UI;

namespace CCDailyGoal;

public sealed partial class Plugin
{
    private readonly IFramework framework;
    private readonly IGameGui gui;
    private ulong active;
    private readonly Dictionary<uint, long> due = new();
    private readonly Dictionary<uint, string> status = new();
    private long timeout, nextAllowed;
    private Plan? pending;
    private uint priority;
    private List<Plan> ordered = new();

    private void Schedule(int delay)
    {
        if (!config.Characters.TryGetValue(player.ContentId, out var goal)) return;
        ordered = goal.OrderedPlans();
        var when = Environment.TickCount64 + delay;
        foreach (var plan in ordered)
        {
            if (plan.AchievementId == 0) continue;
            if (due.TryGetValue(plan.AchievementId, out var existing) && existing <= when) continue;
            due[plan.AchievementId] = when;
            status[plan.AchievementId] = "Queued";
        }
        priority = goal.Deadline?.AchievementId ?? 0;
    }

    private void RequestFirst(uint id)
    {
        if (id == 0 || pending?.AchievementId == id) return;
        priority = id;
        due[id] = Environment.TickCount64;
        status[id] = "Queued";
    }

    private unsafe void Tick(IFramework _)
    {
        if (!client.IsLoggedIn || player.ContentId == 0)
        {
            if (!client.IsLoggedIn) active = 0;
            return;
        }
        var id = player.ContentId;
        if (active != id)
        {
            active = id;
            historyOpen = managing = false;
            visible = true;
            nextCollapsed = false;
            pending = null;
            ordered.Clear();
            due.Clear();
            status.Clear();
            Schedule(3500);
        }
        if (due.Count == 0 || !config.Characters.TryGetValue(id, out var goal)) return;
        var now = Environment.TickCount64;
        if (pending is { } plan)
        {
            var data = Achievement.Instance();
            if (data == null) return;
            var key = plan.AchievementId;
            if (data->ProgressRequestState == Achievement.AchievementState.Loaded &&
                data->ProgressAchievementId == key && data->ProgressMax == plan.Total)
            {
                goal.Refresh(DateOnly.FromDateTime(DateTime.Now));
                goal.SyncAchievement(plan, (int)Math.Min(data->ProgressCurrent, data->ProgressMax));
                pi.SavePluginConfig(config);
                ordered = goal.OrderedPlans();
                if (due[key] == long.MaxValue)
                {
                    status.Remove(key);
                    due[key] = now + 300000;
                }
                pending = null;
                return;
            }
            if (now < timeout) return;
            pending = null;
            status[key] = "Sync unavailable";
            due[key] = now + 60000;
            return;
        }
        if (now < nextAllowed) return;
        uint next = 0;
        var earliest = long.MaxValue;
        foreach (var pair in due)
        {
            if (pair.Value > now) continue;
            if (pair.Key == priority) { next = priority; break; }
            if (pair.Value < earliest) { next = pair.Key; earliest = pair.Value; }
        }
        if (next == 0) return;
        var service = Achievement.Instance();
        if (service == null) return;
        if (gui.GetAddonByName("Achievement").IsVisible ||
            service->ProgressRequestState == Achievement.AchievementState.Requested)
        {
            status[next] = "Waiting for achievement window";
            nextAllowed = now + 2000;
            return;
        }
        pending = goal.FindPlan(next);
        if (pending == null) { due.Remove(next); return; }
        if (priority == next) priority = 0;
        service->RequestAchievementProgress(next);
        due[next] = long.MaxValue;
        status[next] = "Refreshing...";
        timeout = now + 10000;
        nextAllowed = now + 5000;
    }

    private void DrawPlan(Plan plan, DailyGoal goal)
    {
        var item = Array.Find(Choice.Options, x => x.Id == plan.AchievementId);
        if (item == null) return;

        DrawReward(item.Id);
        var earned = goal.EarnedToday(item);
        if (plan.Current is int synced && plan.StartOfDay is int start)
            earned = Math.Max(earned, synced - start);
        ImGui.TextUnformatted($"Today  |  {earned:N0} {item.Unit}");
        var date = DateOnly.FromDayNumber(plan.EndDay);
        if (plan.Current != null)
        {
            var p = plan.Calculate(goal.Day);
            var done = p.Left == 0;
            var color = done ? new Vector4(.38f, 1, .56f, 1) : new Vector4(1, .38f, .38f, 1);
            ImGui.TextColored(color, $"{plan.Current:N0} / {plan.Total:N0} {item.Unit}");
            DrawBar(plan.Current.Value, plan.Total);
            if (done) ImGui.TextColored(color, $"Complete  |  +{plan.Current - plan.Total:N0} extra");
            else if (p.Days == 0) ImGui.TextColored(color, $"Deadline passed  |  {p.Left:N0} left");
            else
            {
                ImGui.TextUnformatted($"{p.Left:N0} left  |  {p.Pace:N0} {item.Unit}/day");
                ImGui.TextColored(p.TodayLeft == 0 ? new Vector4(.38f, 1, .56f, 1) : color,
                    p.TodayLeft == 0 ? "On pace for today" : $"{p.TodayLeft:N0} more today");
            }
            if (!done) DrawEstimate(goal, item, p.Left, p.TodayLeft);
        }
        else ImGui.TextDisabled($"Awaiting progress / {plan.Total:N0} {item.Unit}");
        if (ImGui.SmallButton($"Through {date:dd MMM yyyy}##editDate")) OpenManager(goal);
        if (item.Id == 0) return;
        var sync = status.GetValueOrDefault(item.Id, "");
        if (sync.Length > 0) ImGui.TextDisabled(plan.Current == null ? sync : $"Last saved  |  {sync}");
        if (ImGui.SmallButton("Refresh")) RequestFirst(item.Id);
    }
}
