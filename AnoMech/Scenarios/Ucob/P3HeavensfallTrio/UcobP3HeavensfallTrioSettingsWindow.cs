using System;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Ucob.P3HeavensfallTrio;

public sealed class UcobP3HeavensfallTrioSettingsWindow
{
    public UcobP3HeavensfallTrioStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto")) ResetAll();
        if (SettingsGrid.Begin("##ucobp3heavensfall"))
        {
            SettingsGrid.Row("Nael lands:");
            DrawDirections("nael", Direction.All, Overrides.Nael, v => Overrides.Nael = v);
            SettingsGrid.Row("Twintania / Bahamut:");
            DrawChoices("arrangement",
                ["T+45° B+90°", "B+45° T+90°", "T-45° B-90°", "B-45° T-90°", "T-45° B+45°", "T+45° B-45°"],
                [0, 1, 2, 3, 4, 5], Overrides.Arrangement, v => Overrides.Arrangement = v);
            SettingsGrid.Row("Thermionic Burst turns:");
            DrawChoices("turn", ["Clockwise", "Counterclockwise"], [1, -1], Overrides.Turn, v => Overrides.Turn = v);
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.Nael = null;
        Overrides.Arrangement = null;
        Overrides.Turn = null;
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
