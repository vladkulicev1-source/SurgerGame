using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SettingsMenu : MonoBehaviour
{
    [Header("Вкладки (Панели)")]
    [SerializeField] private GameObject videoPanel;
    [SerializeField] private GameObject audioPanel;
    [SerializeField] private GameObject controlsPanel;

    [Header("Кнопки вкладок")]
    [SerializeField] private Button tabVideoButton;
    [SerializeField] private Button tabAudioButton;
    [SerializeField] private Button tabControlsButton;

    [Header("Видео (Старый монитор)")]
    [SerializeField] private Toggle flickerToggle;
    [SerializeField] private Toggle scanlinesToggle;
    [SerializeField] private Toggle textStyleToggle;

    [Header("Аудио")]
    [SerializeField] private Toggle stereoToggle;
    [SerializeField] private Slider footstepsSlider;
    [SerializeField] private TextMeshProUGUI footstepsPercentText;
    [SerializeField] private Slider dialogueSlider;
    [SerializeField] private TextMeshProUGUI dialoguePercentText;

    [Header("Нижние кнопки")]
    [SerializeField] private Button backButton;
    [SerializeField] private Button resetButton;
    [SerializeField] private Button applyButton;

    [Header("Связь с главным меню")]
    [SerializeField] private GameObject mainPanel;

    [Header("Подтверждение при выходе")]
    [SerializeField] private SaveConfirmDialog confirmDialog;

    private bool started;

    private void Start()
    {
        if (tabVideoButton != null) tabVideoButton.onClick.AddListener(() => ShowTab(videoPanel));
        if (tabAudioButton != null) tabAudioButton.onClick.AddListener(() => ShowTab(audioPanel));
        if (tabControlsButton != null) tabControlsButton.onClick.AddListener(() => ShowTab(controlsPanel));

        if (backButton != null) backButton.onClick.AddListener(OnBackClicked);
        if (resetButton != null) resetButton.onClick.AddListener(ResetToDefaults);
        if (applyButton != null) applyButton.onClick.AddListener(ApplyAndSave);

        if (footstepsSlider != null) footstepsSlider.onValueChanged.AddListener(v => UpdatePercentText(footstepsPercentText, v));
        if (dialogueSlider != null) dialogueSlider.onValueChanged.AddListener(v => UpdatePercentText(dialoguePercentText, v));

        LoadSettings();
        ShowTab(videoPanel);
        started = true;
    }

    // каждый раз при открытии окна показываем сохранённые значения
    private void OnEnable()
    {
        if (!started) return;
        KeyBindings.DiscardPending();
        LoadSettings();
        ShowTab(videoPanel);
    }

    private void ShowTab(GameObject activePanel)
    {
        if (videoPanel != null) videoPanel.SetActive(activePanel == videoPanel);
        if (audioPanel != null) audioPanel.SetActive(activePanel == audioPanel);
        if (controlsPanel != null) controlsPanel.SetActive(activePanel == controlsPanel);
    }

    private void UpdatePercentText(TextMeshProUGUI label, float value)
    {
        if (label != null)
            label.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    // ---------- сохранение ----------

    public void ApplyAndSave()
    {
        if (flickerToggle != null) PlayerPrefs.SetInt("CRT_Flicker", flickerToggle.isOn ? 1 : 0);
        if (scanlinesToggle != null) PlayerPrefs.SetInt("CRT_Scanlines", scanlinesToggle.isOn ? 1 : 0);
        if (textStyleToggle != null) PlayerPrefs.SetInt("CRT_TextStyle", textStyleToggle.isOn ? 1 : 0);

        if (stereoToggle != null) PlayerPrefs.SetInt("Audio_Stereo", stereoToggle.isOn ? 1 : 0);
        if (footstepsSlider != null) PlayerPrefs.SetFloat("Audio_Footsteps", footstepsSlider.value);
        if (dialogueSlider != null) PlayerPrefs.SetFloat("Audio_Dialogue", dialogueSlider.value);

        KeyBindings.Commit();   // клавиши управления
        PlayerPrefs.Save();
    }

    public void LoadSettings()
    {
        if (flickerToggle != null) flickerToggle.isOn = PlayerPrefs.GetInt("CRT_Flicker", 1) == 1;
        if (scanlinesToggle != null) scanlinesToggle.isOn = PlayerPrefs.GetInt("CRT_Scanlines", 1) == 1;
        if (textStyleToggle != null) textStyleToggle.isOn = PlayerPrefs.GetInt("CRT_TextStyle", 0) == 1;

        if (stereoToggle != null) stereoToggle.isOn = PlayerPrefs.GetInt("Audio_Stereo", 1) == 1;
        if (footstepsSlider != null)
        {
            footstepsSlider.value = PlayerPrefs.GetFloat("Audio_Footsteps", 0.7f);
            UpdatePercentText(footstepsPercentText, footstepsSlider.value);
        }
        if (dialogueSlider != null)
        {
            dialogueSlider.value = PlayerPrefs.GetFloat("Audio_Dialogue", 0.85f);
            UpdatePercentText(dialoguePercentText, dialogueSlider.value);
        }
    }

    public void ResetToDefaults()
    {
        KeyBindings.ResetAll();   // клавиши вернутся к стандартным после «Применить»

        if (flickerToggle != null) flickerToggle.isOn = true;
        if (scanlinesToggle != null) scanlinesToggle.isOn = true;
        if (textStyleToggle != null) textStyleToggle.isOn = false;

        if (stereoToggle != null) stereoToggle.isOn = true;
        if (footstepsSlider != null) footstepsSlider.value = 0.7f;
        if (dialogueSlider != null) dialogueSlider.value = 0.85f;
    }

    // ---------- проверка изменений и выход ----------

    private bool HasUnsavedChanges()
    {
        if (KeyBindings.HasPending) return true;

        if (flickerToggle != null && flickerToggle.isOn != (PlayerPrefs.GetInt("CRT_Flicker", 1) == 1)) return true;
        if (scanlinesToggle != null && scanlinesToggle.isOn != (PlayerPrefs.GetInt("CRT_Scanlines", 1) == 1)) return true;
        if (textStyleToggle != null && textStyleToggle.isOn != (PlayerPrefs.GetInt("CRT_TextStyle", 0) == 1)) return true;
        if (stereoToggle != null && stereoToggle.isOn != (PlayerPrefs.GetInt("Audio_Stereo", 1) == 1)) return true;

        if (footstepsSlider != null &&
            Mathf.Abs(footstepsSlider.value - PlayerPrefs.GetFloat("Audio_Footsteps", 0.7f)) > 0.001f) return true;
        if (dialogueSlider != null &&
            Mathf.Abs(dialogueSlider.value - PlayerPrefs.GetFloat("Audio_Dialogue", 0.85f)) > 0.001f) return true;

        return false;
    }

    private void OnBackClicked()
    {
        if (!HasUnsavedChanges())
        {
            CloseSettings();
            return;
        }

        if (confirmDialog == null)
        {
            Debug.LogWarning("SettingsMenu: не назначено окно подтверждения (Confirm Dialog). Изменения отброшены.");
            DiscardAndClose();
            return;
        }

        confirmDialog.Show(
            () => { ApplyAndSave(); CloseSettings(); },   // «Сохранить»
            DiscardAndClose                               // «Не сохранять»
        );
    }

    private void DiscardAndClose()
    {
        KeyBindings.DiscardPending();
        LoadSettings();
        CloseSettings();
    }

    private void CloseSettings()
    {
        gameObject.SetActive(false);
        if (mainPanel != null)
            mainPanel.SetActive(true);
    }
}