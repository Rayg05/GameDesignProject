using System.Threading;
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

    void Start() {
        player = GetComponentInParent<Basic_Movement2>();
        audiosource = GetComponent<AudioSource>();
    }

    void Update() {
        // Increase timer when necessary.
        if (itimer < imax) {
            itimer += Time.deltaTime;
            // If timer is done, set invincible to be false.
            if (itimer >= imax) { invincible = false; }
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log("TOUCHING: " + other.name);

        // If not invincible, hurt player by the attack's damage and set invincible.
        if (!invincible)
        {
            BossDamage source = other.GetComponentInParent<BossDamage>();
            if (source == null) {
                return;
            }
            float dmg = source.damage;
            player.HurtPlayer(dmg, other.bounds.center); // pass the attacker's position so knockback pushes away from it
            audiosource.pitch = Random.Range(0.9f, 1.2f);
            audiosource.PlayOneShot(sfx_hurt); // Play hurt sound effects
            CameraFollow.Instance?.Shake();
            invincible = true; itimer = 0.0f;
        }

        if (other.tag == "BossProjectile")
        {
            // Destroy the projectile.
            Destroy(other.gameObject);
        }
    }
}
