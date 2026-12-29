using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    // ===== Настройки =====
    public Transform target;       // за кем следим (сюда перетащим Player)
    public float mapLeft = -30f;   // левая граница карты
    public float mapRight = 30f;   // правая граница карты
    public float smooth = 8f;      // плавность (больше число, быстрее камера)

    private Camera cam;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        cam = GetComponent<Camera>();
    }

    // Update is called once per frame
    void Update()
    {
        if (target == null) return;

        // 1. Половина ширины экрана в единицах мира
        float halfWidth = cam.orthographicSize * cam.aspect;

        // 2. Дальше каких точек центру камеры ходить нельзя
        float minX = mapLeft + halfWidth;
        float maxX = mapRight - halfWidth;

        // 3. Плавно идём к игроку
        float x = Mathf.Lerp(transform.position.x, target.position.x, smooth * Time.deltaTime);

        // 4. Не выходим за границы
        x = Mathf.Clamp(x, minX, maxX);

        // 5. Двигаем камеру только по X
        transform.position = new Vector3(x, transform.position.y, transform.position.z);
    }
}
