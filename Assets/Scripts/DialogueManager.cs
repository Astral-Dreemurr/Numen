using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// Plays a stage's story:
/// - Two characters, left and right; the speaker is bright, the other is dimmed
/// - Text appears letter by letter at the speed chosen in Settings
/// - Manual mode: click (or Space / Enter) to finish the line, click again for the next one
/// - Auto mode: the next line starts by itself after a short pause (clicking still works)
/// - Pause button: Roadmap / Main Menu. Settings button: text speed and mode. Esc toggles pause.
/// - After the last line: go to the next scene (or back to the roadmap)
/// </summary>
public class DialogueManager : MonoBehaviour
{
    [Header("Story")]
    public DialogueData dialogue;

    [Tooltip("Scene to load when the story ends (e.g. this stage's battle). Leave empty to return to the roadmap.")]
    public string nextScene = "";
    public string roadmapScene = "RoadMapScene";
    public string mainMenuScene = "MainMenuScene";

    [Header("Characters")]
    public Image leftPortrait;
    public Image rightPortrait;
    public Color speakingColor = Color.white;
    public Color dimmedColor = new Color(0.4f, 0.4f, 0.4f, 1f);

    [Header("Dialogue Box")]
    [Tooltip("Optional. The background behind the name, hidden for narration lines.")]
    public GameObject nameBox;
    public TMP_Text nameText;
    public TMP_Text dialogueText;
    [Tooltip("Optional. A small arrow shown when the line is finished.")]
    public GameObject nextIndicator;

    [Header("Auto Mode")]
    [Tooltip("Pause after a line finishes before the next one starts (seconds).")]
    public float autoDelay = 1.2f;
    [Tooltip("Extra pause per letter, so long lines stay on screen a bit longer.")]
    public float autoDelayPerCharacter = 0.02f;

    [Header("Pause")]
    public Button pauseButton;
    public GameObject pausePanel;
    [Tooltip("Optional. Closes the pause window and continues the story.")]
    public Button resumeButton;
    public Button roadmapButton;
    public Button mainMenuButton;

    [Header("Settings")]
    public Button settingsButton;
    public SettingsPanel settingsPanel;

    int lineIndex = -1;
    bool isTyping;
    bool started;
    bool finished;
    float autoTimer;
    Coroutine typingRoutine;

    bool MenuOpen =>
        (pausePanel != null && pausePanel.activeSelf) ||
        (settingsPanel != null && settingsPanel.IsOpen);

    IEnumerator Start()
    {
        dialogueText.text = "";
        nameText.text = "";
        if (nextIndicator != null) nextIndicator.SetActive(false);

        // Menus
        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.Close();
        if (pauseButton != null) pauseButton.onClick.AddListener(OpenPause);
        if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
        if (resumeButton != null) resumeButton.onClick.AddListener(ClosePause);
        if (roadmapButton != null) roadmapButton.onClick.AddListener(() => LeaveTo(roadmapScene));
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(() => LeaveTo(mainMenuScene));

        SetPortrait(leftPortrait, dialogue != null ? dialogue.leftCharacter : null);
        SetPortrait(rightPortrait, dialogue != null ? dialogue.rightCharacter : null);

        // Wait for the scene fade-in to finish before starting
        while (SceneTransition.IsTransitioning) yield return null;

        if (dialogue == null || dialogue.lines.Count == 0)
        {
            Debug.LogWarning("DialogueManager has no dialogue (or the dialogue has no lines).");
            EndDialogue();
            yield break;
        }

        started = true;
        ShowNextLine();
    }

    void Update()
    {
        // Freeze typing and auto mode while a menu is open
        Time.timeScale = MenuOpen ? 0f : 1f;

        if (!started || finished || SceneTransition.IsTransitioning) return;

        // Esc toggles the pause window
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (settingsPanel != null && settingsPanel.IsOpen) settingsPanel.Close();
            else if (pausePanel != null && pausePanel.activeSelf) ClosePause();
            else OpenPause();
            return;
        }

        if (MenuOpen) return;

