using UnityEngine;
using UnityEngine.UI;

public class UIListInstaller : MonoBehaviour
{
    [Header("Настройки скролла")]
    [Tooltip("Скорость прокрутки колесиком мыши")]
    public float scrollSensitivity = 30f;

    [ContextMenu("Настроить скролл-панель автоматически")]
    public void SetupScrollView()
    {
        // 1. Проверяем и настраиваем ScrollRect на текущем объекте
        ScrollRect scrollRect = GetComponent<ScrollRect>();
        if (scrollRect == null)
        {
            scrollRect = gameObject.AddComponent<ScrollRect>();
        }

        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Elastic;
        scrollRect.scrollSensitivity = scrollSensitivity;

        // Отключаем фоновый Image у самого ScrollView, если он мешает фон-панели
        Image bgImage = GetComponent<Image>();
        if (bgImage != null)
        {
            // Оставляем цвет или делаем полупрозрачным/прозрачным на ваше усмотрение
            // bgImage.color = new Color(1, 1, 1, 0); 
        }

        // 2. Ищем или проверяем Viewport
        Transform viewportTransform = transform.Find("Viewport");
        if (viewportTransform == null)
        {
            Debug.LogError("Не найден дочерний объект 'Viewport'! Убедитесь, что это стандартный UI Scroll View.");
            return;
        }

        RectTransform viewportRect = viewportTransform.GetComponent<RectTransform>();
        scrollRect.viewport = viewportRect;

        // Проверяем Mask на Viewport для обрезки контента
        Mask viewportMask = viewportTransform.GetComponent<Mask>();
        if (viewportMask == null) viewportTransform.gameObject.AddComponent<Mask>();

        Image viewportImage = viewportTransform.GetComponent<Image>();
        if (viewportImage == null) viewportImage = viewportTransform.gameObject.AddComponent<Image>();
        viewportImage.raycastTarget = true;

        // 3. Ищем или проверяем Content
        Transform contentTransform = viewportTransform.Find("Content");
        if (contentTransform == null)
        {
            Debug.LogError("Не найден объект 'Content' внутри Viewport!");
            return;
        }

        RectTransform contentRect = contentTransform.GetComponent<RectTransform>();
        scrollRect.content = contentRect;

        // Настраиваем якоря Content (привязка к верху)
        contentRect.anchorMin = new Vector2(0, 1);
        contentRect.anchorMax = new Vector2(1, 1);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0, 0);

        // 4. Добавляем Vertical Layout Group на Content, если его нет
        VerticalLayoutGroup layoutGroup = contentTransform.GetComponent<VerticalLayoutGroup>();
        if (layoutGroup == null)
        {
            layoutGroup = contentTransform.gameObject.AddComponent<VerticalLayoutGroup>();
        }
        layoutGroup.childControlWidth = true;
        layoutGroup.childControlHeight = false; // Важно, чтобы элементы не сплющивались
        layoutGroup.childScaleWidth = false;
        layoutGroup.childScaleHeight = false;
        layoutGroup.spacing = 10; // Отступ между строками

        // 5. Добавляем Content Size Fitter на Content, чтобы высота списка росла автоматически
        ContentSizeFitter sizeFitter = contentTransform.GetComponent<ContentSizeFitter>();
        if (sizeFitter == null)
        {
            sizeFitter = contentTransform.gameObject.AddComponent<ContentSizeFitter>();
        }
        sizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        sizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

        // 6. Ищем вертикальный скроллбар
        Scrollbar verticalScrollbar = GetComponentInChildren<Scrollbar>();
        if (verticalScrollbar != null)
        {
            scrollRect.verticalScrollbar = verticalScrollbar;
            scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        }

        Debug.Log("<color=green>Скролл-панель успешно настроена скриптом!</color>");
    }
}