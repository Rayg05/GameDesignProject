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
        IDamageable target = collider.GetComponentInParent<IDamageable>();
        if (target != null)
        {
            target.Damage(damage + DamageModifiers.FlatBonus);
            CameraFollow.Instance?.Shake();

            if (player != null) player.ApplyKnockback(collider.bounds.center);
            return;
        }

        Health health = collider.GetComponent<Health>();
        if (health != null)
        {
            health.Damage(damage + DamageModifiers.FlatBonus);
            CameraFollow.Instance?.Shake();
            return;
        }
    }
}