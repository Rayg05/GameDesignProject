using UnityEngine;

public class Projectile_Area : MonoBehaviour
{
    [SerializeField] public int damage = 3;

    private void OnTriggerEnter2D(Collider2D collider)
    {
        // Earth's water clouds burst when shot.
        Earth_WaterDroplet cloud = collider.GetComponentInParent<Earth_WaterDroplet>();
        if (cloud != null)
        {
            cloud.Pop();
            return;
        }

        // Bosses use BossHealth instead of Health
        BossHealth bossHealth = collider.GetComponentInParent<BossHealth>();
        Minion_Health minionhealth = collider.GetComponentInParent<Minion_Health>();
        Health health = collider.GetComponent<Health>();
        if (bossHealth != null)
        {
            bossHealth.Damage(damage + DamageModifiers.FlatBonus);
            return;
        }
        if (minionhealth != null)
        {
            minionhealth.Damage(damage + DamageModifiers.FlatBonus);
        }
        if (health != null)
        {
            health.Damage(damage + DamageModifiers.FlatBonus);
            return;
        }
    }
}

