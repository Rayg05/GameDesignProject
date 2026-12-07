using UnityEngine;

public class Earth_Idle : IState {
    readonly Earth_Boss earth;
    float timer;
    private Animator animator;

    public Earth_Idle(Earth_Boss boss) {
        earth = boss;
    }

    public void Enter() {
        animator = earth.GetComponent<Animator>();
        //animator.SetBool("Idle", true);
        Debug.Log("Entering Earth_Idle.");
        timer = 0f;
        earth.PlayAnim("Idle");
        //earth.SetAnim("Idle", true);
        earth.FaceTarget();
    }

    public void Execute() {
        timer += Time.deltaTime;
        if (timer > earth.idleTime) earth.ChooseNextState();
    }

    public void Exit() {
        //animator.SetBool("Idle", false);
        //earth.SetAnim("Idle", false);
        Debug.Log("Exiting Earth_Idle.");
    }
}
