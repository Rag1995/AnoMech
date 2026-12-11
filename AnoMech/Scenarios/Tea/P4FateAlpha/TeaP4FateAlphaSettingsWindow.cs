using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Tea.P4FateAlpha;

public sealed class TeaP4FateAlphaSettingsWindow
{
    public TeaP4FateAlphaStateOverrides Overrides { get; } = new();

    private static readonly string[] OrdainedLabels = ["Random", "Motion", "Stillness"];
    private static readonly string[] SafeLabels = ["Random", "NNW (2nd from west)", "NNE (3rd from west)"];
    private static readonly string[] DebuffLabels = ["Random", "Defamation", "Shared Sentence", "Aggravated Assault", "None"];

    public void Draw()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.FirstMotion = null;
            Overrides.SecondMotion = null;
            Overrides.SafeEast = null;
            Overrides.MyDebuff = null;
        }
        if (!SettingsGrid.Begin("##teap4alpha")) return;

        SettingsGrid.Row("First Ordained:");
        var first = Overrides.FirstMotion is { } m1 ? m1 ? 1 : 2 : 0;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##teap4first", ref first, OrdainedLabels, OrdainedLabels.Length))
            Overrides.FirstMotion = first == 0 ? null : first == 1;

        SettingsGrid.Row("Second Ordained:");
        var second = Overrides.SecondMotion is { } m2 ? m2 ? 1 : 2 : 0;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##teap4second", ref second, OrdainedLabels, OrdainedLabels.Length))
            Overrides.SecondMotion = second == 0 ? null : second == 1;

        SettingsGrid.Row("Safe Alexander:");
        var safe = Overrides.SafeEast is { } east ? east ? 2 : 1 : 0;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##teap4safe", ref safe, SafeLabels, SafeLabels.Length))
            Overrides.SafeEast = safe == 0 ? null : safe == 2;

        SettingsGrid.Row("Your punishment:");
        var debuff = Overrides.MyDebuff switch
        {
            FateAlphaDebuff.Defamation => 1,
            FateAlphaDebuff.SharedSentence => 2,
            FateAlphaDebuff.AggravatedAssault => 3,
            FateAlphaDebuff.None => 4,
            _ => 0,
        };
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##teap4debuff", ref debuff, DebuffLabels, DebuffLabels.Length))
            Overrides.MyDebuff = debuff switch
            {
                1 => FateAlphaDebuff.Defamation,
                2 => FateAlphaDebuff.SharedSentence,
                3 => FateAlphaDebuff.AggravatedAssault,
                4 => FateAlphaDebuff.None,
                _ => null,
            };
        SettingsGrid.End();
    }
}
