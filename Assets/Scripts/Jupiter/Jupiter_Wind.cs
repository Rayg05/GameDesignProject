using UnityEngine;

// Jupiter's wind. It isn't a state, so the boss keeps attacking while the wind blows.
// Once Jupiter first drops to activationThreshold of max HP, the wind comes in bursts until the fight ends.
// Each burst blows a random direction. Its strength scales linearly from minStrength (at the threshold)
// up to maxStrength (at 0 HP). Strength is picked when a burst starts and doesn't change during that burst.
public class Jupiter_Wind : MonoBehaviour {
    [Range(0f, 1f)] public float activationThreshold = 0.5f; // fraction of max HP where the wind starts
    public float burstDuration = 8f;   // seconds the wind blows each burst
    public float pauseDuration = 6f;   // seconds of calm between bursts
    public float minStrength = 5f;     // push speed at the threshold (player runs at 26)
    public float maxStrength = 12f;    // push speed at 0 HP

    BossHealth health;
    Basic_Movement2 player;
    bool active;      // latched on: stays on even if Jupiter regens back above the threshold
    bool blowing;     // true during a burst, false during a pause
    float timer;
    float direction;  // +1 pushes the player right, -1 pushes left
    float strength;

    void Awake() {
        health = GetComponent<BossHealth>();
        if (health != null) health.HealthChanged += OnHealthChanged;
    }

    void OnHealthChanged(float current, float max) {
        if (!active && current <= max * activationThreshold) {
            active = true;
            Debug.Log("Jupiter's wind is now active.");
            StartBurst();
        }
    }

    void Update() {
        if (!active) return;

        timer += Time.deltaTime;
        if (blowing) {
            if (FindPlayer()) player.SetExternalPush(direction * strength);
            if (timer >= burstDuration) StopBurst();
        } else if (timer >= pauseDuration) {
            StartBurst();
        }
    }

    void StartBurst() {
        blowing = true;
        timer = 0f;
        direction = Random.value < 0.5f ? -1f : 1f;
        strength = CurrentStrength();
        Debug.Log("Wind burst: blowing " + (direction > 0 ? "right" : "left") + " at " + strength.ToString("0.0") + " for " + burstDuration + "s.");
    }

    void StopBurst() {
        blowing = false;
        timer = 0f;
        if (player != null) player.SetExternalPush(0f);
    }

    // 0 at the threshold, 1 at 0 HP, mapped onto min..max strength.
    float CurrentStrength() {
        if (health == null || health.Max <= 0f || activationThreshold <= 0f) return minStrength;
        float hpFraction = Mathf.Max(health.Current, 0f) / health.Max;
        float t = Mathf.Clamp01((activationThreshold - hpFraction) / activationThreshold);
        return Mathf.Lerp(minStrength, maxStrength, t);
    }

    bool FindPlayer() {
        if (player == null) {
            Boss boss = GetComponent<Boss>();
            if (boss != null && boss.target != null) player = boss.target.GetComponentInParent<Basic_Movement2>();
            if (player == null) player = FindFirstObjectByType<Basic_Movement2>();
        }
        return player != null;
    }

    // Runs when Jupiter dies (BossHealth destroys him) or is disabled, so the player is never left being pushed.
    void OnDisable() {
        if (player != null) player.SetExternalPush(0f);
    }

    void OnDestroy() {
        if (health != null) health.HealthChanged -= OnHealthChanged;
    }
}
