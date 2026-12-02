using UnityEngine;

public enum TextSpeed
{
    Slow,
    Normal,
    Fast
}

/// <summary>
/// Player settings for Numen, saved between play sessions.
/// Use from any script, e.g. GameSettings.AutoMode or GameSettings.CharactersPerSecond.
/// </summary>
public static class GameSettings
{
    const string TextSpeedKey = "TextSpeed";
    const string AutoModeKey = "AutoMode";

    // Letters per second for each speed — tweak to taste
    public const float SlowSpeed = 20f;
    public const float NormalSpeed = 40f;
    public const float FastSpeed = 80f;

    public static TextSpeed TextSpeed
    {
        get => (TextSpeed)PlayerPrefs.GetInt(TextSpeedKey, (int)TextSpeed.Normal);
        set { PlayerPrefs.SetInt(TextSpeedKey, (int)value); PlayerPrefs.Save(); }
    }

    public static bool AutoMode
    {
        get => PlayerPrefs.GetInt(AutoModeKey, 0) == 1;
        set { PlayerPrefs.SetInt(AutoModeKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static float CharactersPerSecond
    {
        get
        {
            switch (TextSpeed)
            {
                case TextSpeed.Slow: return SlowSpeed;
                case TextSpeed.Fast: return FastSpeed;
                default: return NormalSpeed;
            }
        }
    }
}
