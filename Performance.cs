namespace CCDailyGoal;

// Stored per character. Only actual result rows contribute to these denominators.
public sealed class Performance
{
    public long Games { get; set; }
    public long Wins { get; set; }
    public long Kills { get; set; }
    public long Assists { get; set; }
    public long Timed { get; set; }
    public long Seconds { get; set; }

    internal void Add(Score score)
    {
        Games++;
        if (score.Victory) Wins++;
        Kills += score.Kills;
        Assists += score.Assists;
        if (score.Seconds > 0)
        {
            Timed++;
            Seconds += score.Seconds;
        }
    }

    internal double Average => Timed == 0 ? 0 : (double)Seconds / Timed;
    internal double WinRate => Games == 0 ? 0 : (double)Wins / Games;
    internal double KillsPerMatch => Games == 0 ? 0 : (double)Kills / Games;
    internal double AssistsPerMatch => Games == 0 ? 0 : (double)Assists / Games;

    internal static Role RequiredRole(uint id) => id switch
    {
        >= 1447 and <= 1451 => Role.Tank,
        >= 1452 and <= 1456 => Role.Melee,
        >= 1457 and <= 1461 => Role.PhysicalRanged,
        >= 1462 and <= 1466 => Role.MagicalRanged,
        >= 1467 and <= 1471 => Role.Healer,
        _ => Role.None
    };

    internal Estimate? Forecast(int remaining, string unit)
    {
        if (remaining <= 0) return new Estimate(0, 0);
        var earned = unit switch
        {
            "matches" => Games,
            "KOs" => Kills,
            "assists" => Assists,
            _ when unit.EndsWith("wins", StringComparison.Ordinal) => Wins,
            _ => 0
        };
        if (earned <= 0 || Timed == 0 || Games == 0) return null;
        var matches = (long)Math.Ceiling((decimal)remaining * Games / earned);
        return new Estimate(matches, (long)Math.Ceiling((decimal)matches * Seconds / Timed));
    }
}

internal readonly record struct Estimate(long Matches, long Seconds)
{
    internal string Duration
    {
        get
        {
            var minutes = (Seconds + 59) / 60;
            return minutes < 60 ? $"{minutes}m" : $"{minutes / 60:N0}h {minutes % 60:00}m";
        }
    }
}
