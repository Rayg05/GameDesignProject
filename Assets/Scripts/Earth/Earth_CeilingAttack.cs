using UnityEngine;

public class Earth_CeilingAttack : IState
{
    readonly Earth_Boss earth;
    readonly CeilingAttackController attack;
    readonly Animator animator;
    

    public Earth_CeilingAttack(Earth_Boss boss, CeilingAttackController attackController)
    {
        earth = boss;
        attack = attackController;
        animator = earth.GetComponent<Animator>();
    }

    public void Enter()
    {
        bool enhanced = earth.IsEnhanced;
        earth.FaceTarget();
        attack.StartAttack(enhanced);
    }

    public void Execute()
    {
        // stay in this state until the controller reports it's finished
        if (!attack.IsRunning) earth.ChooseNextState();
    }

    public void Exit()
    {
        Debug.Log("Exiting Jupiter_CeilingAttack.");
    }
}