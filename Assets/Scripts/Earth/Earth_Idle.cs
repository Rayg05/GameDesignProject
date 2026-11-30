using UnityEngine;

public class Earth_Idle : IState {
    readonly Earth_Boss earth;
    float timer;
    const float idleTime = 2.5f;

    public Earth_Idle(Earth_Boss boss) {
        earth = boss;
    }

    public void Enter() {
        Debug.Log("Entering Earth_Idle.");
        timer = 0f;
        earth.SetAnim("Idle", true);
        earth.FaceTarget();
    }

    public void Execute() {
        timer += Time.deltaTime;
        if (timer > idleTime) earth.ChooseNextState();
    }

    public void Exit() {
        earth.SetAnim("Idle", false);
        Debug.Log("Exiting Earth_Idle.");
    }
}
