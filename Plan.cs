namespace CCDailyGoal;

public sealed class Plan
{
    public uint AchievementId { get; set; }
    public int EndDay { get; set; }
    public int Total { get; set; }
    public int? Current { get; set; }
    public int? StartOfDay { get; set; }

    public void Update(int value)
    {
        Current = value;
        StartOfDay ??= value;
    }

    public (int Days, int Left, int Pace, int TodayLeft) Calculate(int day)
    {
        var days = Math.Max(0, EndDay - day + 1);
        var left = Math.Max(0, Total - Current!.Value);
        if (days == 0 || left == 0) return (days, left, 0, 0);
        var start = StartOfDay ?? Current.Value;
        var quota = (int)Math.Ceiling((Total - start) / (double)days);
        return (days, left, (int)Math.Ceiling(left / (double)days),
            Math.Clamp(start + quota - Current.Value, 0, left));
    }
}
