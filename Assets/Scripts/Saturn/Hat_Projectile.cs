
using Unity.AppUI.Core;
using Unity.AppUI.UI;
using UnityEngine;

public class Hat_Projectile : MonoBehaviour
{
    Rigidbody2D rb;
    public float speed = 60f;
    private int bounces = 8;
    private float rotateSpeed = 200f;

    [SerializeField] Transform plutoPos;

    public Transform saturn;

    private AudioSource source;
    private AudioClip hatwoosh;
    private float basevolume = 0.4f;
    private float fadedist = 10f;
   
    void Awake() {
        // Get and play audio.
        hatwoosh = Resources.Load<AudioClip>("Sounds/woosh");
        source = GetComponent<AudioSource>();
        source.clip = hatwoosh;
        source.loop = true;
        source.volume = basevolume;
        source.pitch = 1.5f;
        source.Play();

        rb = GetComponent<Rigidbody2D>();
        Shoot(new Vector2(2, 0));

        plutoPos = GameObject.Find("Pluto").transform;
        saturn = GameObject.Find("Saturn").transform;

    }

    void OnCollisionEnter2D(Collision2D collision)
    {

        if(bounces > 0 && !collision.gameObject.CompareTag("Boss"))
        {
          bounces--;  
        }
        

        if(bounces % 2 == 0 && !collision.gameObject.CompareTag("Boss"))   //every other bounce goes towards the player so it doesnt bounce off randomly and get it stuck somewhere
        {
            Shoot((plutoPos.position - transform.position).normalized);
        }
        else
        {
            Vector2 incoming =  -collision.relativeVelocity.normalized;

            Shoot(Vector2.Reflect(incoming, collision.contacts[0].normal));
            
        }

        // if(bounces == 0 && collision.gameObject.CompareTag("Boss"))
        // {
        //     Destroy(gameObject);
        // }

    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if(bounces == 0 && collision.gameObject.CompareTag("Boss"))
        {
            Destroy(gameObject);
        }
    }

    public void Shoot(Vector2 dir) {
        rb.linearVelocity = dir * speed;
    }

    void Update() {
        float dist = Vector3.Distance(plutoPos.position, transform.position);
        plutoPos = GameObject.Find("Pluto").transform;
        source.volume = basevolume * 1/(1f + (dist/fadedist));
        if(bounces == 0)
        {   //returns back to the boss after it is done bouncing
            Vector2 direction = (Vector2)saturn.position - rb.position;

            direction.Normalize();

            float rotate = Vector3.Cross(direction, transform.up).z;

            rb.angularVelocity = -rotate * rotateSpeed;

            rb.linearVelocity = transform.up * speed;
        }
        
    }
}
