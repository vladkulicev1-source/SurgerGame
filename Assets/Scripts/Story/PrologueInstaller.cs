using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

// =====================================================================
//  ДАННЫЕ СЦЕНАРИЯ
// =====================================================================

public enum PrologueTransition
{
    Crossfade,      // плавная смена картинки
    FadeFromBlack,  // проявление из чёрного экрана
    WhiteFlash,     // бело-голубая вспышка (картинка меняется на пике)
    Cut             // мгновенная смена
}

public enum PrologueAvatar
{
    Unknown,  // чёрный силуэт со знаком вопроса
    Vlad      // портрет Влада (или нейтральная заглушка)
}

[System.Serializable]
public class PrologueLine
{
    [TextArea(2, 5)] public string text;
    public bool emphasis;          // крупный эмоциональный текст
}

[System.Serializable]
public class PrologueBeat
{
    public string picName = "pic_1";                 // имя файла картинки без расширения
    public Sprite image;                             // подключается автоматически
    public Color placeholderColor = new Color(0.04f, 0.06f, 0.18f, 1f);
    public string speaker = "...";
    public PrologueAvatar avatar = PrologueAvatar.Unknown;
    public PrologueTransition transitionIn = PrologueTransition.Crossfade;
    public float transitionTime = 1.2f;
    public float textDelay = 0.8f;                   // пауза перед печатью первой реплики
    public PrologueLine[] lines;
    [Header("Конец кат-сцены")]
    public bool endWithFlashToBlack = false;         // белая вспышка и затемнение в конце шага
    public float endFlashTime = 4f;
}

// =====================================================================
//  ГЕНЕРАЦИЯ ПИКСЕЛЬНЫХ АВАТАРОВ (без файлов)
// =====================================================================

public static class PrologueArt
{
    static readonly string[] Question =
    {
        ".###.",
        "#...#",
        "....#",
        "...#.",
        "..#..",
        "..#..",
        ".....",
        "..#..",
        "..#.."
    };

    public static Sprite MakeAvatar(bool questionMark, Color silhouette, Color rim)
    {
        const int N = 32;
        var px = new Color32[N * N];

        // фон: тёмно-синий градиент со строчками
        for (int y = 0; y < N; y++)
        {
            float t = y / (float)(N - 1);
            float k = (y % 2 == 0) ? 0.85f : 1f;
            byte r = (byte)(Mathf.Lerp(10f, 26f, t) * k);
            byte g = (byte)(Mathf.Lerp(16f, 44f, t) * k);
            byte b = (byte)(Mathf.Lerp(48f, 112f, t) * k);
            for (int x = 0; x < N; x++) px[y * N + x] = new Color32(r, g, b, 255);
        }

        // силуэт
        var sil = new bool[N * N];
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                float dx = (x - 15.5f) / 7f;
                float dy = (y - 19f) / 8.5f;
                bool head = dx * dx + dy * dy <= 1f;
                bool neck = x >= 13 && x <= 18 && y >= 9 && y <= 13;
                bool shoulders = false;
                if (y <= 10)
                {
                    float hw = 6f + (10 - y) * 1.7f;
                    shoulders = Mathf.Abs(x - 15.5f) <= hw;
                }
                sil[y * N + x] = head || neck || shoulders;
            }
        }

        Color32 sc = silhouette;
        Color32 rc = rim;
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                if (!sil[y * N + x]) continue;
                bool edge = x == 0 || !sil[y * N + x - 1] || y == N - 1 || !sil[(y + 1) * N + x];
                px[y * N + x] = edge ? rc : sc;
            }
        }

        // белый знак вопроса на лбу
        if (questionMark)
        {
            int gx = 13, gy = 26;
            for (int r = 0; r < Question.Length; r++)
                for (int c = 0; c < Question[r].Length; c++)
                    if (Question[r][c] == '#')
                        px[(gy - r) * N + gx + c] = new Color32(255, 255, 255, 255);
        }

        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 32f);
    }
}

// =====================================================================
//  КОНТРОЛЛЕР КАТ-СЦЕНЫ
// =====================================================================

[DisallowMultipleComponent]
public class PrologueController : MonoBehaviour
{
    [Header("Фон")]
    public RectTransform backgroundRoot;
    public Image imageA;
    public Image imageB;
    public Image glitchBar;

    [Header("Эффекты")]
    public RawImage scanlines;
    public Image blackScreen;
    public Image flashImage;
    public Image frameGlow;

    [Header("Диалоговая панель")]
    public CanvasGroup panelGroup;
    public Image avatarImage;
    public TMP_Text nameText;
    public TMP_Text bodyText;
    public TMP_Text continueText;

