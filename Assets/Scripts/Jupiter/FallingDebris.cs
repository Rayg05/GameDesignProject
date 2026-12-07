using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class FallingDebris : MonoBehaviour
{
    [SerializeField] int damage = 10;
    [SerializeField] float lifetimeAfterLanding = 1.5f;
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
    void OnCollisionEnter2D(Collision2D collision)
    {
        if (landed) return;

        if (collision.gameObject.CompareTag("Player"))
        {
            var health = collision.gameObject.GetComponent<Health>();
            if (health != null)
                health.Damage(damage);
            CameraFollow.Instance?.Shake();

            landed = true;
            Destroy(gameObject);
        }
        else if (collision.gameObject.CompareTag("Ground"))
        {
            landed = true;
            Destroy(gameObject, lifetimeAfterLanding);
        }
    }
}