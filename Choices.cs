namespace CCDailyGoal;

internal record Choice(uint Id, string Name, int Total, string Unit)
{
    public static readonly Choice[] Options =
    [
        new(0, "Custom match total", 0, "matches"),
        new(1440, "Raised by Wolves", 1000, "matches"),
        new(1435, "Battle Bred I", 1, "matches"),
        new(1436, "Battle Bred II", 50, "matches"),
        new(1437, "Battle Bred III", 100, "matches"),
        new(1438, "Battle Bred IV", 200, "matches"),
        new(1439, "Battle Bred V", 500, "matches"),
        new(1441, "Blood Born I", 1, "wins"),
        new(1442, "Blood Born II", 50, "wins"),
        new(1443, "Blood Born III", 100, "wins"),
        new(1444, "Blood Born IV", 200, "wins"),
        new(1445, "Blood Born V", 500, "wins"),
        new(1446, "The Young and the Relentless", 1000, "wins"),
        new(1747, "Mama Said Knock You Out I", 1, "KOs"),
        new(1748, "Mama Said Knock You Out II", 100, "KOs"),
        new(1749, "Mama Said Knock You Out III", 300, "KOs"),
        new(1750, "Mama Said Knock You Out IV", 1000, "KOs"),
        new(1751, "Mama Said Knock You Out V", 5000, "KOs"),
        new(1752, "How Can I Help I", 1, "assists"),
        new(1753, "How Can I Help II", 100, "assists"),
        new(1754, "How Can I Help III", 300, "assists"),
        new(1755, "How Can I Help IV", 1000, "assists"),
        new(1756, "How Can I Help V", 5000, "assists"),
        new(3041, "Crystal Lining I", 1, "wins"),
        new(3042, "Crystal Lining II", 50, "wins"),
        new(3043, "Crystal Lining III", 100, "wins"),
        new(3044, "Crystal Lining IV", 500, "wins"),
        new(3045, "Crystal Lining V", 1000, "wins"),
    ];
}
