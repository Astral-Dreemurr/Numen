using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// A unit's fixed clash stats (player or enemy).
/// </summary>
[System.Serializable]
public struct ClashStats
{
    public int basePower;
    public int coinCount;
    public int coinPower;

    public ClashStats(int basePower, int coinCount, int coinPower)
    {
        this.basePower = basePower;
        this.coinCount = coinCount;
        this.coinPower = coinPower;
    }

    /// <summary>Returns these stats with card buffs/debuffs applied (never below 0).</summary>
    public ClashStats With(ClashModifiers m)
    {
        if (m == null) return this;
        return new ClashStats(
            Mathf.Max(0, basePower + m.basePower),
            Mathf.Max(0, coinCount + m.coinCount),
            Mathf.Max(0, coinPower + m.coinPower));
    }
}

/// <summary>
/// Changes for ONE clash, from one or more cards. Cards stack by adding these together.
/// </summary>
[System.Serializable]
public class ClashModifiers
{
    public int basePower;
    public int coinCount;
    public int coinPower;

    [Tooltip("Light values this side can roll. Leave empty for the normal 0/25/50/75/100.")]
    public int[] lightOptions;

    [Tooltip("Take 0 damage from the whole clash if the sum of your coin values is higher (Card M).")]
    [UnityEngine.Serialization.FormerlySerializedAs("noDamageOnWinningCoins")]
    public bool noDamageIfCoinSumHigher;

    [Tooltip("Take 0 damage from the whole clash if your total is higher (Card N).")]
    public bool noDamageIfTotalHigher;

    [Tooltip("Heal by your total and deal no damage; you still take damage (Card O).")]
    public bool healInsteadOfDamage;

    public bool HasCustomLight => lightOptions != null && lightOptions.Length > 0;

    /// <summary>Stacks another card's effects onto this one.</summary>
    public void Add(ClashModifiers other)
    {
        if (other == null) return;
        basePower += other.basePower;
        coinCount += other.coinCount;
        coinPower += other.coinPower;
        if (other.HasCustomLight) lightOptions = (int[])other.lightOptions.Clone();
        noDamageIfCoinSumHigher |= other.noDamageIfCoinSumHigher;
        noDamageIfTotalHigher |= other.noDamageIfTotalHigher;
        healInsteadOfDamage |= other.healInsteadOfDamage;
    }

    public ClashModifiers Copy()
    {
        ClashModifiers c = new ClashModifiers();
        c.Add(this);
        return c;
    }
}

/// <summary>
/// What happened on one coin position.
/// </summary>
public class CoinOutcome
{
    public bool aHasCoin, bHasCoin;
    public int aLight, bLight;   // percent
    public int aValue, bValue;   // coin power x light
    public int damageToA, damageToB;
}

/// <summary>
/// Full result of a clash, including every coin, for animations and logs later.
/// </summary>
public class ClashResult
{
    public List<CoinOutcome> coins = new List<CoinOutcome>();
    public int aTotal, bTotal;
    public int aCoinSum, bCoinSum;                 // coin values only, no base power
    public int totalDamageToA, totalDamageToB;     // from the total comparison only
    public int damageToA, damageToB;               // everything combined (after card effects)
    public int healA, healB;                       // from Card O
    public List<string> notes = new List<string>(); // which card effects kicked in

    public string Describe(string aName, string bName)
    {
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < coins.Count; i++)
        {
            CoinOutcome c = coins[i];
            string a = c.aHasCoin ? $"{c.aValue} ({c.aLight}%)" : "-";
            string b = c.bHasCoin ? $"{c.bValue} ({c.bLight}%)" : "-";
            sb.AppendLine($"  Coin {i + 1}: {aName} {a} vs {bName} {b} -> " +
                          $"{aName} deals {c.damageToB}, {bName} deals {c.damageToA}");
        }
        sb.AppendLine($"  Total: {aName} {aTotal} vs {bName} {bTotal} -> " +
                      $"{aName} deals {totalDamageToB}, {bName} deals {totalDamageToA}");
        foreach (string note in notes) sb.AppendLine($"  * {note}");
        sb.Append($"  RESULT: {aName} dealt {damageToB}, {bName} dealt {damageToA}");
        if (healA > 0) sb.Append($", {aName} healed {healA}");
        if (healB > 0) sb.Append($", {bName} healed {healB}");
        return sb.ToString();
    }
}

/// <summary>
/// Numen's light clash rules:
/// 1. Every coin rolls light: 0 / 25 / 50 / 75 / 100 %, all equally likely.
/// 2. Coin value = coin power x light, with .5 rounded up.
/// 3. Coin by coin: the higher value deals the difference. A coin with no opponent deals its full value.
///    Ties deal nothing.
/// 4. Totals (base power + all coin values): the higher total deals the difference. Ties deal nothing.
/// 5. Both sides can take damage in the same clash.
/// 6. Card effects (M, N, O) are applied at the end.
/// Unopposed attack = a clash where the defender has no coins, only base power.
/// </summary>
public static class ClashResolver
{
    public static readonly int[] LightSteps = { 0, 25, 50, 75, 100 };

    // ---------- Light ----------

    public static int RollLight(int[] options = null)
    {
        int[] pool = (options != null && options.Length > 0) ? options : LightSteps;
        return pool[Random.Range(0, pool.Length)];
    }

    public static int[] RollLights(int coinCount, ClashModifiers m = null)
    {
        int[] options = m != null && m.HasCustomLight ? m.lightOptions : null;
        int[] lights = new int[coinCount];
        for (int i = 0; i < coinCount; i++) lights[i] = RollLight(options);
        return lights;
    }

