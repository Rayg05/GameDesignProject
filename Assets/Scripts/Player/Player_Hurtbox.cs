using UnityEngine;

public class Player_Hurtbox : MonoBehaviour
{

    private float itimer = 0.0f;
    private float imax = 1.5f;
    private bool invincible = false;
    //[SerializeField] private float defaultDamage = 5f; // used when whatever hit us has no BossDamage

    Basic_Movement2 player;
    public AudioClip sfx_hurt;
    private AudioSource audiosource;

    void Start()
    {
        player = GetComponentInParent<Basic_Movement2>();
        audiosource = GetComponent<AudioSource>();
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

        if (audiosource != null && sfx_hurt != null)
        {
            audiosource.pitch = Random.Range(0.9f, 1.2f);
            audiosource.PlayOneShot(sfx_hurt); // Play hurt sound effects
        }

        CameraFollow.Instance?.Shake();
    }
}