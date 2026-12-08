using UnityEngine;

public class Boss_Scene_Wind : MonoBehaviour
{
    [SerializeField] float strength = 5.0f;
    [SerializeField] Basic_Movement2 player;
    float direction;   // +1 pushes the player right, -1 pushes left
    float duration = 10f;
    float timer;
    float timer2 = 0f;
    float timeUntilEnable = 0;
    bool blowing; // a gust is on (drives the on-screen wind effect)
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        timeUntilEnable = Random.Range(15, 31);
        direction = Random.value < 0.5f ? -1f : 1f;
        if (player == null) return;
        
            
        if (player != null) player = player.GetComponentInParent<Basic_Movement2>();
    }

    void OnDisable()
    {
        blowing = false;
        WindScreenEffect.Stop();
    }

    // Update is called once per frame
    void Update()
    {
        timer += Time.deltaTime;
        //if (player != null) 
        if (timer >= timeUntilEnable)
        {
            timer2 += Time.deltaTime;
            if (timer2 <= duration)
            {
                if (!blowing) { blowing = true; WindScreenEffect.Play(direction); }
                player.SetExternalPush(direction * strength);
            }
            else
            {
                blowing = false;
                WindScreenEffect.Stop();
                player.SetExternalPush(direction / strength);
                timer = 0;
                timeUntilEnable = Random.Range(15, 31);
                direction = Random.value < 0.5f ? -1f : 1f;
                timer2 = 0;
                
            }
        }
    }
}
