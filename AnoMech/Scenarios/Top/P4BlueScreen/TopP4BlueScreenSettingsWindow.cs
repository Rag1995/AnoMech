using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Top.P4BlueScreen;

public sealed class TopP4BlueScreenSettingsWindow
{
    public TopP4BlueScreenStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto")) Overrides.StackTarget.Clear();
        if (SettingsGrid.Begin("##topp4bluescreen"))
        {
            SettingsGrid.PlayerRow("Stack marker:");
            var mine = Overrides.StackTarget.Mine;
            if (ImGui.RadioButton("Auto##p4stack", mine == null)) Overrides.StackTarget.Mine = null;
            ImGui.SameLine();
            if (ImGui.RadioButton("Every round##p4stack", mine == true)) Overrides.StackTarget.Mine = true;
            ImGui.SameLine();
            if (ImGui.RadioButton("Never##p4stack", mine == false)) Overrides.StackTarget.Mine = false;
            SettingsGrid.End();
        }
    }
}
