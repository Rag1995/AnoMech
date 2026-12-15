using System;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Tea.P4FateBeta;

public sealed class TeaP4FateBetaSettingsWindow
{
    public TeaP4FateBetaStateOverrides Overrides { get; } = new();

    private static readonly string[] DebuffLabels =
    [
        "Random", "Light beacon", "Light, Shared Sentence", "Light, green tether", "Light, blue tether",
        "Dark beacon", "Dark, no tether", "Dark, green tether", "Dark, blue tether",
    ];
    private static readonly string[] LayoutLabels = ["Random", "Light beacon east", "Light beacon west"];
    private static readonly string[] SightLabels = ["Random", "Stack", "Spread"];
    private static readonly string[] SacramentLabels = ["Random", "1st from west", "2nd from west", "3rd from west", "4th from west"];

    public void Draw()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.MyDebuff = null;
            Overrides.Mirrored = null;
            Overrides.Stack = null;
            Overrides.SacramentClone = null;
        }
        if (!SettingsGrid.Begin("##teap4beta")) return;

        SettingsGrid.Row("Your debuff:");
        var debuff = Overrides.MyDebuff is { } mine ? (int)mine + 1 : 0;
        SettingsGrid.ItemWidth(180);
        if (ImGui.Combo("##teap4betadebuff", ref debuff, DebuffLabels, DebuffLabels.Length))
            Overrides.MyDebuff = debuff == 0 ? null : (FateBetaDebuff)(debuff - 1);

        SettingsGrid.Row("Projections:");
        var layout = Overrides.Mirrored is { } mirrored ? mirrored ? 2 : 1 : 0;
        SettingsGrid.ItemWidth(180);
        if (ImGui.Combo("##teap4betalayout", ref layout, LayoutLabels, LayoutLabels.Length))
            Overrides.Mirrored = layout == 0 ? null : layout == 2;

        SettingsGrid.Row("Optical Sight:");
        var sight = Overrides.Stack is { } stack ? stack ? 1 : 2 : 0;
        SettingsGrid.ItemWidth(180);
        if (ImGui.Combo("##teap4betasight", ref sight, SightLabels, SightLabels.Length))
            Overrides.Stack = sight == 0 ? null : sight == 1;

        // The light beacon east leaves the 3rd Alexander still, west the 2nd.
        SettingsGrid.Row("Radiant Sacrament:");
        var clone = Overrides.SacramentClone is { } index ? index + 1 : 0;
        SettingsGrid.ItemWidth(180);
        if (ImGui.Combo("##teap4betasacrament", ref clone, SacramentLabels, SacramentLabels.Length))
            Overrides.SacramentClone = clone == 0 ? null : Math.Clamp(clone - 1, 0, 3);
        SettingsGrid.End();
    }
}
