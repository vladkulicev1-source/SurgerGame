using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SliderStyleInstaller : MonoBehaviour
{
    [SerializeField] private Sprite frameSprite;   // SliderFrameWhite
    [SerializeField] private Color lowColor = new Color(1f, 0.17f, 0.17f, 0.9f);
    [SerializeField] private Color midColor = new Color(1f, 0.6f, 0f, 0.9f);
    [SerializeField] private Color highColor = new Color(0.16f, 1f, 0.4f, 0.9f);
    [SerializeField] private Color handleColor = new Color(0.85f, 0.95f, 1f, 1f);
    [SerializeField] private Vector2 padding = new Vector2(22f, 14f);
    [SerializeField] private float handleWidth = 8f;
    [SerializeField] private Vector2 size = new Vector2(380f, 64f);

    private class Item
    {
        public Slider slider;
        public Image fill;
        public Image frame;
        public float last = -1f;
    }

    private readonly List<Item> items = new List<Item>();

#if UNITY_EDITOR
    void Reset() { LoadMissing(); }

    void LoadMissing()
    {
        if (frameSprite == null)
            frameSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Menu/SliderFrameWhite.png");
    }
#endif

    void Awake()
    {
#if UNITY_EDITOR
        LoadMissing();
#endif
        foreach (var s in GetComponentsInChildren<Slider>(true))
        {
            if (s == null) continue;
            try { Setup(s); }
            catch (System.Exception e)
            {
                Debug.LogError("SliderStyleInstaller: ошибка на слайдере '" + s.name + "': " + e.Message);
            }
        }
    }

    RectTransform CreateStretched(string objName, Transform parent, Vector2 pad)
    {
        var go = new GameObject(objName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = pad;
        rt.offsetMax = -pad;
        return rt;
    }

    void Setup(Slider s)
    {
        s.transition = Selectable.Transition.None;
        s.direction = Slider.Direction.LeftToRight;

        // прячем старые части слайдера (фон, заливку, бегунок)
        foreach (Transform c in s.transform) c.gameObject.SetActive(false);

        // прячем собственную картинку корневого объекта (серый фон)
        var rootImg = s.GetComponent<Image>();
        if (rootImg != null) rootImg.enabled = false;

        // размер слайдера
        var le = s.GetComponent<LayoutElement>();
        if (le == null) le = s.gameObject.AddComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = size.x;
        le.minHeight = le.preferredHeight = size.y;
        le.flexibleWidth = 0f;

        // рамка (самый нижний слой)
        var frameRt = CreateStretched("StyleFrame", s.transform, Vector2.zero);
        var frame = frameRt.gameObject.AddComponent<Image>();
        frame.sprite = frameSprite;
        frame.type = Image.Type.Simple;
        frame.raycastTarget = true;

        // заливка слева от бегунка
        var fillArea = CreateStretched("StyleFillArea", s.transform, padding);
        var fillGo = new GameObject("StyleFill", typeof(RectTransform), typeof(Image));
        fillGo.transform.SetParent(fillArea, false);
        var fillRt = fillGo.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = new Vector2(Mathf.Clamp01(s.normalizedValue), 1f);
        fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;
        var fillImg = fillGo.GetComponent<Image>();
        fillImg.raycastTarget = false;

        // маленький бегунок
        var handleArea = CreateStretched("StyleHandleArea", s.transform, padding);
        var handleGo = new GameObject("StyleHandle", typeof(RectTransform), typeof(Image));
        handleGo.transform.SetParent(handleArea, false);
        var handleRt = handleGo.GetComponent<RectTransform>();
        handleRt.anchorMin = new Vector2(Mathf.Clamp01(s.normalizedValue), 0f);
        handleRt.anchorMax = new Vector2(Mathf.Clamp01(s.normalizedValue), 1f);
        handleRt.pivot = new Vector2(0.5f, 0.5f);
        handleRt.sizeDelta = new Vector2(handleWidth, 6f);
        var handleImg = handleGo.GetComponent<Image>();
        handleImg.color = handleColor;
        handleImg.raycastTarget = false;

        s.fillRect = fillRt;
        s.handleRect = handleRt;
        s.targetGraphic = handleImg;

        items.Add(new Item { slider = s, fill = fillImg, frame = frame });
    }

    void Update()
    {
        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            if (it == null || it.slider == null || it.fill == null || it.frame == null) continue;

            float v = it.slider.normalizedValue;
            if (Mathf.Approximately(v, it.last)) continue;
            it.last = v;

            Color c = v < 0.5f
                ? Color.Lerp(lowColor, midColor, v * 2f)
                : Color.Lerp(midColor, highColor, (v - 0.5f) * 2f);

            it.fill.color = c;
            it.frame.color = new Color(c.r, c.g, c.b, 1f);
        }
    }
}