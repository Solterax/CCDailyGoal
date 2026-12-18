using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace CCDailyGoal;

public sealed partial class Plugin
{
    private static readonly Theme EditorStyle = new();
    private static readonly string[] Groups = ["Window", "Text", "Progress"];
    private static readonly int[] Boundaries = [0, (int)Tone.Text, (int)Tone.Track, Theme.Labels.Length];
    private bool focusAppearance;
    private int group, previewGoal;
    private int previewProgress = 50;

    private void OpenAppearance()
    {
        if (draft == null)
        {
            draft = new Theme(savedTheme.Export());
            library = new(config.CustomThemes, StringComparer.OrdinalIgnoreCase);
            selectedTheme = config.ActiveThemeName is { } name && library.ContainsKey(name) ? name : null;
            themeName = selectedTheme ?? "";
            libraryChanged = false;
            themeMessage = "";
        }
        focusAppearance = true;
    }

    private void DrawAppearance(Theme edit)
    {
        var open = true;
        var s = Unit;
        var wide = ImGui.GetIO().DisplaySize.X > s * 58;
        if (focusAppearance) ImGui.SetNextWindowFocus();
        focusAppearance = false;
        PushPalette(EditorStyle);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(s * .9f));
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(s * .5f, s * .36f));
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(s * .5f, s * .48f));
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, s * .25f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, s * .45f);
        try
        {
            var show = ImGui.Begin("CC Daily Goal | Appearance", ref open,
                ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoCollapse);
            try
            {
                if (!show || !open) return;
                ImGui.BeginGroup();
                DrawEditor(edit);
                ImGui.EndGroup();
                if (wide) ImGui.SameLine(0, s * 1.2f);
                else ImGui.Separator();
                ImGui.BeginGroup();
                DrawSample(edit);
                ImGui.EndGroup();
            }
            finally { ImGui.End(); }
        }
        finally
        {
            ImGui.PopStyleVar(5);
            ImGui.PopStyleColor(Palette.Length);
            if (!open) draft = null;
        }
    }

    private static bool ActionButton(string name, bool enabled)
    {
        ImGui.BeginDisabled(!enabled);
        var hit = ImGui.Button(name);
        ImGui.EndDisabled();
        return enabled && hit;
    }

    private void DrawEditor(Theme edit)
    {
        var s = Unit;
        var x = ImGui.GetCursorPosX();
        DrawThemeLibrary(edit);
        ImGui.Spacing();
        for (int i = 0; i < Groups.Length; i++)
        {
            if (i > 0) ImGui.SameLine();
            var changed = 0;
            for (int k = Boundaries[i]; k < Boundaries[i + 1]; k++)
                if (edit.Changed((Tone)k)) changed++;
            var label = Groups[i] + (changed > 0 ? $" ({changed})" : "");
            if (group == i) ImGui.PushStyleColor(ImGuiCol.Button, EditorStyle[Tone.Bar]);
            bool clicked = ImGui.Button($"{label}##group{i}", new Vector2(s * 8, 0));
            if (group == i) ImGui.PopStyleColor();
            if (clicked) group = i;
        }
        ImGui.Spacing();
        for (int i = Boundaries[group]; i < Boundaries[group + 1]; i++)
        {
            var tone = (Tone)i;
            ImGui.PushID(i);
            ImGui.AlignTextToFramePadding();
            ImGui.TextUnformatted(Theme.Labels[i]);
            ImGui.SameLine(x + s * 11);
            var col = edit[tone];
            var rgb = new Vector3(col.X, col.Y, col.Z);
            ImGui.SetNextItemWidth(s * 8.7f);
            if (ImGui.ColorEdit3("##rgb", ref rgb, ImGuiColorEditFlags.DisplayHex |
                ImGuiColorEditFlags.NoOptions | ImGuiColorEditFlags.NoLabel))
                edit[tone] = new Vector4(rgb, 1);
            ImGui.SameLine(x + s * 20.25f);
            if (ActionButton("Reset", edit.Changed(tone))) edit.Reset(tone);
            ImGui.PopID();
        }
        for (int i = Boundaries[group + 1] - Boundaries[group]; i < 7; i++)
            ImGui.Dummy(new Vector2(1, ImGui.GetFrameHeight()));
        ImGui.Spacing();
        if (ActionButton("Reset theme", edit.Changes > 0)) edit.Apply(0);
        ImGui.SameLine();
        ImGui.TextDisabled(edit.Changes == 0 ? "Default colours" : $"{edit.Changes} changed");
        ImGui.Spacing();
        bool dirty = libraryChanged || selectedTheme != config.ActiveThemeName || !edit.Same(savedTheme);
        if (ActionButton("Save", dirty))
        {
            if (selectedTheme != null) library[selectedTheme] = edit.Export();
            config.CustomThemes = library;
            config.ActiveThemeName = selectedTheme;
            config.ThemeColours = edit.Export();
            pi.SavePluginConfig(config);
            savedTheme = edit;
            draft = null;
        }
        ImGui.SameLine();
        if (ActionButton("Cancel", dirty)) draft = null;
        ImGui.SameLine();
        ImGui.TextDisabled(dirty ? "Unsaved changes" : VersionLabel);
    }

    private static readonly (string Name, string Title, int Value, int Total, string Unit, int Done, int Quota, int Days, string Time)[] Samples =
    [
        ("Raised by Wolves", "Hungry Wolf", 825, 1000, "matches", 5, 10, 18, "23m"),
        ("Leader of the Pack", "The Alpha Wolf", 4718, 5000, "wins", 3, 6, 48, "27m"),
        ("A Stalwart to Remember", "The Unmoving", 962, 1000, "tank wins", 2, 4, 10, "18m")
    ];

    private void DrawSample(Theme edit)
    {
        var s = Unit;
        var width = s * 25;
        PushPalette(edit);
        ImGui.PushStyleColor(ImGuiCol.ChildBg, edit[Tone.Surface]);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(s * .75f));
        try
        {
            if (ImGui.BeginChild("##sample", new Vector2(width, s * 24), true))
            {
                var origin = ImGui.GetCursorScreenPos();
                ImGui.GetWindowDrawList().AddRectFilled(origin - new Vector2(s * .75f),
                    origin + new Vector2(width - s * .75f, s * 1.45f), ImGui.GetColorU32(edit[Tone.Bar]));
                Pair("CC Daily Goal", "Streak 3", edit[Tone.Heading], edit[Tone.Streak]);
                ImGui.Dummy(new Vector2(1, s * .15f));
                Pair($"{previewProgress} / 100 matches today",
                    previewProgress == 100 ? "Goal met" : $"{100 - previewProgress} remaining",
                    edit[Tone.Text], previewProgress == 100 ? edit[Tone.Met] : edit[Tone.Remaining]);
                Bar(previewProgress, 100);
                Pair("16 kills  ·  32 assists", "Tank  ·  2 wins", edit[Tone.Muted], edit[Tone.Muted]);
                ImGui.Separator();
                Pair("ACHIEVEMENT", $"{previewGoal + 1} / 3", edit[Tone.Muted], edit[Tone.Muted]);
                var avail = Width;
                ImGui.PushStyleColor(ImGuiCol.Text, edit[Tone.Controls]);
                if (ImGui.ArrowButton("##prev", ImGuiDir.Left)) previewGoal = (previewGoal + 2) % 3;
                ImGui.SameLine();
                ImGui.SetNextItemWidth(avail - 2 * (ImGui.GetFrameHeight() + ImGui.GetStyle().ItemSpacing.X));
                if (ImGui.BeginCombo("##sampleChoice", Samples[previewGoal].Name))
                {
                    for (int i = 0; i < Samples.Length; i++)
                        if (ImGui.Selectable(Samples[i].Name, i == previewGoal)) previewGoal = i;
                    ImGui.EndCombo();
                }
                ImGui.SameLine();
                if (ImGui.ArrowButton("##next", ImGuiDir.Right)) previewGoal = (previewGoal + 1) % 3;
                ImGui.PopStyleColor();
                var sample = Samples[previewGoal];
                ImGui.TextColored(edit[Tone.Reward], sample.Title);
                Pair($"{sample.Value:N0} / {sample.Total:N0} {sample.Unit}", $"{100d * sample.Value / sample.Total:F1}%", edit[Tone.Text], edit[Tone.Muted]);
                Bar(sample.Value, sample.Total);
                Pair($"{sample.Total - sample.Value:N0} left", $"{sample.Days} days left", edit[Tone.Muted], edit[Tone.Muted]);
                Pair($"Today   {sample.Done} / {sample.Quota}", $"{sample.Quota - sample.Done} more", edit[Tone.Text], edit[Tone.Remaining]);
                ImGui.TextDisabled($"About {sample.Time} of play left today");
                Pair("Target date", DateTime.Today.AddDays(sample.Days - 1).ToString("dd MMM yyyy"), edit[Tone.Muted], edit[Tone.Text]);
                ImGui.Separator();
                Pair("Manage goals (3)", "Avg 4:30  ·  55% wins", edit[Tone.Controls], edit[Tone.Muted]);
            }
            ImGui.EndChild();
        }
        finally
        {
            ImGui.PopStyleVar();
            ImGui.PopStyleColor(Palette.Length + 1);
        }
        ImGui.TextUnformatted("Preview daily progress");
        ImGui.SetNextItemWidth(width);
        ImGui.SliderInt("##progress", ref previewProgress, 0, 100, "%d%%", ImGuiSliderFlags.AlwaysClamp);
    }
}
