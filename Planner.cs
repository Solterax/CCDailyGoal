using System.Globalization;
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
    private long due, timeout, nextAllowed;
    private bool waiting;
    private string sync = "";
    private bool enabled;
    private Choice choice = Choice.Options[0];
    private string end = "";
    private int total, current;


    private void Schedule(int delay)
    {
        waiting = false;
        due = Environment.TickCount64 + delay;
        sync = "Refreshing...";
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
            historyOpen = false;
            visible = true;
            nextCollapsed = false;
            Schedule(3500);
        }
        if (!config.Characters.TryGetValue(id, out var goal) ||
            goal.Deadline is not { AchievementId: > 0 } plan) return;
        var now = Environment.TickCount64;
        if (now < due) return;
        var data = Achievement.Instance();
        if (data == null) return;
        if (waiting)
        {
            if (data->ProgressRequestState == Achievement.AchievementState.Loaded &&
                data->ProgressAchievementId == plan.AchievementId && data->ProgressMax == plan.Total)
            {
                goal.Refresh(DateOnly.FromDateTime(DateTime.Now));
                goal.SyncAchievement(plan, (int)Math.Min(data->ProgressCurrent, data->ProgressMax));
                pi.SavePluginConfig(config);
                sync = "";
                waiting = false;
                due = now + 300000;
                return;
            }
            if (now < timeout) return;
            waiting = false;
            sync = "Sync unavailable";
            due = now + 60000;
            return;
        }
        if (now < nextAllowed) return;
        if (gui.GetAddonByName("Achievement").IsVisible ||
            data->ProgressRequestState == Achievement.AchievementState.Requested)
        {
            sync = "Waiting for achievement window";
            due = now + 2000;
            return;
        }
        data->RequestAchievementProgress(plan.AchievementId);
        waiting = true;
        sync = "Refreshing...";
        timeout = now + 10000;
        nextAllowed = now + 5000;
    }

    private void DrawPlan(Plan plan, DailyGoal goal)
    {
        var item = Array.Find(Choice.Options, x => x.Id == plan.AchievementId);
        if (item == null) return;
        ImGui.Separator();
        ImGui.TextUnformatted(item.Name);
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
        ImGui.TextDisabled($"Through {date:dd MMM yyyy}");
        if (item.Id == 0) return;
        if (sync.Length > 0) ImGui.TextDisabled(plan.Current == null ? sync : $"Last saved  |  {sync}");
        if (ImGui.SmallButton("Refresh") && !waiting) Schedule(0);
    }

    private void LoadPlan(DailyGoal goal)
    {
        var plan = goal.Deadline;
        enabled = plan != null;
        choice = Array.Find(Choice.Options, x => x.Id == (plan?.AchievementId ?? 1440)) ?? Choice.Options[0];
        end = DateOnly.FromDayNumber(plan?.EndDay ?? goal.Day + 29).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        total = plan is { AchievementId: 0 } ? plan.Total : 1000;

        current = plan is { AchievementId: 0 } ? plan.Current ?? 0 : goal.Count;
    }

    private bool PlanSettings(DailyGoal goal, out int endDay)
    {
        endDay = 0;
        ImGui.Separator();
        ImGui.Checkbox("Track a goal by date", ref enabled);
        if (!enabled) return true;
        ImGui.SetNextItemWidth(ImGui.GetFontSize() * 20);
        if (ImGui.BeginCombo("Goal", choice.Name))
        {
            foreach (var item in Choice.Options)
            {
                var label = item.Id == 0 ? item.Name : $"{item.Name}  ({item.Total:N0} {item.Unit})";
                if (ImGui.Selectable(label, item.Id == choice.Id)) choice = item;
            }
            ImGui.EndCombo();
        }
        if (choice.Id == 0)
        {
            ImGui.SetNextItemWidth(ImGui.GetFontSize() * 10);
            ImGui.InputInt("Total target", ref total);
            ImGui.SetNextItemWidth(ImGui.GetFontSize() * 10);
            ImGui.InputInt("Already played", ref current);
            ImGui.TextDisabled("Include today's matches in this total.");
        }
        else
        {
            ImGui.TextUnformatted($"Game achievement  |  {choice.Total:N0} {choice.Unit}");
            DrawReward(choice.Id);
        }
        ImGui.SetNextItemWidth(ImGui.GetFontSize() * 9);
        ImGui.InputText("End date (YYYY-MM-DD)", ref end, 16);
        if (!DateOnly.TryParseExact(end, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            || (date.DayNumber < goal.Day && date.DayNumber != goal.Deadline?.EndDay))
        {
            ImGui.TextUnformatted("Enter today or a later date.");
            return false;
        }
        endDay = date.DayNumber;
        if (choice.Id != 0 || (total > 0 && current >= 0))
        {
            int? progress = choice.Id == 0 ? current : goal.Deadline?.AchievementId == choice.Id ? goal.Deadline.Current : null;
            var days = endDay - goal.Day + 1;
            if (days > 0 && progress.HasValue)
            {
                var left = Math.Max(0, (choice.Id == 0 ? total : choice.Total) - progress.Value);
                ImGui.TextDisabled($"{days} days  |  {Math.Ceiling((double)left / days):N0} {choice.Unit}/day");
            }
            return true;
        }
        ImGui.TextUnformatted("Check the total and current progress.");
        return false;
    }

    private void SavePlan(DailyGoal goal, int endDay)
    {
        if (!enabled) { goal.Deadline = null; return; }
        var plan = goal.Deadline;
        if (plan == null || plan.AchievementId != choice.Id)
            goal.Deadline = plan = new Plan { AchievementId = choice.Id };
        plan.EndDay = endDay;
        plan.Total = choice.Id == 0 ? total : choice.Total;
        if (choice.Id == 0)
        {
            if (current != plan.Current) plan.StartOfDay = Math.Max(0, current - goal.Count);
            plan.Update(current);
        }
        else Schedule(0);
    }
}
