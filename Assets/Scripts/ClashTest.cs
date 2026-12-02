using UnityEngine;

/// <summary>
/// Temporary test: put on any object, press Play, and read the Console.
/// Checks the clash math and card effects against the design examples,
/// then runs a few random clashes. Delete this once the battle scene works.
/// </summary>
public class ClashTest : MonoBehaviour
{
    [Tooltip("Optional. Use real unit assets for the random test clashes.")]
    public UnitData player;
    public UnitData enemy;

    [Tooltip("Optional. Cards the player uses on the random test clashes (they stack).")]
    public CardData[] playerCards;

    public int randomClashes = 3;

    void Start()
    {
        ClashStats p = new ClashStats(100, 3, 50);
        ClashStats e = new ClashStats(50, 2, 100);
        int[] pLights = { 50, 25, 100 };
        int[] eLights = { 0, 100 };

        // Example 1: clash. Expected: player 113, enemy 87
        ClashResult r1 = ClashResolver.Resolve(p, pLights, e, eLights);
        Report("Example 1 (clash)", r1, "Player", "Enemy",
               r1.damageToB == 113 && r1.damageToA == 87, "Player 113 / Enemy 87");

        // Example 2: unopposed enemy attack. Expected: enemy 150
        ClashResult r2 = ClashResolver.ResolveUnopposed(e, eLights, p.basePower);
        Report("Example 2 (unopposed)", r2, "Enemy", "Player",
               r2.damageToB == 150 && r2.damageToA == 0, "Enemy 150");

        // Card N on example 1 (without its -50 base, just the effect): totals 188 > 150 -> player takes 0
        ClashModifiers n = new ClashModifiers { noDamageIfTotalHigher = true };
        ClashResult r3 = ClashResolver.Resolve(p, pLights, e, eLights, n, null);
        Report("Card N effect", r3, "Player", "Enemy",
               r3.damageToB == 113 && r3.damageToA == 0, "Player 113 / Enemy 0");

        // Card M on example 1 (just the effect): coin sums 88 vs 100 -> player NOT protected, takes 87
        ClashModifiers m = new ClashModifiers { noDamageIfCoinSumHigher = true };
        ClashResult r5 = ClashResolver.Resolve(p, pLights, e, eLights, m, null);
        Report("Card M effect (sum lower)", r5, "Player", "Enemy",
               r5.damageToB == 113 && r5.damageToA == 87, "Player 113 / Enemy 87");

        // Card M with better light: coin sums 125 vs 100 -> player takes 0
        ClashResult r6 = ClashResolver.Resolve(p, new[] { 100, 50, 100 }, e, eLights, m, null);
        Report("Card M effect (sum higher)", r6, "Player", "Enemy",
               r6.damageToA == 0, "Enemy 0");

        // Card O on example 1: heal 188, deal 0, still take 87
        ClashModifiers o = new ClashModifiers { healInsteadOfDamage = true };
        ClashResult r4 = ClashResolver.Resolve(p, pLights, e, eLights, o, null);
        Report("Card O effect", r4, "Player", "Enemy",
               r4.damageToB == 0 && r4.damageToA == 87 && r4.healA == 188, "Player 0 + heal 188 / Enemy 87");

        // Random clashes, with optional stacked cards
        ClashStats rp = player != null ? player.Stats : p;
        ClashStats re = enemy != null ? enemy.Stats : e;
        ClashModifiers mods = new ClashModifiers();
        string cardNames = "";
        if (playerCards != null)
        {
            foreach (CardData card in playerCards)
            {
                if (card == null || card.target != CardTarget.Clash) continue;
                mods.Add(card.thisClash);
                cardNames += card.cardName + " ";
            }
        }

        for (int i = 0; i < randomClashes; i++)
        {
            ClashResult r = ClashResolver.Clash(rp, re, mods, null);
            string label = cardNames.Length > 0 ? $" with {cardNames.Trim()}" : "";
            Debug.Log($"[ClashTest] Random clash {i + 1}{label}\n{r.Describe("Player", "Enemy")}");
        }
    }

    void Report(string title, ClashResult r, string aName, string bName, bool passed, string expected)
    {
        string status = passed ? "PASS" : $"FAIL (expected {expected})";
        string message = $"[ClashTest] {title}: {status}\n{r.Describe(aName, bName)}";
        if (passed) Debug.Log(message);
        else Debug.LogError(message);
    }
}
