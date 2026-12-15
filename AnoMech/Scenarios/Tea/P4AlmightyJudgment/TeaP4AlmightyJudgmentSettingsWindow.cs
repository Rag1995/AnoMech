using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Tea.P4AlmightyJudgment;

public sealed class TeaP4AlmightyJudgmentSettingsWindow
{
    public TeaP4AlmightyJudgmentStateOverrides Overrides { get; } = new();

    // A takes the centre, B the spot south of it, C the one south-east; in TeaP4AlmightyJudgmentState.Orders' order.
    private static readonly string[] OrderLabels = ["Random", "A > B > C", "A > C > B", "B > A > C", "B > C > A", "C > A > B", "C > B > A"];

    public void Draw()
    {
        if (ImGui.Button("Auto")) Overrides.Order = null;
        if (!SettingsGrid.Begin("##teap4judgment")) return;

        SettingsGrid.Row("Circle order:");
        var order = Overrides.Order is { } index ? index + 1 : 0;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##teap4judgmentorder", ref order, OrderLabels, OrderLabels.Length))
            Overrides.Order = order == 0 ? null : order - 1;
        SettingsGrid.End();
    }
}
