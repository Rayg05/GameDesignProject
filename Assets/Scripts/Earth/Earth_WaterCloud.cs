using System.Collections;
using UnityEngine;

// Earth sprays water droplets from the center of her hitbox in a cone (triangle) aimed at the player,
// teleports once, and sprays a second wave from her new spot.
// Each spray is random: droplet count, angles inside the cone, and distances all vary. No two clouds
// ever overlap (including clouds from earlier waves/attacks still in the arena), so each one is its own
// obstacle blocking off part of the arena.
// Each droplet stops, condenses into a cloud 1.5x its size, lingers in the arena, then dissipates.
// Enhanced: the clouds are bigger and last longer.
public class Earth_WaterCloud : IState {
    readonly Earth_Boss earth;
    Coroutine routine;

    public Earth_WaterCloud(Earth_Boss boss) {
        earth = boss;
    }

    public void Enter() {
        Debug.Log("Entering Earth_WaterCloud." + (earth.IsEnhanced ? " (ENHANCED)" : ""));
        earth.SetAnim("Water", true);
        routine = earth.StartCoroutine(Run());
    }

    public void Execute() {
        // Everything happens in the Run coroutine.
    }

    public void Exit() {
        if (routine != null) earth.StopCoroutine(routine);
        routine = null;
        earth.Sprite.color = Color.white;
        earth.ResetToFloor(); // in case the attack was cut short mid-teleport
        earth.SetAnim("Water", false);
        Debug.Log("Exiting Earth_WaterCloud.");
    }

    IEnumerator Run() {
        // Enhanced: bigger, longer-lasting clouds.
        bool enhanced = earth.IsEnhanced;
        float cloudScale = earth.cloudScale * (enhanced ? earth.enhancedCloudSizeMultiplier : 1f);
        float cloudLifetime = earth.cloudLifetime * (enhanced ? earth.enhancedCloudLifetimeMultiplier : 1f);

        float lastSprayDone = 0f; // flight time of the slowest droplet in the last wave
        for (int wave = 0; wave < earth.waterWaves; wave++) {
            if (wave > 0) {
                yield return new WaitForSeconds(earth.waterWavePause);
                // Farther out than the vine attack's teleport, so the player can see the spray coming.
                yield return earth.TeleportTo(earth.PickTeleportPosition(earth.waterTeleportInnerRadius,
                                                                         earth.waterTeleportOuterRadius),
                                              earth.teleportFadeTime);
            }

            earth.FaceTarget();

            // Wind-up: tint blue so the player knows water is coming (placeholder for an animation).
            earth.Sprite.color = new Color(0.55f, 0.75f, 1f);
            yield return new WaitForSeconds(earth.waterWindupTime);
            earth.Sprite.color = Color.white;

            lastSprayDone = Spray(cloudScale, cloudLifetime);
        }

        // Stay in the attack until the last droplets have become clouds; the clouds keep going on their own.
        yield return new WaitForSeconds(lastSprayDone + earth.condenseTime + 0.3f);
        yield return earth.ReturnToFloor(earth.teleportFadeTime);

        routine = null;
        earth.ChooseNextState();
    }

    // Fires one random spray at the player. Returns the longest droplet flight time.
    float Spray(float cloudScale, float cloudLifetime) {
        Vector2 origin = earth.Center;
        Vector2 toPlayer = earth.target != null ? (Vector2)earth.target.position - origin : Vector2.left;
        if (toPlayer.sqrMagnitude < 0.01f) toPlayer = Vector2.left;
        float aim = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;

        int count = earth.dropletCount + Random.Range(-earth.dropletCountVariance, earth.dropletCountVariance + 1);
        count = Mathf.Max(1, count);
        float halfCone = earth.waterSprayAngle * 0.5f;
        float cloudRadius = earth.dropletSize * cloudScale * 0.5f;
        float longestTravel = 0f;
        int spawned = 0;

        for (int i = 0; i < count; i++) {
            // Try random spots in the cone until one is clear of every other cloud. If the cone is too
            // crowded, skip this droplet rather than overlap.
            for (int attempt = 0; attempt < 30; attempt++) {
                float angle = (aim + Random.Range(-halfCone, halfCone)) * Mathf.Deg2Rad;
                float distance = Random.Range(earth.dropletMinDistance, earth.dropletMaxDistance);
                Vector2 target = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;

                // Keep the finished cloud above the floor and inside the arena.
                target.y = Mathf.Max(target.y, earth.GroundY + cloudRadius);
                if (earth.rightEdgeX > earth.leftEdgeX)
                    target.x = Mathf.Clamp(target.x, earth.leftEdgeX + cloudRadius, earth.rightEdgeX - cloudRadius);

                if (!Earth_WaterDroplet.IsSpotFree(target, cloudRadius, earth.cloudGap)) continue;

                float travel = earth.dropletTravelTime * Random.Range(0.8f, 1.2f) * (distance / earth.dropletMaxDistance + 0.5f);
                longestTravel = Mathf.Max(longestTravel, travel);
                Earth_WaterDroplet.Spawn(origin, target, travel, earth.dropletSize, cloudScale, earth.condenseTime,
                                         cloudLifetime, earth.cloudDissipateTime,
                                         earth.waterDropletDamage, earth.cloudDamage);
                spawned++;
                break;
            }
        }
        Debug.Log($"Earth water spray: {spawned}/{count} droplets placed.");
        return longestTravel;
    }
}
