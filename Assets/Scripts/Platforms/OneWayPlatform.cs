using UnityEngine;

// A platform the player can jump up through from below and stand on from above.
// Holding S (or Down) while standing on it drops the player through (handled in Basic_Movement2).
//
// Sets up its own PlatformEffector2D, so it just needs a BoxCollider2D on the "Ground" layer.
// Use the OneWayPlatform prefab (Assets/Prefab/OneWayPlatform.prefab) and scale it to resize.
[RequireComponent(typeof(BoxCollider2D))]
public class OneWayPlatform : MonoBehaviour
{
    void Awake()
    {
        BoxCollider2D col = GetComponent<BoxCollider2D>();
        col.isTrigger = false;
        col.usedByEffector = true;

        PlatformEffector2D effector = GetComponent<PlatformEffector2D>();
        if (effector == null) effector = gameObject.AddComponent<PlatformEffector2D>();
        effector.useOneWay = true;          // solid only from above
        effector.surfaceArc = 170f;         // the top counts as the standable side
        effector.useSideFriction = false;   // don't stick to the edges when jumping past
        effector.useSideBounce = false;
    }
}
