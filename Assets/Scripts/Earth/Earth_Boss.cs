using System.Collections;
using UnityEngine;

// Earth has three attacks:
//   Earth_TeleportVines - teleports near the player and shoots 8 vines radially outward after each teleport.
//   Earth_VineEruption  - erupts big vines out of the ground across the arena (glow telegraph first).
//   Earth_WaterCloud    - sprays random water droplets at the player that condense into lingering clouds.
// Enhanced mode (once she drops to enhancedHealthThreshold of max HP, and stays on even if she regens):
//   teleport attack: one more teleport, and teleports faster.
//   vine eruption: vines sprout faster, and a second wave comes with a different spacing and offset.
// Debug: press K to drop Earth to half health (turns enhanced mode on).
public class Earth_Boss : Boss
{
    [Header("Pacing")]
    public float idleTime = 1.2f;                 // downtime between attacks

    [Header("Attack Damage")]
    public float radialVineDamage = 8f;
    [Tooltip("Testing only: K drops Earth to half health.")]
    public bool debugKeys = false;
    public float groundVineDamage = 12f;

    [Header("Enhanced Mode")]
    [Range(0f, 1f)] public float enhancedHealthThreshold = 0.5f; // fraction of max HP where enhanced kicks in
    public float enhancedSpeedMultiplier = 0.6f;                  // enhanced teleport / vine sprout times are multiplied by this

    [Header("Teleport Attack")]
    public int teleportCount = 3;                 // enhanced does one more
    public float teleportFadeTime = 0.15f;        // time to fade out (and again to fade back in)
    public float teleportPauseTime = 0.15f;        // pause after the vines retract, before the next teleport
    // She reappears anywhere in the ring between these two radii around the player (center to center),
    // including in the air, where she hovers. Spots that overlap the player, go into the floor, past
    // the arena edges or above airMaxHeight are skipped.
    public float teleportInnerRadius = 10f;
    public float teleportOuterRadius = 18f;
    public float teleportMinMoveDistance = 6f;    // each teleport lands at least this far from where she was
    public float airMaxHeight = 14f;              // highest her feet can be above the floor

    [Header("Radial Vines (after each teleport)")]
    [Range(0f, 1f)] public float cryTearsFrame = 0.27f;   // how far into the Cry clip the teardrops start (when she bursts into tears, frame 15 of 55)
    [Range(0f, 1f)] public float radialSpikeFrame = 0.45f; // how far into the TPAttack clip the vines fire (when the spikes burst out)
    public int radialVineCount = 8;               // evenly spaced directions
    public float radialVineLength = 12.5f;        // how far the spikes reach in the TPAttack art
    public float radialVineWidth = 1.5f;
    public float radialWarnTime = 0f;             // delay before the hitboxes grow (the clip's wind-up is the warning)
    public float radialExtendTime = 0.15f;        // time to shoot out (and to retract)
    public float radialHoldTime = 0.3f;           // time fully extended

    [Header("Vine Eruption Attack")]
    public int groundVinesPerSide = 5;            // only used if the arena edges aren't set; otherwise vines fill to the edges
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

    [Header("Water Cloud Attack")]
    public float waterDropletDamage = 5f;
    public float cloudDamage = 5f;                // touching a cloud
    public float waterWindupTime = 0.25f;         // blue tint before the spray (telegraph)
    public int waterWaves = 2;                    // sprays per attack; she teleports once between each
    public float waterWavePause = 1f;             // time after a spray before she teleports for the next one
    public float waterTeleportInnerRadius = 22f;  // water attack teleports farther from the player than the vine
    public float waterTeleportOuterRadius = 32f;  // attack, so the player has time to react to the spray
    public int dropletCount = 6;                  // average droplets per spray...
    public int dropletCountVariance = 1;          // ...plus or minus this many (random each time)
    public float waterSprayAngle = 70f;           // full width of the cone aimed at the player, in degrees
    public float dropletMinDistance = 12f;        // each droplet travels a random distance in this range
    public float dropletMaxDistance = 38f;
    public float cloudGap = 3f;                   // minimum empty space between any two clouds (they never overlap)
    public float dropletTravelTime = 0.6f;        // flight time scale (farther droplets fly longer, +-20% random)
    public float dropletSize = 2.5f;              // droplet diameter
    public float cloudScale = 1.5f;               // cloud size = droplet size x this
    public float condenseTime = 0.4f;             // time to turn from droplet into cloud
    public float cloudLifetime = 10f;             // how long a cloud stays in the arena
    public float cloudDissipateTime = 0.6f;       // fade-out at the end
    public float enhancedCloudSizeMultiplier = 1.5f;     // enhanced: clouds are this much bigger...
    public float enhancedCloudLifetimeMultiplier = 1.5f; // ...and last this much longer (10s -> 15s)

