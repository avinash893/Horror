using UnityEngine;

/// <summary>
/// Centralized Bio-Containment Field Telemetry palette and PlayerPrefs-backed runtime settings.
/// </summary>
public static class HorrorUITheme
{
    // Bio-Containment Field Telemetry Palette
    public static readonly Color Void = Hex(0x07, 0x08, 0x0A);
    public static readonly Color Surface = Hex(0x0D, 0x0F, 0x13);
    public static readonly Color Slot = Hex(0x14, 0x17, 0x1D);
    public static readonly Color Bone = Hex(0xE6, 0xE1, 0xD6);
    public static readonly Color Ash = Hex(0x9A, 0x96, 0x8D);
    public static readonly Color Muted = Hex(0x63, 0x60, 0x5A);
    public static readonly Color HealthFine = Hex(0xDD, 0xD9, 0xCE);
    public static readonly Color HealthCaution = Hex(0xC7, 0x8E, 0x3A);
    public static readonly Color Danger = Hex(0x9E, 0x29, 0x2B);
    public static readonly Color StaminaReady = Hex(0x7F, 0xA3, 0x9B);
    public static readonly Color StaminaExhausted = Hex(0xD9, 0x82, 0x45);
    public static readonly Color InfectionLow = Hex(0xA8, 0x95, 0x48);
    public static readonly Color InfectionMid = Hex(0xC4, 0x6A, 0x2B);

    private const string VolumeKey = "Horror_Volume";
    private const string MouseSensKey = "Horror_MouseSens";
    private const string CaptionsKey = "Horror_Captions";

    public const float DefaultVolume = 0.85f;
    public const float DefaultMouseSensitivity = 1.0f;
    public const bool DefaultCaptionsEnabled = true;

    public static float Volume { get; private set; } = DefaultVolume;
    public static float MouseSensitivity { get; private set; } = DefaultMouseSensitivity;
    public static bool CaptionsEnabled { get; private set; } = DefaultCaptionsEnabled;

    private static Color Hex(byte r, byte g, byte b, float a = 1f)
    {
        return new Color(r / 255f, g / 255f, b / 255f, a);
    }

    public static void LoadAndApplyPrefs()
    {
        Volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, DefaultVolume));
        MouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(MouseSensKey, DefaultMouseSensitivity), 0.2f, 3.0f);
        CaptionsEnabled = PlayerPrefs.GetInt(CaptionsKey, DefaultCaptionsEnabled ? 1 : 0) != 0;
        AudioListener.volume = Volume;
    }

    public static void SetVolume(float value)
    {
        Volume = Mathf.Clamp01(value);
        AudioListener.volume = Volume;
        PlayerPrefs.SetFloat(VolumeKey, Volume);
        PlayerPrefs.Save();
    }

    public static void SetMouseSensitivity(float value)
    {
        MouseSensitivity = Mathf.Clamp(value, 0.2f, 3.0f);
        PlayerPrefs.SetFloat(MouseSensKey, MouseSensitivity);
        PlayerPrefs.Save();
    }

    public static void SetCaptions(bool enabled)
    {
        CaptionsEnabled = enabled;
        PlayerPrefs.SetInt(CaptionsKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }
}
