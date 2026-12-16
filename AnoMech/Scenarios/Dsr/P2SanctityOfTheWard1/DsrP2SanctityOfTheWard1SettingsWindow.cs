using System;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P2SanctityOfTheWard1;

public sealed class DsrP2SanctityOfTheWard1SettingsWindow
{
    public DsrP2SanctityOfTheWard1StateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto")) ResetAll();
        if (SettingsGrid.Begin("##dsrp2sanctity1"))
        {
            SettingsGrid.Row("Zephirin lands:");
            DrawDirections("zephirin", Direction.Intercardinal, Overrides.Zephirin, v => Overrides.Zephirin = v);
            SettingsGrid.Row("Adelphel lands:");
            DrawChoices("adelphel", ["West (counterclockwise)", "East (clockwise)"], [false, true], Overrides.AdelphelEast, v => Overrides.AdelphelEast = v);
            SettingsGrid.Row("Thordan lands:");
            DrawDirections("thordan", Direction.All, Overrides.Thordan, v => Overrides.Thordan = v);
            SettingsGrid.Row("Eye, clockwise of Thordan:");
            DrawChoices("eye", ["90°", "135°", "180°", "225°", "270°"], [2, 3, 4, 5, 6], Overrides.EyeSteps, v => Overrides.EyeSteps = v);
            SettingsGrid.PlayerRow("Sword:");
            DrawChoices("sword", ["Sword 1", "Sword 2", "None"], [SwordMark.SwordOne, SwordMark.SwordTwo, SwordMark.None], Overrides.Sword.Mine, v => Overrides.Sword.Mine = v);
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.Zephirin = null;
        Overrides.AdelphelEast = null;
        Overrides.Thordan = null;
        Overrides.EyeSteps = null;
        Overrides.Sword.Clear();
    }

    private static void DrawDirections(string id, IReadOnlyList<Direction> directions, Direction? current, Action<Direction?> set)
    {
        if (ImGui.RadioButton($"Auto##{id}", current == null)) set(null);
        foreach (var direction in directions)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{direction.Name()}##{id}{direction.Index()}", current == direction)) set(direction);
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
