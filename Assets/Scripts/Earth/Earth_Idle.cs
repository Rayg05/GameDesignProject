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
        Debug.Log("Entering Earth_Idle.");
        timer = 0f;
        earth.SetAnim(null); // all animation bools off = Idle
        earth.FaceTarget();
    }

    public void Execute() {
        timer += Time.deltaTime;
        if (timer > earth.idleTime) earth.ChooseNextState();
    }

    public void Exit() {
        Debug.Log("Exiting Earth_Idle.");
    }
}