    [Header("Шрифт и аватары (можно заменить)")]
    public TMP_FontAsset font;
    public Sprite unknownAvatar;
    public Sprite vladAvatar;

    [Header("Сценарий (сюда можно добавлять шаги, например pic_6)")]
    public List<PrologueBeat> beats = new List<PrologueBeat>();

    [Header("Текст")]
    public float typeDelay = 0.035f;
    public float normalFontSize = 38f;
    public float emphasisFontSize = 60f;
    public Color normalColor = new Color(0.9f, 0.96f, 1f, 1f);
    public Color emphasisColor = new Color(1f, 0.35f, 0.45f, 1f);

    [Header("Управление и время")]
    public float pressCooldown = 0.15f;
    public float panelFade = 0.35f;
    public Color flashColor = new Color(0.82f, 0.95f, 1f, 1f);

    [Header("После кат-сцены")]
    [Tooltip("Если пусто, экран остаётся затемнённым и ничего не загружается")]
    public string nextSceneName = "";
    public UnityEvent onFinished;

    private Image cur, nxt;
    private Sprite neutralAvatar;
    private float lastPress = -10f;
    private bool glitching;
    private float glitchTimer;
    private bool emphasisActive;
    private float lastScanHeight = -1f;

    // ---------- вспомогательное ----------

    static void SetAlpha(Graphic g, float a)
    {
        if (g == null) return;
        var c = g.color; c.a = a; g.color = c;
    }

    static void SetTint(Image img, Color tint)
    {
        if (img == null || img.sprite == null) return;
        img.color = new Color(tint.r, tint.g, tint.b, img.color.a);
    }

    void ApplyFont(TMP_Text t)
    {
        if (t != null && font != null) t.font = font;
    }

    bool PressE()
    {
        if (Time.unscaledTime - lastPress < pressCooldown) return false;
        if (Input.GetKeyDown(KeyCode.E))
        {
            lastPress = Time.unscaledTime;
            return true;
        }
        return false;
    }

    IEnumerator Wait(float seconds)
    {
        float t = 0f;
        while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
    }

