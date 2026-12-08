using System.Collections;
using UnityEngine;

// Earth's crying attack: she plays her Cry clip, and teardrops start falling from the ceiling when she
// bursts into tears (cryTearsFrame). The attack ends once the drops are done and the clip has finished.
public class Earth_CeilingAttack : IState
{
    readonly Earth_Boss earth;
    readonly CeilingAttackController attack;
    Coroutine routine;
    bool done;

    public Earth_CeilingAttack(Earth_Boss boss, CeilingAttackController attackController)
    {
        earth = boss;
        attack = attackController;
    }

    public void Enter()
    {
        done = false;
        earth.FaceTarget();
        earth.SetAnim(Earth_Boss.AnimCry);
        routine = earth.StartCoroutine(Run(earth.IsEnhanced));
    }

    public void Execute()
    {
        if (done) earth.ChooseNextState();
    }

    public void Exit()
    {
        if (routine != null) earth.StopCoroutine(routine);
        routine = null;
        earth.SetAnim(null);
        Debug.Log("Exiting Earth_CeilingAttack.");
    }

    IEnumerator Run(bool enhanced)
    {
        yield return earth.WaitForAnim(Earth_Boss.AnimCry, earth.cryTearsFrame, 6f);
        attack.StartAttack(enhanced);

        while (attack.IsRunning) yield return null;
        yield return earth.WaitForAnim(Earth_Boss.AnimCry, 0.98f, 6f); // let her finish crying

        routine = null;
        done = true;
    }
}
