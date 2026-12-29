using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public string gameScene = "SampleScene";   // имя сцены с игрой

    public GameObject mainPanel;
    public GameObject loadPanel;
    public GameObject settingsPanel;
    public GameObject infoPanel;

    void Start()
    {
        Time.timeScale = 1f;
        ShowMain();
    }

    public void NewGame() { SceneManager.LoadScene(gameScene); }
    public void ShowMain() { Show(mainPanel); }
    public void ShowLoad() { Show(loadPanel); }
    public void ShowSettings() { Show(settingsPanel); }
    public void ShowInfo() { Show(infoPanel); }

    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    void Show(GameObject panel)
    {
        mainPanel.SetActive(panel == mainPanel);
        loadPanel.SetActive(panel == loadPanel);
        settingsPanel.SetActive(panel == settingsPanel);
        infoPanel.SetActive(panel == infoPanel);
    }
}