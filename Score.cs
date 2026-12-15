using System.Buffers.Binary;
using System.Text;

namespace CCDailyGoal;

internal enum Role { None, Tank, Melee, PhysicalRanged, MagicalRanged, Healer }

internal readonly record struct Score(Role Role, int Kills, int Assists, bool Victory, int Seconds = 0)
{
    internal static Role JobRole(uint job) => job switch
    {
        19 or 21 or 32 or 37 => Role.Tank,
        20 or 22 or 30 or 34 or 39 or 41 => Role.Melee,
        23 or 31 or 38 => Role.PhysicalRanged,
        25 or 27 or 35 or 42 => Role.MagicalRanged,
        24 or 28 or 33 or 40 => Role.Healer,
        _ => Role.None
    };

    internal static string Label(Role role) => role switch
    {
        Role.PhysicalRanged => "Physical ranged",
        Role.MagicalRanged => "Magical ranged",
        _ => role.ToString()
    };

    // Participant results layout documented by PvpStats. See THIRD-PARTY.txt.
    internal const int Length = 0x48 + 10 * 0x50;
    internal static Score? Read(ReadOnlySpan<byte> result, ulong id, string name, uint world)
    {
        if (result.Length < Length || id == 0 || result[0x3c] is not (1 or 2)) return null;
        for (int i = 0; i < 10; i++)
        {
            var row = result.Slice(0x48 + i * 0x50, 0x50);
            var role = JobRole(row[0x1e]);
            if (role == Role.None) continue;
            if (BinaryPrimitives.ReadUInt64LittleEndian(row[8..]) != id)
            {
                if (world == 0 || BinaryPrimitives.ReadUInt16LittleEndian(row[0x1c..]) != world ||
                    string.IsNullOrEmpty(name)) continue;
                var text = row[0x26..];
                var end = text.IndexOf((byte)0);
                if (end < 0 || Encoding.UTF8.GetString(text[..end]) != name) continue;
            }
            return new Score(role, row[0x1f], row[0x21], result[0x3c] == 1,
                BinaryPrimitives.ReadUInt16LittleEndian(result[0x10..]));
        }
        return null;
    }
}
