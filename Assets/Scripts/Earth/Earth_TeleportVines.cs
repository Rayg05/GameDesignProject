using System.Collections;
using UnityEngine;

// Earth teleports to a spot near the player (on the floor or hovering in the air), then shoots vines
// radially outward (8 directions). Faint lines show the directions first. Repeats teleportCount times,
// then returns to the floor.
// Enhanced: one extra teleport, and the teleports are faster.
public class Earth_TeleportVines : IState {
    readonly Earth_Boss earth;
    Coroutine routine;

    public Earth_TeleportVines(Earth_Boss boss) {
        earth = boss;
    }

    public void Enter() {
        Debug.Log("Entering Earth_TeleportVines." + (earth.IsEnhanced ? " (ENHANCED)" : ""));
        earth.SetAnim("Teleport", true);
        routine = earth.StartCoroutine(Run());
    }

    public void Execute() {
        // Everything happens in the Run coroutine.
    }

    public void Exit() {
        if (routine != null) earth.StopCoroutine(routine);
        routine = null;

        // Make sure she's back to normal (and on the floor) if the attack was cut short.
        earth.SetAlpha(1f);
        earth.Body.enabled = true;
        Vector3 p = earth.transform.position;
        earth.transform.position = new Vector3(p.x, earth.StandY, p.z);
        earth.SetAnim("Teleport", false);
        Debug.Log("Exiting Earth_TeleportVines.");
    }

    IEnumerator Run() {
        bool enhanced = earth.IsEnhanced;
        int count = earth.teleportCount + (enhanced ? 1 : 0);
        float speed = enhanced ? earth.enhancedSpeedMultiplier : 1f;
        float fade = earth.teleportFadeTime * speed;
        float pause = earth.teleportPauseTime * speed;

        for (int i = 0; i < count; i++) {
            // Teleport near the player.
            yield return Fade(1f, 0f, fade);
            earth.Body.enabled = false; // can't hurt or be hit while gone

            // Somewhere in the ring around the player, on the floor or in the air (she has no gravity, so she hovers).
            earth.transform.position = PickTeleportPosition();
            earth.FaceTarget();

            earth.Body.enabled = true;
            yield return Fade(0f, 1f, fade);

            // Shoot vines in evenly spaced directions from her center.
            Vector2 origin = earth.Center;
            float step = 360f / earth.radialVineCount;
            for (int v = 0; v < earth.radialVineCount; v++) {
                Earth_RadialVine.Spawn(origin, v * step, earth.radialVineLength, earth.radialVineWidth,
                                       earth.radialVineDamage, earth.radialWarnTime, earth.radialExtendTime,
                                       earth.radialHoldTime);
            }

            // Wait for the vines to finish, then a short pause before the next teleport.
            yield return new WaitForSeconds(earth.radialWarnTime + earth.radialExtendTime * 2f + earth.radialHoldTime);
            yield return new WaitForSeconds(pause);
        }

        // If she ended up in the air, teleport back down to the floor (same spot) before idling.
        if (!Mathf.Approximately(earth.transform.position.y, earth.StandY)) {
            yield return Fade(1f, 0f, fade);
            Vector3 p = earth.transform.position;
            earth.transform.position = new Vector3(p.x, earth.StandY, p.z);
            yield return Fade(0f, 1f, fade);
        }

        routine = null;
        earth.ChooseNextState();
    }

    IEnumerator Fade(float from, float to, float duration) {
        for (float t = 0f; t < duration; t += Time.deltaTime) {
            earth.SetAlpha(Mathf.Lerp(from, to, t / duration));
            yield return null;
        }
        earth.SetAlpha(to);
    }

    // Pluto's body is about 4 x 12.75; used so Earth never reappears on top of the player.
    static readonly Vector2 playerHalfSize = new Vector2(2f, 6.4f);
    const float groundSnapDistance = 3f;

    // A random point in the ring between teleportInnerRadius and teleportOuterRadius around the player
    // (any direction), that keeps her above the floor, under airMaxHeight, inside the arena, not overlapping
    // the player, and at least teleportMinMoveDistance from where she is now.
    Vector3 PickTeleportPosition() {
        Vector3 current = earth.transform.position;
        if (earth.target == null) return current;

        Vector2 player = earth.target.position;
        Vector2 offset = earth.Body.offset;                // her transform -> her center
        Vector2 half = earth.Body.size * 0.5f;
        bool hasEdges = earth.rightEdgeX > earth.leftEdgeX;
        float minY = earth.StandY;                         // feet on the floor
        float maxY = earth.StandY + earth.airMaxHeight;    // feet at max hover height

        Vector3 best = current;
        float bestScore = float.MinValue;
        for (int i = 0; i < 40; i++) {
            // Uniform over the ring's area (sqrt so points aren't bunched toward the inner radius).
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float r = Mathf.Sqrt(Random.Range(earth.teleportInnerRadius * earth.teleportInnerRadius,
                                              earth.teleportOuterRadius * earth.teleportOuterRadius));
            Vector2 center = player + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
            Vector3 pos = new Vector3(center.x - offset.x, center.y - offset.y, current.z);

            // Close to the floor (just above or a bit into it): stand on the floor instead of hovering an inch up.
            if (Mathf.Abs(pos.y - minY) < groundSnapDistance) {
                pos.y = minY;
                center.y = minY + offset.y;
            }

            bool valid = pos.y >= minY && pos.y <= maxY
                && (!hasEdges || (center.x - half.x >= earth.leftEdgeX && center.x + half.x <= earth.rightEdgeX))
                && !(Mathf.Abs(center.x - player.x) < half.x + playerHalfSize.x + 0.5f
                     && Mathf.Abs(center.y - player.y) < half.y + playerHalfSize.y + 0.5f)
                && Vector2.Distance(pos, current) >= earth.teleportMinMoveDistance;
            if (valid) return pos;

            // Nothing valid yet: remember the least-bad spot (snapped into bounds) as a fallback.
            pos.y = Mathf.Clamp(pos.y, minY, maxY);
            if (hasEdges) pos.x = Mathf.Clamp(pos.x, earth.leftEdgeX + half.x - offset.x, earth.rightEdgeX - half.x - offset.x);
            float score = Vector2.Distance(pos, current) + Mathf.Abs(pos.x - player.x);
            if (score > bestScore) { bestScore = score; best = pos; }
        }
        return best;
    }
}
