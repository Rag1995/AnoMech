using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P4BlueScreen;

// The Wave Cannon lines: 6y wide, out from the centre through a player. A spread line takes one
// player; a stack line takes four, and everyone exactly one. Each hit leaves 1.93s of Magic
// Vulnerability Up, so the next hit on that player is lethal. The echo, cast as the spread
// fires, comes back down the same lines 5s later.
public static class TopP4BlueScreenMechanics
{
    public const float LineHalfWidth = 3f;
    public const float LineLength = 100f;

    public static bool LineContains(Vector2 direction, Vector2 point)
    {
        if (direction.LengthSquared() < 0.0001f) return point.LengthSquared() <= LineHalfWidth * LineHalfWidth;
        var unit = Vector2.Normalize(direction);
        var forward = Vector2.Dot(unit, point);
        return forward >= 0f && forward <= LineLength && MathF.Abs(unit.X * point.Y - unit.Y * point.X) <= LineHalfWidth;
    }

    // Everyone on a line shared with someone else.
    public static bool[] FailedSpreads(Vector2?[] positions)
    {
        var failed = new bool[positions.Length];
        foreach (var direction in positions)
        {
            if (direction is not { } d) continue;
            var victims = Enumerable.Range(0, positions.Length).Where(i => positions[i] is { } p && LineContains(d, p)).ToArray();
            if (victims.Length > 1)
                foreach (var victim in victims) failed[victim] = true;
        }
        return failed;
    }

    // Everyone on a line that isn't four, under two lines, or under none.
    public static bool[] FailedStacks(Vector2?[] positions, int[] targets)
    {
        var hits = new int[positions.Length];
        var failed = new bool[positions.Length];
        foreach (var target in targets)
        {
            if (positions[target] is not { } direction)
            {
                Array.Fill(failed, true);
                continue;
            }
            var victims = Enumerable.Range(0, positions.Length).Where(i => positions[i] is { } p && LineContains(direction, p)).ToArray();
            foreach (var victim in victims)
            {
                hits[victim]++;
                if (victims.Length != 4) failed[victim] = true;
            }
        }
        for (var i = 0; i < positions.Length; i++) failed[i] |= positions[i] != null && hits[i] != 1;
        return failed;
    }
}
