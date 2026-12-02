using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Settings window: text speed (Slow / Normal / Fast) and text mode (Auto / Manual).
/// Put this on the settings panel object. The chosen option is highlighted,
/// and choices are saved automatically.
/// </summary>
public class SettingsPanel : MonoBehaviour
{
    [Header("Text Speed")]
    public Button slowButton;
    public Button normalButton;
    public Button fastButton;

    [Header("Text Mode")]
    public Button autoButton;
    public Button manualButton;

    [Header("Window")]
    public Button closeButton;

    [Header("Look")]
    public Color selectedColor = new Color(1f, 0.85f, 0.4f, 1f);
    public Color unselectedColor = Color.white;

    void Awake()
    {
        slowButton.onClick.AddListener(() => SetSpeed(TextSpeed.Slow));
        normalButton.onClick.AddListener(() => SetSpeed(TextSpeed.Normal));
        fastButton.onClick.AddListener(() => SetSpeed(TextSpeed.Fast));

        autoButton.onClick.AddListener(() => SetAuto(true));
        manualButton.onClick.AddListener(() => SetAuto(false));

        if (closeButton != null) closeButton.onClick.AddListener(Close);
    }

    void OnEnable() => RefreshHighlights();

    public void Open() => gameObject.SetActive(true);
    public void Close() => gameObject.SetActive(false);
    public bool IsOpen => gameObject.activeSelf;

    void SetSpeed(TextSpeed speed)
    {
        GameSettings.TextSpeed = speed;
        RefreshHighlights();
    }

    void SetAuto(bool auto)
    {
        GameSettings.AutoMode = auto;
        RefreshHighlights();
    }

    void RefreshHighlights()
    {
        TextSpeed speed = GameSettings.TextSpeed;
        Highlight(slowButton, speed == TextSpeed.Slow);
        Highlight(normalButton, speed == TextSpeed.Normal);
        Highlight(fastButton, speed == TextSpeed.Fast);

        bool auto = GameSettings.AutoMode;
        Highlight(autoButton, auto);
        Highlight(manualButton, !auto);
    }

    void Highlight(Button button, bool selected)
    {
        if (button != null && button.image != null)
            button.image.color = selected ? selectedColor : unselectedColor;
    }
}
