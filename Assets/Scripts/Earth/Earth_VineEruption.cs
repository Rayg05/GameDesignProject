using System.Collections;
using UnityEngine;

// Earth erupts big vines out of the ground, rippling outward on both sides to the arena edges.
// Each spot glows on the ground for a moment before its vine shoots up.
// The vines are too tall to jump over: stand in a gap between vines to dodge.
// Enhanced: vines sprout faster, and a second wave follows with a different spacing and offset.
public class Earth_VineEruption : IState {
    readonly Earth_Boss earth;
    Coroutine routine;
    Coroutine waveRoutine;
    float originX; // the vines ripple out from where she stands when the attack starts

    // Timings for the current eruption (shortened in enhanced mode).
    float ripple, warn, grow, hold;

    public Earth_VineEruption(Earth_Boss boss) {
        earth = boss;
    }

    public void Enter() {
        Debug.Log("Entering Earth_VineEruption." + (earth.IsEnhanced ? " (ENHANCED)" : ""));
        earth.PlayAnim("Vines");
        //earth.SetAnim("Vines", true);
        routine = earth.StartCoroutine(Run());
    }

    public void Execute() {
        // Everything happens in the Run coroutine.
    }

    public void Exit() {
        if (routine != null) earth.StopCoroutine(routine);
        if (waveRoutine != null) earth.StopCoroutine(waveRoutine);
        routine = null;
        waveRoutine = null;
        //earth.SetAnim("Vines", false);
        Debug.Log("Exiting Earth_VineEruption.");
    }

    IEnumerator Run() {
        originX = earth.transform.position.x;

        // Enhanced: everything sprouts faster, and a second wave follows with a different spacing/offset.
        bool enhanced = earth.IsEnhanced;
        float speed = enhanced ? earth.enhancedSpeedMultiplier : 1f;
        ripple = earth.groundVineRippleDelay * speed;
        warn = earth.groundVineWarnTime * speed;
        grow = earth.groundVineGrowTime * speed;
        hold = earth.groundVineHoldTime;

        if (!enhanced) {
            yield return Wave(earth.groundVineSpacing, earth.groundVineSpacing);
        } else {
            // Wave 1 runs on its own coroutine so wave 2 can be scheduled against its start time.
            waveRoutine = earth.StartCoroutine(Wave(earth.groundVineSpacing, earth.groundVineSpacing));

            // Wave 2's vines shoot up secondWaveDelay after wave 1's retract, giving the player time to
            // move to a new gap. Its glows show up before that, so they can see where the new gaps are.
            yield return new WaitForSeconds(grow * 2f + hold + earth.secondWaveDelay);
            yield return Wave(earth.secondWaveOffset, earth.secondWaveSpacing);
        }

        // Wait for the last vines to finish (Wave returns once its last vine has spawned).
        yield return new WaitForSeconds(warn + grow * 2f + hold);

        routine = null;
        earth.ChooseNextState();
    }

    // Spawns vines on both sides of Earth, the first `offset` away and then every `spacing`, rippling
    // outward until each side reaches the arena edge (so they cover the whole floor wherever she stands).
    // If the arena edges aren't set, it does groundVinesPerSide per side instead.
    IEnumerator Wave(float offset, float spacing) {
        bool hasEdges = earth.rightEdgeX > earth.leftEdgeX;
        float half = earth.groundVineWidth * 0.5f;
        for (int i = 0; ; i++) {
            float d = offset + i * spacing;
            float left = originX - d;
            float right = originX + d;
            bool leftFits = hasEdges ? left - half >= earth.leftEdgeX : i < earth.groundVinesPerSide;
            bool rightFits = hasEdges ? right + half <= earth.rightEdgeX : i < earth.groundVinesPerSide;
            if (!leftFits && !rightFits) yield break; // both sides have reached the edge

            if (leftFits) SpawnVine(left);
            if (rightFits) SpawnVine(right);
            yield return new WaitForSeconds(ripple);
        }
    }

    void SpawnVine(float x) {
        Earth_Vine.Spawn(new Vector2(x, earth.GroundY), earth.groundVineWidth, earth.groundVineHeight,
                         earth.groundVineDamage, warn, grow, hold);
    }
}
