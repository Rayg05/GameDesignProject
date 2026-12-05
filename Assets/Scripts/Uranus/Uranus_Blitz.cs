using UnityEngine;

public class Uranus_Blitz : IState
{
    readonly Uranus_Boss uranus;
    readonly float rEX;
    readonly float lEX;
    readonly GameObject hitbox;

    float targetX;
    float curY;
    float startTime;

    float uranusSpd = 35f;
    float duration = 8f;   // total time spent blitzing
    bool ismoving = false;

    readonly Animator animator;
    AudioSource source;

    public Uranus_Blitz(Uranus_Boss boss)
    {
        uranus = boss;
        rEX = uranus.rightEdgeX;
        lEX = uranus.leftEdgeX;

        Uranus_Boss.BeginMovement += BlitzMove;
        Uranus_Boss.EndMovement += StopMove;

        Transform hb = uranus.transform.Find("Hitbox");
        hitbox = hb != null ? hb.gameObject : null;
        if (hitbox == null)
            Debug.LogWarning("Uranus has no child named 'Hitbox'. Blitz won't deal damage.");

        // Get components.
        animator = uranus.GetComponent<Animator>();
        source = uranus.audiosource;
    }

    public void BlitzMove() {
        ismoving = true;
        return;
    }

    public void StopMove() {
        ismoving = false;
    }

    public void Enter()
    {
        Debug.Log("Entering Uranus_Blitz.");
        ismoving = false;
        startTime = Time.time;
        curY = uranus.transform.position.y;
        if (hitbox != null)
        {
            BossDamage.Apply(hitbox, uranus.blitzDamage);
            hitbox.SetActive(true);
        }

        // Audio parameters.
        source.clip = uranus.sfx_blitz;
        source.loop = true;

        // Play audio.
        source.Play();

        // his body hits as hard as the blitz while blitzing, so it doesn't matter which collider touches first
        BossDamage.Apply(uranus.gameObject, uranus.blitzDamage);

        //start by dashing to whichever edge is farther away.
        float x = uranus.transform.position.x;
        targetX = Mathf.Abs(x - rEX) > Mathf.Abs(x - lEX) ? rEX : lEX;
        animator.SetBool("Blitz", true);
    }

    public void Execute()
    {
        // stop and move to next state
        if (Time.time - startTime >= duration)
        {
            uranus.ChooseNextState();
            return;
        }

        Vector3 pos = uranus.transform.position;

        // Move toward the current edge.
        if (ismoving) {
            pos.x = Mathf.MoveTowards(pos.x, targetX, uranusSpd * Time.deltaTime);
            pos.y = curY;
            uranus.transform.position = pos;
        }

        //when arrived flip to opposed edge
        if (Mathf.Approximately(pos.x, targetX))
        {
            uranus.FaceTarget();
            targetX = (targetX == rEX) ? lEX : rEX;
        }
    }

    public void Exit()
    {
        ismoving = false;
        // Reset audio.
        source.Stop();
        
        // Animation.
        animator.SetBool("Blitz", false);
        if (hitbox != null) hitbox.SetActive(false);
        BossDamage.Apply(uranus.gameObject, uranus.contactDamage);
        Debug.Log("Exiting Uranus_Blitz.");
    }
}