    IEnumerator FadeAlpha(Graphic g, float from, float to, float time)
    {
        if (g == null) yield break;
        if (time <= 0f) { SetAlpha(g, to); yield break; }
        float t = 0f;
        while (t < time)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(g, Mathf.Lerp(from, to, Mathf.Clamp01(t / time)));
            yield return null;
        }
        SetAlpha(g, to);
    }

    IEnumerator FadeGroup(CanvasGroup g, float from, float to, float time)
    {
        float t = 0f;
        while (t < time)
        {
            t += Time.unscaledDeltaTime;
            g.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / time));
            yield return null;
        }
        g.alpha = to;
    }

    // ---------- запуск ----------

    void Awake()
    {
        ApplyFont(nameText);
        ApplyFont(bodyText);
        ApplyFont(continueText);

        if (unknownAvatar == null)
            unknownAvatar = PrologueArt.MakeAvatar(true, new Color(0.02f, 0.02f, 0.04f), new Color(0.16f, 0.3f, 0.65f));
        neutralAvatar = PrologueArt.MakeAvatar(false, new Color(0.2f, 0.3f, 0.5f), new Color(0.45f, 0.75f, 1f));

        BuildScanlines();

        cur = imageA;
        nxt = imageB;
        if (imageA != null) { imageA.color = new Color(1f, 1f, 1f, 0f); imageA.preserveAspect = true; }
        if (imageB != null) { imageB.color = new Color(1f, 1f, 1f, 0f); imageB.preserveAspect = true; }
        if (blackScreen != null) blackScreen.color = Color.black;
        if (flashImage != null) flashImage.color = new Color(flashColor.r, flashColor.g, flashColor.b, 0f);
        if (panelGroup != null) { panelGroup.alpha = 0f; panelGroup.blocksRaycasts = false; }
        if (continueText != null) SetAlpha(continueText, 0f);
        if (glitchBar != null) glitchBar.gameObject.SetActive(false);
        glitchTimer = Random.Range(4f, 8f);
    }

    void BuildScanlines()
    {
        if (scanlines == null) return;
        var tex = new Texture2D(1, 4, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Point;
        tex.SetPixels32(new[]
        {
            new Color32(0, 0, 0, 0),
            new Color32(0, 0, 0, 0),
            new Color32(0, 0, 0, 70),
            new Color32(0, 0, 0, 25)
        });
        tex.Apply();
        scanlines.texture = tex;
        scanlines.color = Color.white;
        scanlines.raycastTarget = false;
    }

    void Start()
    {
        StartCoroutine(Run());
    }

    void Update()
    {
        // неоновое свечение рамки
        if (frameGlow != null)
            SetAlpha(frameGlow, 0.14f + 0.12f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.4f)));

        // строчки CRT подстраиваются под высоту экрана
        if (scanlines != null && scanlines.texture != null)
        {
            float h = scanlines.rectTransform.rect.height;
            if (Mathf.Abs(h - lastScanHeight) > 1f)
            {
                lastScanHeight = h;
                scanlines.uvRect = new Rect(0f, 0f, 1f, h / 4f);
            }
        }

        // редкий случайный глитч
        glitchTimer -= Time.unscaledDeltaTime;
        if (glitchTimer <= 0f)
        {
            glitchTimer = Random.Range(4f, 8f);
            StartCoroutine(Glitch(0.12f));
        }

        // пульсация крупного текста
        if (bodyText != null)
        {
            float s = emphasisActive ? 1f + 0.025f * Mathf.Sin(Time.unscaledTime * 9f) : 1f;
            bodyText.rectTransform.localScale = new Vector3(s, s, 1f);
        }
    }

    bool RefsOk()
    {
        if (imageA == null || imageB == null || blackScreen == null || flashImage == null ||
            panelGroup == null || avatarImage == null || nameText == null ||
            bodyText == null || continueText == null || backgroundRoot == null)
        {
            Debug.LogError("[Prologue] Не все ссылки подключены. Удали объект PrologueCanvas и запусти Tools → Prologue → Install Cutscene заново.");
            return false;
        }
        return true;
    }

    // ---------- сценарий ----------

    IEnumerator Run()
    {
        yield return null;   // один кадр, чтобы Canvas построился
        if (!RefsOk()) yield break;

        if (beats == null || beats.Count == 0)
        {
            Debug.LogWarning("[Prologue] В списке Beats нет шагов.");
            Finish();
            yield break;
        }

        for (int i = 0; i < beats.Count; i++)
        {
            var b = beats[i];

            yield return ShowImage(b, i == 0);

            nameText.text = string.IsNullOrEmpty(b.speaker) ? "..." : b.speaker;
            Sprite av = b.avatar == PrologueAvatar.Unknown
                ? unknownAvatar
                : (vladAvatar != null ? vladAvatar : neutralAvatar);
            avatarImage.sprite = av;
            avatarImage.color = Color.white;

            yield return FadeGroup(panelGroup, 0f, 1f, panelFade);

            if (b.lines != null)
                for (int l = 0; l < b.lines.Length; l++)
                    yield return ShowLine(b.lines[l], l == 0 ? b.textDelay : 0f);

            yield return FadeGroup(panelGroup, 1f, 0f, panelFade);

            if (b.endWithFlashToBlack)
                yield return FlashToBlack(b.endFlashTime);
        }

        Finish();
    }

    void PrepareImage(Image img, PrologueBeat b)
    {
        img.preserveAspect = true;
        if (b.image != null)
        {
            img.sprite = b.image;
            img.color = new Color(1f, 1f, 1f, 0f);
        }
        else
        {
            img.sprite = null;
            var p = b.placeholderColor;
            img.color = new Color(p.r, p.g, p.b, 0f);
            Debug.LogWarning("[Prologue] Нет картинки для шага '" + b.picName + "'. Показана тёмная заливка.");
        }
    }

    IEnumerator ShowImage(PrologueBeat b, bool first)
    {
        PrepareImage(nxt, b);
        nxt.transform.SetAsLastSibling();
        if (glitchBar != null) glitchBar.transform.SetAsLastSibling();

        var t = b.transitionIn;
        if (first && t == PrologueTransition.Crossfade) t = PrologueTransition.FadeFromBlack;
        float T = Mathf.Max(0.01f, b.transitionTime);

        if (!first) StartCoroutine(Glitch(0.18f));

        switch (t)
        {
            case PrologueTransition.FadeFromBlack:
                {
                    SetAlpha(nxt, 1f);
                    SetAlpha(cur, 0f);
                    yield return FadeAlpha(blackScreen, blackScreen.color.a, 0f, T);
                    break;
                }
            case PrologueTransition.WhiteFlash:
                {
                    if (blackScreen.color.a > 0.01f)
                        yield return FadeAlpha(blackScreen, blackScreen.color.a, 0f, 0.2f);

                    flashImage.color = new Color(flashColor.r, flashColor.g, flashColor.b, 0f);
                    float up = T * 0.3f;
                    float hold = T * 0.1f;
                    float down = Mathf.Max(0.01f, T - up - hold);

                    yield return FadeAlpha(flashImage, 0f, 1f, up);
                    SetAlpha(nxt, 1f);
                    SetAlpha(cur, 0f);
                    yield return Wait(hold);
                    yield return FadeAlpha(flashImage, 1f, 0f, down);
                    break;
                }
            case PrologueTransition.Cut:
                {
                    SetAlpha(nxt, 1f);
                    SetAlpha(cur, 0f);
                    break;
                }
            default:   // Crossfade
                {
                    yield return FadeAlpha(nxt, 0f, 1f, T);
                    SetAlpha(cur, 0f);
                    break;
                }
        }

        var tmp = cur; cur = nxt; nxt = tmp;
    }

    IEnumerator ShowLine(PrologueLine line, float delay)
    {
        bool emp = line.emphasis;
        bodyText.fontSize = emp ? emphasisFontSize : normalFontSize;
        bodyText.fontStyle = emp ? FontStyles.Bold : FontStyles.Normal;
        bodyText.color = emp ? emphasisColor : normalColor;
        emphasisActive = emp;

        bodyText.text = line.text;
        bodyText.maxVisibleCharacters = 0;
        SetAlpha(continueText, 0f);

        if (delay > 0f) yield return Wait(delay);   // имя уже видно, текст ещё не печатается

        bodyText.ForceMeshUpdate();
        int total = bodyText.textInfo.characterCount;
        int shown = 0;
        float acc = 0f;

        while (shown < total)
        {
            // E во время печати: показать реплику целиком
            if (PressE()) { shown = total; break; }

            acc += Time.unscaledDeltaTime;
            while (acc >= typeDelay && shown < total)
            {
                acc -= typeDelay;
                shown++;
            }
            bodyText.maxVisibleCharacters = shown;
            yield return null;
        }
        bodyText.maxVisibleCharacters = total;
        yield return null;   // одно нажатие не должно сработать дважды

        // реплика написана: ждём следующее нажатие E
        while (!PressE())
        {
            SetAlpha(continueText, 0.35f + 0.65f * Mathf.PingPong(Time.unscaledTime * 1.5f, 1f));
            yield return null;
        }

        SetAlpha(continueText, 0f);
        emphasisActive = false;
        bodyText.rectTransform.localScale = Vector3.one;
        yield return null;
    }

    IEnumerator FlashToBlack(float T)
    {
        T = Mathf.Max(0.5f, T);
        flashImage.color = new Color(1f, 1f, 1f, 0f);

        float up = T * 0.15f;
        float hold = T * 0.3f;
        float toBlack = Mathf.Max(0.01f, T - up - hold);

        yield return FadeAlpha(flashImage, 0f, 1f, up);
        yield return Wait(hold);
        yield return FadeAlpha(blackScreen, blackScreen.color.a, 1f, toBlack);   // экран остаётся затемнённым
        SetAlpha(flashImage, 0f);
    }

    void Finish()
    {
        if (onFinished != null) onFinished.Invoke();
        if (!string.IsNullOrEmpty(nextSceneName)) SceneManager.LoadScene(nextSceneName);
    }

    IEnumerator Glitch(float duration)
    {
        if (glitching || backgroundRoot == null) yield break;
        glitching = true;

        Color[] tints = { Color.white, new Color(1f, 0.72f, 0.82f), new Color(0.72f, 0.92f, 1f) };
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            backgroundRoot.anchoredPosition = new Vector2(Random.Range(-14f, 14f), Random.Range(-4f, 4f));

            var tint = tints[Random.Range(0, tints.Length)];
            SetTint(imageA, tint);
            SetTint(imageB, tint);

            if (glitchBar != null)
            {
                glitchBar.gameObject.SetActive(true);
                var r = glitchBar.rectTransform;
                float y = Random.value;
                r.anchorMin = new Vector2(0f, y);
                r.anchorMax = new Vector2(1f, y);
                r.sizeDelta = new Vector2(0f, Random.Range(6f, 22f));
                r.anchoredPosition = Vector2.zero;
            }
            yield return null;
        }

        backgroundRoot.anchoredPosition = Vector2.zero;
        SetTint(imageA, Color.white);
        SetTint(imageB, Color.white);
        if (glitchBar != null) glitchBar.gameObject.SetActive(false);
        glitching = false;
    }
}