    public BossHealth Health { get; private set; }
    public SpriteRenderer Sprite { get; private set; }
    public BoxCollider2D Body { get; private set; }
    public float GroundY { get; private set; }    // Y of Earth's feet (the floor she stands on)
    public float StandY { get; private set; }     // her transform Y when standing on the floor
    public Vector3 Center => transform.position + (Vector3)Body.offset;
    public CeilingAttackController ceilingAttackController;

    Animator animator;
    bool enhanced;

    public bool IsEnhanced => enhanced;

    protected override void Awake() {
        Health = GetComponent<BossHealth>();
        Sprite = GetComponent<SpriteRenderer>();
        Body = GetComponent<BoxCollider2D>();
        animator = GetComponent<Animator>();
        Health.winGameOnDefeat = true; // Earth is the final boss: beating her ends the game
        StandY = transform.position.y;
        GroundY = StandY + Body.offset.y - Body.size.y * 0.5f;

        // Enhanced turns on the first time she drops to the threshold and stays on (bosses regen HP).
        Health.HealthChanged += (current, max) => {
            if (!enhanced && current <= max * enhancedHealthThreshold) {
                enhanced = true;
                Debug.Log("Earth is now ENHANCED.");
            }
        };

        if (debugKeys) gameObject.AddComponent<Earth_DebugKeys>();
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
        states.Add(new Earth_WaterCloud(this));    // 3
        states.Add(new Earth_CeilingAttack(this, ceilingAttackController));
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
        // No new water attack while clouds from the last one are still in the arena, otherwise they stack up
        // and box the player into a corner.
        System.Collections.Generic.List<IState> options = new System.Collections.Generic.List<IState>();
        for (int i = 1; i < states.Count; i++) {
            if (states[i] is Earth_WaterCloud && Earth_WaterDroplet.ActiveCount > 0) continue;
            options.Add(states[i]);
        }
        state_machine.ChangeState(options[Random.Range(0, options.Count)]);
    }

    // ---------------- Animation (EarthAnims.controller) ----------------
    // Same setup as the other bosses: one animator bool per animation. Idle is the default state and
    // plays whenever every bool is off; turning a bool on switches to that animation.
    public const string AnimTeleport = "Teleport"; // EarthTPStart: curls into her hair and flies off
    public const string AnimTPAttack = "TPAttack"; // EarthTPAttack: pops in from a puff, bursts spikes, flies off
    public const string AnimBlow = "Blow";         // EarthBlow: the water spray
    public const string AnimCry = "Cry";           // EarthCry: she sobs while teardrops fall from the ceiling
    static readonly string[] animBools = { AnimTeleport, AnimTPAttack, AnimBlow, AnimCry };

    // Turns on exactly one animation bool (null = all off = Idle).
    public void SetAnim(string anim)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;
        foreach (string b in animBools) animator.SetBool(b, b == anim);

