using System;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P2SanctityOfTheWard2;

public sealed class DsrP2SanctityOfTheWard2SettingsWindow
{
    public DsrP2SanctityOfTheWard2StateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto")) ResetAll();
        if (SettingsGrid.Begin("##dsrp2sanctity2"))
        {
            SettingsGrid.Row("Prey on:");
            DrawChoices("prey", ["Tanks and healers", "DPS"], [true, false], Overrides.PreyOnSupports, v => Overrides.PreyOnSupports = v);
            SettingsGrid.Row("Hiemal Storm on:");
            DrawChoices("storm", ["Tanks and healers", "DPS"], [true, false], Overrides.StormsOnSupports, v => Overrides.StormsOnSupports = v);
            SettingsGrid.PlayerRow("Prey:");
            DrawChoices("myprey", ["Prey", "No Prey"], [true, false], Overrides.Prey.Mine, v => Overrides.Prey.Mine = v);
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.PreyOnSupports = null;
        Overrides.StormsOnSupports = null;
        Overrides.Prey.Clear();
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
