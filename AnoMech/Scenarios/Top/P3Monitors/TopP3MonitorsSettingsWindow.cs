using System;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Top.P3Monitors;

public sealed class TopP3MonitorsSettingsWindow
{
    public TopP3MonitorsStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.BossRight = null;
            Overrides.Monitor.Clear();
        }
        if (SettingsGrid.Begin("##topp3monitors"))
        {
            SettingsGrid.Row("Omega's monitor:");
            DrawChoices("boss", ["Right (east)", "Left (west)"], [true, false], Overrides.BossRight, v => Overrides.BossRight = v);
            SettingsGrid.PlayerRow("Monitor:");
            DrawChoices("mine", ["Have one", "None"], [true, false], Overrides.Monitor.Mine, v => Overrides.Monitor.Mine = v);
            SettingsGrid.End();
        }
    }

    private static void DrawChoices<T>(string id, string[] labels, T[] values, T? current, Action<T?> set) where T : struct
    {
        if (ImGui.RadioButton($"Auto##{id}", current == null)) set(null);
        for (var i = 0; i < labels.Length; i++)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{labels[i]}##{id}{i}", current is { } c && c.Equals(values[i]))) set(values[i]);
        }
    }
}
