using System;
using System.Collections.Generic;
using System.Linq;
using ArmyCompositionRebalance.Composition;

namespace ArmyCompositionRebalance.Settings;

/// <summary>
/// Custom-Battle style % allocator: changing one unlocked role redistributes the rest
/// among other unlocked roles so the sum stays 100. Locked roles stay fixed.
/// </summary>
internal static class CompositionPercentAllocator
{
    public static readonly TroopType[] EditableTypes =
    {
        TroopType.Infantry,
        TroopType.Skirmisher,
        TroopType.ShockInfantry,
        TroopType.Archer,
        TroopType.Cavalry,
        TroopType.SkirmisherCavalry,
        TroopType.CavalryArcher
    };

    public static void NormalizeToHundred(CulturePreferenceOptions options)
    {
        var values = new Dictionary<TroopType, int>();
        foreach (var t in EditableTypes)
        {
            values[t] = Math.Max(0, (int)Math.Round(options.GetWeight(t)));
        }

        var sum = 0;
        foreach (var v in values.Values)
        {
            sum += v;
        }

        if (sum <= 0)
        {
            var even = 100 / EditableTypes.Length;
            var rem = 100 - even * EditableTypes.Length;
            for (var i = 0; i < EditableTypes.Length; i++)
            {
                options.SetWeight(EditableTypes[i], even + (i == 0 ? rem : 0));
            }

            return;
        }

        if (sum == 100)
        {
            foreach (var pair in values)
            {
                options.SetWeight(pair.Key, pair.Value);
            }

            return;
        }

        var exact = new List<(TroopType Type, double Exact)>();
        foreach (var t in EditableTypes)
        {
            exact.Add((t, values[t] * 100.0 / sum));
        }

        var floors = new List<(TroopType Type, int Value, double Frac)>();
        foreach (var x in exact)
        {
            var floored = (int)Math.Floor(x.Exact);
            floors.Add((x.Type, floored, x.Exact - floored));
        }

        var used = 0;
        foreach (var f in floors)
        {
            used += f.Value;
        }

        var left = 100 - used;
        foreach (var item in floors.OrderByDescending(x => x.Frac).Take(left).ToList())
        {
            for (var i = 0; i < floors.Count; i++)
            {
                if (floors[i].Type == item.Type)
                {
                    floors[i] = (item.Type, item.Value + 1, item.Frac);
                    break;
                }
            }
        }

        foreach (var item in floors)
        {
            options.SetWeight(item.Type, item.Value);
        }
    }

    public static void SetPercent(
        CulturePreferenceOptions options,
        Dictionary<TroopType, bool> locked,
        TroopType changed,
        int newValue)
    {
        var values = new Dictionary<TroopType, int>();
        foreach (var t in EditableTypes)
        {
            values[t] = Math.Max(0, (int)Math.Round(options.GetWeight(t)));
        }

        if (IsLocked(locked, changed))
        {
            return;
        }

        var lockedSumOthers = 0;
        foreach (var t in EditableTypes)
        {
            if (t != changed && IsLocked(locked, t))
            {
                lockedSumOthers += values[t];
            }
        }

        var maxForChanged = Math.Max(0, 100 - lockedSumOthers);
        if (newValue < 0) newValue = 0;
        if (newValue > maxForChanged) newValue = maxForChanged;
        values[changed] = newValue;

        var unlockedOthers = new List<TroopType>();
        foreach (var t in EditableTypes)
        {
            if (t != changed && !IsLocked(locked, t))
            {
                unlockedOthers.Add(t);
            }
        }

        var remaining = 100 - newValue - lockedSumOthers;
        if (remaining < 0)
        {
            remaining = 0;
        }

        if (unlockedOthers.Count < 1)
        {
            values[changed] = 100 - lockedSumOthers;
        }
        else
        {
            Distribute(values, unlockedOthers, remaining);
        }

        foreach (var type in EditableTypes)
        {
            options.SetWeight(type, values[type]);
        }
    }

    private static bool IsLocked(Dictionary<TroopType, bool> locked, TroopType type)
        => locked.TryGetValue(type, out var value) && value;

    private static void Distribute(Dictionary<TroopType, int> values, List<TroopType> targets, int remaining)
    {
        if (targets.Count < 1)
        {
            return;
        }

        var currentSum = 0;
        foreach (var t in targets)
        {
            currentSum += values[t];
        }

        if (currentSum <= 0)
        {
            var even = remaining / targets.Count;
            var rem = remaining - even * targets.Count;
            for (var i = 0; i < targets.Count; i++)
            {
                values[targets[i]] = even + (i == 0 ? rem : 0);
            }

            return;
        }

        var exact = new List<(TroopType Type, double Exact)>();
        foreach (var t in targets)
        {
            exact.Add((t, values[t] * (double)remaining / currentSum));
        }

        var floors = new List<(TroopType Type, int Value, double Frac)>();
        foreach (var x in exact)
        {
            var floored = (int)Math.Floor(x.Exact);
            floors.Add((x.Type, floored, x.Exact - floored));
        }

        var used = 0;
        foreach (var f in floors)
        {
            used += f.Value;
        }

        var left = remaining - used;
        foreach (var item in floors.OrderByDescending(x => x.Frac).Take(Math.Max(0, left)).ToList())
        {
            for (var i = 0; i < floors.Count; i++)
            {
                if (floors[i].Type == item.Type)
                {
                    floors[i] = (item.Type, item.Value + 1, item.Frac);
                    break;
                }
            }
        }

        foreach (var item in floors)
        {
            values[item.Type] = item.Value;
        }
    }
}
