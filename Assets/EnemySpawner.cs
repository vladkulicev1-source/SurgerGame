using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [Header("Ссылки на границы уровня")]
    public Transform leftWall;          // Перетащите LeftWall
    public Transform rightWall;         // Перетащите RightWall
    public Transform groundPlatform;    // Перетащите Ground

    [Header("Настройки")]
    public GameObject enemyPrefab;
    public int maxEnemiesOnScreen = 3;
    public float spawnInterval = 3f;

    private float nextSpawnTime;

    void Update()
    {
        GameObject[] activeEnemies = GameObject.FindGameObjectsWithTag("Enemy");

        if (Time.time >= nextSpawnTime && activeEnemies.Length < maxEnemiesOnScreen)
        {
            SpawnEnemy();
            nextSpawnTime = Time.time + spawnInterval;
        }
    }

    void SpawnEnemy()
    {
        if (enemyPrefab == null || leftWall == null || rightWall == null) return;

        // Случайно выбираем: спавнить у левой стены или у правой (чуть отступив внутрь уровня)
        bool spawnOnLeft = Random.Range(0, 2) == 0;
        float spawnX;

        if (spawnOnLeft)
        {
            spawnX = leftWall.position.x + 1.5f; // Чуть правее левой стены
        }
        else
        {
            spawnX = rightWall.position.x - 1.5f; // Чуть левее правой стены
        }

        // Высота пола
        float spawnY = 0f;
        if (groundPlatform != null)
        {
            spawnY = groundPlatform.position.y + 0.5f;
        }

        Vector3 spawnPosition = new Vector3(spawnX, spawnY, 0f);
        Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
    }
}