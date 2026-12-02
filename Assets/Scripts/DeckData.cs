using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class DeckEntry
{
    public CardData card;
    [Min(0)] public int count = 1;
}

/// <summary>
/// A deck: which cards it contains and how many of each.
/// Create with right-click > Create > Numen > Deck.
/// Each turn the hand is replaced with random cards drawn from this list.
/// </summary>
[CreateAssetMenu(fileName = "NewDeck", menuName = "Numen/Deck")]
public class DeckData : ScriptableObject
{
    public const int MinimumSize = 20;

    public List<DeckEntry> cards = new List<DeckEntry>();

    public int TotalCards
    {
        get
        {
            int total = 0;
            foreach (DeckEntry e in cards)
                if (e.card != null) total += e.count;
            return total;
        }
    }

    /// <summary>Every card in the deck as a flat list (2x Card A = Card A twice).</summary>
    public List<CardData> BuildCardList()
    {
        List<CardData> list = new List<CardData>();
        foreach (DeckEntry e in cards)
        {
            if (e.card == null) continue;
            for (int i = 0; i < e.count; i++) list.Add(e.card);
        }
        return list;
    }

    /// <summary>Draws a fresh hand of random cards (no copy is drawn twice in one hand).</summary>
    public List<CardData> DrawHand(int handSize = 4)
    {
        List<CardData> pool = BuildCardList();
        // Shuffle, then take the first few
        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }
        return pool.GetRange(0, Mathf.Min(handSize, pool.Count));
    }

    /// <summary>One random card, for enemies.</summary>
    public CardData RandomCard()
    {
        List<CardData> pool = BuildCardList();
        return pool.Count > 0 ? pool[Random.Range(0, pool.Count)] : null;
    }

    void OnValidate()
    {
        if (TotalCards < MinimumSize)
            Debug.LogWarning($"Deck '{name}' has {TotalCards} cards; the minimum is {MinimumSize}.", this);
    }
}
