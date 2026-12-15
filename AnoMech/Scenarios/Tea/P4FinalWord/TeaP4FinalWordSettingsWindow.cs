using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Tea.P4FinalWord;

public sealed class TeaP4FinalWordSettingsWindow
{
    public TeaP4FinalWordStateOverrides Overrides { get; } = new();

    private static readonly string[] DebuffLabels =
        ["Random", "Big light (Contact Regulation)", "Small light (Contact Prohibition)", "Big dark (Escape Detection)", "Small dark (Escape Prohibition)"];
    private static readonly string[] OrdainedLabels = ["Random", "Motion", "Stillness"];
    private static readonly string[] SightLabels = ["Random", "Stack", "Spread"];

    public void Draw()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.MyDebuff = null;
            Overrides.FirstMotion = null;
            Overrides.StackFirst = null;
        }
        if (!SettingsGrid.Begin("##teap4finalword")) return;

        SettingsGrid.Row("Your debuff:");
        var debuff = Overrides.MyDebuff is { } mine ? (int)mine + 1 : 0;
        SettingsGrid.ItemWidth(220);
        if (ImGui.Combo("##teap4fwdebuff", ref debuff, DebuffLabels, DebuffLabels.Length))
            Overrides.MyDebuff = debuff == 0 ? null : (FinalWordDebuff)(debuff - 1);

        SettingsGrid.Row("First Ordained:");
        var first = Overrides.FirstMotion is { } motion ? motion ? 1 : 2 : 0;
        SettingsGrid.ItemWidth(220);
        if (ImGui.Combo("##teap4fwordained", ref first, OrdainedLabels, OrdainedLabels.Length))
            Overrides.FirstMotion = first == 0 ? null : first == 1;

        SettingsGrid.Row("First Optical Sight:");
        var sight = Overrides.StackFirst is { } stack ? stack ? 1 : 2 : 0;
        SettingsGrid.ItemWidth(220);
        if (ImGui.Combo("##teap4fwsight", ref sight, SightLabels, SightLabels.Length))
            Overrides.StackFirst = sight == 0 ? null : sight == 1;
        SettingsGrid.End();
    }
}
