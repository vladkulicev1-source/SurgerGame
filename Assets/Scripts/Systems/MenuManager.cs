using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MenuManager : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject settingsPanel;
    
    [Header("Settings Tabs")]
    [SerializeField] private GameObject videoPanel;
    [SerializeField] private GameObject audioPanel;
    [SerializeField] private GameObject controlsPanel;

    [Header("Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button backButton;
    
    [SerializeField] private Button tabVideoButton;
    [SerializeField] private Button tabAudioButton;
    [SerializeField] private Button tabControlsButton;

    void Start()
    {
        // Подписка на кнопки главного меню
        if (playButton != null) playButton.onClick.AddListener(StartGame);
        if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
        if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
        if (backButton != null) backButton.onClick.AddListener(CloseSettings);

        // Подписка на вкладки настроек
        if (tabVideoButton != null) tabVideoButton.onClick.AddListener(() => ShowTab(videoPanel));
        if (tabAudioButton != null) tabAudioButton.onClick.AddListener(() => ShowTab(audioPanel));
        if (tabControlsButton != null) tabControlsButton.onClick.AddListener(() => ShowTab(controlsPanel));

        // Инициализация состояния
        ShowMain();
    }

    public void StartGame()
    {
        // Замените "GameScene" на имя вашей игровой сцены
        SceneManager.LoadScene(1); 
    }

    public void OpenSettings()
    {
        mainPanel.SetActive(false);
        settingsPanel.SetActive(true);
        ShowTab(videoPanel); // По умолчанию открываем Видео
    }

    public void CloseSettings()
    {
        settingsPanel.SetActive(false);
        mainPanel.SetActive(true);
    }

    private void ShowTab(GameObject activeTab)
    {
        videoPanel.SetActive(activeTab == videoPanel);
        audioPanel.SetActive(activeTab == audioPanel);
        controlsPanel.SetActive(activeTab == controlsPanel);
    }

    private void ShowMain()
    {
        mainPanel.SetActive(true);
        settingsPanel.SetActive(false);
    }

    public void QuitGame()
    {
        Application.Quit();
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }
}
