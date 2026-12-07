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
        //earth.SetAnim("Teleport", true);
        routine = earth.StartCoroutine(Run());
    }

    public void Execute() {
        // Everything happens in the Run coroutine.
    }

    public void Exit() {
        if (routine != null) earth.StopCoroutine(routine);
        routine = null;
        earth.ResetToFloor(); // in case the attack was cut short
        //earth.SetAnim("Teleport", false);
        Debug.Log("Exiting Earth_TeleportVines.");
    }

    IEnumerator Run()
    {
        bool enhanced = earth.IsEnhanced;
        int count = earth.teleportCount + (enhanced ? 1 : 0);
        float speed = enhanced ? earth.enhancedSpeedMultiplier : 1f;
        float fade = earth.teleportFadeTime * speed;
        float pause = earth.teleportPauseTime * speed;

        for (int i = 0; i < count; i++)
        {
            //earth.PlayAnim("TPStart");   // vanish clip plays while she fades out/moves
            yield return earth.TeleportTo(earth.PickTeleportPosition(), fade);

            earth.PlayAnim("TPAttack");
            yield return earth.WaitForAnim("TPAttack", 0.95f, .5f);

            //Vector2 origin = earth.Center;

            Vector2 origin = earth.Center;
            float step = 360f / earth.radialVineCount;
            for (int v = 0; v < earth.radialVineCount; v++)
            {
                Earth_RadialVine.Spawn(origin, v * step, earth.radialVineLength, earth.radialVineWidth,
                                       earth.radialVineDamage, earth.radialWarnTime, earth.radialExtendTime,
                                       earth.radialHoldTime);
            }

            // Wait for the vines to finish, then a short pause before the next teleport.
            yield return new WaitForSeconds(earth.radialWarnTime + earth.radialExtendTime * 2f + earth.radialHoldTime);
            yield return new WaitForSeconds(pause);
        }

        yield return earth.ReturnToFloor(fade, playAnim: true);

        routine = null;
        earth.ChooseNextState();
    }

}
