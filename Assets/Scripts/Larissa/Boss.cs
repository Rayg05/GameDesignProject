using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

public abstract class Boss : MonoBehaviour {
    public FSM state_machine { get; private set; }
    public GameObject projectile;
    public Transform target;
    public AudioSource audiosource;
    public float leftEdgeX;
    public float rightEdgeX;
    public float contactDamage = 5f; // touching the boss itself

    [Header("Dialogue")]
    [Tooltip("Said before each fight, in order: [0] first meeting, [1] second, [2] third... Add as many as you like. " +
             "Once they run out, the fight starts with no intro. Meetings are counted per game launch.")]
    public NPCDialogue[] introDialogues;
    [Tooltip("Said after the boss is beaten, once the screen has faded to black. Leave empty for none.")]
    public NPCDialogue defeatDialogue;
    [Tooltip("Testing: play this intro every fight (0 = first meeting). -1 = normal order.")]
    public int testIntroIndex = -1;

    // The boss does nothing until this is true (it stays false while the intro dialogue plays).
    public bool FightStarted { get; private set; }

    protected List<IState> states = new List<IState>();
    int num_states;

    protected abstract void BuildStates();
    protected abstract IState GetStartState();
    public abstract void ChooseNextState();
    // my bad y'all
    public IState GetCurrentState() {
        return state_machine.current_state;
    }

    protected virtual void Awake() {
        audiosource = GetComponentInChildren<AudioSource>();
        BossDamage.Apply(gameObject, contactDamage);
        BuildStates();
        state_machine = new FSM(this);
    }

    void Start() {
        // Pick the intro for this meeting (first, second, ...), then count this meeting.
        int meeting = testIntroIndex >= 0 ? testIntroIndex : BossIntroDialogue.RecordMeeting(IntroId);
        NPCDialogue intro = introDialogues != null && meeting < introDialogues.Length ? introDialogues[meeting] : null;

        // Talk first, and start the fight when the dialogue is done.
        if (intro != null) {
            // Frame the player and boss above the dialogue box while they talk.
            if (CameraFollow.Instance != null) CameraFollow.Instance.FrameIntro(transform);
            BossIntroDialogue.Play(intro, BeginFight);
        } else {
            BeginFight();
        }
    }

    void BeginFight() {
        // Camera glides from the intro shot back to following the player.
        if (CameraFollow.Instance != null) CameraFollow.Instance.EndIntro();
        FightStarted = true;
        state_machine.ChangeState(GetStartState());
    }

    // Each boss's meetings are counted separately (scene + boss name).
    string IntroId => SceneManager.GetActiveScene().name + "/" + gameObject.name;

    void Update() {
        if (!FightStarted) return; // inactive until the intro dialogue is finished

        // Execute whatever state we're in, every frame.
        state_machine.Tick();
    }

    // If player is to the left, face the same way, and vice versa.
    public void FaceTarget() {
        if(target == null) { return;  }
        if(target.position.x < transform.position.x) {
            transform.localScale = new Vector2(1, transform.localScale.y);
        } else {
            transform.localScale = new Vector2(-1, transform.localScale.y);
        }
    }

    public int PickWeight(float[] weights, float total) {
        // Pick random weight.
        float val = Random.value * total;
        for (int i = 0; i < weights.Length; i++) {
            val -= weights[i];
            if (val <= 0 && weights[i] > 0f) {
                // Return chosen position.
                return i;
            }
        }

        // If failed, return idle.
        return 0;
    }
}