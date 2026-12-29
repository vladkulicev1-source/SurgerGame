using System;
using UnityEngine;
using UnityEngine.UI;

public class PlayerStats : MonoBehaviour
{
    public const int HealthUpgradeCost = 50;
    public const int EnergyUpgradeCost = 50;
    public const int HandUpgradeCost = 100;
    public const int SuperUpgradeCost = 150;
    public const float StatCap = 200f;
    public const float HandBonusCap = 30f;
    public const float SuperBonusCap = 50f;
    const float HealthStep = 10f;
    const float EnergyStep = 10f;
    const float HandStep = 5f;
    const float SuperStep = 10f;

    // ===== Настройки =====
    public float maxHealth = 100f;    // максимум здоровья
    public float maxEnergy = 100f;    // максимум энергии
    public float energyRegen = 5f;    // восстановление энергии в секунду

    // ===== Шкалы на экране =====
    public Slider healthBar;
    public Slider energyBar;

    // ===== Текущие значения =====
    private float health;
    private float energy;
    private int points;
    private float handBonus;
    private float superBonus;

    public int Points => points;
    public float HandBonus => handBonus;
    public float SuperBonus => superBonus;
    public float Health => health;
    public float Energy => energy;

    public event Action Changed;

    void Awake()
    {
        if (FindFirstObjectByType<UpgradeMenu>() == null)
            new GameObject("UpgradeMenu").AddComponent<UpgradeMenu>();
    }

    void Start()
    {
        health = maxHealth;
        energy = maxEnergy;

        if (healthBar != null) healthBar.maxValue = maxHealth;
        if (energyBar != null) energyBar.maxValue = maxEnergy;
        UpdateBars();
        Changed?.Invoke();
    }

    void Update()
    {
        // Энергия сама восстанавливается
        if (energy < maxEnergy)
        {
            energy += energyRegen * Time.deltaTime;
            energy = Mathf.Min(energy, maxEnergy);
            UpdateBars();
        }

        // ВРЕМЕННО, только для проверки (потом удалим)
        if (Input.GetKeyDown(KeyCode.H)) TakeDamage(10f);
        if (Input.GetKeyDown(KeyCode.K)) UseEnergy(20f);
    }

    // Получить урон
    public void TakeDamage(float damage)
    {
        health -= damage;
        health = Mathf.Max(health, 0f);
        UpdateBars();

        if (health <= 0f)
        {
            Debug.Log("Игрок погиб");
        }
    }

    // Потратить энергию. Вернёт true, если хватило
    public bool UseEnergy(float amount)
    {
        if (energy < amount) return false;

        energy -= amount;
        UpdateBars();
        return true;
    }

    public void AddPoints(int amount)
    {
        if (amount <= 0) return;
        points += amount;
        Changed?.Invoke();
    }

    public bool TryUpgradeHealth()
    {
        if (points < HealthUpgradeCost || maxHealth >= StatCap) return false;
        points -= HealthUpgradeCost;
        maxHealth = Mathf.Min(StatCap, maxHealth + HealthStep);
        health = Mathf.Min(StatCap, health + HealthStep);
        UpdateBars();
        Changed?.Invoke();
        return true;
    }

    public bool TryUpgradeEnergy()
    {
        if (points < EnergyUpgradeCost || maxEnergy >= StatCap) return false;
        points -= EnergyUpgradeCost;
        maxEnergy = Mathf.Min(StatCap, maxEnergy + EnergyStep);
        energy = Mathf.Min(StatCap, energy + EnergyStep);
        UpdateBars();
        Changed?.Invoke();
        return true;
    }

    public bool TryUpgradeHand()
    {
        if (points < HandUpgradeCost || handBonus >= HandBonusCap) return false;
        points -= HandUpgradeCost;
        handBonus = Mathf.Min(HandBonusCap, handBonus + HandStep);
        Changed?.Invoke();
        return true;
    }

    public bool TryUpgradeSuper()
    {
        if (points < SuperUpgradeCost || superBonus >= SuperBonusCap) return false;
        points -= SuperUpgradeCost;
        superBonus = Mathf.Min(SuperBonusCap, superBonus + SuperStep);
        Changed?.Invoke();
        return true;
    }

    // Обновить шкалы на экране
    void UpdateBars()
    {
        if (healthBar != null)
        {
            healthBar.maxValue = maxHealth;
            healthBar.value = health;
        }
        if (energyBar != null)
        {
            energyBar.maxValue = maxEnergy;
            energyBar.value = energy;
        }
    }
}