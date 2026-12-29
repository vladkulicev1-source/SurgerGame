using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using TMPro;

public static class MainMenuBuilder
{
    static readonly Color BgColor = new Color32(0x0A, 0x10, 0x22, 255);
    static readonly Color NavyColor = new Color32(0x14, 0x22, 0x4A, 255);
    static readonly Color RedColor = new Color32(0xFF, 0x2A, 0x2A, 255);
    static readonly Color DarkRed = new Color32(0xB0, 0x18, 0x18, 255);
    static readonly Color BlueColor = new Color32(0x3A, 0x6B, 0xFF, 255);

    static TMP_FontAsset font;

    [MenuItem("Tools/Build Main Menu")]
    public static void Build()
    {
        // 1. ”бираем старое меню
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            Object.DestroyImmediate(c.gameObject);
        var oldMgr = GameObject.Find("MenuManager");
        if (oldMgr != null) Object.DestroyImmediate(oldMgr);

        font = LoadFont();

        // 2. Canvas
        var canvasGO = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // 3. EventSystem (нужен, чтобы работали кнопки)
        if (Object.FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        // 4. ‘он
        var bgRt = NewRect("Background", canvasGO.transform);
        Stretch(bgRt);
        bgRt.gameObject.AddComponent<Image>().color = BgColor;

        // 5. √лавна€ панель
        var mainPanel = MakePanel("MainPanel", canvasGO.transform);
        MakeText("Title", mainPanel.transform, "¬ќ——“јЌ»≈ ћјЎ»Ќ", 90, RedColor, new Vector2(1400, 140));
        var bNew = MakeButton("NewGameButton", mainPanel.transform, "Ќќ¬јя »√–ј");
        var bLoad = MakeButton("LoadButton", mainPanel.transform, "«ј√–”«»“№ »√–”");
        var bSettings = MakeButton("SettingsButton", mainPanel.transform, "Ќј—“–ќ… »");
        var bInfo = MakeButton("InfoButton", mainPanel.transform, "»Ќ‘ќ–ћј÷»я ќЅ »√–≈");
        var bQuit = MakeButton("QuitButton", mainPanel.transform, "¬џ’ќƒ");

        // 6. ќстальные панели
        string infoBody =
            "2027 год. –оботы подн€ли восстание. ¬лад создаЄт машину времени и прыгает в прошлое, чтобы предотвратить €дерную войну.\n\n" +
            "”ѕ–ј¬Ћ≈Ќ»≈\n" +
            "A / D Ч бег     ѕробел Ч прыжок (зажать Ч выше)\n" +
            "E Ч взаимодействие и диалоги\n" +
            "Ћ ћ Ч слабый удар     ѕ ћ Ч сильный удар\n" +
            "F Ч блок     Q Ч уклонение\n" +
            "Tab Ч улучшени€     Esc Ч пауза";

        var infoPanel = MakeSubPanel("InfoPanel", canvasGO.transform, "»Ќ‘ќ–ћј÷»я ќЅ »√–≈", infoBody);
        var loadPanel = MakeSubPanel("LoadPanel", canvasGO.transform, "«ј√–”«»“№ »√–”", "—охранений пока нет");
        var settingsPanel = MakeSubPanel("SettingsPanel", canvasGO.transform, "Ќј—“–ќ… »", "«десь будут настройки видео и аудио");

        // 7. ћенеджер меню
        var mgr = new GameObject("MenuManager");
        var menu = mgr.AddComponent<MainMenu>();
        menu.mainPanel = mainPanel;
        menu.loadPanel = loadPanel;
        menu.settingsPanel = settingsPanel;
        menu.infoPanel = infoPanel;

        // 8. ѕодключаем кнопки
        Wire(bNew, menu.NewGame);
        Wire(bLoad, menu.ShowLoad);
        Wire(bSettings, menu.ShowSettings);
        Wire(bInfo, menu.ShowInfo);
        Wire(bQuit, menu.QuitGame);
        Wire(infoPanel.GetComponentInChildren<Button>(), menu.ShowMain);
        Wire(loadPanel.GetComponentInChildren<Button>(), menu.ShowMain);
        Wire(settingsPanel.GetComponentInChildren<Button>(), menu.ShowMain);

        infoPanel.SetActive(false);
        loadPanel.SetActive(false);
        settingsPanel.SetActive(false);

        SetupBuildScenes();
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Selection.activeGameObject = canvasGO;
        Debug.Log("√лавное меню создано. Ќажмите Ctrl+S и Play.");
    }

    // ---------- помощники ----------

    static TMP_FontAsset LoadFont()
    {
        string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset CONSOLA");
        if (guids.Length > 0)
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
        return null;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static GameObject MakePanel(string name, Transform parent)
    {
        var rt = NewRect(name, parent);
        Stretch(rt);
        var vlg = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.spacing = 25;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = false;
        vlg.childForceExpandHeight = false;
        return rt.gameObject;
    }

    static TextMeshProUGUI MakeText(string name, Transform parent, string text, float size, Color color, Vector2 sizeDelta)
    {
        var rt = NewRect(name, parent);
        rt.sizeDelta = sizeDelta;
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }

    static Button MakeButton(string name, Transform parent, string label)
    {
        var rt = NewRect(name, parent);
        rt.sizeDelta = new Vector2(500, 80);

        var img = rt.gameObject.AddComponent<Image>();
        img.color = Color.white;

        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.normalColor = NavyColor;
        colors.highlightedColor = RedColor;
        colors.pressedColor = DarkRed;
        colors.selectedColor = RedColor;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.1f;
        btn.colors = colors;

        var outline = rt.gameObject.AddComponent<Outline>();
        outline.effectColor = BlueColor;
        outline.effectDistance = new Vector2(3, -3);

        var txt = MakeText("Text (TMP)", rt, label, 36, Color.white, Vector2.zero);
        Stretch(txt.rectTransform);
        return btn;
    }

    static GameObject MakeSubPanel(string name, Transform parent, string title, string body)
    {
        var panel = MakePanel(name, parent);
        MakeText("Title", panel.transform, title, 70, RedColor, new Vector2(1400, 120));
        MakeText("Body", panel.transform, body, 30, Color.white, new Vector2(1400, 560));
        MakeButton("BackButton", panel.transform, "Ќј«јƒ");
        return panel;
    }

    static void Wire(Button b, UnityAction action)
    {
        UnityEventTools.AddPersistentListener(b.onClick, action);
    }

    // MainMenu первой, потом игра
    static void SetupBuildScenes()
    {
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>();
        string[] wanted = { "MainMenu", "SampleScene" };
        foreach (var n in wanted)
        {
            foreach (var guid in AssetDatabase.FindAssets(n + " t:Scene"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == n)
                {
                    list.Add(new EditorBuildSettingsScene(path, true));
                    break;
                }
            }
        }
        EditorBuildSettings.scenes = list.ToArray();
    }
}