using UnityEngine;

public class Saturn_Boss : Boss
{
    //public GameObject projectile;
    [Header("Attack Damage")]
    public float whipDamage = 5f;
    public float diveDamage = 5f;   // touching her at any point during the dive attack

    [Header("Dive Attack")]
    public int diveCount = 3;                  // how many dives per attack
    public float diveJumpHeight = 8f;          // how far above the player's feet her feet get at the apex
    public float diveJumpDuration = 0.8f;      // time to reach the apex
    public float diveHangTime = 0.3f;          // pause above the player before diving
    public float diveSpeed = 30f;              // downward speed of the dive
    public float diveUndergroundDepth = 25f;   // how far below the floor she goes (enough to be hidden)
    public float diveUndergroundTime = 0.6f;   // time spent underground between dives
    public float diveResurfaceDuration = 0.4f; // time to rise from underground back onto the floor
    public float diveGroundedTime = 0.5f;      // pause on the floor before the next jump
    public float diveMinSurfaceDistance = 4f;  // try to resurface at least this far from the player

    public float whipDist = 40.0f;

    [Header("Durations")]
    public float idleDuration = 3f;

    [Header("Sounds")]
    public AudioClip sfx_whipStart;
    public AudioClip sfx_whipCrack;
    [Range(0f, 1f)] public float drillVolume = 0.35f; // volume of the drill sound during the dive attack

    public GameObject whipHitbox;
    BoxCollider2D selfHitbox;

    public float hatDamage= 5f;
    float[] weights;
    float baseWeight = 10f;

    // Weight modifiers.
    float distMod = 1f;

    // Index of previous state.
    int prevIndex = 0;

    protected override void Awake() {
        base.Awake();
        selfHitbox = GetComponent<BoxCollider2D>();
    }

    protected override void BuildStates() {
        // IDLE SHOULD BE FIRST ON THE LIST!
        states.Add(new Saturn_Idle(this));
        states.Add(new Saturn_Whip(this));   // 1
        states.Add(new Saturn_Drill(this));  // 2
        states.Add(new Saturn_Hat(this)); //3

        // # of weights depends on # of states.
        weights = new float[states.Count];
    }

    // Just Idle, in this case.
    protected override IState GetStartState() {
        return states[0];
    }

    public override void ChooseNextState() {
        IState prev = GetCurrentState();
        float total = 0f;

        // If the previous state wasn't idle, just go to idling.
        if (prev != states[0]) {
            state_machine.ChangeState(states[0]);
            return;
        }

        // Distance between Saturn and player.
        float dist = Mathf.Abs(target.position.x - transform.position.x);
        if(dist < whipDist) { distMod = 3f; } else { distMod = 0.3f; }

        // Number of hats in the scene.
        int numhats = GameObject.FindGameObjectsWithTag("SaturnHat").Length;

        // Initialize weights.
        for (int i = 0; i < weights.Length; i++) {
            // Start with base weight.
            float curWeight = baseWeight;
            // Weight modifiers.
            if(i == 0) { curWeight = 0f; } // Idle should not be possible.
            if(i == 1) { curWeight *= distMod; } // Whip is affected by distance.
            if (i == 3) { curWeight *= (numhats > 0) ? 0f : (1/distMod); } // Hat is inversely affected by distance, and only one hat can be out at a time.
            if (i == prevIndex) { curWeight *= 0.1f; } // Heavily reduce previous attack weight.
            // Assign to total weight.
            weights[i] = curWeight;
            total += weights[i];
            Debug.Log("Weight " + i + ": " + weights[i]);
        }

        // Call random function.
        int picked = PickWeight(weights, total);
        prevIndex = picked;
        // Change idle durations after attack.
        if(picked == 1) { idleDuration = 1.5f; } else { idleDuration = 3f; }
        // Go to attack.
        state_machine.ChangeState(states[picked]);
        return;
    }

    // Called on animation events only.
    public void WhipHitboxActivation(int activate) {
        // Play crack sound when hitbox activates.
        if(activate != 0) { audiosource.PlayOneShot(sfx_whipCrack); }
        // Activate and deactivate whip at given keyframes.
        whipHitbox.SetActive(activate != 0);
    }

    public void ShortenHitbox() {
        selfHitbox.size = new Vector2(selfHitbox.size.x, 10f);
        selfHitbox.offset = new Vector2(selfHitbox.offset.x, 5f);
    }

    public void LengthenHitbox() {
        selfHitbox.size = new Vector2(selfHitbox.size.x, 20f);
        selfHitbox.offset = new Vector2(selfHitbox.offset.x, 0f);
    }

    public void PlayWhipWoosh() {
        audiosource.PlayOneShot(sfx_whipStart);
    }
}
