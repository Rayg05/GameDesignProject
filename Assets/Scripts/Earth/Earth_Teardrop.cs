using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Earth_Teardrop : MonoBehaviour
{
    [SerializeField] int damage = 10;
    bool landed;
    private Collider2D myCollider;
    void Start()
    {
        myCollider = GetComponentInChildren<Collider2D>();

        foreach (var go in GameObject.FindGameObjectsWithTag("ignoreCollisions"))
            foreach (var col in go.GetComponentsInChildren<Collider2D>())
                Physics2D.IgnoreCollision(myCollider, col, true);
        BossDamage.Apply(gameObject, damage);
        Destroy(gameObject, 10f);
    }
    // Splashes away on whatever it touches first: the player (who takes damage), the floor or a platform.
    // Nothing is left lying on the ground.
    void OnCollisionEnter2D(Collision2D collision)
    {
        if (landed) return;
        if (collision.gameObject.GetComponentInParent<Earth_Teardrop>() != null) return; // ignore other drops

        if (collision.gameObject.CompareTag("Player"))
        {
            var health = collision.gameObject.GetComponent<Health>();
            if (health != null)
            {
                health.Damage(damage);
                CameraFollow.Instance?.Shake();
            }
        }

        landed = true;
        Destroy(gameObject);
    }
}