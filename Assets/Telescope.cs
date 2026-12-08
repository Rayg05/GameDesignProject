using UnityEngine;

public class Telescope : MonoBehaviour
{
    [SerializeField] private GameObject player;
    [SerializeField] private GameObject selectionScreen;
    [SerializeField] private GameObject selectionObj;
    private bool inRange = false;
    // Frame the menu was last opened/closed, so one E press can't both open and close it.
    public static int lastToggleFrame = -1;
    // Set when the player leaves the hub through the telescope, so coming back puts them here.
    public static bool returnToTelescope = false;
    private bool opening = false; // true from the E press until the scene changes
    private InteractPrompt prompt;

    private void Awake() {
        prompt = InteractPrompt.GetOrAdd(gameObject, "USE");

        // Coming back to the hub: stand the player at the telescope. Done in Awake so the
        // camera's Start (SnapToTarget) already sees the new position.
        if (returnToTelescope && player != null) {
            returnToTelescope = false;
            Vector3 p = player.transform.position;
            player.transform.position = new Vector3(transform.position.x, p.y, p.z);
        }
    }

    private void Update() {
        // When the player is inside the telescope trigger, they can press E to go to planet select.
        if(Input.GetKeyDown(KeyCode.E) && inRange && !opening && !SceneFader.IsTransitioning && Time.frameCount != lastToggleFrame) {
            lastToggleFrame = Time.frameCount;
            opening = true;
            returnToTelescope = true;
            FreezePlayer(); // keep the player visible during the fade, just stop them moving
            SceneFader.LoadScene("Boss Select");
        }

        prompt.SetVisible(inRange && !opening);
    }

    private void FreezePlayer() {
        Basic_Movement2 movement = player.GetComponent<Basic_Movement2>();
        if (movement != null) movement.enabled = false;

        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

        Animator anim = player.GetComponent<Animator>();
        if (anim != null) anim.SetFloat("Speed", 0f);
    }

    private void OnTriggerEnter2D(Collider2D collision) {
        inRange = true;
    }

    private void OnTriggerExit2D(Collider2D collision) {
        inRange = false;
    }
}
