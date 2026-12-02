using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Smooth scene changes for Numen: fades the screen to black, loads the next
/// scene in the background, then fades back in.
///
/// No scene setup needed — it creates its own overlay the first time it's used
/// and keeps it alive across scenes.
///
/// Usage (from any script):
///     SceneTransition.LoadScene("RoadMapScene");
/// </summary>
public class SceneTransition : MonoBehaviour
{
    // Tweak these to change the feel of every transition in the game
    public static float FadeOutDuration = 0.6f;
    public static float FadeInDuration = 0.6f;
    public static float HoldOnWhite = 0.15f;
    public static Color FadeColor = Color.white;

    public static bool IsTransitioning { get; private set; }

    static SceneTransition instance;
    CanvasGroup group;

    // Resets everything when Play starts, so a fade interrupted by stopping Play
    // can't leave the game stuck (matters when Domain Reload is turned off)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        IsTransitioning = false;
        instance = null;
    }

    public static void LoadScene(string sceneName)
    {
        if (IsTransitioning)
        {
            Debug.Log($"[SceneTransition] Ignored '{sceneName}': a transition is already running.");
            return; // ignore double-clicks during a fade
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning($"Scene '{sceneName}' doesn't exist or isn't in File > Build Profiles > Scene List.");
            return;
        }

        EnsureInstance();
        instance.StartCoroutine(instance.Transition(sceneName));
    }

    static void EnsureInstance()
    {
        if (instance != null) return;

        // Overlay canvas drawn above everything else
        GameObject root = new GameObject("SceneTransition");
        DontDestroyOnLoad(root);

        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32767;
        root.AddComponent<GraphicRaycaster>(); // lets the overlay block clicks while fading

        GameObject fade = new GameObject("Fade");
        fade.transform.SetParent(root.transform, false);
        Image image = fade.AddComponent<Image>();
        image.color = FadeColor;
        RectTransform rt = image.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        instance = root.AddComponent<SceneTransition>();
        instance.group = root.AddComponent<CanvasGroup>();
        instance.group.alpha = 0f;
        instance.group.blocksRaycasts = false;
    }

    IEnumerator Transition(string sceneName)
    {
        IsTransitioning = true;
        group.blocksRaycasts = true;

        // Fade out
        yield return Fade(0f, 1f, FadeOutDuration);

        // Load the next scene behind the black screen
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        while (!op.isDone) yield return null;

        // Give the new scene a moment to set itself up, then fade in
        yield return Wait(HoldOnWhite);
        yield return Fade(1f, 0f, FadeInDuration);

        group.blocksRaycasts = false;
        IsTransitioning = false;
    }

    IEnumerator Fade(float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / duration));
            yield return null;
        }
        group.alpha = to;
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
}
