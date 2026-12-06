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

    float[] weights;
    float baseWeight = 10f;
    int prevIndex = 0;
    public float idleDuration = 3f;
    float blitzDist = 30f;
    float distMod = 1f;

    [Header("Sounds")]
    public AudioClip sfx_blitz;
    public AudioClip sfx_slash;

    protected override void Awake() {
        base.Awake();

        // # of weights depends on # of states.
        weights = new float[states.Count];
    }

    protected override void BuildStates() {
        // IDLE SHOULD BE FIRST ON THE LIST!
        states.Add(new Uranus_Idle(this)); // 0
        states.Add(new Uranus_Blitz(this)); // 1
        states.Add(new Uranus_Slash(this)); // 2
    }

    // Just Idle, in this case.
    protected override IState GetStartState() {
        return states[0];
    }

    // Picks a random state (NOT IDLE) and goes there.
    // NOTE: All states should go to Idle on termination, at least for this boss.
    public override void ChooseNextState() {
        IState prev = GetCurrentState();
        float total = 0f;

        // If the previous state wasn't idle, just go to idling.
        if (prev != states[0]) {
            state_machine.ChangeState(states[0]);
            return;
        }

        // Distance between Uranus and player.
        float dist = Mathf.Abs(target.position.x - transform.position.x);
        if (dist > blitzDist) { distMod = 3f; } else { distMod = 0.5f; }

        // Initialize weights.
        for (int i = 0; i < weights.Length; i++) {
            // Start with base weight.
            float curWeight = baseWeight;
            // Weight modifiers.
            if (i == 0) { curWeight = 0f; } // Idle should not be possible.
            if(i == 1) { curWeight *= distMod; } // Blitz has higher chance when far away.
            if(i == 2) { curWeight *= 1/distMod; } // Slash is inverse to blitz.
            if (i == prevIndex) { curWeight *= 0.1f; } // Heavily reduce previous attack weight.
            // Assign to total weight.
            weights[i] = curWeight;
            total += weights[i];
        }

        // Call random function.
        int picked = PickWeight(weights, total);
        prevIndex = picked;
        // Change idle durations after attack.
        if (picked == 2) { idleDuration = 2f; } else { idleDuration = 3f; }
        // Go to attack.
        state_machine.ChangeState(states[picked]);
        return;
    }
}
