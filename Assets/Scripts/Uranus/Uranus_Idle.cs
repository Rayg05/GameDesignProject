using UnityEngine;

public class Uranus_Idle : IState
{
    readonly Uranus_Boss uranus;
    readonly Animator animator;
    float timer;
    float dur;

    public Uranus_Idle(Uranus_Boss boss)
    {
        uranus = boss;
        animator = uranus.GetComponent<Animator>();
    }

    public void Enter()
    {
        Debug.Log("Entering Uranus_Idle.");
        dur = uranus.idleDuration;
        timer = 0f;
        animator.SetBool("Idle", true);
        uranus.FaceTarget();
    }

    public void Execute()
    {
        timer += Time.deltaTime;
        if (timer > dur) uranus.ChooseNextState();
    }

    public void Exit()
    {
        animator.SetBool("Idle", false);
        Debug.Log("Exiting Uranus_Idle.");
    }
}