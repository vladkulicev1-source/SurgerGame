using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SettingsButtonsStyle : MonoBehaviour
{
    [Header("Верхние вкладки (красные)")]
    [SerializeField] private Button[] tabs;
    [SerializeField] private GameObject[] tabPanels; // в том же порядке, что и tabs
    [SerializeField] private Sprite tabSprite;

    [Header("Нижние кнопки (синие)")]
    [SerializeField] private Button[] footerButtons;
    [SerializeField] private Sprite footerSprite;

    [Header("Цвета")]
    [SerializeField] private Color hoverColor = new Color(0.75f, 0.75f, 0.75f, 1f);
    [SerializeField] private Color activeTabColor = new Color(0.35f, 0.35f, 0.35f, 1f);

    private HoverFlag[] tabFlags, footerFlags;

    void Awake()
    {
        tabFlags = Prepare(tabs);
        footerFlags = Prepare(footerButtons);
    }

    HoverFlag[] Prepare(Button[] list)
    {
        var flags = new HoverFlag[list.Length];
        for (int i = 0; i < list.Length; i++)
        {
            flags[i] = list[i].GetComponent<HoverFlag>();
            if (flags[i] == null) flags[i] = list[i].gameObject.AddComponent<HoverFlag>();
        }
        return flags;
    }

    void LateUpdate()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            var b = tabs[i];
            b.transition = Selectable.Transition.None;
            var img = b.GetComponent<Image>();
            img.overrideSprite = null;
            img.sprite = tabSprite;

            bool active = tabPanels[i] != null && tabPanels[i].activeSelf;
            b.interactable = !active;               // активную вкладку нельзя нажать
            img.color = active ? activeTabColor : (tabFlags[i].hover ? hoverColor : Color.white);
        }

        for (int i = 0; i < footerButtons.Length; i++)
        {
            var b = footerButtons[i];
            b.transition = Selectable.Transition.None;
            var img = b.GetComponent<Image>();
            img.overrideSprite = null;
            img.sprite = footerSprite;

            bool dark = footerFlags[i].hover || footerFlags[i].pressed;
            img.color = dark ? hoverColor : Color.white;
        }
    }
}

public class HoverFlag : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public bool hover, pressed;
    public void OnPointerEnter(PointerEventData e) { hover = true; }
    public void OnPointerExit(PointerEventData e) { hover = false; pressed = false; }
    public void OnPointerDown(PointerEventData e) { pressed = true; }
    public void OnPointerUp(PointerEventData e) { pressed = false; hover = false; } // после клика снова светлая
    void OnDisable() { hover = false; pressed = false; }
}