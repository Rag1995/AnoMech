using System.Collections.Generic;
using AnoMech.Core.Native.Interfaces;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace AnoMech.Tests;

internal sealed class FakeHeadMarkers : IHeadMarkers
{
    public readonly Dictionary<Sign, GameObjectId> Signs = new();

    public GameObjectId Wearer(Sign sign) => Signs.GetValueOrDefault(sign);
}
