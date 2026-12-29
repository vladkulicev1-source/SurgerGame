using UnityEngine;

public class Enemy : MonoBehaviour
{
    // ===== Здоровье =====
    public int maxHealth = 30;       // робот-полицейский по ТЗ: 30 HP
    public Transform fillPivot;      // сюда перетащен FillPivot

    // ===== Движение =====
    public float moveSpeed = 3f;     // скорость бега (полицейский медленный)
    public float detectRange = 10f;  // с какого расстояния враг замечает игрока

    // ===== Атака =====
    public float attackRange = 1.3f;     // на каком расстоянии бьёт
    public float attackHeight = 1.5f;    // насколько игрок может быть выше (в прыжке не достанет)
    public float attackCooldown = 1.5f;  // интервал между ударами (сек)
    public float attackDamage = 10f;     // урон по игроку
    public int scoreReward = 10;         // очки за убийство (полицейский)

    private int health;
    private Rigidbody2D rb;
    private PlayerStats player;
    private float nextAttackTime;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        health = maxHealth;
        UpdateBar();
        player = FindFirstObjectByType<PlayerStats>();   // ищем игрока на сцене
    }

    void Update()
    {
        if (player == null) return;

        float dx = player.transform.position.x - transform.position.x;
        float dy = player.transform.position.y - transform.position.y;
        float distance = Mathf.Abs(dx);

        // ВРАГ ВСЕГДА БЕЖИТ К ИГРОКУ (если он не в зоне удара)
        if (distance > attackRange)
        {
            rb.linearVelocity = new Vector2(Mathf.Sign(dx) * moveSpeed, rb.linearVelocity.y);
        }
        else
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y); // стоим и бьем
        }

        // Поворот спрайта в сторону игрока
        if (dx != 0)
        {
            Vector3 localScale = transform.localScale;
            localScale.x = Mathf.Abs(localScale.x) * Mathf.Sign(dx);
            transform.localScale = localScale;
        }

        // Атака
        bool inAttackRange = distance <= attackRange && Mathf.Abs(dy) <= attackHeight;
        if (inAttackRange && Time.time >= nextAttackTime)
        {
            Attack();
        }
    }

    void Attack()
    {
        nextAttackTime = Time.time + attackCooldown;   // следующий удар через 1.5 сек
        player.TakeDamage(attackDamage);
        Debug.Log("Враг ударил игрока на " + attackDamage);
    }

    // Этот метод вызывает игрок, когда бьёт врага
    public void TakeDamage(int damage, bool strong)
    {
        health -= damage;
        health = Mathf.Max(health, 0);
        UpdateBar();

        Debug.Log("Враг получил " + damage + " урона, осталось " + health);

        DamagePopup.Create(transform.position, damage, strong);

        if (health <= 0)
        {
            if (player != null) player.AddPoints(scoreReward);
            Destroy(gameObject);
        }
    }

    void UpdateBar()
    {
        if (fillPivot == null) return;

        float percent = (float)health / maxHealth;
        fillPivot.localScale = new Vector3(percent, 1f, 1f);
    }
}