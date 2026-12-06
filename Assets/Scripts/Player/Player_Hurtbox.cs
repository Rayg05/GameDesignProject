using UnityEngine;

public class Player_Hurtbox : MonoBehaviour
{
    Basic_Movement2 player;

    void Start()
    {
        player = GetComponentInParent<Basic_Movement2>();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log("TOUCHING: " + other.name);

        TryHit(other);

        // Projectiles are destroyed on contact whether or not they dealt damage.
        if (other.tag == "BossProjectile")
        {
            Destroy(other.gameObject);
        }
    }

    // Standing inside a hitbox hurts again once the player's i-frames run out.
    void OnTriggerStay2D(Collider2D other)
    {
        TryHit(other);
    }

    void TryHit(Collider2D other)
    {
        if (player == null || player.IsInvulnerable) return;

        BossDamage source = other.GetComponentInParent<BossDamage>();
        if (source == null) return;

        // pass the attacker's position so knockback pushes away from it
        player.HurtPlayer(source.damage, other.bounds.center);
        CameraFollow.Instance?.Shake();
    }
}