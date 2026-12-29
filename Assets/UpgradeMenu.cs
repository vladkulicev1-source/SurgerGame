using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UpgradeMenu : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    static readonly Color PanelColor = new Color32(0x0A, 0x10, 0x22, 235);
    static readonly Color NavyColor = new Color32(0x14, 0x22, 0x4A, 255);
    static readonly Color RedColor = new Color32(0xFF, 0x2A, 0x2A, 255);
    static readonly Color DarkRed = new Color32(0xB0, 0x18, 0x18, 255);
    static readonly Color BlueColor = new Color32(0x3A, 0x6B, 0xFF, 255);

    PlayerStats stats;
    GameObject panel;
    TextMeshProUGUI pointsLabel;
    TextMeshProUGUI scoreHud;
    TextMeshProUGUI healthValue;
    TextMeshProUGUI energyValue;
    TextMeshProUGUI handValue;
    TextMeshProUGUI superValue;
    Button healthButton;
    Button energyButton;
    Button handButton;
    Button superButton;
    TextMeshProUGUI healthButtonLabel;
    TextMeshProUGUI energyButtonLabel;
    TextMeshProUGUI handButtonLabel;
    TextMeshProUGUI superButtonLabel;
    float previousTimeScale = 1f;

    void Awake()
    {
        stats = FindFirstObjectByType<PlayerStats>();
        BuildUi();
        panel.SetActive(false);
    }

    void OnEnable()
    {
        if (stats != null) stats.Changed += Refresh;
    }

    void OnDisable()
    {
        if (stats != null) stats.Changed -= Refresh;
        if (IsOpen) Close();
    }

    void Start()
    {
        Refresh();
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Tab)) return;
        if (IsOpen) Close();
        else Open();
    }

    void Open()
    {
        IsOpen = true;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        panel.SetActive(true);
        Refresh();
    }

    void Close()
    {
        IsOpen = false;
        Time.timeScale = previousTimeScale <= 0f ? 1f : previousTimeScale;
        if (panel != null) panel.SetActive(false);
    }

    void Refresh()
    {
        if (stats == null) return;

        string points = "Очки: " + stats.Points;
        pointsLabel.text = points;
        scoreHud.text = points;

        healthValue.text = Mathf.RoundToInt(stats.maxHealth) + " / " + Mathf.RoundToInt(PlayerStats.StatCap);
        energyValue.text = Mathf.RoundToInt(stats.maxEnergy) + " / " + Mathf.RoundToInt(PlayerStats.StatCap);
        handValue.text = "+" + Mathf.RoundToInt(stats.HandBonus) + " / " + Mathf.RoundToInt(PlayerStats.HandBonusCap);
        superValue.text = "+" + Mathf.RoundToInt(stats.SuperBonus) + " / " + Mathf.RoundToInt(PlayerStats.SuperBonusCap);

        SetBuyButton(healthButton, healthButtonLabel, stats.Points >= PlayerStats.HealthUpgradeCost, stats.maxHealth < PlayerStats.StatCap, PlayerStats.HealthUpgradeCost);
        SetBuyButton(energyButton, energyButtonLabel, stats.Points >= PlayerStats.EnergyUpgradeCost, stats.maxEnergy < PlayerStats.StatCap, PlayerStats.EnergyUpgradeCost);
        SetBuyButton(handButton, handButtonLabel, stats.Points >= PlayerStats.HandUpgradeCost, stats.HandBonus < PlayerStats.HandBonusCap, PlayerStats.HandUpgradeCost);
        SetBuyButton(superButton, superButtonLabel, stats.Points >= PlayerStats.SuperUpgradeCost, stats.SuperBonus < PlayerStats.SuperBonusCap, PlayerStats.SuperUpgradeCost);
    }

    static void SetBuyButton(Button button, TextMeshProUGUI label, bool canAfford, bool belowCap, int cost)
    {
        if (!belowCap)
        {
            label.text = "МАКСИМУМ";
            button.interactable = false;
            return;
        }

        label.text = canAfford ? "КУПИТЬ  " + cost : "НУЖНО  " + cost;
        button.interactable = canAfford;
    }

    void BuildUi()
    {
        var canvasGo = new GameObject("UpgradeCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        scoreHud = MakeText("ScoreHud", canvasGo.transform, "Очки: 0", 32, Color.white, TextAlignmentOptions.TopLeft);
        var hud = scoreHud.rectTransform;
        hud.anchorMin = new Vector2(0f, 1f);
        hud.anchorMax = new Vector2(0f, 1f);
        hud.pivot = new Vector2(0f, 1f);
        hud.anchoredPosition = new Vector2(36f, -28f);
        hud.sizeDelta = new Vector2(420f, 50f);

        panel = new GameObject("UpgradePanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(canvasGo.transform, false);
        var panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(860f, 640f);
        panel.GetComponent<Image>().sprite = WhiteSprite();
        panel.GetComponent<Image>().color = PanelColor;
        var outline = panel.AddComponent<Outline>();
        outline.effectColor = BlueColor;
        outline.effectDistance = new Vector2(4f, -4f);

        var layout = panel.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(40, 40, 28, 28);
        layout.spacing = 16f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        MakeText("Title", panel.transform, "УЛУЧШЕНИЯ", 52, RedColor, TextAlignmentOptions.Center, 70f);
        pointsLabel = MakeText("Points", panel.transform, "Очки: 0", 32, Color.white, TextAlignmentOptions.Center, 44f);

        healthValue = AddRow(panel.transform, "Здоровье  +10", out healthButton, out healthButtonLabel);
        energyValue = AddRow(panel.transform, "Энергия  +10", out energyButton, out energyButtonLabel);
        handValue = AddRow(panel.transform, "Удар рукой  +5", out handButton, out handButtonLabel);
        superValue = AddRow(panel.transform, "Суперудар  +10", out superButton, out superButtonLabel);

        healthButton.onClick.AddListener(() => stats.TryUpgradeHealth());
        energyButton.onClick.AddListener(() => stats.TryUpgradeEnergy());
        handButton.onClick.AddListener(() => stats.TryUpgradeHand());
        superButton.onClick.AddListener(() => stats.TryUpgradeSuper());

        MakeText("Hint", panel.transform, "Tab — закрыть", 26, new Color(0.75f, 0.8f, 0.9f), TextAlignmentOptions.Center, 40f);
    }

    TextMeshProUGUI AddRow(Transform parent, string title, out Button button, out TextMeshProUGUI buttonLabel)
    {
        var row = new GameObject(title, typeof(RectTransform));
        row.transform.SetParent(parent, false);
        var rowLayout = row.AddComponent<HorizontalLayoutGroup>();
        rowLayout.spacing = 16f;
        rowLayout.childAlignment = TextAnchor.MiddleLeft;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = true;
        var rowElement = row.AddComponent<LayoutElement>();
        rowElement.preferredHeight = 72f;

        var name = MakeText("Name", row.transform, title, 28, Color.white, TextAlignmentOptions.MidlineLeft);
        name.gameObject.AddComponent<LayoutElement>().preferredWidth = 280f;

        var value = MakeText("Value", row.transform, "0", 28, Color.white, TextAlignmentOptions.Center);
        value.gameObject.AddComponent<LayoutElement>().preferredWidth = 220f;

        button = MakeButton("Buy", row.transform, out buttonLabel);
        return value;
    }

    Button MakeButton(string name, Transform parent, out TextMeshProUGUI label)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.sprite = WhiteSprite();
        image.color = Color.white;

        var button = go.GetComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = NavyColor;
        colors.highlightedColor = RedColor;
        colors.pressedColor = DarkRed;
        colors.selectedColor = RedColor;
        colors.disabledColor = new Color32(0x2A, 0x2E, 0x3A, 255);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        var element = go.AddComponent<LayoutElement>();
        element.preferredWidth = 240f;
        element.preferredHeight = 64f;

        label = MakeText("Label", go.transform, "КУПИТЬ", 24, Color.white, TextAlignmentOptions.Center);
        Stretch(label.rectTransform);
        return button;
    }

    static TextMeshProUGUI MakeText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align, float preferredHeight = 0f)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        if (preferredHeight > 0f)
            go.AddComponent<LayoutElement>().preferredHeight = preferredHeight;
        var label = go.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = align;
        label.raycastTarget = false;
        if (TMP_Settings.defaultFontAsset != null)
            label.font = TMP_Settings.defaultFontAsset;
        return label;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static Sprite whiteSprite;

    static Sprite WhiteSprite()
    {
        if (whiteSprite != null) return whiteSprite;
        var texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        whiteSprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
        return whiteSprite;
    }
}
