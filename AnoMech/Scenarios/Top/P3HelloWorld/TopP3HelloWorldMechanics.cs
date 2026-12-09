using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;
using Actions = AnoMech.Scenarios.Top.TopActions;

namespace AnoMech.Scenarios.Top.P3HelloWorld;

// What Hello, World judges from live positions: rots passing on touch and going off where they end
// up, each tower taking exactly one player whose defect the matching rot must clear in time.
// Contact is centre to centre. UNVERIFIED: the contact, explosion and tower radii, taken from a
// single replay's reconstruction.
public sealed class TopP3HelloWorldMechanics(SimWorld world, Func<SimEnemy?> caster)
{
    public const float ContactRadius = 3f;
    public const float RotDuration = 27f;
    public const float RotExplosionRadius = 6f;
    public const float TowerRadius = 6f;
    public const float DefectDuration = 10f;

    private readonly Dictionary<PartyRole, (ushort Rot, float Until)> rots = new();
    private readonly Dictionary<PartyRole, (ushort Defect, float Until)> defects = new();
    private float elapsed;

    public void Reset()
    {
        rots.Clear();
        defects.Clear();
        elapsed = 0f;
    }

    public static ushort DebuggerFor(ushort rot) =>
        rot == StatusId.CriticalUnderflowBug ? StatusId.UnderflowDebugger : StatusId.PerformanceDebugger;

    private static ushort DefectClearedBy(ushort rot) =>
        rot == StatusId.CriticalUnderflowBug ? StatusId.CascadingLatentDefect : StatusId.LatentPerformanceDefect;

    public void Infect(PartyRole role, ushort rot)
    {
        if (world.Party.Get(role) is not { } player || !player.IsAlive() || player.HasStatus(DebuggerFor(rot))) return;
        if (rots.TryGetValue(role, out var held))
        {
            if (held.Rot == rot) return;
            player.RemoveStatus(held.Rot);
        }
        rots[role] = (rot, elapsed + RotDuration);
        player.AddStatus(rot, RotDuration);
    }

    public void ResolveTower(Vector2 tower, ushort defect)
    {
        var inside = Enum.GetValues<PartyRole>()
            .Where(r => world.Party.Get(r) is { } p && p.IsAlive() && Vector2.Distance(Xz(p.Position), tower) <= TowerRadius)
            .ToList();
        if (inside.Count != 1)
        {
            world.Party.WipeAllPlayers(SimCharacterDeathExtensions.Environment, $"Hello, World: {inside.Count} players in a tower, it takes exactly one");
            return;
        }
        world.Party.Get(inside[0])!.AddStatus(defect, DefectDuration);
        defects[inside[0]] = (defect, elapsed + DefectDuration);
    }

    public void Tick(float now)
    {
        elapsed = now;
        foreach (var (role, defect) in defects.ToList())
        {
            if (elapsed < defect.Until) continue;
            defects.Remove(role);
            world.Party.WipeAllPlayers(SimCharacterDeathExtensions.Environment, "Hello, World: a tower's defect ran out before the matching rot cleared it");
        }
        foreach (var (role, rot) in rots.ToList())
        {
            if (world.Party.Get(role) is not { } holder || !holder.IsAlive())
            {
                rots.Remove(role);
                continue;
            }
            if (elapsed >= rot.Until) GoOff(role, holder, rot.Rot);
        }
        PassOnTouch();
    }

    // A snapshot, so a rot can't run through several people in one tick; the older holder wins a tie.
    private void PassOnTouch()
    {
        var snapshot = rots.OrderBy(r => r.Value.Until).ToList();
        foreach (var (source, held) in snapshot)
        {
            if (!rots.TryGetValue(source, out var still) || still.Rot != held.Rot) continue;
            if (world.Party.Get(source) is not { } holder || !holder.IsAlive()) continue;
            foreach (var target in Enum.GetValues<PartyRole>())
            {
                if (target == source || world.Party.Get(target) is not { } other || !other.IsAlive()) continue;
                if (Vector2.Distance(Xz(holder.Position), Xz(other.Position)) <= ContactRadius) Infect(target, held.Rot);
            }
        }
    }

    private void GoOff(PartyRole role, SimCharacter holder, ushort rot)
    {
        rots.Remove(role);
        holder.RemoveStatus(rot);
        caster()?.CastFromHelper(rot == StatusId.CriticalUnderflowBug ? Actions.CriticalUnderflowBug : Actions.CriticalPerformanceBug,
            at: new Placement(holder.Position, 0f));
        var explosion = rot == StatusId.CriticalUnderflowBug ? ActionId.CriticalUnderflowBug : ActionId.CriticalPerformanceBug;
        foreach (var other in world.Party.ActiveMembers().Where(m => m.IsAlive() && m != holder).ToList())
            if (Vector2.Distance(Xz(other.Position), Xz(holder.Position)) <= RotExplosionRadius)
                other.Die(explosion, "caught in someone else's rot going off");
        var cleared = DefectClearedBy(rot);
        if (defects.TryGetValue(role, out var defect) && defect.Defect == cleared)
        {
            defects.Remove(role);
            holder.RemoveStatus(cleared);
        }
        holder.AddStatus(DebuggerFor(rot));
    }

    private static Vector2 Xz(Vector3 v) => new(v.X, v.Z);
}
