using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class HelpButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Header("Панели (если пусто, найдутся по названию)")]
    [SerializeField] private GameObject mainPanel;   // MainPanel
    [SerializeField] private GameObject infoPanel;   // InfoPanel

    [Header("Вид")]
    [Range(0f, 1f)]
    [SerializeField] private float normalBrightness = 0.45f;

    private Image img;
    private CanvasGroup group;
    private bool hover;

    void Awake()
    {
        img = GetComponent<Image>();
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();

        var canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            foreach (var t in canvas.GetComponentsInChildren<Transform>(true))
            {
                if (mainPanel == null && t.name == "MainPanel") mainPanel = t.gameObject;
                if (infoPanel == null && t.name == "InfoPanel") infoPanel = t.gameObject;
            }
        }
        Apply();
    }

    void Update()
    {
        // кнопка видна только в главном меню
        bool visible = mainPanel == null || mainPanel.activeInHierarchy;
        float a = visible ? 1f : 0f;
        if (!Mathf.Approximately(group.alpha, a))
        {
            group.alpha = a;
            group.interactable = visible;
            group.blocksRaycasts = visible;
            if (!visible) { hover = false; Apply(); }
        }
    }

    void Apply()
    {
        float b = hover ? 1f : normalBrightness;
        img.color = new Color(b, b, b, 1f);
    }

    public void OnPointerEnter(PointerEventData e) { hover = true; Apply(); }
    public void OnPointerExit(PointerEventData e) { hover = false; Apply(); }

    public void OnPointerClick(PointerEventData e)
    {
        if (infoPanel == null) { Debug.LogWarning("HelpButton: панель InfoPanel не найдена"); return; }
        if (mainPanel != null) mainPanel.SetActive(false);
        infoPanel.SetActive(true);
        hover = false;
        Apply();
    }
}