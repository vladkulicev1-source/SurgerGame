using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SwitchToggleInstaller : MonoBehaviour
{
    [SerializeField] private Sprite onFrame;   // SwitchFrameOn
    [SerializeField] private Sprite offFrame;  // SwitchFrameOff
    [SerializeField] private Color onColor = new Color(0.16f, 1f, 0.4f, 0.85f);
    [SerializeField] private Color offColor = new Color(1f, 0.17f, 0.17f, 0.85f);
    [SerializeField] private float padding = 10f;
    [SerializeField] private float speed = 12f;

    private class Item
    {
        public Toggle toggle;
        public Image frame;
        public RectTransform knob;
        public Image knobImg;
        public float t;
    }

    private readonly List<Item> items = new List<Item>();

    void Awake()
    {
        var used = new HashSet<Image>();
        var toggles = GetComponentsInChildren<Toggle>(true);

        // сначала те, у кого картинка прямо на Toggle
        foreach (var tg in toggles)
        {
            var img = tg.GetComponent<Image>();
            if (img != null && used.Add(img)) Setup(tg, img);
        }
        // потом остальные: картинка в дочернем объекте (не Label)
        foreach (var tg in toggles)
        {
            if (tg.GetComponent<Image>() != null) continue;
            foreach (var img in tg.GetComponentsInChildren<Image>(true))
            {
                if (img.transform.parent != null && img.transform.parent.name == "Label") continue;
                if (img.name == "Label" || img.name == "Checkmark" || img.name == "SwitchKnob") continue;
                if (used.Add(img)) { Setup(tg, img); break; }
            }
        }
    }

    void Setup(Toggle tg, Image frame)
    {
        tg.transition = Selectable.Transition.None;
        tg.targetGraphic = frame;
        if (tg.graphic != null) { tg.graphic.enabled = false; tg.graphic = null; }

        frame.color = Color.white;
        frame.type = Image.Type.Simple;
        frame.raycastTarget = true;

        var go = new GameObject("SwitchKnob", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        go.transform.SetParent(frame.transform, false);
        go.GetComponent<LayoutElement>().ignoreLayout = true;
        var img = go.GetComponent<Image>();
        img.raycastTarget = false;

        var it = new Item
        {
            toggle = tg,
            frame = frame,
            knob = go.GetComponent<RectTransform>(),
            knobImg = img,
            t = tg.isOn ? 1f : 0f
        };
        items.Add(it);
        Apply(it);
    }

    void OnEnable()
    {
        foreach (var it in items) { it.t = it.toggle.isOn ? 1f : 0f; Apply(it); }
    }

    void Update()
    {
        foreach (var it in items)
        {
            float target = it.toggle.isOn ? 1f : 0f;
            if (!Mathf.Approximately(it.t, target))
            {
                it.t = Mathf.MoveTowards(it.t, target, speed * Time.unscaledDeltaTime);
                Apply(it);
            }
            if (onFrame != null && offFrame != null)
                it.frame.sprite = it.toggle.isOn ? onFrame : offFrame;
        }
    }

    void Apply(Item it)
    {
        it.knob.anchorMin = new Vector2(0.5f * it.t, 0f);
        it.knob.anchorMax = new Vector2(0.5f + 0.5f * it.t, 1f);
        it.knob.offsetMin = new Vector2(padding, padding);
        it.knob.offsetMax = new Vector2(-padding, -padding);
        it.knobImg.color = Color.Lerp(offColor, onColor, it.t);
    }
}