    /// <summary>Coin power x light%, rounding .5 up (12.5 -> 13).</summary>
    public static int CoinValue(int coinPower, int lightPercent)
    {
        return (coinPower * lightPercent + 50) / 100;
    }

    // ---------- Clashes ----------

    /// <summary>Clash with random light rolls. Modifiers (from cards) are optional.</summary>
    public static ClashResult Clash(ClashStats a, ClashStats b,
                                    ClashModifiers aMods = null, ClashModifiers bMods = null)
    {
        ClashStats finalA = a.With(aMods);
        ClashStats finalB = b.With(bMods);
        return Resolve(finalA, RollLights(finalA.coinCount, aMods),
                       finalB, RollLights(finalB.coinCount, bMods),
                       aMods, bMods);
    }

    /// <summary>Unopposed attack with random light rolls.</summary>
    public static ClashResult Unopposed(ClashStats attacker, int defenderBasePower,
                                        ClashModifiers attackerMods = null)
    {
        ClashStats finalA = attacker.With(attackerMods);
        return ResolveUnopposed(finalA, RollLights(finalA.coinCount, attackerMods),
                                defenderBasePower, attackerMods);
    }

    public static ClashResult ResolveUnopposed(ClashStats attacker, int[] attackerLights,
                                               int defenderBasePower, ClashModifiers attackerMods = null)
    {
        ClashStats defender = new ClashStats(defenderBasePower, 0, 0);
        return Resolve(attacker, attackerLights, defender, new int[0], attackerMods, null);
    }

    /// <summary>
    /// The core rule, with lights already decided (number of lights = number of coins).
    /// Stats should already include card buffs; the mods here are only for the special effects.
    /// </summary>
    public static ClashResult Resolve(ClashStats a, int[] aLights, ClashStats b, int[] bLights,
                                      ClashModifiers aMods = null, ClashModifiers bMods = null)
    {
        ClashResult r = new ClashResult();
        r.aTotal = a.basePower;
        r.bTotal = b.basePower;

        int positions = Mathf.Max(aLights.Length, bLights.Length);
        for (int i = 0; i < positions; i++)
        {
            CoinOutcome c = new CoinOutcome();
            c.aHasCoin = i < aLights.Length;
            c.bHasCoin = i < bLights.Length;

            if (c.aHasCoin) { c.aLight = aLights[i]; c.aValue = CoinValue(a.coinPower, c.aLight); }
            if (c.bHasCoin) { c.bLight = bLights[i]; c.bValue = CoinValue(b.coinPower, c.bLight); }

            if (c.aHasCoin && c.bHasCoin)
            {
                int diff = c.aValue - c.bValue;
                if (diff > 0) c.damageToB = diff;
                else if (diff < 0) c.damageToA = -diff;
            }
            else if (c.aHasCoin) c.damageToB = c.aValue;
            else c.damageToA = c.bValue;

            r.aCoinSum += c.aValue;
            r.bCoinSum += c.bValue;
            r.aTotal += c.aValue;
            r.bTotal += c.bValue;
            r.coins.Add(c);
        }

        int totalDiff = r.aTotal - r.bTotal;
        if (totalDiff > 0) r.totalDamageToB = totalDiff;
        else if (totalDiff < 0) r.totalDamageToA = -totalDiff;

        ApplyCardEffects(r, aMods, bMods);
        return r;
    }

    // ---------- Card effects M, N, O ----------

    static void ApplyCardEffects(ClashResult r, ClashModifiers aMods, ClashModifiers bMods)
    {
        // Add up coin damage + total comparison
        r.damageToA = r.totalDamageToA;
        r.damageToB = r.totalDamageToB;
        foreach (CoinOutcome c in r.coins)
        {
            r.damageToA += c.damageToA;
            r.damageToB += c.damageToB;
        }

        // Card M: no damage at all if the sum of your coin values is higher (base power not counted)
        if (aMods != null && aMods.noDamageIfCoinSumHigher && r.aCoinSum > r.bCoinSum)
        {
            r.damageToA = 0;
            r.notes.Add($"Side A's coin sum was higher ({r.aCoinSum} vs {r.bCoinSum}): A takes no damage (Card M)");
        }
        if (bMods != null && bMods.noDamageIfCoinSumHigher && r.bCoinSum > r.aCoinSum)
        {
            r.damageToB = 0;
            r.notes.Add($"Side B's coin sum was higher ({r.bCoinSum} vs {r.aCoinSum}): B takes no damage (Card M)");
        }

        // Card N: no damage at all if your total is higher
        if (aMods != null && aMods.noDamageIfTotalHigher && r.aTotal > r.bTotal)
        {
            r.damageToA = 0;
            r.notes.Add("Side A's total was higher: A takes no damage (Card N)");
        }
        if (bMods != null && bMods.noDamageIfTotalHigher && r.bTotal > r.aTotal)
        {
            r.damageToB = 0;
            r.notes.Add("Side B's total was higher: B takes no damage (Card N)");
        }

        // Card O: heal by your total, deal no damage (you still take damage)
        if (aMods != null && aMods.healInsteadOfDamage)
        {
            r.healA = r.aTotal;
            r.damageToB = 0;
            r.notes.Add($"Side A heals {r.aTotal} instead of dealing damage (Card O)");
        }
        if (bMods != null && bMods.healInsteadOfDamage)
        {
            r.healB = r.bTotal;
            r.damageToA = 0;
            r.notes.Add($"Side B heals {r.bTotal} instead of dealing damage (Card O)");
        }
    }
}
