using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    // ===== Слабый удар (ЛКМ) =====
    public float weakDamage = 10f;
    public float weakCost = 5f;        // тратит энергии
    public float weakCooldown = 0.3f;  // пауза до следующего удара

    // ===== Сильный удар (ПКМ) =====
    public float strongDamage = 25f;
    public float strongCost = 15f;
    public float strongCooldown = 0.8f;

    // ===== Зона удара =====
    public float attackRange = 0.8f;   // радиус круга удара
    public float attackOffset = 0.9f;  // насколько далеко перед героем

    private PlayerStats stats;
    private SpriteRenderer sr;
    private Collider2D col;
    private float nextAttackTime;

    void Awake()
    {
        stats = GetComponent<PlayerStats>();
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();
    }

    void Update()
    {
        if (UpgradeMenu.IsOpen) return;

        // Пока пауза после прошлого удара не прошла, бить нельзя
        if (Time.time < nextAttackTime) return;

        if (Input.GetMouseButtonDown(0))
        {
            TryAttack(weakDamage + stats.HandBonus, weakCost, weakCooldown, false);
        }
        else if (Input.GetMouseButtonDown(1))
        {
            TryAttack(strongDamage + stats.SuperBonus, strongCost, strongCooldown, true);
        }
    }

    void TryAttack(float damage, float cost, float cooldown, bool strong)
    {
        // Сначала пробуем потратить энергию. Не хватило: удара нет
        if (!stats.UseEnergy(cost))
        {
            Debug.Log("Не хватает энергии");
            return;
        }

        nextAttackTime = Time.time + cooldown;

        // Куда смотрит герой: вправо = 1, влево = -1
        float facing = sr.flipX ? -1f : 1f;

        // Центр круга удара: перед героем
        Vector2 point = (Vector2)col.bounds.center + Vector2.right * facing * attackOffset;

        // Все коллайдеры, попавшие в круг
        Collider2D[] hits = Physics2D.OverlapCircleAll(point, attackRange);

        foreach (Collider2D hit in hits)
        {
            Enemy enemy = hit.GetComponent<Enemy>();
            if (enemy != null)
            {
                enemy.TakeDamage(Mathf.RoundToInt(damage), strong);
            }
        }
    }

    // Красный круг в окне Scene, чтобы видеть зону удара
    void OnDrawGizmosSelected()
    {
        Collider2D c = GetComponent<Collider2D>();
        if (c == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(c.bounds.center + Vector3.right * attackOffset, attackRange);
    }
}