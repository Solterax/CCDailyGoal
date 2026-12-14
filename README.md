# CC Daily Goal

A Dalamud overlay for daily Crystalline Conflict matches. Each character has a separate target (initially 10) and count. The window appears at login. Drag the title bar to reposition it or close it for the rest of the session.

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
