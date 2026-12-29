using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

public class ControlsPanelBuilder : MonoBehaviour
{
    [System.Serializable]
    public class RowRefs
    {
        public GameAction action;
        public TMP_Text keyText;
        public TMP_Text changeText;
        public Image frame;
    }

    [Header("Картинки")]
    [SerializeField] private Sprite frameNormal;   // ButtonNormalWide
    [SerializeField] private Sprite frameActive;   // ButtonHoverWide

    [Header("Положение таблицы")]
    [Tooltip("Таблица сама встаёт между вкладками и нижними кнопками")]
    [SerializeField] private bool autoFit = true;
    [Tooltip("Одинаковый отступ сверху (до вкладок) и снизу (до кнопок)")]
    [SerializeField] private float margin = 20f;
    [SerializeField] private float sideMargin = 20f;

    [Header("Шрифт")]
    [Tooltip("Максимальный размер шрифта. Реальный размер подгоняется под высоту строки")]
    [SerializeField] private float maxFontSize = 30f;
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color headerColor = new Color(0.6f, 0.7f, 0.9f, 1f);

    [Header("Колонки")]
    [SerializeField] private float headerHeight = 36f;
    [SerializeField] private float keyColumnWidth = 200f;
    [SerializeField] private float changeColumnWidth = 240f;

    [Header("Поведение")]
    [Tooltip("Если включено, колонка «Клавиша» показывает текущую клавишу, а не стандартную")]
    [SerializeField] private bool updateKeyColumn = false;

    [Header("Заполняется при построении")]
    [SerializeField] private RectTransform tableRt;
    [SerializeField] private List<RowRefs> rows = new List<RowRefs>();

    private RowRefs current;
    private readonly HashSet<RowRefs> hovered = new HashSet<RowRefs>();
    private List<KeyCode> allKeys;

    // ================= работа в игре =================

    void Awake()
    {
        allKeys = KeyBindings.AllKeys();

        if (tableRt == null)
        {
            var t = transform.Find("ControlsTable");
            if (t != null) tableRt = (RectTransform)t;
        }

        foreach (var row in rows)
        {
            if (row == null || row.frame == null) continue;

            var click = row.frame.GetComponent<ChangeBoxClick>();
            if (click == null) click = row.frame.gameObject.AddComponent<ChangeBoxClick>();

            var captured = row;
            click.onClick = () => OnBoxClicked(captured);
            click.onHover = h =>
            {
                if (h) hovered.Add(captured); else hovered.Remove(captured);
                Refresh(captured);
            };
        }
    }

    void OnEnable()
    {
        KeyBindings.Changed += RefreshAll;
        RefreshAll();
        if (autoFit) StartCoroutine(FitRoutine());
    }

    void OnDisable()
    {
        KeyBindings.Changed -= RefreshAll;
        hovered.Clear();
        StopListening();
    }

    IEnumerator FitRoutine()
    {
        // ждём, пока окно рассчитает свою раскладку, и подгоняем несколько раз для надёжности
        yield return null;
        FitNow();
        yield return null;
        FitNow();
    }

    void FitNow()
    {
        if (tableRt == null) return;

        var win = transform.parent as RectTransform;
        if (win == null) return;
        var tabs = win.Find("TabsBar") as RectTransform;
        var footer = win.Find("Footer") as RectTransform;
        if (tabs == null || footer == null) return;

        LayoutRebuilder.ForceRebuildLayoutImmediate(win);

        var corners = new Vector3[4];
        tabs.GetWorldCorners(corners);
        float tabsBottom = transform.InverseTransformPoint(corners[0]).y;
        footer.GetWorldCorners(corners);
        float footerTop = transform.InverseTransformPoint(corners[1]).y;

        float top = tabsBottom - margin;
        float bottom = footerTop + margin;
        if (top - bottom < 120f) return;

        Rect r = ((RectTransform)transform).rect;
        tableRt.anchorMin = Vector2.zero;
        tableRt.anchorMax = Vector2.one;
        tableRt.offsetMin = new Vector2(sideMargin, bottom - r.yMin);
        tableRt.offsetMax = new Vector2(-sideMargin, top - r.yMax);

        LayoutRebuilder.ForceRebuildLayoutImmediate(tableRt);
        ApplyFontSizes();
    }

    void ApplyFontSizes()
    {
        if (tableRt == null || tableRt.childCount < 2) return;

        float rowH = ((RectTransform)tableRt.GetChild(1)).rect.height;
        if (rowH < 10f) return;

        float size = Mathf.Min(maxFontSize, rowH * 0.6f);
        foreach (var t in tableRt.GetComponentsInChildren<TMP_Text>(true))
        {
            t.enableAutoSizing = false;
            if (t.name.StartsWith("H_")) t.fontSize = size * 0.75f;
            else if (t.name == "Label") t.fontSize = size * 0.9f;
            else t.fontSize = size;
        }
    }

