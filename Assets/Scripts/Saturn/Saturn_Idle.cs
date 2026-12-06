using UnityEngine;

public class Saturn_Idle : IState {
    readonly Saturn_Boss saturn;
    readonly Animator animator;
    float timer;
    float dur;

    public Saturn_Idle(Saturn_Boss boss) {
        saturn = boss;
        animator = saturn.GetComponent<Animator>();
    }

    public void Enter() {
        Debug.Log("Entering Saturn_Idle.");
        timer = 0f;
        dur = saturn.idleDuration;
        animator.SetBool("Idle", true);
        saturn.FaceTarget();
    }

    public void Execute() {
        timer += Time.deltaTime;
        if (timer > dur) saturn.ChooseNextState();
    }

    public void Exit() {
        animator.SetBool("Idle", false);
        Debug.Log("Exiting Saturn_Idle.");
    }
}