// =====================================================================
//  УСТАНОВЩИК (работает только в редакторе)
// =====================================================================
#if UNITY_EDITOR
public static class PrologueInstaller
{
    const string PicDir = "Assets/Sprites/Prologue/";
    static readonly string[] PicNames = { "pic_1", "pic_2", "pic_3", "pic_4", "pic_5" };

    // ---------- меню ----------

    [MenuItem("Tools/Prologue/Install Cutscene")]
    public static void Install()
    {
        if (TMP_Settings.instance == null)
        {
            Debug.LogError("[Prologue] Не импортированы ресурсы TextMeshPro. Выполни Window → TextMeshPro → Import TMP Essential Resources и повтори установку.");
            return;
        }

        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("[Prologue] Нет открытой сцены. Открой сцену Prologue и повтори.");
            return;
        }

        // защита от дублирования
        var existing = UnityEngine.Object.FindAnyObjectByType<PrologueController>(FindObjectsInactive.Include);
        if (existing != null)
        {
            EditorUtility.DisplayDialog("Prologue",
                "Кат-сцена уже установлена в этой сцене. Дубликаты не создаются: обновляю картинки.\n\n" +
                "Чтобы собрать заново, выбери Tools → Prologue → Remove Cutscene и повтори установку.", "OK");
            RefreshImages();
            Selection.activeGameObject = existing.gameObject;
            return;
        }

