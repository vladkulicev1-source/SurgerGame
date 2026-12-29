using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SaveDialogBuilder
{
    static Sprite Load(string path) { return AssetDatabase.LoadAssetAtPath<Sprite>(path); }

    static GameObject NewObj(string name, Transform parent, params System.Type[] extra)
    {
        var types = new System.Type[extra.Length + 1];
        types[0] = typeof(RectTransform);
        for (int i = 0; i < extra.Length; i++) types[i + 1] = extra[i];
        var go = new GameObject(name, types);
        go.transform.SetParent(parent, false);
        return go;
    }

    static TMP_Text NewText(string name, Transform parent, string text, float size, TMP_FontAsset font)
    {
        var go = NewObj(name, parent, typeof(TextMeshProUGUI));
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Color.white;
        t.raycastTarget = false;
        return t;
    }

    static Button NewButton(string name, Transform parent, string label, TMP_FontAsset font, Sprite normal, Sprite hover)
    {
        var go = NewObj(name, parent, typeof(Image), typeof(Button), typeof(LayoutElement));
        var img = go.GetComponent<Image>();
        img.sprite = normal;
        img.type = Image.Type.Simple;

        var le = go.GetComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = 250f;
        le.minHeight = le.preferredHeight = 62f;

        var b = go.GetComponent<Button>();
        b.targetGraphic = img;
        b.transition = Selectable.Transition.SpriteSwap;
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        var ss = b.spriteState;
        ss.highlightedSprite = hover;
        ss.pressedSprite = hover;
        ss.selectedSprite = normal;
        ss.disabledSprite = normal;
        b.spriteState = ss;

        var t = NewText("Label", go.transform, label, 26, font);
        t.enableAutoSizing = true;
        t.fontSizeMin = 14;
        t.fontSizeMax = 26;
        var rt = t.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(8, 0); rt.offsetMax = new Vector2(-8, 0);
        return b;
    }

    [MenuItem("Tools/Создать окно подтверждения настроек")]
    static void Create()
    {
        var menu = Object.FindAnyObjectByType<SettingsMenu>(FindObjectsInactive.Include);
        if (menu == null) { Debug.LogWarning("Не найден SettingsMenu в сцене."); return; }
        var root = menu.transform;

        var old = root.Find("SaveConfirmDialog");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        var panelSprite = Load("Assets/Sprites/Menu/Panel.png");
        var btnNormal = Load("Assets/Sprites/Menu/ButtonNormalWide.png");
        var btnHover = Load("Assets/Sprites/Menu/ButtonHoverWide.png");

        // шрифт как у вкладок окна настроек
        TMP_FontAsset font = null;
        var win = root.Find("WindowPanel");
        if (win != null)
        {
            var tabs = win.Find("TabsBar");
            if (tabs != null)
            {
                var tt = tabs.GetComponentInChildren<TMP_Text>(true);
                if (tt != null) font = tt.font;
            }
        }

        // затемнение на весь экран
        var dialog = NewObj("SaveConfirmDialog", root, typeof(Image), typeof(SaveConfirmDialog));
        Undo.RegisterCreatedObjectUndo(dialog, "Создать окно подтверждения");
        var drt = (RectTransform)dialog.transform;
        drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one;
        drt.offsetMin = drt.offsetMax = Vector2.zero;
        var dim = dialog.GetComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.7f);
        dim.raycastTarget = true;

        // окно
        var window = NewObj("Window", dialog.transform, typeof(Image));
        var wrt = (RectTransform)window.transform;
        wrt.anchorMin = wrt.anchorMax = new Vector2(0.5f, 0.5f);
        wrt.pivot = new Vector2(0.5f, 0.5f);
        wrt.sizeDelta = new Vector2(860f, 420f);
        wrt.anchoredPosition = Vector2.zero;
        var wimg = window.GetComponent<Image>();
        wimg.sprite = panelSprite;
        wimg.type = Image.Type.Simple;
        wimg.raycastTarget = true;

        // текст
        var msg = NewText("Message", window.transform, "Вы изменили настройки.\nСохранить изменения?", 38, font);
        var mrt = msg.rectTransform;
        mrt.anchorMin = new Vector2(0f, 0.38f);
        mrt.anchorMax = new Vector2(1f, 0.9f);
        mrt.offsetMin = new Vector2(60f, 0f);
        mrt.offsetMax = new Vector2(-60f, 0f);

        // ряд кнопок
        var row = NewObj("Buttons", window.transform, typeof(HorizontalLayoutGroup));
        var rrt = (RectTransform)row.transform;
        rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 0f);
        rrt.pivot = new Vector2(0.5f, 0f);
        rrt.sizeDelta = new Vector2(790f, 70f);
        rrt.anchoredPosition = new Vector2(0f, 60f);
        var h = row.GetComponent<HorizontalLayoutGroup>();
        h.spacing = 20f;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = true; h.childControlHeight = true;
        h.childForceExpandWidth = false; h.childForceExpandHeight = false;

        var save = NewButton("SaveButton", row.transform, "СОХРАНИТЬ", font, btnNormal, btnHover);
        var discard = NewButton("DiscardButton", row.transform, "НЕ СОХРАНЯТЬ", font, btnNormal, btnHover);
        var cancel = NewButton("CancelButton", row.transform, "ОТМЕНА", font, btnNormal, btnHover);

        // связываем ссылки
        var comp = dialog.GetComponent<SaveConfirmDialog>();
        var so = new SerializedObject(comp);
        so.FindProperty("saveButton").objectReferenceValue = save;
        so.FindProperty("discardButton").objectReferenceValue = discard;
        so.FindProperty("cancelButton").objectReferenceValue = cancel;
        so.FindProperty("message").objectReferenceValue = msg;
        so.ApplyModifiedProperties();

        var mso = new SerializedObject(menu);
        mso.FindProperty("confirmDialog").objectReferenceValue = comp;
        mso.ApplyModifiedProperties();

        dialog.SetActive(false);   // показывается только при выходе с изменениями
        Selection.activeGameObject = dialog;
        EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
        Debug.Log("Окно подтверждения создано внутри SettingsPanel. Сохрани сцену (Ctrl+S).");
    }
}