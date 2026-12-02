using System.Collections.Generic;
using UnityEngine;

public enum SpeakerSide
{
    Left,
    Right,
    Narration // no speaker: both characters dimmed, name box hidden
}

[System.Serializable]
public class DialogueLine
{
    public string speakerName;
    public SpeakerSide side = SpeakerSide.Left;

    [Tooltip("Optional. Changes that side's character image from this line on (e.g. a new expression).")]
    public Sprite portrait;

    [TextArea(2, 6)]
    public string text;
}

/// <summary>
/// One stage's story. Create with right-click > Create > Numen > Dialogue.
/// </summary>
[CreateAssetMenu(fileName = "NewDialogue", menuName = "Numen/Dialogue")]
public class DialogueData : ScriptableObject
{
    [Header("Characters at the start")]
    [Tooltip("Character shown on the left when the dialogue begins. Leave empty for nobody.")]
    public Sprite leftCharacter;
    [Tooltip("Character shown on the right when the dialogue begins. Leave empty for nobody.")]
    public Sprite rightCharacter;

    [Header("Lines")]
    public List<DialogueLine> lines = new List<DialogueLine>();
}
