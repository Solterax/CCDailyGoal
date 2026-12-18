using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.UI;

namespace CCDailyGoal;

public sealed partial class Plugin
{
    private readonly IUnlockState unlocks;
    private readonly HashSet<uint> unlocked = new();
    private bool listReady;
    private long nextListCheck, nextListRequest;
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
            if (plan.AchievementId == 0 || unlocked.Contains(plan.AchievementId)) continue;
            if (due.TryGetValue(plan.AchievementId, out var existing) && existing <= when) continue;
            due[plan.AchievementId] = when;
            status[plan.AchievementId] = "Queued";
        }
        priority = goal.Deadline?.AchievementId ?? 0;
    }

    private void RequestFirst(uint id)
    {
        if (id == 0 || unlocked.Contains(id) || pending?.AchievementId == id) return;
        priority = id;
        due[id] = Environment.TickCount64;
        status[id] = "Queued";
    }

    private unsafe void CheckUnlocks(DailyGoal goal, long now)
    {
        nextListCheck = now + (managing ? 1000 : 5000);
        if (!unlocks.IsAchievementListLoaded)
        {
            if (managing && now >= nextListRequest && pending == null)
            {
                var service = Achievement.Instance();
                if (service == null) return;
                service->RequestCompletedAchievements();
                nextListRequest = now + 30000;
            }
            return;
        }

        var sheet = data.GetExcelSheet<Lumina.Excel.Sheets.Achievement>();
        var changed = false;
        foreach (var item in Choice.Options)
        {
            if (item.Id == 0) continue;
            if (!unlocked.Contains(item.Id) && sheet.TryGetRow(item.Id, out var row) &&
                unlocks.IsAchievementComplete(row)) unlocked.Add(item.Id);
            if (!unlocked.Contains(item.Id)) continue;
            var plan = goal.FindPlan(item.Id);
            if (plan == null) continue;
            if (pending == plan) pending = null;
            due.Remove(item.Id);
            status.Remove(item.Id);
            if (plan.Current >= plan.Total) continue;
            goal.Refresh(DateOnly.FromDateTime(DateTime.Now));
            goal.SyncAchievement(plan, plan.Total);
            changed = true;
        }
        listReady = true;
        if (changed)
        {
            ordered = goal.OrderedPlans();
            pi.SavePluginConfig(config);
        }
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
            unlocked.Clear();
            listReady = false;
            nextListCheck = nextListRequest = 0;
            historyOpen = managing = false;
            visible = true;
            nextCollapsed = false;
            pending = null;
            ordered.Clear();
            due.Clear();
            status.Clear();
            Schedule(3500);
        }
        if (!config.Characters.TryGetValue(id, out var goal)) return;
        var now = Environment.TickCount64;
        if (now >= nextListCheck && (managing || goal.Deadline != null))
            CheckUnlocks(goal, now);
        if (due.Count == 0) return;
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
}
