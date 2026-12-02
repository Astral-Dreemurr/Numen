#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor tool: creates Card A to Card Q from the team's card list, plus a starting deck.
/// Run it from the top menu: Numen > Create Default Cards.
/// Existing cards are NOT overwritten, so it's safe to run again.
/// This file must be inside a folder named "Editor".
/// </summary>
public static class NumenCardGenerator
{
    const string Folder = "Assets/Cards";

    [MenuItem("Numen/Create Default Cards")]
    static void CreateDefaultCards()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets", "Cards");

        var deck = new List<DeckEntry>();
        void Add(CardData card, int count) => deck.Add(new DeckEntry { card = card, count = count });

        Add(Make("A", 1, "Base Power +50", c => c.thisClash.basePower = 50), 2);
        Add(Make("B", 2, "Base Power +100", c => c.thisClash.basePower = 100), 2);
        Add(Make("C", 3, "Base Power +150", c => c.thisClash.basePower = 150), 1);

        Add(Make("D", 1, "Coin Power +10", c => c.thisClash.coinPower = 10), 2);
        Add(Make("E", 2, "Coin Power +20", c => c.thisClash.coinPower = 20), 2);
        Add(Make("F", 3, "Coin Power +30", c => c.thisClash.coinPower = 30), 1);

        Add(Make("G", 7, "Coins +1, BUT Base Power -100", c =>
        {
            c.thisClash.coinCount = 1;
            c.thisClash.basePower = -100;
        }), 1);

        Add(Make("H", 7, "Coins +1, BUT Coin Power -20", c =>
        {
            c.thisClash.coinCount = 1;
            c.thisClash.coinPower = -20;
        }), 1);

        Add(Make("I", 15, "Coins +2, BUT Base Power -50 and Coin Power -10", c =>
        {
            c.thisClash.coinCount = 2;
            c.thisClash.basePower = -50;
            c.thisClash.coinPower = -10;
        }), 1);

        Add(Make("J", 15, "Coins +3, BUT 1 fewer clash next turn", c =>
        {
            c.thisClash.coinCount = 3;
            c.nextTurnClashChange = -1;
        }), 1);

        Add(Make("K", 5, "Light becomes 0% / 50% / 100%", c =>
            c.thisClash.lightOptions = new[] { 0, 50, 100 }), 1);

        Add(Make("L", 5, "Every turn: 50 damage to a random enemy when the turn begins", c =>
        {
            c.target = CardTarget.Turn;
            c.startOfTurnDamage = 50;
        }), 1);

        Add(Make("M", 3, "Take 0 damage if the sum of your coin values is higher, BUT Coin Power -10", c =>
        {
            c.thisClash.noDamageIfCoinSumHigher = true;
            c.thisClash.coinPower = -10;
        }), 1);

        Add(Make("N", 3, "Take 0 damage if your total is higher, BUT Base Power -50", c =>
        {
            c.thisClash.noDamageIfTotalHigher = true;
            c.thisClash.basePower = -50;
        }), 1);

        Add(Make("O", 5, "Heal by your total, BUT deal no damage", c =>
            c.thisClash.healInsteadOfDamage = true), 1);

        Add(Make("P", 20, "Next turn: one random clash gets Coins +3 and Coin Power +30, BUT no clashes this turn", c =>
        {
            c.target = CardTarget.Turn;
            c.skipThisTurn = true;
            c.nextTurnOneRandomClash.coinCount = 3;
            c.nextTurnOneRandomClash.coinPower = 30;
        }), 1);

        Add(Make("Q", 30, "Next turn: every clash gets Coins +1, Base Power +100, Coin Power +20, BUT no clashes this turn", c =>
        {
            c.target = CardTarget.Turn;
            c.skipThisTurn = true;
            c.nextTurnAllClashes.coinCount = 1;
            c.nextTurnAllClashes.basePower = 100;
            c.nextTurnAllClashes.coinPower = 20;
        }), 1);

        // Starting deck (21 cards). Change the counts in the Inspector.
        string deckPath = $"{Folder}/PlayerDeck.asset";
        DeckData deckAsset = AssetDatabase.LoadAssetAtPath<DeckData>(deckPath);
        if (deckAsset == null)
        {
            deckAsset = ScriptableObject.CreateInstance<DeckData>();
            deckAsset.cards = deck;
            AssetDatabase.CreateAsset(deckAsset, deckPath);
        }

        AssetDatabase.SaveAssets();
        Selection.activeObject = deckAsset;
        EditorGUIUtility.PingObject(deckAsset);
        Debug.Log($"[Numen] Cards A-Q and PlayerDeck ({deckAsset.TotalCards} cards) are in {Folder}.");
    }

    static CardData Make(string id, int cost, string description, Action<CardData> setup)
    {
        string path = $"{Folder}/Card {id}.asset";
        CardData existing = AssetDatabase.LoadAssetAtPath<CardData>(path);
        if (existing != null) return existing; // don't overwrite the team's edits

        CardData card = ScriptableObject.CreateInstance<CardData>();
        card.cardName = $"Card {id}";
        card.manaCost = cost;
        card.description = description;
        setup(card);
        AssetDatabase.CreateAsset(card, path);
        return card;
    }
}
#endif
