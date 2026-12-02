using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// Start menu for Numen:
/// 1. Plays the intro (a video, or a placeholder wait until the video is ready)
/// 2. Flashes the screen
/// 3. Reveals the title "Numen" from left to right
/// 4. Fades in the Start / Continue buttons
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("Intro")]
    [Tooltip("Leave empty until your intro animation is ready. Uncheck 'Loop' on the Video Player.")]
    public VideoPlayer introVideo;

    [Tooltip("How long to wait when there's no intro video yet (seconds).")]
    public float placeholderIntroLength = 5f;

    [Tooltip("Let the player skip the intro with a click or any key.")]
    public bool allowSkip = true;

    [Header("Flash")]
    [Tooltip("A full-screen white Image on top of everything. Leave empty to skip the flash.")]
    public Image flashImage;
    public float flashInDuration = 0.08f;
    public float flashOutDuration = 0.6f;

    [Header("Title Reveal")]
    [Tooltip("The 'Numen' text. Leave empty to skip the reveal.")]
    public TMP_Text titleText;
    public float titleRevealDuration = 1.5f;
    [Tooltip("How many letters wide the soft fading edge is. Higher = smoother, blurrier sweep.")]
    public float revealSoftness = 2f;
    [Tooltip("Pause after the title finishes before the buttons appear (seconds).")]
    public float pauseAfterTitle = 0.3f;

    [Header("Menu")]
    [Tooltip("The panel holding the title and buttons. Needs a Canvas Group component.")]
    public CanvasGroup menuGroup;
    public Button StartButton;
    public Button ContinueButton;
    public float fadeDuration = 1f;

    [Header("Scenes")]
    [Tooltip("Scene loaded by Start. Must be added to the scene list in File > Build Profiles.")]
    public string newGameScene = "RoadMapScene";

    [Tooltip("PlayerPrefs key that marks a save exists. Your save system should set it to 1.")]
    public string saveKey = "HasSave";

    bool skipRequested;
    bool introFinished;
    CanvasGroup startButtonGroup;
    CanvasGroup continueButtonGroup;

    void Start()
    {
        // Hide the menu until the intro is over
        menuGroup.alpha = 0f;
        menuGroup.interactable = false;
        menuGroup.blocksRaycasts = false;

        // Buttons get their own fade so the title can appear before them
        startButtonGroup = GetOrAddCanvasGroup(StartButton.gameObject);
        continueButtonGroup = GetOrAddCanvasGroup(ContinueButton.gameObject);
        startButtonGroup.alpha = 0f;
        continueButtonGroup.alpha = 0f;

        if (flashImage != null)
        {
            flashImage.gameObject.SetActive(true);
            flashImage.raycastTarget = false;
            SetFlashAlpha(0f);
        }

        StartButton.onClick.AddListener(StartNewGame);
        ContinueButton.onClick.AddListener(ContinueGame);

        // Continue only works if there's a save
        ContinueButton.interactable = PlayerPrefs.GetInt(saveKey, 0) == 1;

        StartCoroutine(PlaySequence());
    }

    void Update()
    {
        if (!allowSkip || introFinished) return;

        bool keyPressed = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;
        bool clicked = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        if (keyPressed || clicked) skipRequested = true;
    }

    IEnumerator PlaySequence()
    {
        yield return PlayIntro();
        introFinished = true;

        yield return Flash();
        yield return RevealTitle();
        yield return Wait(pauseAfterTitle);
        yield return FadeInButtons();
    }

    IEnumerator PlayIntro()
    {
        if (introVideo != null && introVideo.clip != null)
        {
            introVideo.isLooping = false;
            introVideo.Prepare();
            while (!introVideo.isPrepared) yield return null;

            introVideo.Play();
            while (introVideo.isPlaying && !skipRequested) yield return null;
            introVideo.Stop();
        }
        else
        {
            // Placeholder until the intro animation exists
            float t = 0f;
            while (t < placeholderIntroLength && !skipRequested)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }
    }

    IEnumerator Flash()
    {
        if (flashImage == null)
        {
            ShowMenuWithHiddenTitle();
            yield break;
        }

        // Quick flash to white
        float t = 0f;
        while (t < flashInDuration)
        {
            t += Time.unscaledDeltaTime;
            SetFlashAlpha(Mathf.Clamp01(t / flashInDuration));
            yield return null;
        }
        SetFlashAlpha(1f);

        // While the screen is fully white, switch to the menu (title still invisible)
        ShowMenuWithHiddenTitle();

        // Fade the white away
        t = 0f;
        while (t < flashOutDuration)
        {
            t += Time.unscaledDeltaTime;
            SetFlashAlpha(1f - Mathf.Clamp01(t / flashOutDuration));
            SetTitleReveal(0f); // keep the title hidden until the reveal starts
            yield return null;
        }
        SetFlashAlpha(0f);
    }

    void ShowMenuWithHiddenTitle()
    {
        menuGroup.alpha = 1f;
        if (titleText != null)
        {
            titleText.ForceMeshUpdate();
            SetTitleReveal(0f);
        }
    }

    IEnumerator RevealTitle()
    {
        if (titleText == null) yield break;

        float t = 0f;
        while (t < titleRevealDuration)
        {
            t += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(t / titleRevealDuration);
            SetTitleReveal(Mathf.SmoothStep(0f, 1f, progress));
            yield return null;
        }
        SetTitleReveal(1f);
    }

    /// <summary>
    /// Shows the title from left to right. 0 = fully hidden, 1 = fully shown.
    /// Each letter fades in as a soft edge sweeps across the word.
    /// </summary>
    void SetTitleReveal(float progress)
    {
        if (titleText == null) return;

        TMP_TextInfo info = titleText.textInfo;
        int count = info.characterCount;
        if (count == 0) return;

        float softness = Mathf.Max(0.01f, revealSoftness);
        float front = progress * (count + softness);

        for (int i = 0; i < count; i++)
        {
            TMP_CharacterInfo c = info.characterInfo[i];
            if (!c.isVisible) continue;

            float letterAlpha = Mathf.Clamp01((front - i) / softness);
            byte alpha = (byte)(c.color.a * letterAlpha);

            Color32[] colors = info.meshInfo[c.materialReferenceIndex].colors32;
            int v = c.vertexIndex;
            for (int j = 0; j < 4; j++) colors[v + j].a = alpha;
        }

        titleText.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
    }

    IEnumerator FadeInButtons()
    {
        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Clamp01(t / fadeDuration);
            startButtonGroup.alpha = a;
            continueButtonGroup.alpha = a;
            yield return null;
        }

        startButtonGroup.alpha = 1f;
        continueButtonGroup.alpha = 1f;
        menuGroup.interactable = true;
        menuGroup.blocksRaycasts = true;
    }

    IEnumerator Wait(float seconds)
    {
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    void SetFlashAlpha(float a)
    {
        Color c = flashImage.color;
        c.a = a;
        flashImage.color = c;
    }

    static CanvasGroup GetOrAddCanvasGroup(GameObject go)
    {
        CanvasGroup group = go.GetComponent<CanvasGroup>();
        return group != null ? group : go.AddComponent<CanvasGroup>();
    }

    public void StartNewGame()
    {
        SceneTransition.LoadScene(newGameScene);
    }

    public void ContinueGame()
    {
        // TODO: load the player's save data here once a save system exists.
        // For now it just goes to the same scene as Start.
        SceneTransition.LoadScene(newGameScene);
    }
}