        // Asking for the animation that's already showing (e.g. a second water spray) starts it over.
        if (anim != null && animator.GetCurrentAnimatorStateInfo(0).IsName(StateFor(anim)))
            animator.Play(StateFor(anim), 0, 0f);
    }

    // Animator state name for each bool, for WaitForAnim.
    static string StateFor(string anim)
    {
        switch (anim)
        {
            case AnimTeleport: return "EarthTPStart";
            case AnimTPAttack: return "EarthTPAttack";
            case AnimBlow: return "EarthBlow";
            case AnimCry: return "EarthCry";
            default: return "EarthIdle";
        }
    }

    public void SetAlpha(float a) {
        Color c = Sprite.color;
        c.a = a;
        Sprite.color = c;
    }

    // ---------------- Teleporting (shared by the teleport and water attacks) ----------------

    // Fade out, move to destination, fade back in. She can't hurt or be hit while she's gone.
    // playAnim: play the teleport-out clip (she curls up and flies off) first, then fade back in idling.
    public IEnumerator TeleportTo(Vector3 destination, float fadeTime, bool playAnim = false)
    {
        if (playAnim)
        {
            SetAnim(AnimTeleport);
            yield return WaitForAnim(AnimTeleport, 0.98f, 3f);
        }
        yield return Fade(Sprite.color.a, 0f, fadeTime);
        MoveTo(destination);
        if (playAnim) SetAnim(null); // reappear idling, not on the last (flown-off) frame
        yield return Fade(0f, 1f, fadeTime);
    }

    // Instantly move (while hidden or mid-teleport) and face the player.
    public void MoveTo(Vector3 destination)
    {
        Body.enabled = false;
        transform.position = destination;
        FaceTarget();
        Body.enabled = true;
    }

    // Back onto the floor where she is. alreadyGone: she just flew off-screen (end of the teleport
    // attack clip), so skip the teleport-out clip and just fade back in idling on the floor.
    public IEnumerator ReturnToFloor(float fadeTime, bool playAnim = false, bool alreadyGone = false)
    {
        Vector3 p = transform.position;
        Vector3 floor = new Vector3(p.x, StandY, p.z);
        if (alreadyGone)
        {
            SetAlpha(0f);
            MoveTo(floor);
            SetAnim(null);
            yield return Fade(0f, 1f, fadeTime);
            yield break;
        }
        if (Mathf.Approximately(p.y, StandY)) yield break;
        yield return TeleportTo(floor, fadeTime, playAnim);
    }

    public void ResetToFloor()
    {
        SetAnim(null);
        SetAlpha(1f);
        Body.enabled = true;
        Vector3 p = transform.position;
        transform.position = new Vector3(p.x, StandY, p.z);
    }

    IEnumerator Fade(float from, float to, float duration) {
        for (float t = 0f; t < duration; t += Time.deltaTime) {
            SetAlpha(Mathf.Lerp(from, to, t / duration));
            yield return null;
        }
        SetAlpha(to);
    }

    // Pluto's body is about 4 x 12.75; used so Earth never reappears on top of the player.
    static readonly Vector2 playerHalfSize = new Vector2(2f, 6.4f);
    const float groundSnapDistance = 3f;

    // Teleport spot for the vine attack: the ring between teleportInnerRadius and teleportOuterRadius.
    public Vector3 PickTeleportPosition() {
        return PickTeleportPosition(teleportInnerRadius, teleportOuterRadius);
    }

    // A random point in the ring between innerRadius and outerRadius around the player
    // (any direction), that keeps her above the floor, under airMaxHeight, inside the arena, not overlapping
    // the player, and at least teleportMinMoveDistance from where she is now.
    public Vector3 PickTeleportPosition(float innerRadius, float outerRadius) {
        Vector3 current = transform.position;
        if (target == null) return current;

        Vector2 player = target.position;
        Vector2 offset = Body.offset;                // her transform -> her center
        Vector2 half = Body.size * 0.5f;
        bool hasEdges = rightEdgeX > leftEdgeX;
        float minY = StandY;                         // feet on the floor
        float maxY = StandY + airMaxHeight;          // feet at max hover height

        Vector3 best = current;
        float bestScore = float.MinValue;
        for (int i = 0; i < 60; i++) {
            // Uniform over the ring's area (sqrt so points aren't bunched toward the inner radius).
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float r = Mathf.Sqrt(Random.Range(innerRadius * innerRadius, outerRadius * outerRadius));
            Vector2 center = player + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
            Vector3 pos = new Vector3(center.x - offset.x, center.y - offset.y, current.z);

            // Close to the floor (just above or a bit into it): stand on the floor instead of hovering an inch up.
            if (Mathf.Abs(pos.y - minY) < groundSnapDistance) {
                pos.y = minY;
                center.y = minY + offset.y;
            }

            bool valid = pos.y >= minY && pos.y <= maxY
                && (!hasEdges || (center.x - half.x >= leftEdgeX && center.x + half.x <= rightEdgeX))
                && !(Mathf.Abs(center.x - player.x) < half.x + playerHalfSize.x + 0.5f
                     && Mathf.Abs(center.y - player.y) < half.y + playerHalfSize.y + 0.5f)
                && Vector2.Distance(pos, current) >= teleportMinMoveDistance;
            if (valid) return pos;

            // Nothing valid yet: remember the least-bad spot (snapped into bounds) as a fallback.
            pos.y = Mathf.Clamp(pos.y, minY, maxY);
            if (hasEdges) pos.x = Mathf.Clamp(pos.x, leftEdgeX + half.x - offset.x, rightEdgeX - half.x - offset.x);
            float score = Vector2.Distance(pos, current) + Mathf.Abs(pos.x - player.x);
            if (score > bestScore) { bestScore = score; best = pos; }
        }
        return best;
    }

    // Waits until the animation for this bool has played past `threshold` (0-1 of the clip), or `timeout`
    // seconds pass (so a missing controller can never stall an attack).
    public IEnumerator WaitForAnim(string anim, float threshold = 0.95f, float timeout = 3f)
    {
        string stateName = StateFor(anim);
        if (animator == null || animator.runtimeAnimatorController == null) yield break;
        float t = 0f;
        yield return null; 

   
        while (t < timeout &&
               (animator.IsInTransition(0) || !animator.GetCurrentAnimatorStateInfo(0).IsName(stateName)))
        {
            t += Time.deltaTime;
            yield return null;
        }

        while (t < timeout &&
               animator.GetCurrentAnimatorStateInfo(0).IsName(stateName) &&
               animator.GetCurrentAnimatorStateInfo(0).normalizedTime < threshold)
        {
            t += Time.deltaTime;
            yield return null;
        }
    }
}
