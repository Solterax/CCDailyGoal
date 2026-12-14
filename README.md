# CC Daily Goal

A Dalamud overlay for daily Crystalline Conflict matches. Each character has a separate target (initially 10) and count. The window opens at every login. Both progress bars shift from red through gold to green and turn pink at or above 100%. Drag the title bar to reposition it or close it for the rest of the session.

Use **Settings** or **/ccgoal** to change the daily target. Set **Played today** to include matches completed before installation or correct a missed result, then select **Save**.

- Red means matches remain. At the target the text turns green and shows +0 extra. Further matches increase the extra count.
- The count resets at local midnight, including while logged in. A match belongs to the date it finishes.
- The plugin listens for Dalamud duty completions in the seven current CC arenas, including custom variants. Wins and losses both qualify. It ignores custom completions while the spectator agent is active. It cannot retrieve past results while disabled.

## Install

Add the [Solterax catalogue](https://raw.githubusercontent.com/Solterax/DalamudPlugins/main/pluginmaster.json) under Experimental in /xlsettings. Search for **CC Daily Goal** in /xlplugins.

## Development

Use .NET 10 and Dalamud API 15. Set DalamudLibPath to the directory containing Dalamud.dll.

```powershell
dotnet build -c Release "-p:DalamudLibPath=$env:DALAMUD_HOME"
dotnet run --project tests
```

For an in-game check, set the target to one and played today to zero. Finish a match and verify the overlay turns green exactly once. Finish another and check for +1 extra. Relog to check persistence.

## Deadline goals

Open **/ccgoal**, enable **Track a goal by date**, choose a goal, enter the last day in YYYY-MM-DD format and save. This is separate from the daily match counter.

- **Raised by Wolves** uses game achievement 1440, including qualifying Feast and Crystalline Conflict matches. Other choices track wins, KOs or assists in their own units. The game decides what qualifies.
- **Custom match total** starts from the cumulative amount you enter, including today. Each subsequent tracked match adds one. Edit this total separately from the daily count.
- Both today and the end date count. With 793/1,000 and ten days left, the pace is 21 per day. After ten more matches the average drops to 20 per day and 11 remain for today. Today's quota starts at first sync or local midnight. Missed days increase the pace automatically.
- The plugin requests the selected achievement at login, after a tracked match and every five minutes. Close the game achievement window before refreshing. If unavailable, the last saved value is marked or the overlay waits for the first result.
- Disabling this option and saving clears the current plan. Switching goals replaces it. Game achievement data is never modified.
