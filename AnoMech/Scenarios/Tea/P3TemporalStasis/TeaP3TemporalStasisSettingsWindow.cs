using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Tea.P3TemporalStasis;

public sealed class TeaP3TemporalStasisSettingsWindow
{
    public TeaP3TemporalStasisStateOverrides Overrides { get; } = new();

    private static readonly string[] SideLabels = ["Random", "Brute Justice west", "Brute Justice east"];
    private static readonly string[] DebuffLabels =
        ["Random", "None", "Aggravated Assault (lightning)", "House Arrest (green)", "Restraining Order (blue)"];

    public void Draw()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.BruteJusticeWest = null;
            Overrides.MyDebuff = null;
        }
        if (!SettingsGrid.Begin("##teap3stasis")) return;

        SettingsGrid.Row("Robots:");
        var side = Overrides.BruteJusticeWest is { } west ? west ? 1 : 2 : 0;
        SettingsGrid.ItemWidth(220);
        if (ImGui.Combo("##teap3stasisside", ref side, SideLabels, SideLabels.Length))
            Overrides.BruteJusticeWest = side == 0 ? null : side == 1;

        SettingsGrid.Row("Your debuff:");
        var debuff = Overrides.MyDebuff is { } mine ? (int)mine + 1 : 0;
        SettingsGrid.ItemWidth(220);
        if (ImGui.Combo("##teap3stasisdebuff", ref debuff, DebuffLabels, DebuffLabels.Length))
            Overrides.MyDebuff = debuff == 0 ? null : (StasisDebuff)(debuff - 1);
        SettingsGrid.End();
    }
}
