# CC Daily Goal

A Dalamud overlay for daily Crystalline Conflict matches. Each character has a separate target (initially 10) and count. The window opens at every login. Both progress bars shift from red through gold to green and turn pink at or above 100%. Click the title-bar arrow, double-click the title bar or right-click it to minimise or restore the overlay. Tracking continues while minimised. Drag the title bar to reposition it. The X closes it for the session. Click the gear for settings or use **/ccgoal**. The clock toggles match history. Click the average and win rate in the footer to expand detailed statistics, estimates and the achievement refresh button. Right-clicking the window body leaves settings unchanged.

Use **Settings** or **/ccgoal** to change the daily target. Set **Played today** to include matches completed before installation or correct a missed result, then select **Save**.

- Red means matches remain. At the target the text turns green and shows +0 extra. Further matches increase the extra count.
- The count resets at local midnight, including while logged in. A match belongs to the date it finishes.
- The plugin listens for Dalamud duty completions in the seven current CC arenas, including custom variants. Wins and losses both qualify. It ignores custom completions while the spectator agent is active. It cannot retrieve past results while disabled.

In **Appearance**, enter a name and choose **Save as new** to keep a custom palette. Select a saved theme to edit its colours, rename it or delete it. **Export to clipboard** copies the current palette and **Import from clipboard** adds a named copy. Click **Save** to keep library and colour changes or **Cancel** to discard them.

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

Click **Manage goals**, tick each achievement you want, enter an end date for each in YYYY-MM-DD format and click **Save goals**. New selections default to 30 days including today. Use the arrows to cycle or the dropdown to jump to a goal. Click the displayed date to edit it. Each character keeps their last viewed goal. Completed goals sort last. Your previous single goal is kept automatically.

- **Leader of the Pack** tracks 5,000 wins across the Feast, the Fold and Crystalline Conflict using achievement 854. The daily pace is measured in wins across all roles.
- **Raised by Wolves** uses game achievement 1440, including qualifying Feast and Crystalline Conflict matches. Other choices track wins, KOs or assists in their own units. The game decides what qualifies.
- **Custom match total** starts from the cumulative amount you enter, including today. Each subsequent tracked match adds one. Edit this total separately from the daily count.
- Both today and the end date count. With 793/1,000 and ten days left, the pace is 21 per day. After ten more matches the average drops to 20 per day and 11 remain for today. Switching achievements keeps today's qualifying progress for each goal, including role-specific wins. Custom matches count only for match totals outside game achievements. Missed days increase the pace automatically.
- The plugin refreshes tracked achievements one at a time at login, after a match and periodically. Requests are spaced at least five seconds apart. The selected achievement gets priority. Close the game achievement window before refreshing. If unavailable, the last saved value is marked or the overlay waits for the first result.
- Untick a goal and save to stop tracking it. Removing a custom total discards its saved amount. Changing the displayed goal preserves all tracked plans. Game achievement data is never modified.

## Daily performance

The login overlay shows kills, assists and wins for your equipped job's role. Open **/ccgoal → Today's role wins** to see all five totals. Jobs in the same role share wins. With a non-PvP job equipped the overlay shows combined wins. All three stats reset at local midnight and are stored per character.

Only casual and ranked participant results count for these stats. Losses contribute kills and assists. Custom matches still count for the original match counter. Daily results start when tracking is enabled and cannot be reconstructed from lifetime achievements. The plugin reads your own scoreboard row using the participant result callback. Game updates can affect result detection. If the callback is unavailable the other counters and deadline planner remain available.

The deadline picker also includes the 10, 50, 100, 500 and 1,000 win milestones for tank, healer, melee, physical ranged and magical ranged. These use the game's achievement totals independently of daily performance.

Result format reference and license are in THIRD-PARTY.txt.

## Match averages and time estimates

Starting with v1.4.0, each character keeps aggregate statistics from casual and ranked scoreboards. The overlay shows average duration (minutes and seconds), win rate, kills per match and assists per match across recorded games. Open **/ccgoal** and expand the footer statistics for today's averages. Daily totals reset at local midnight. Historical averages persist across days. Manually entered counts and matches played before this update do not add samples.

The daily goal uses matches left multiplied by average match duration. Deadline estimates cover both the remaining daily quota and the full goal. Win goals use win rate, kill and assist goals use their respective averages, and role wins use only that role's results and duration. For example, with a 50% win rate and five-minute average, three more wins take an estimated six games or 30 minutes. Estimates round up to whole games and then whole minutes, excluding queues, loading and breaks. They overlap when a match counts toward both goals. A missing duration or zero rate leaves the estimate pending.

## Streak, rewards and history

The title bar shows consecutive local calendar days on which the character met the daily match target. Finishing today adds one day, even if you exceed the target. Yesterday's streak remains visible until today's deadline. Missing an entire day breaks the streak. Adjusting today's count or target updates the streak immediately. The latest saved day can count when upgrading.

Manage goals shows title rewards in gold beside achievement names, even before selection. Search by achievement name or title. The selected reward also appears on the overlay. When the game provides different masculine and feminine titles, both appear. The version beside Save and Cancel comes from the installed plugin assembly.

Select the clock beside **Manage goals** to browse the latest 500 completed matches per character, ten per page. Select **Older** or **Newer** to change pages. Each row shows local finish time, arena, role, result, kills, assists and duration when available. Custom matches and missing scoreboards have blank statistics. Individual records start with v1.5.0. Earlier cumulative statistics are preserved. Manual count corrections do not create or remove match records.

## Appearance

Open **/ccgoal → Appearance** or click the gear and choose **Appearance**. The saved colours apply to all characters. Start with Dalamud blue, Iris, Ember or Sea glass. In Window, Text or Progress, select a swatch or type a six-digit hex colour. Changes preview on the live overlay. The sample achievement picker and progress slider only affect the preview.

Each **Reset** restores one colour to Dalamud blue. **Reset theme** restores all 18 colours across all tabs. Reset controls are disabled when their colours already match the defaults. **Save** and **Cancel** become available when the preview differs from the saved colours. Cancel or close the Appearance window to discard unsaved changes. The editor itself keeps the default colours for readability.

## Completed achievements

**Manage goals** shows how many supported achievements your current character has earned. Completed rows use the Goal met colour. Checkboxes still control tracking. Filter by **All**, **Incomplete** or **Completed**, then search for a title or achievement. Filtering preserves your selections and dates. Custom totals appear only under All and are excluded from the count.

The plugin checks the game unlock list, including achievements you have never selected. While loading, only confirmed completions are shown as completed and the Incomplete filter is disabled. If the list stays unavailable, open the in-game Achievements window. Completed tracked goals appear at the end of the Quick switch list.