        // Auto mode
        if (!isTyping && GameSettings.AutoMode)
        {
            autoTimer += Time.deltaTime;
            float wait = autoDelay + autoDelayPerCharacter * dialogueText.textInfo.characterCount;
            if (autoTimer >= wait)
            {
                ShowNextLine();
                return;
            }
        }

        // Click / key to advance (clicks on buttons like Pause and Settings don't count)
        bool clicked = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame
                       && !IsPointerOverButton();
        bool keyPressed = Keyboard.current != null &&
                          (Keyboard.current.spaceKey.wasPressedThisFrame ||
                           Keyboard.current.enterKey.wasPressedThisFrame);

        if (!clicked && !keyPressed) return;

        if (isTyping) FinishTyping();
        else ShowNextLine();
    }

    void ShowNextLine()
    {
        lineIndex++;
        if (lineIndex >= dialogue.lines.Count)
        {
            EndDialogue();
            return;
        }

        DialogueLine line = dialogue.lines[lineIndex];

        // Expression / character change
        if (line.portrait != null)
        {
            if (line.side == SpeakerSide.Left) SetPortrait(leftPortrait, line.portrait);
            else if (line.side == SpeakerSide.Right) SetPortrait(rightPortrait, line.portrait);
        }

        // Highlight the speaker
        leftPortrait.color = line.side == SpeakerSide.Left ? speakingColor : dimmedColor;
        rightPortrait.color = line.side == SpeakerSide.Right ? speakingColor : dimmedColor;

        // Name
        bool narration = line.side == SpeakerSide.Narration || string.IsNullOrEmpty(line.speakerName);
        if (nameBox != null) nameBox.SetActive(!narration);
        nameText.text = narration ? "" : line.speakerName;

        if (typingRoutine != null) StopCoroutine(typingRoutine);
        typingRoutine = StartCoroutine(TypeLine(line.text));
    }

    IEnumerator TypeLine(string text)
    {
        isTyping = true;
        if (nextIndicator != null) nextIndicator.SetActive(false);

        dialogueText.text = text;
        dialogueText.maxVisibleCharacters = 0;
        dialogueText.ForceMeshUpdate();
        int total = dialogueText.textInfo.characterCount;

        float shown = 0f;
        while (shown < total)
        {
            // Read the speed every frame so changing it in Settings applies immediately
            shown += GameSettings.CharactersPerSecond * Time.deltaTime;
            dialogueText.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(shown));
            yield return null;
        }

        FinishTyping();
    }

    void FinishTyping()
    {
        if (typingRoutine != null) StopCoroutine(typingRoutine);
        typingRoutine = null;

        dialogueText.maxVisibleCharacters = 99999;
        isTyping = false;
        autoTimer = 0f;
        if (nextIndicator != null) nextIndicator.SetActive(true);
    }

    void EndDialogue()
    {
        finished = true;
        string target = string.IsNullOrEmpty(nextScene) ? roadmapScene : nextScene;
        LeaveTo(target);
    }

    // ---------- Menus ----------

    void OpenPause()
    {
        if (settingsPanel != null) settingsPanel.Close();
        if (pausePanel != null) pausePanel.SetActive(true);
    }

    void ClosePause()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    void OpenSettings()
    {
        ClosePause();
        if (settingsPanel != null) settingsPanel.Open();
    }

    void LeaveTo(string sceneName)
    {
        finished = true;
        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.Close();
        Time.timeScale = 1f; // never carry a paused game into the next scene
        SceneTransition.LoadScene(sceneName);
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    // ---------- Helpers ----------

    static readonly List<RaycastResult> raycastResults = new List<RaycastResult>();

    static bool IsPointerOverButton()
    {
        if (EventSystem.current == null || Mouse.current == null) return false;

        PointerEventData data = new PointerEventData(EventSystem.current)
        {
            position = Mouse.current.position.ReadValue()
        };
        raycastResults.Clear();
        EventSystem.current.RaycastAll(data, raycastResults);

        foreach (RaycastResult r in raycastResults)
            if (r.gameObject.GetComponentInParent<Button>() != null) return true;
        return false;
    }

    static void SetPortrait(Image image, Sprite sprite)
    {
        if (image == null) return;
        image.sprite = sprite;
        image.enabled = sprite != null;
        image.preserveAspect = true;
    }
}