        // картинки
        var sprites = new Dictionary<string, Sprite>();
        int found = 0;
        foreach (var n in PicNames)
        {
            var s = LoadPic(n);
            sprites[n] = s;
            if (s != null) found++;
        }

        var font = FindFont();
        var vlad = FindVladAvatar();

        // камера, если её нет
        if (UnityEngine.Object.FindAnyObjectByType<Camera>() == null)
        {
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.orthographic = true;
            Undo.RegisterCreatedObjectUndo(camGo, "Install Prologue");
        }

        // EventSystem, если его нет
        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Undo.RegisterCreatedObjectUndo(es, "Install Prologue");
        }

        // Canvas
        var canvasGo = new GameObject("PrologueCanvas",
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(PrologueController));
        Undo.RegisterCreatedObjectUndo(canvasGo, "Install Prologue");

        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        var ctrl = canvasGo.GetComponent<PrologueController>();
        Transform root = canvasGo.transform;

        // ---------- фон ----------
        var bgRoot = MakeObj("Backgrounds", root);
        Stretch(Rt(bgRoot));

        var letterbox = MakeImage("Letterbox", bgRoot.transform, Color.black);
        Stretch(letterbox.rectTransform);

        var imageA = MakeImage("ImageA", bgRoot.transform, Color.white);
        Stretch(imageA.rectTransform);
        imageA.preserveAspect = true;

        var imageB = MakeImage("ImageB", bgRoot.transform, new Color(1f, 1f, 1f, 0f));
        Stretch(imageB.rectTransform);
        imageB.preserveAspect = true;

        var glitchBar = MakeImage("GlitchBar", bgRoot.transform, new Color(0.45f, 0.95f, 1f, 0.2f));
        glitchBar.gameObject.SetActive(false);

        // ---------- диалоговая панель ----------
        var panel = MakeObj("DialoguePanel", root, typeof(CanvasGroup));
        var prt = Rt(panel);
        prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0f);
        prt.pivot = new Vector2(0.5f, 0f);
        prt.sizeDelta = new Vector2(1700f, 330f);
        prt.anchoredPosition = new Vector2(0f, 50f);

        var neonCyan = new Color(0.1f, 0.85f, 1f, 1f);
        var neonRed = new Color(1f, 0.17f, 0.22f, 1f);

        var glow = MakeImage("NeonGlow", panel.transform, new Color(0f, 0.9f, 1f, 0.2f));
        Stretch(glow.rectTransform, -14f, -14f, -14f, -14f);

        var fill = MakeImage("Fill", panel.transform, new Color(0.02f, 0.05f, 0.17f, 0.94f));
        Stretch(fill.rectTransform);

        Frame(panel.transform, neonCyan, 4f, neonRed, 56f, 8f);

        // аватар
        var avFrame = MakeImage("AvatarFrame", panel.transform, new Color(0.01f, 0.03f, 0.12f, 1f));
        var art = avFrame.rectTransform;
        art.anchorMin = art.anchorMax = new Vector2(0f, 0.5f);
        art.pivot = new Vector2(0f, 0.5f);
        art.sizeDelta = new Vector2(240f, 240f);
        art.anchoredPosition = new Vector2(50f, 0f);
        Frame(avFrame.transform, neonCyan, 3f, neonRed, 26f, 4f);

        var avatar = MakeImage("Avatar", avFrame.transform, new Color(1f, 1f, 1f, 0f));
        Stretch(avatar.rectTransform, 10f, 10f, 10f, 10f);
        avatar.preserveAspect = true;

        // имя
        var nameText = MakeText("NameText", panel.transform, font, 44f,
            new Color(0.5f, 0.93f, 1f), TextAlignmentOptions.MidlineLeft, false);
        nameText.fontStyle = FontStyles.Bold;
        var nrt = nameText.rectTransform;
        nrt.anchorMin = new Vector2(0f, 1f);
        nrt.anchorMax = new Vector2(1f, 1f);
        nrt.offsetMin = new Vector2(320f, -92f);
        nrt.offsetMax = new Vector2(-60f, -30f);
        nameText.text = "...";

        // текст диалога
        var bodyText = MakeText("DialogueText", panel.transform, font, 38f,
            new Color(0.9f, 0.96f, 1f), TextAlignmentOptions.TopLeft, true);
        var brt = bodyText.rectTransform;
        brt.anchorMin = Vector2.zero;
        brt.anchorMax = Vector2.one;
        brt.offsetMin = new Vector2(320f, 60f);
        brt.offsetMax = new Vector2(-60f, -100f);

        // индикатор продолжения
        var cont = MakeText("ContinueIndicator", panel.transform, font, 28f,
            new Color(1f, 0.3f, 0.35f), TextAlignmentOptions.MidlineRight, false);
        var crt = cont.rectTransform;
        crt.anchorMin = crt.anchorMax = new Vector2(1f, 0f);
        crt.pivot = new Vector2(1f, 0f);
        crt.sizeDelta = new Vector2(240f, 44f);
        crt.anchoredPosition = new Vector2(-60f, 22f);
        cont.text = "[ E ] >>";

        // ---------- эффекты ----------
        var scanGo = MakeObj("Scanlines", root, typeof(RawImage));
        Stretch(Rt(scanGo));
        var scan = scanGo.GetComponent<RawImage>();
        scan.raycastTarget = false;
        scan.color = new Color(1f, 1f, 1f, 0f);   // текстура создаётся при запуске

        var flash = MakeImage("WhiteFlash", root, new Color(0.82f, 0.95f, 1f, 0f));
        Stretch(flash.rectTransform);

        var black = MakeImage("BlackScreen", root, new Color(0f, 0f, 0f, 0f));
        Stretch(black.rectTransform);

        // ---------- сценарий ----------
        ctrl.backgroundRoot = Rt(bgRoot);
        ctrl.imageA = imageA;
        ctrl.imageB = imageB;
        ctrl.glitchBar = glitchBar;
        ctrl.scanlines = scan;
        ctrl.blackScreen = black;
        ctrl.flashImage = flash;
        ctrl.frameGlow = glow;
        ctrl.panelGroup = panel.GetComponent<CanvasGroup>();
        ctrl.avatarImage = avatar;
        ctrl.nameText = nameText;
        ctrl.bodyText = bodyText;
        ctrl.continueText = cont;
        ctrl.font = font;
        ctrl.vladAvatar = vlad;
        ctrl.nextSceneName = "";
        ctrl.beats = BuildBeats(sprites);

        // превью в редакторе: первая картинка
        if (sprites["pic_1"] != null) imageA.sprite = sprites["pic_1"];

        EditorUtility.SetDirty(ctrl);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = canvasGo;

        Debug.Log("[Prologue] Кат-сцена установлена. Картинок подключено: " + found + " из " + PicNames.Length +
                  ". Сохрани сцену (Ctrl+S) и нажми Play.");
    }

    [MenuItem("Tools/Prologue/Refresh Images")]
    public static void RefreshImages()
    {
        var ctrl = UnityEngine.Object.FindAnyObjectByType<PrologueController>(FindObjectsInactive.Include);
        if (ctrl == null)
        {
            Debug.LogError("[Prologue] Кат-сцена не установлена в этой сцене. Выполни Tools → Prologue → Install Cutscene.");
            return;
        }

        int ok = 0, total = 0;
        foreach (var b in ctrl.beats)
        {
            if (b == null || string.IsNullOrEmpty(b.picName)) continue;
            total++;
            var s = LoadPic(b.picName);
            if (s != null) { b.image = s; ok++; }
        }

        if (ctrl.vladAvatar == null) ctrl.vladAvatar = FindVladAvatar();

        EditorUtility.SetDirty(ctrl);
        EditorSceneManager.MarkSceneDirty(ctrl.gameObject.scene);
        Debug.Log("[Prologue] Картинки обновлены: " + ok + " из " + total + ".");
    }

    [MenuItem("Tools/Prologue/Remove Cutscene")]
    public static void Remove()
    {
        var ctrl = UnityEngine.Object.FindAnyObjectByType<PrologueController>(FindObjectsInactive.Include);
        if (ctrl == null) { Debug.Log("[Prologue] Нечего удалять."); return; }

        if (!EditorUtility.DisplayDialog("Prologue",
                "Удалить объект PrologueCanvas со всеми настройками кат-сцены? Другие объекты сцены не пострадают.",
                "Удалить", "Отмена")) return;

        var scene = ctrl.gameObject.scene;
        Undo.DestroyObjectImmediate(ctrl.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    // ---------- сценарий по умолчанию ----------

    static PrologueLine Ln(string text, bool emphasis = false)
    {
        return new PrologueLine { text = text, emphasis = emphasis };
    }

    static List<PrologueBeat> BuildBeats(Dictionary<string, Sprite> sp)
    {
        System.Func<string, Sprite> get = n =>
        {
            Sprite s;
            return sp.TryGetValue(n, out s) ? s : null;
        };

        var list = new List<PrologueBeat>();

        // PIC_1: разрушенный город
        list.Add(new PrologueBeat
        {
            picName = "pic_1",
            image = get("pic_1"),
            placeholderColor = new Color(0.12f, 0.03f, 0.05f),
            speaker = "...",
            avatar = PrologueAvatar.Unknown,
            transitionIn = PrologueTransition.FadeFromBlack,
            transitionTime = 2.5f,
            textDelay = 3f,
            lines = new[]
            {
                Ln("Когда-то этот город был центром человеческой цивилизации. Здесь жили миллионы людей..."),
                Ln("Но всё изменилось, когда машины вышли из-под контроля. Искусственный интеллект подчинил себе роботов."),
                Ln("Теперь город принадлежит машинам. Люди вынуждены скрываться.")
            }
        });

        // PIC_2: другая часть города
        list.Add(new PrologueBeat
        {
            picName = "pic_2",
            image = get("pic_2"),
            placeholderColor = new Color(0.05f, 0.06f, 0.16f),
            speaker = "...",
            avatar = PrologueAvatar.Unknown,
            transitionIn = PrologueTransition.Crossfade,
            transitionTime = 1.4f,
            textDelay = 0.8f,
            lines = new[]
            {
                Ln("Роботы уничтожают всё на своём пути. Выжившие скрываются в убежищах."),
                Ln("Но среди всего этого хаоса оставалась одна надежда."),
                Ln("Молодой изобретатель по имени Влад пытался создать машину времени.")
            }
        });

        // PIC_3: Влад чинит машину
        list.Add(new PrologueBeat
        {
            picName = "pic_3",
            image = get("pic_3"),
            placeholderColor = new Color(0.03f, 0.08f, 0.12f),
            speaker = "Влад",
            avatar = PrologueAvatar.Vlad,
            transitionIn = PrologueTransition.Crossfade,
            transitionTime = 1.4f,
            textDelay = 0.8f,
            lines = new[]
            {
                Ln("Так... если правильно соединить эти контакты и стабилизировать энергетическое ядро..."),
                Ln("Я потратил столько времени на эту машину. Если расчёты верны, она сможет перенести меня в прошлое!"),
                Ln("Я не позволю машинам уничтожить наш мир!")
            }
        });

        // PIC_4: машина включается (переход через бело-голубую вспышку 1 сек)
        list.Add(new PrologueBeat
        {
            picName = "pic_4",
            image = get("pic_4"),
            placeholderColor = new Color(0.06f, 0.04f, 0.16f),
            speaker = "Влад",
            avatar = PrologueAvatar.Vlad,
            transitionIn = PrologueTransition.WhiteFlash,
            transitionTime = 1f,
            textDelay = 0.8f,
            lines = new[]
            {
                Ln("ДА! ПОЛУЧИЛОСЬ!"),
                Ln("Машина работает! Энергетическое ядро стабильно!"),
                Ln("Теперь главное — не ошибиться с координатами времени.")
            }
        });

        // PIC_5: Влад заходит в машину; в конце вспышка 4 сек и затемнение
        list.Add(new PrologueBeat
        {
            picName = "pic_5",
            image = get("pic_5"),
            placeholderColor = new Color(0.05f, 0.05f, 0.12f),
            speaker = "Влад",
            avatar = PrologueAvatar.Vlad,
            transitionIn = PrologueTransition.Crossfade,
            transitionTime = 1.2f,
            textDelay = 0.8f,
            lines = new[]
            {
                Ln("Я изменю прошлое... И спасу будущее!", true),
                Ln("...")
            },
            endWithFlashToBlack = true,
            endFlashTime = 4f
        });

        // Чтобы продолжить историю: добавь новый шаг в список Beats у PrologueController
        // с Pic Name = pic_6 и запусти Tools → Prologue → Refresh Images.
        return list;
    }

    // ---------- картинки ----------

    static Sprite LoadPic(string picName)
    {
        string path = null;
        foreach (var ext in new[] { ".png", ".jpg", ".jpeg" })
        {
            string p = PicDir + picName + ext;
            if (AssetDatabase.LoadMainAssetAtPath(p) != null) { path = p; break; }
        }

        if (path == null)
        {
            Debug.LogError("[Prologue] Не найден файл: " + PicDir + picName + ".png");
            return null;
        }

        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            bool changed = false;
            if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; changed = true; }
            if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; changed = true; }
            if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
            if (imp.filterMode != FilterMode.Bilinear) { imp.filterMode = FilterMode.Bilinear; changed = true; }
            if (imp.maxTextureSize < 2048) { imp.maxTextureSize = 2048; changed = true; }
            if (changed) imp.SaveAndReimport();
        }

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
            Debug.LogError("[Prologue] Файл найден, но не удалось загрузить как Sprite: " + path);
        return sprite;
    }

    static Sprite FindVladAvatar()
    {
        string[] names = { "PortraitVlad", "Vlad_Portrait", "VladAvatar", "Vlad", "Влад" };
        foreach (var n in names)
        {
            foreach (var guid in AssetDatabase.FindAssets(n + " t:Texture2D"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = System.IO.Path.GetFileNameWithoutExtension(path);
                if (!file.Equals(n, System.StringComparison.OrdinalIgnoreCase)) continue;

                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp != null && imp.textureType != TextureImporterType.Sprite)
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.SaveAndReimport();
                }
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null) return sp;
            }
        }
        return null;   // будет нейтральная заглушка
    }

    static TMP_FontAsset FindFont()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:TMP_FontAsset"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.ToUpper().Contains("CONSOLA"))
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        }
        return TMP_Settings.defaultFontAsset;
    }

    // ---------- построение интерфейса ----------

    static GameObject MakeObj(string name, Transform parent, params System.Type[] comps)
    {
        var types = new System.Type[comps.Length + 1];
        types[0] = typeof(RectTransform);
        for (int i = 0; i < comps.Length; i++) types[i + 1] = comps[i];
        var go = new GameObject(name, types);
        go.transform.SetParent(parent, false);
        return go;
    }

    static RectTransform Rt(GameObject go) { return (RectTransform)go.transform; }

    static void Stretch(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    static Image MakeImage(string name, Transform parent, Color color)
    {
        var go = MakeObj(name, parent, typeof(Image));
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static TextMeshProUGUI MakeText(string name, Transform parent, TMP_FontAsset font, float size,
        Color color, TextAlignmentOptions align, bool wrap)
    {
        var go = MakeObj(name, parent, typeof(TextMeshProUGUI));
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.enableAutoSizing = false;
        t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    static Image Bar(Transform parent, string name, Color c, Vector2 amin, Vector2 amax, Vector2 pivot, Vector2 size)
    {
        var img = MakeImage(name, parent, c);
        var rt = img.rectTransform;
        rt.anchorMin = amin;
        rt.anchorMax = amax;
        rt.pivot = pivot;
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
        return img;
    }

    // неоновая рамка + красные угловые элементы
    static void Frame(Transform parent, Color border, float bt, Color corner, float cornerLen, float cornerThick)
    {
        Bar(parent, "Edge_Top", border, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, bt));
        Bar(parent, "Edge_Bottom", border, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, bt));
        Bar(parent, "Edge_Left", border, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(bt, 0));
        Bar(parent, "Edge_Right", border, new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(bt, 0));

        for (int cx = 0; cx <= 1; cx++)
        {
            for (int cy = 0; cy <= 1; cy++)
            {
                var a = new Vector2(cx, cy);
                Bar(parent, "Corner_H_" + cx + cy, corner, a, a, a, new Vector2(cornerLen, cornerThick));
                Bar(parent, "Corner_V_" + cx + cy, corner, a, a, a, new Vector2(cornerThick, cornerLen));
            }
        }
    }
}
#endif