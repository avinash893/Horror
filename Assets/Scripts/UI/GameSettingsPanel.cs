using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Shared runtime settings panel used by both MainMenu (Scene 0) and Pause Menu (HorrorScene).
/// </summary>
public class GameSettingsPanel : MonoBehaviour
{
    public GameObject panelRoot;
    public GameObject hideWhileOpen;
    public Slider volumeSlider;
    public TextMeshProUGUI volumeValueText;
    public Slider sensitivitySlider;
    public TextMeshProUGUI sensitivityValueText;
    public Button captionsToggleButton;
    public TextMeshProUGUI captionsValueText;
    public Button backButton;

    private bool listenersBound = false;

    public bool IsOpen
    {
        get
        {
            GameObject root = panelRoot != null ? panelRoot : gameObject;
            return root != null && root.activeSelf;
        }
    }

    void Awake()
    {
        BindListeners();
    }

    private void BindListeners()
    {
        if (listenersBound) return;
        listenersBound = true;

        if (volumeSlider != null)
        {
            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        }

        if (sensitivitySlider != null)
        {
            sensitivitySlider.minValue = 0.2f;
            sensitivitySlider.maxValue = 3.0f;
            sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
        }

        if (captionsToggleButton != null)
        {
            captionsToggleButton.onClick.AddListener(OnCaptionsToggled);
        }

        if (backButton != null)
        {
            backButton.onClick.AddListener(Close);
        }
    }

    public void Open()
    {
        BindListeners();
        HorrorUITheme.LoadAndApplyPrefs();

        if (volumeSlider != null)
        {
            volumeSlider.SetValueWithoutNotify(HorrorUITheme.Volume);
        }
        if (sensitivitySlider != null)
        {
            sensitivitySlider.SetValueWithoutNotify(HorrorUITheme.MouseSensitivity);
        }

        RefreshLabels();

        if (hideWhileOpen != null) hideWhileOpen.SetActive(false);

        if (panelRoot != null) panelRoot.SetActive(true);
        else gameObject.SetActive(true);
    }

    public void Close()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
        else gameObject.SetActive(false);

        if (hideWhileOpen != null) hideWhileOpen.SetActive(true);
    }

    private void OnVolumeChanged(float value)
    {
        HorrorUITheme.SetVolume(value);
        RefreshVolumeLabel();
    }

    private void OnSensitivityChanged(float value)
    {
        HorrorUITheme.SetMouseSensitivity(value);
        RefreshSensitivityLabel();
    }

    private void OnCaptionsToggled()
    {
        bool next = !HorrorUITheme.CaptionsEnabled;
        HorrorUITheme.SetCaptions(next);
        if (DaySurvivalManager.Instance != null)
        {
            DaySurvivalManager.Instance.SetCaptionsEnabled(next);
        }
        RefreshCaptionsLabel();
    }

    private void RefreshLabels()
    {
        RefreshVolumeLabel();
        RefreshSensitivityLabel();
        RefreshCaptionsLabel();
    }

    private void RefreshVolumeLabel()
    {
        if (volumeValueText != null)
        {
            volumeValueText.text = Mathf.RoundToInt(HorrorUITheme.Volume * 100f) + "%";
        }
    }

    private void RefreshSensitivityLabel()
    {
        if (sensitivityValueText != null)
        {
            sensitivityValueText.text = HorrorUITheme.MouseSensitivity.ToString("0.00") + "x";
        }
    }

    private void RefreshCaptionsLabel()
    {
        if (captionsValueText != null)
        {
            captionsValueText.text = HorrorUITheme.CaptionsEnabled ? "ON" : "OFF";
        }
    }
}
