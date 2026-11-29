using UnityEngine;

public class JabAttackArea : MonoBehaviour
{
    [SerializeField] public int damage = 3;

    private Basic_Movement2 player;

    private void Awake()
    {
        player = GetComponentInParent<Basic_Movement2>();
    }

    private void OnTriggerEnter2D(Collider2D collider)
    {
        // Bosses use BossHealth instead of Health
        BossHealth bossHealth = collider.GetComponentInParent<BossHealth>();
        if (bossHealth != null)
        {
            bossHealth.Damage(damage + DamageModifiers.FlatBonus);

            if (player != null) player.ApplyKnockback(collider.bounds.center);
            return;
        }

        Health health = collider.GetComponent<Health>();
        if (health != null)
        {
            health.Damage(damage + DamageModifiers.FlatBonus);
            return;
        }
    }
}