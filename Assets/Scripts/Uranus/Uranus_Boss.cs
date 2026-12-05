using System;
using UnityEngine;

public class Uranus_Boss : Boss
{
    [Header("Attack Damage")]
    public float blitzDamage = 5f;
    public float slashDamage = 5f; // per slash line

    public static event Action BeginMovement; // For animation event
    public static event Action EndMovement;
    // Activates animation event.
    public void Move() { BeginMovement.Invoke(); }
    public void StopMove() { EndMovement.Invoke(); }

    [Header("Sounds")]
    public AudioClip sfx_blitz;
    public AudioClip sfx_slash;

    protected override void BuildStates() {
        // IDLE SHOULD BE FIRST ON THE LIST!
        states.Add(new Uranus_Idle(this));
        states.Add(new Uranus_Blitz(this));
        states.Add(new Uranus_Slash(this));
    }

    // Just Idle, in this case.
    protected override IState GetStartState() {
        return states[0];
    }

    // Picks a random state (NOT IDLE) and goes there.
    // NOTE: All states should go to Idle on termination, at least for this boss.
    public override void ChooseNextState() {
        IState prev = GetCurrentState();
        // If the previous state wasn't idle, just go to idling.
        // This can be handled differently in other bosses.
        if (prev != states[0]) {
            state_machine.ChangeState(states[0]);
            return;
        }

        // From Idle, pick a random state to transition to.
        int rand = UnityEngine.Random.Range(1, states.Count);
        Debug.Log("Rand = " + rand + ", num_states = " + states.Count);
        state_machine.ChangeState(states[rand]);
    }
}
