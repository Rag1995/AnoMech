using System;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Top.P3ColossalBlow;

public sealed class TopP3ColossalBlowSettingsWindow
{
    public TopP3ColossalBlowStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto")) ResetAll();
        if (SettingsGrid.Begin("##topp3colossal"))
        {
            SettingsGrid.Row("First arms:");
            DrawChoices("arms", ["North/SW/SE", "South/NW/NE"], [true, false], Overrides.NorthFirst, v => Overrides.NorthFirst = v);
            SettingsGrid.PlayerRow("Sniper Cannon:");
            DrawChoices("sniper", ["Spread", "Stack", "None"], [SniperFodder.Spread, SniperFodder.Stack, SniperFodder.None], Overrides.Fodder.Mine, v => Overrides.Fodder.Mine = v);
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.NorthFirst = null;
        Overrides.Fodder.Clear();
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
