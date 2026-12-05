using UnityEngine;

public class Minion : MonoBehaviour
{
    [SerializeField] int damage = 100;
    void Start()
    {
        BossDamage.Apply(gameObject, damage);
    }
    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            var health = collision.gameObject.GetComponent<Health>(); 
            if (health != null)
                health.Damage(damage);
            CameraFollow.Instance?.Shake();
        }
    }

}