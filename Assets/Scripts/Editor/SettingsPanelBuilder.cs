using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

public class SettingsPanelBuilder : EditorWindow
{
    private Sprite panelSprite;
    private Sprite buttonSprite;
    private TMP_FontAsset customFont;

    [MenuItem("Tools/Собрать окно настроек")]
    public static void ShowWindow()
    {
        GetWindow<SettingsPanelBuilder>("Сборка Настроек");
    }

    private void OnGUI()
    {
        GUILayout.Label("Спрайты для окна настроек", EditorStyles.boldLabel);
        EditorGUILayout.Space(5);

        panelSprite = (Sprite)EditorGUILayout.ObjectField("Фон окна (Panel)", panelSprite, typeof(Sprite), false);
        buttonSprite = (Sprite)EditorGUILayout.ObjectField("Кнопка (1 спрайт)", buttonSprite, typeof(Sprite), false);
        customFont = (TMP_FontAsset)EditorGUILayout.ObjectField("Шрифт (необязательно)", customFont, typeof(TMP_FontAsset), false);

        EditorGUILayout.Space(15);

        if (GUILayout.Button("Применить к SettingsPanel", GUILayout.Height(40)))
        {
            ApplySpritesAndTint();
        }
    }

    private void ApplySpritesAndTint()
    {
        GameObject settingsPanelObj = GameObject.Find("SettingsPanel");
        if (settingsPanelObj == null)
        {
            EditorUtility.DisplayDialog("Ошибка", "В сцене не найден объект SettingsPanel!", "ОК");
            return;
        }

        // 1. Настраиваем фон окна (WindowPanel)
        Transform windowPanel = settingsPanelObj.transform.Find("WindowPanel");
        if (windowPanel != null && panelSprite != null)
        {
            Image panelImg = windowPanel.GetComponent<Image>();
            if (panelImg != null)
            {
                panelImg.sprite = panelSprite;
                panelImg.color = Color.white;
                EditorUtility.SetDirty(panelImg);
            }
        }

        // 2. Настраиваем все кнопки внутри SettingsPanel
        Button[] buttons = settingsPanelObj.GetComponentsInChildren<Button>(true);
        foreach (Button btn in buttons)
        {
            if (buttonSprite != null && btn.image != null)
            {
                btn.image.sprite = buttonSprite;
                btn.image.color = Color.white;
                EditorUtility.SetDirty(btn.image);
            }

            // Включаем затемнение через Color Tint
            btn.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.75f, 0.75f, 0.75f, 1f); // Лёгкое затемнение при наведении
            cb.pressedColor = new Color(0.45f, 0.45f, 0.45f, 1f);     // Сильное затемнение при нажатии
            cb.selectedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            cb.colorMultiplier = 1f;
            btn.colors = cb;

            EditorUtility.SetDirty(btn);
        }

        // 3. Применяем шрифт, если выбран
        if (customFont != null)
        {
            TextMeshProUGUI[] texts = settingsPanelObj.GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (var txt in texts)
            {
                txt.font = customFont;
                EditorUtility.SetDirty(txt);
            }
        }

        EditorUtility.DisplayDialog("Готово!", "Спрайты применены, затемнение кнопок настроено.", "ОК");
    }
}