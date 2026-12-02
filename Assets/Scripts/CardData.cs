using UnityEngine;

public enum CardTarget
{
    [Tooltip("Dragged onto one of the player's clashes. Only affects that clash.")]
    Clash,
    [Tooltip("Played on the whole turn (Cards L, P, Q).")]
    Turn
}

/// <summary>
/// One card. Create with right-click > Create > Numen > Card,
/// or generate the whole team list with Numen > Create Default Cards.
/// </summary>
[CreateAssetMenu(fileName = "NewCard", menuName = "Numen/Card")]
public class CardData : ScriptableObject
{
    [Header("Card")]
    public string cardName = "Card";
    [TextArea(2, 5)] public string description;
    public Sprite artwork;
    public int manaCost = 1;
    public CardTarget target = CardTarget.Clash;

    [Header("This clash (Clash cards)")]
    [Tooltip("Base power, coins, coin power, light and special effects for the clash this card is used on.")]
    public ClashModifiers thisClash = new ClashModifiers();

    [Header("Rest of the battle (Card L)")]
    [Tooltip("Damage dealt to a random enemy at the start of every turn. Stacks.")]
    public int startOfTurnDamage;

    [Header("This turn (Cards P, Q)")]
    [Tooltip("The player gets NO clashes this turn; every enemy attack is unopposed.")]
    public bool skipThisTurn;

    [Header("Next turn")]
    [Tooltip("Change to the player's clash count next turn (Card J: -1).")]
    public int nextTurnClashChange;

    [Tooltip("Applied to ONE random player clash next turn (Card P).")]
    public ClashModifiers nextTurnOneRandomClash = new ClashModifiers();

    [Tooltip("Applied to EVERY player clash next turn (Card Q).")]
    public ClashModifiers nextTurnAllClashes = new ClashModifiers();
}
