using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace AnoMech.Core.Native.Interfaces;

// Party head markers as the client holds them. Out of a party the game marks client-side, so a
// sign the player puts on a sim member through the party list or /mk lands here too.
public interface IHeadMarkers
{
    // Who wears the sign; default when nobody does.
    GameObjectId Wearer(Sign sign);
}
