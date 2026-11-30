using System.Collections;
using UnityEngine;

// The Moon swoops in and scares Earth, and she erupts big vines out of the ground, rippling outward
// on both sides. Each spot glows on the ground for a moment before its vine shoots up.
// The vines are too tall to jump over: stand in a gap between vines to dodge.
// Enhanced: vines sprout faster, and a second wave follows with a different spacing and offset.
public class Earth_VineEruption : IState {
    readonly Earth_Boss earth;
    Coroutine routine;
    GameObject moon;
    Vector3 restPosition; // where she stands while shaking

    public Earth_VineEruption(Earth_Boss boss) {
        earth = boss;
    }

    public void Enter() {
        Debug.Log("Entering Earth_VineEruption.");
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
        if (moon != null) Object.Destroy(moon);

        // Make sure she's back to normal if the attack was cut short.
        earth.Sprite.color = Color.white;
        earth.SetAnim("Scared", false);
        Debug.Log("Exiting Earth_VineEruption.");
    }

    IEnumerator Run() {
        // --- Moon swoops in and scares her ---
        restPosition = earth.transform.position;
        float side = earth.target != null && earth.target.position.x < restPosition.x ? -1f : 1f;
        float earthTop = earth.GroundY + earth.Body.size.y;
        Vector3 moonEnd = new Vector3(restPosition.x + side * (earth.Body.size.x * 0.5f + earth.moonSize), earthTop + 2f, 0f);
        Vector3 moonStart = moonEnd + new Vector3(side * 15f, 30f, 0f);
        moon = SpawnMoon(moonStart);

        for (float t = 0f; t < earth.moonFlyTime; t += Time.deltaTime) {
            float k = 1f - Mathf.Pow(1f - t / earth.moonFlyTime, 3f); // ease out
            moon.transform.position = Vector3.Lerp(moonStart, moonEnd, k);
            yield return null;
        }
        moon.transform.position = moonEnd;

        earth.SetAnim("Scared", true);
        earth.Sprite.color = new Color(0.7f, 0.85f, 1f); // pale with fright (placeholder for a scared animation)
        for (float t = 0f; t < earth.scaredTime; t += Time.deltaTime) {
            float offset = Random.Range(-earth.scaredShake, earth.scaredShake);
            earth.transform.position = restPosition + new Vector3(offset, 0f, 0f);
            yield return null;
        }
        earth.transform.position = restPosition;
        earth.Sprite.color = Color.white;
        earth.SetAnim("Scared", false);

        // --- Vines erupt from the ground, rippling outward on both sides ---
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

        Object.Destroy(moon); // the moon leaves once she's lashed out
        moon = null;

        // Wait for the last vines to finish (Wave returns once its last vine has spawned).
        yield return new WaitForSeconds(warn + grow * 2f + hold);

        routine = null;
        earth.ChooseNextState();
    }

    // Timings for the current eruption (shortened in enhanced mode).
    float ripple, warn, grow, hold;
    Coroutine waveRoutine;

    // Spawns vines on both sides of Earth, the first `offset` away and then every `spacing`, rippling
    // outward until each side reaches the arena edge (so they cover the whole floor wherever she stands).
    // If the arena edges aren't set, it does groundVinesPerSide per side instead.
    IEnumerator Wave(float offset, float spacing) {
        bool hasEdges = earth.rightEdgeX > earth.leftEdgeX;
        float half = earth.groundVineWidth * 0.5f;
        for (int i = 0; ; i++) {
            float d = offset + i * spacing;
            float left = restPosition.x - d;
            float right = restPosition.x + d;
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

    GameObject SpawnMoon(Vector3 position) {
        // No collider: the moon is just a scare, it doesn't hurt the player.
        GameObject m = new GameObject("EarthMoon");
        m.transform.position = position;
        m.transform.localScale = Vector3.one * earth.moonSize;
        SpriteRenderer sr = m.AddComponent<SpriteRenderer>();
        sr.sprite = Earth_Placeholders.Circle;
        sr.color = new Color(0.75f, 0.75f, 0.78f);
        sr.sortingOrder = 1;
        Object.Destroy(m, 15f); // safety net in case Earth dies mid-attack
        return m;
    }
}
