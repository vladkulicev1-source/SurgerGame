using UnityEngine;
using TMPro;

public class DamagePopup : MonoBehaviour
{
    // ===== Настройки анимации =====
    const float duration = 0.9f;      // сколько живёт цифра (сек)
    const float riseHeight = 1.8f;    // на сколько единиц взлетает
    const float startScale = 0.4f;    // размер в начале (маленькая)
    const float endScale = 1.3f;      // размер в конце (чуть больше)

    private TextMeshPro text;
    private Vector3 startPos;
    private float driftX;             // лёгкий уход в сторону
    private float timer;
    private Color baseColor;

    // Вызываем из других скриптов: DamagePopup.Create(...)
    public static void Create(Vector3 position, int damage, bool strong)
    {
        GameObject obj = new GameObject("DamagePopup");
        obj.transform.position = position;
        DamagePopup popup = obj.AddComponent<DamagePopup>();
        popup.Setup(damage, strong);
    }

    void Setup(int damage, bool strong)
    {
        text = gameObject.AddComponent<TextMeshPro>();
        text.text = damage.ToString();
        text.alignment = TextAlignmentOptions.Center;
        text.fontStyle = FontStyles.Bold;
        text.fontSize = strong ? 8f : 5.5f;   // сильный удар крупнее
        text.outlineWidth = 0.25f;            // чёрная обводка
        text.outlineColor = new Color32(0, 0, 0, 255);
        text.sortingOrder = 100;              // поверх врага

        baseColor = strong ? new Color(1f, 0.55f, 0.1f) : Color.white;
        text.color = baseColor;

        startPos = transform.position;        // центр врага
        driftX = Random.Range(-0.5f, 0.5f);

        transform.localScale = Vector3.one * startScale;
    }

    void Update()
    {
        timer += Time.deltaTime;
        float t = timer / duration;           // 0 в начале, 1 в конце

        if (t >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        // Полёт вверх: быстро выскакивает, ближе к концу замедляется
        float rise = 1f - Mathf.Pow(1f - t, 3f);
        transform.position = startPos + new Vector3(driftX * rise, riseHeight * rise, 0f);

        // Размер: из маленькой постепенно растёт
        float scale = Mathf.Lerp(startScale, endScale, t);
        transform.localScale = Vector3.one * scale;

        // Прозрачность: первые 30% полностью видна, дальше плавно исчезает
        float alpha = t < 0.3f ? 1f : 1f - (t - 0.3f) / 0.7f;
        Color c = baseColor;
        c.a = alpha;
        text.color = c;
    }
}