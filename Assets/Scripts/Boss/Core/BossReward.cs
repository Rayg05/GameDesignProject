using UnityEngine;

public class BossReward : MonoBehaviour
{
    [SerializeField] EquipmentData[] rewards;
    [SerializeField] BossHealth bossHealth; 

    bool granted;

    void Awake()
    {
        if (bossHealth == null) bossHealth = GetComponentInChildren<BossHealth>();
        if (bossHealth != null) bossHealth.HealthChanged += OnHealthChanged;
        else Debug.LogWarning("no health component");
    }

    void OnDestroy()
    {
        if (bossHealth != null) bossHealth.HealthChanged -= OnHealthChanged;
    }

    void OnHealthChanged(float current, float max)
    {
        if (current <= 0f) Grant();
    }
    public void Grant()
    {
        if (granted) return;
        granted = true;
        foreach (EquipmentData reward in rewards) Unlock.Unlocks(reward);
        // Neptune's news about the win (and the new items) is posted by BossHealth for every boss.
    }
}
