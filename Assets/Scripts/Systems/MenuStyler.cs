using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class MenuStyler : MonoBehaviour
{
    [Header("Картинки")]
    [SerializeField] private Sprite background;                 // MenuBackground
    [FormerlySerializedAs("buttonHover")]
    [SerializeField] private Sprite buttonSprite;               // ButtonHoverWide (красная рамка)

    [Header("Кнопки")]
    [SerializeField] private Vector2 buttonSize = new Vector2(520f, 98f);
    [Range(0f, 1f)]
    [SerializeField] private float normalBrightness = 0.3f;     // яркость в обычном состоянии
    [SerializeField] private Color textDimColor = new Color(0.75f, 0.75f, 0.75f, 1f);

#if UNITY_EDITOR
    void Reset() { LoadMissing(); }

    void LoadMissing()
    {
        if (background == null)
            background = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Menu/MenuBackground.png");
        if (buttonSprite == null)
            buttonSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Menu/ButtonHoverWide.png");
    }
#endif

    IEnumerator Start()
    {
        yield return null; // ждём, пока меню создаст свои объекты

#if UNITY_EDITOR
        LoadMissing();
#endif
        if (buttonSprite == null)
            Debug.LogWarning("MenuStyler: не задана картинка кнопки (Button Sprite)!");

        var canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) yield break;

        SetupBackground(canvas);
        SetupButtons(canvas);
    }

    void SetupBackground(Canvas canvas)
    {
        if (background == null) return;

        // выключаем старую однотонную заливку
        foreach (var im in canvas.GetComponentsInChildren<Image>(true))
            if (im.name == "Background") im.enabled = false;

        var go = new GameObject("MenuBackgroundImage", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(canvas.transform, false);
        go.transform.SetAsFirstSibling();

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        var img = go.GetComponent<Image>();
        img.sprite = background;
        img.raycastTarget = false;
    }

    void SetupButtons(Canvas canvas)
    {
        foreach (var b in canvas.GetComponentsInChildren<Button>(true))
        {
            // кнопки окна настроек оформляет SettingsButtonsStyle
            if (IsInside(b.transform, "SettingsPanel")) continue;

            var img = b.GetComponent<Image>();
            if (img == null) continue;

            img.sprite = buttonSprite;
            img.overrideSprite = null;
            img.type = Image.Type.Simple;
            img.preserveAspect = false;

            // отключаем встроенную смену цвета/картинки у Button
            b.targetGraphic = img;
            b.transition = Selectable.Transition.None;
            b.navigation = new Navigation { mode = Navigation.Mode.None };

            // сбрасываем тёмно-синий фильтр, оставшийся от Color Tint
            var cb = b.colors;
            cb.normalColor = cb.highlightedColor = cb.pressedColor = cb.selectedColor = Color.white;
            cb.colorMultiplier = 1f;
            b.colors = cb;
            img.canvasRenderer.SetColor(Color.white);

            // размер кнопки
            var le = b.GetComponent<LayoutElement>();
            if (le == null) le = b.gameObject.AddComponent<LayoutElement>();
            le.minWidth = le.preferredWidth = buttonSize.x;
            le.minHeight = le.preferredHeight = buttonSize.y;

            // эффект наведения
            var fx = b.GetComponent<ButtonHoverFx>();
            if (fx == null) fx = b.gameObject.AddComponent<ButtonHoverFx>();
            fx.Init(img, normalBrightness, textDimColor);
        }
    }

    static bool IsInside(Transform t, string parentName)
    {
        for (var p = t.parent; p != null; p = p.parent)
            if (p.name == parentName) return true;
        return false;
    }
}

public class ButtonHoverFx : MonoBehaviour
{
    private Image frame;
    private float brightness;
    private Graphic[] labels;
    private Color[] normalColors;
    private Color dim;
    private bool isHover;
    private RectTransform rt;
    private Canvas canvas;

    public void Init(Image ownImage, float normalBrightness, Color dimColor)
    {
        frame = ownImage;
        brightness = normalBrightness;
        dim = dimColor;
        rt = (RectTransform)transform;
        canvas = GetComponentInParent<Canvas>();

        var list = new List<Graphic>();
        foreach (var g in GetComponentsInChildren<Graphic>(true))
            if (g != ownImage) list.Add(g);
        labels = list.ToArray();
        normalColors = new Color[labels.Length];
        for (int i = 0; i < labels.Length; i++) normalColors[i] = labels[i].color;

        isHover = false;
        Apply(false);
    }

    void Update()
    {
        if (frame == null || rt == null) return;

        Camera cam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? canvas.worldCamera : null;
        bool inside = RectTransformUtility.RectangleContainsScreenPoint(rt, Input.mousePosition, cam);

        if (inside != isHover)
        {
            isHover = inside;
            Apply(isHover);
        }
    }

    void Apply(bool on)
    {
        frame.canvasRenderer.SetColor(Color.white);
        frame.color = on ? Color.white : new Color(brightness, brightness, brightness, 1f);

        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i] == null) continue;
            var n = normalColors[i];
            labels[i].color = on
                ? new Color(n.r * dim.r, n.g * dim.g, n.b * dim.b, n.a)
                : n;
        }
    }

    void OnDisable()
    {
        isHover = false;
        if (frame != null && labels != null) Apply(false);
    }
}