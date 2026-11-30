using UnityEngine;

// Earth has two attacks:
//   Earth_TeleportVines - teleports near the player and shoots 8 vines radially outward after each teleport.
//   Earth_VineEruption  - gets scared by the Moon and erupts big vines out of the ground (glow telegraph first).
// Enhanced mode (once she drops to enhancedHealthThreshold of max HP, and stays on even if she regens):
//   teleport attack: one more teleport, and teleports faster.
//   vine eruption: vines sprout faster, and a second wave comes with a different spacing and offset.
// Debug: press K to drop Earth to half health (turns enhanced mode on).
public class Earth_Boss : Boss
{
    [Header("Attack Damage")]
    public float radialVineDamage = 8f;
    public float groundVineDamage = 12f;

    [Header("Enhanced Mode")]
    [Range(0f, 1f)] public float enhancedHealthThreshold = 0.5f; // fraction of max HP where enhanced kicks in
    public float enhancedSpeedMultiplier = 0.6f;                  // enhanced teleport / vine sprout times are multiplied by this

    [Header("Teleport Attack")]
    public int teleportCount = 3;                 // enhanced does one more
    public float teleportFadeTime = 0.25f;        // time to fade out (and again to fade back in)
    public float teleportPauseTime = 0.3f;        // pause after the vines retract, before the next teleport
    // She reappears anywhere in the ring between these two radii around the player (center to center),
    // including in the air, where she hovers. Spots that overlap the player, go into the floor, past
    // the arena edges or above airMaxHeight are skipped.
    public float teleportInnerRadius = 10f;
    public float teleportOuterRadius = 18f;
    public float teleportMinMoveDistance = 6f;    // each teleport lands at least this far from where she was
    public float airMaxHeight = 14f;              // highest her feet can be above the floor

    [Header("Radial Vines (after each teleport)")]
    public int radialVineCount = 8;               // evenly spaced directions
    public float radialVineLength = 16f;
    public float radialVineWidth = 1.5f;
    public float radialWarnTime = 0.45f;          // faint lines show where the vines will shoot
    public float radialExtendTime = 0.15f;        // time to shoot out (and to retract)
    public float radialHoldTime = 0.3f;           // time fully extended

    [Header("Vine Eruption Attack: Moon Scare")]
    public float moonSize = 5f;                   // diameter of the moon
    public float moonFlyTime = 0.6f;              // time for the moon to swoop in
    public float scaredTime = 0.8f;               // how long Earth shakes before the vines start
    public float scaredShake = 0.3f;              // shake distance

    [Header("Vine Eruption Attack: Ground Vines")]
    public int groundVinesPerSide = 5;            // vines on each side of Earth
    public float groundVineSpacing = 13f;         // gap = spacing - width (player is 4 wide)
    public float groundVineWidth = 4f;
    public float groundVineHeight = 22f;          // a double jump reaches ~14, so these can't be jumped: stand in a gap
    public float groundVineRippleDelay = 0.1f;    // delay between each vine going outward
    public float groundVineWarnTime = 1f;         // ground glow before each vine shoots up
    public float groundVineGrowTime = 0.15f;      // time to shoot up (and to retract)
    public float groundVineHoldTime = 1f;         // time fully grown
    public float secondWaveSpacing = 10f;         // enhanced second wave: different spacing...
    public float secondWaveOffset = 7f;           // ...and first vine this far from Earth, so the old safe gaps aren't safe
    public float secondWaveDelay = 1f;            // time between wave 1's vines retracting and wave 2's shooting up

    public BossHealth Health { get; private set; }
    public SpriteRenderer Sprite { get; private set; }
    public BoxCollider2D Body { get; private set; }
    public float GroundY { get; private set; }    // Y of Earth's feet (the floor she stands on)
    public float StandY { get; private set; }     // her transform Y when standing on the floor
    public Vector3 Center => transform.position + (Vector3)Body.offset;

    Animator animator;
    bool enhanced;

    public bool IsEnhanced => enhanced;

    protected override void Awake() {
        Health = GetComponent<BossHealth>();
        Sprite = GetComponent<SpriteRenderer>();
        Body = GetComponent<BoxCollider2D>();
        animator = GetComponent<Animator>();
        StandY = transform.position.y;
        GroundY = StandY + Body.offset.y - Body.size.y * 0.5f;

        // Enhanced turns on the first time she drops to the threshold and stays on (bosses regen HP).
        Health.HealthChanged += (current, max) => {
            if (!enhanced && current <= max * enhancedHealthThreshold) {
                enhanced = true;
                Debug.Log("Earth is now ENHANCED.");
            }
        };

        gameObject.AddComponent<Earth_DebugKeys>();
        base.Awake();
    }

    // Debug (K key): drop to half health, which turns on enhanced mode.
    public void DebugHalfHealth() {
        float half = Health.Max * 0.5f;
        if (Health.Current > half) {
            Health.invincible = false; // make sure the hit isn't ignored by the brief post-hit invincibility
            Health.Damage(Health.Current - half);
        }
        enhanced = true; // even if the threshold is set below half
        Debug.Log("[DEBUG] Earth set to half health. Enhanced attacks on.");
    }

    protected override void BuildStates() {
        // IDLE SHOULD BE FIRST ON THE LIST!
        states.Add(new Earth_Idle(this));
        states.Add(new Earth_TeleportVines(this)); // 1
        states.Add(new Earth_VineEruption(this));  // 2
    }

    protected override IState GetStartState() {
        return states[0];
    }

    public override void ChooseNextState() {
        // Attacks always return to Idle; from Idle, pick a random attack.
        if (GetCurrentState() != states[0]) {
            state_machine.ChangeState(states[0]);
            return;
        }
        int rand = Random.Range(1, states.Count);
        state_machine.ChangeState(states[rand]);
    }

    // Earth has no animator controller yet (placeholder sprite), so only set parameters once one is assigned.
    public void SetAnim(string parameter, bool value) {
        if (animator != null && animator.runtimeAnimatorController != null) animator.SetBool(parameter, value);
    }

    public void SetAlpha(float a) {
        Color c = Sprite.color;
        c.a = a;
        Sprite.color = c;
    }
}
