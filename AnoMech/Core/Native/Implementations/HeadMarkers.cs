using AnoMech.Core.Native.Interfaces;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.Game.UI;

namespace AnoMech.Core.Native.Implementations;

internal sealed unsafe class HeadMarkers : IHeadMarkers
{
    private const int SlotCount = 17;

    public GameObjectId Wearer(Sign sign)
    {
        var idx = (int)sign;
        if (idx < 0 || idx >= SlotCount) return default;
        var controller = MarkingController.Instance();
        return controller == null ? default : controller->Markers[idx];
    }
}
