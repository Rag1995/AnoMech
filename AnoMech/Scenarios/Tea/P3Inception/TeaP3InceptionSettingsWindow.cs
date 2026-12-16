using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Tea.P3Inception;

public sealed class TeaP3InceptionSettingsWindow
{
    public TeaP3InceptionStateOverrides Overrides { get; } = new();

    private static readonly string[] SideLabels = ["Random", "Alexander Prime north", "Alexander Prime south"];
    private static readonly string[] HeartLabels = ["Random", "NNE", "ENE", "ESE", "SSE", "SSW", "WSW", "WNW", "NNW"];

    public void Draw()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.AlexanderNorth = null;
            Overrides.HeartHeading = null;
        }
        if (!SettingsGrid.Begin("##teap3inception")) return;

        SettingsGrid.Row("Alexander Prime:");
        var side = Overrides.AlexanderNorth is { } north ? north ? 1 : 2 : 0;
        SettingsGrid.ItemWidth(200);
        if (ImGui.Combo("##teap3inceptionside", ref side, SideLabels, SideLabels.Length))
            Overrides.AlexanderNorth = side == 0 ? null : side == 1;

        SettingsGrid.Row("True Heart flies:");
        var heart = Overrides.HeartHeading is { } heading ? (int)((heading - 22.5f) / 45f) + 1 : 0;
        SettingsGrid.ItemWidth(200);
        if (ImGui.Combo("##teap3inceptionheart", ref heart, HeartLabels, HeartLabels.Length))
            Overrides.HeartHeading = heart == 0 ? null : 22.5f + 45f * (heart - 1);
        SettingsGrid.End();
    }
}
