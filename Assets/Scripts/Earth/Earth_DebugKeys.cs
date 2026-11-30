using UnityEngine;

// Debug controls for testing the Earth fight. Added automatically by Earth_Boss.
//   K - drop Earth to half health (turns on enhanced attacks)
public class Earth_DebugKeys : MonoBehaviour {
    Earth_Boss earth;

    void Awake() {
        earth = GetComponent<Earth_Boss>();
    }

    void Update() {
        if (Input.GetKeyDown(KeyCode.K)) earth.DebugHalfHealth();
    }
}