    void OnBoxClicked(RowRefs r)
    {
        if (current == r) { StopListening(); return; }
        StopListening();
        current = r;
        Refresh(r);
    }

    void StopListening()
    {
        var prev = current;
        current = null;
        if (prev != null) Refresh(prev);
    }

    void Update()
    {
        if (current == null || !Input.anyKeyDown) return;

        foreach (var k in allKeys)
        {
            if (!Input.GetKeyDown(k)) continue;

            if (k == KeyCode.Escape) { StopListening(); return; }   // Esc = отмена

            // клик мышью по интерфейсу не считается назначением
            if (k >= KeyCode.Mouse0 && k <= KeyCode.Mouse6 &&
                EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            var action = current.action;
            StopListening();
            KeyBindings.Set(action, k);   // сохраняется сразу
            return;
        }
    }

    void RefreshAll()
    {
        foreach (var r in rows) Refresh(r);
    }

    void Refresh(RowRefs r)
    {
        if (r == null || r.frame == null) return;

        bool listening = r == current;
        bool hov = hovered.Contains(r);

        var sprite = (listening && frameActive != null) ? frameActive : frameNormal;
        if (sprite != null) r.frame.sprite = sprite;
        r.frame.color = (listening || hov) ? Color.white : new Color(0.8f, 0.8f, 0.8f, 1f);

        if (r.changeText != null)
        {
            if (listening) r.changeText.text = "[ нажмите ]";
            else r.changeText.text = KeyBindings.IsCustom(r.action)
                ? KeyBindings.Name(KeyBindings.Get(r.action)) : "[ ... ]";
        }

        if (r.keyText != null)
            r.keyText.text = KeyBindings.Name(updateKeyColumn ? KeyBindings.Get(r.action) : KeyBindings.Default(r.action));
    }

    // ================= построение таблицы (только в редакторе) =================
#if UNITY_EDITOR
    private static readonly string[] Labels =
    {
        "Движение влево", "Движение вправо", "Прыжок", "Действие / Взаимодействие",
        "Действие F", "Аптечка (+40 HP)", "Удар рукой", "Суперудар", "Улучшения", "Пауза"
    };

    void Reset() { LoadSprites(); }

    void LoadSprites()
    {
        if (frameNormal == null)
            frameNormal = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Menu/ButtonNormalWide.png");
        if (frameActive == null)
            frameActive = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Menu/ButtonHoverWide.png");
    }

    static GameObject NewObj(string objName, Transform parent, params System.Type[] extra)
    {
        var types = new System.Type[extra.Length + 1];
        types[0] = typeof(RectTransform);
        for (int i = 0; i < extra.Length; i++) types[i + 1] = extra[i];
        var go = new GameObject(objName, types);
        go.transform.SetParent(parent, false);
        return go;
    }

    [ContextMenu("Построить таблицу")]
    public void BuildTable()
    {
        LoadSprites();

        // прячем старый список со скроллом
        var oldScroll = transform.Find("ControlsScrollView");
        if (oldScroll != null)
        {
            Undo.RecordObject(oldScroll.gameObject, "Построить таблицу");
            oldScroll.gameObject.SetActive(false);
        }

        // удаляем прошлую таблицу
        var prev = transform.Find("ControlsTable");
        if (prev != null) Undo.DestroyObjectImmediate(prev.gameObject);

        // шрифт и размер берём у уже существующих надписей окна
        TMP_FontAsset font = null;
        float refSize = maxFontSize;
        var win = transform.parent;
        if (win != null)
        {
            var tabs = win.Find("TabsBar");
            if (tabs != null)
            {
                var tabText = tabs.GetComponentInChildren<TMP_Text>(true);
                if (tabText != null) font = tabText.font;
            }
            foreach (var panelName in new[] { "VideoPanel", "AudioPanel" })
            {
                var p = win.Find(panelName);
                if (p == null) continue;
                var lbl = p.GetComponentInChildren<TMP_Text>(true);
                if (lbl != null)
                {
                    if (font == null) font = lbl.font;
                    refSize = lbl.fontSize;
                    break;
                }
            }
        }
        maxFontSize = Mathf.Max(18f, refSize);

        rows.Clear();

        // корень таблицы
        var table = NewObj("ControlsTable", transform, typeof(VerticalLayoutGroup), typeof(LayoutElement));
        Undo.RegisterCreatedObjectUndo(table, "Построить таблицу");
        tableRt = (RectTransform)table.transform;
        tableRt.anchorMin = Vector2.zero;
        tableRt.anchorMax = Vector2.one;
        tableRt.offsetMin = new Vector2(sideMargin, 0f);
        tableRt.offsetMax = new Vector2(-sideMargin, 0f);

        table.GetComponent<LayoutElement>().ignoreLayout = true;

        var v = table.GetComponent<VerticalLayoutGroup>();
        v.childControlWidth = true; v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        v.childAlignment = TextAnchor.UpperCenter;
        v.spacing = 0;

        // заголовок
        var head = MakeRow(table.transform, "Header", headerHeight, 0f, false);
        AddCell(MakeText(head, "H_Action", "ДЕЙСТВИЕ", TextAlignmentOptions.MidlineLeft, headerColor, 20, font), 0, 1);
        AddCell(MakeText(head, "H_Key", "КЛАВИША", TextAlignmentOptions.Midline, headerColor, 20, font), keyColumnWidth, 0);
        AddCell(MakeText(head, "H_Change", "ИЗМЕНИТЬ", TextAlignmentOptions.Midline, headerColor, 20, font), changeColumnWidth, 0);

        // строки: высота делится поровну на всё свободное место
        for (int i = 0; i < Labels.Length; i++)
        {
            var rowRt = MakeRow(table.transform, "Row_" + (i + 1), 24f, 1f, true);

            AddCell(MakeText(rowRt, "Action", Labels[i], TextAlignmentOptions.MidlineLeft, textColor, 26, font), 0, 1);

            var keyText = MakeText(rowRt, "Key", "", TextAlignmentOptions.Midline, textColor, 26, font);
            AddCell(keyText, keyColumnWidth, 0);

            var box = NewObj("ChangeBox", rowRt, typeof(Image), typeof(LayoutElement), typeof(ChangeBoxClick));
            var frame = box.GetComponent<Image>();
            frame.sprite = frameNormal;
            frame.type = Image.Type.Simple;
            frame.raycastTarget = true;

            var ble = box.GetComponent<LayoutElement>();
            ble.minWidth = ble.preferredWidth = changeColumnWidth;

            var changeText = MakeText(box.transform, "Label", "", TextAlignmentOptions.Midline, textColor, 24, font);
            var lrt = changeText.rectTransform;
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(8, 0); lrt.offsetMax = new Vector2(-8, 0);

            rows.Add(new RowRefs
            {
                action = (GameAction)i,
                keyText = keyText,
                changeText = changeText,
                frame = frame
            });
        }

        foreach (var r in rows) Refresh(r);

        EditorUtility.SetDirty(this);
        EditorSceneManager.MarkSceneDirty(gameObject.scene);
        Debug.Log("Таблица управления построена. В игре она сама встанет между вкладками и нижними кнопками.");
    }

    RectTransform MakeRow(Transform parent, string objName, float minHeight, float flexHeight, bool withLine)
    {
        var go = NewObj(objName, parent, typeof(HorizontalLayoutGroup), typeof(LayoutElement));

        var h = go.GetComponent<HorizontalLayoutGroup>();
        h.childControlWidth = true; h.childControlHeight = true;
        h.childForceExpandWidth = false; h.childForceExpandHeight = true;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.spacing = 12;
        h.padding = new RectOffset(10, 10, withLine ? 4 : 0, withLine ? 4 : 0);

        var le = go.GetComponent<LayoutElement>();
        le.minHeight = minHeight;
        le.preferredHeight = minHeight;
        le.flexibleHeight = flexHeight;

        if (withLine)
        {
            var line = NewObj("Line", go.transform, typeof(Image), typeof(LayoutElement));
            line.GetComponent<LayoutElement>().ignoreLayout = true;
            var lr = (RectTransform)line.transform;
            lr.anchorMin = new Vector2(0f, 0f);
            lr.anchorMax = new Vector2(1f, 0f);
            lr.pivot = new Vector2(0.5f, 0f);
            lr.sizeDelta = new Vector2(0f, 1f);
            lr.anchoredPosition = Vector2.zero;
            var li = line.GetComponent<Image>();
            li.color = new Color(0.4f, 0.6f, 1f, 0.18f);
            li.raycastTarget = false;
        }
        return (RectTransform)go.transform;
    }

    TMP_Text MakeText(Transform parent, string objName, string text, TextAlignmentOptions align,
                      Color color, float size, TMP_FontAsset font)
    {
        var go = NewObj(objName, parent, typeof(TextMeshProUGUI));
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.alignment = align;
        t.color = color;
        t.fontSize = size;
        t.enableAutoSizing = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Ellipsis;
        t.raycastTarget = false;
        return t;
    }

    void AddCell(TMP_Text t, float width, float flex)
    {
        var le = t.gameObject.AddComponent<LayoutElement>();
        if (width > 0f) le.minWidth = le.preferredWidth = width;
        le.flexibleWidth = flex;
    }
#endif
}