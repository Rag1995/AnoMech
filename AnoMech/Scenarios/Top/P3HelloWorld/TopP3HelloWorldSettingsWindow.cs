using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Top.P3HelloWorld;

public sealed class TopP3HelloWorldSettingsWindow
{
    private static readonly string[] Labels = ["Stack first (red rot)", "Defamation first (blue rot)", "Remote tether first", "Local tether first"];

    public TopP3HelloWorldStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto")) Overrides.PlayerPair = null;
        if (SettingsGrid.Begin("##topp3helloworld"))
        {
            SettingsGrid.PlayerRow("First job:");
            if (ImGui.RadioButton("Auto##hwpair", Overrides.PlayerPair == null)) Overrides.PlayerPair = null;
            for (var i = 0; i < Labels.Length; i++)
            {
                ImGui.SameLine();
                if (ImGui.RadioButton($"{Labels[i]}##hwpair{i}", Overrides.PlayerPair == i)) Overrides.PlayerPair = i;
            }
            SettingsGrid.End();
        }
    }
}
