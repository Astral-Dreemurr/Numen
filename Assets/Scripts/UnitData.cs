using UnityEngine;

/// <summary>
/// Stats for the player or one enemy type.
/// Create with right-click > Create > Numen > Unit.
/// </summary>
[CreateAssetMenu(fileName = "NewUnit", menuName = "Numen/Unit")]
public class UnitData : ScriptableObject
{
    public string unitName = "Unit";
    public Sprite sprite;

    [Header("Stats")]
    public int maxHP = 500;
    public int basePower = 100;
    public int coinCount = 3;
    public int coinPower = 50;

    [Header("Enemies only")]
    [Tooltip("How many clashes this enemy makes each turn.")]
    public int clashesPerTurn = 1;

    public ClashStats Stats => new ClashStats(basePower, coinCount, coinPower);
}
