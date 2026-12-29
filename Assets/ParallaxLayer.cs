using UnityEngine;

[DefaultExecutionOrder(100)]
public class ParallaxLayer : MonoBehaviour
{
    public Transform cam;
    [Range(0f, 1f)]
    public float parallax = 0.7f;   // 0 = стоит в мире, 1 = приклеен к камере

    private float startX;
    private float startCamX;

    void Start()
    {
        if (cam == null) cam = Camera.main.transform;
        startX = transform.position.x;
        startCamX = cam.position.x;
    }

    void LateUpdate()
    {
        float shift = (cam.position.x - startCamX) * parallax;
        transform.position = new Vector3(startX + shift, transform.position.y, transform.position.z);
    }
}