using System.Collections;
using UnityEngine;

// Earth teleports to a spot near the player (on the floor or hovering in the air), then bursts spikes
// out of her hair in 8 directions (drawn by the TPAttack clip; invisible hitboxes match them). Repeats teleportCount times,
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
        routine = earth.StartCoroutine(Run());
    }

    public void Execute() {
        // Everything happens in the Run coroutine.
    }

    public void Exit() {
        if (routine != null) earth.StopCoroutine(routine);
        routine = null;
        earth.ResetToFloor(); // in case the attack was cut short
        Debug.Log("Exiting Earth_TeleportVines.");
    }

    IEnumerator Run()
    {
        bool enhanced = earth.IsEnhanced;
        int count = earth.teleportCount + (enhanced ? 1 : 0);
        float speed = enhanced ? earth.enhancedSpeedMultiplier : 1f;
        float fade = earth.teleportFadeTime * speed;
        float pause = earth.teleportPauseTime * speed;

        // She starts on the floor: curl up and fly off. After that, each spike burst ends with her flying
        // off on its own (end of the TPAttack clip), so later teleports don't need the vanish clip.
        earth.SetAnim(Earth_Boss.AnimTeleport);
        yield return earth.WaitForAnim(Earth_Boss.AnimTeleport, 0.98f);

        for (int i = 0; i < count; i++)
        {
            // Hidden while she moves, then the TPAttack clip pops her in from a puff of hair.
            earth.SetAlpha(0f);
            earth.MoveTo(earth.PickTeleportPosition());
            yield return new WaitForSeconds(fade);
            earth.SetAlpha(1f);
            earth.SetAnim(Earth_Boss.AnimTPAttack);

            // Vines shoot out when the spikes burst out of her hair in the clip.
            yield return earth.WaitForAnim(Earth_Boss.AnimTPAttack, earth.radialSpikeFrame);

            Vector2 origin = earth.Center;
            float step = 360f / earth.radialVineCount;
            for (int v = 0; v < earth.radialVineCount; v++)
            {
                Earth_RadialVine.Spawn(origin, v * step, earth.radialVineLength, earth.radialVineWidth,
                                       earth.radialVineDamage, earth.radialWarnTime, earth.radialExtendTime,
                                       earth.radialHoldTime);
            }

            // Let the clip finish (she flies off), wait for the vines to finish, then a short pause.
            float vinesDone = Time.time + earth.radialWarnTime + earth.radialExtendTime * 2f + earth.radialHoldTime;
            yield return earth.WaitForAnim(Earth_Boss.AnimTPAttack, 0.98f);
            earth.SetAlpha(0f); // gone until the next pop-in
            if (Time.time < vinesDone) yield return new WaitForSeconds(vinesDone - Time.time);
            yield return new WaitForSeconds(pause);
        }

        // She flew off at the end of the last burst: fade back in idling on the floor.
        yield return earth.ReturnToFloor(fade, alreadyGone: true);

        routine = null;
        earth.ChooseNextState();
    }

}
