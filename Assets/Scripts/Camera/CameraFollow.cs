using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public static CameraFollow Instance { get; private set; }

    [SerializeField] Transform target;
    [SerializeField] Vector3 offset = new Vector3(0f, 5f, -5f);
    [SerializeField] float smoothSpeed = 5f;
    [SerializeField] float minX = -20f;
    [SerializeField] float maxX = 20f;
    [SerializeField] float maxY = 10f;
    [SerializeField] float minY = -10f;
    [SerializeField] float hitShakeDuration = 1f;
    [SerializeField] float hitShakeMagnitude = 5f;

    [Header("View Bounds (optional)")]
    // When on, the edges of what the camera SEES stay inside this world-space rectangle
    // (instead of minX/maxX/minY/maxY, which only clamp the camera's center).
    [SerializeField] bool clampViewToBounds = false;
    [SerializeField] Vector2 viewBoundsMin = new Vector2(-50f, -30f); // bottom-left corner
    [SerializeField] Vector2 viewBoundsMax = new Vector2(50f, 30f);   // top-right corner

    [Header("Floor Bounds (boss arenas)")]
    // When on, the camera finds every object whose name starts with floorNamePrefix (the arena's
    // ground, side walls and ceiling all use the Floor prefab) and keeps what it SEES inside the
    // box they make. Works for perspective cameras too: the visible area is measured at the
    // player's depth. Replaces minX/maxX/minY/maxY while it is on.
    [SerializeField] bool boundsFromFloors = false;
    [SerializeField] string floorNamePrefix = "Floor";

    bool hasFloorBounds;
    Rect floorBounds;

    [Header("Boss Intro Framing")]
    // While a boss's intro dialogue plays, the camera frames the player and the boss side by side,
    // with both at the same height on screen, high enough that the dialogue box (bottom of the screen)
    // doesn't cover them. When the dialogue ends, the camera glides back to following the player.
    [Tooltip("Where the player and boss sit on screen during the intro: 0 = bottom edge, 1 = top edge.")]
    [SerializeField, Range(0.5f, 0.9f)] float introScreenY = 0.64f;
    [Tooltip("Space kept around the pair, in world units, so they aren't right at the screen edges.")]
    [SerializeField] float introPadding = 6f;

    Transform introOther; // the boss, while the intro is framed
    bool introActive;

    Camera cam;

    Vector3 basePosition;
    float shakeTimer;
    float currentDuration;
    float currentMagnitude;

    void Awake()
    {
        Instance = this;
        cam = GetComponent<Camera>();
    }

    void Start()
    {
        if (boundsFromFloors) FindFloorBounds();
        SnapToTarget();
    }

    // jump straight onto the target 
    public void SnapToTarget()
    {
        if (target == null) return;
        basePosition = GetDesiredPosition();
        transform.position = basePosition;
        shakeTimer = 0f;
    }

    // Called by Boss when its intro dialogue starts: jump straight to a shot of the player and the boss.
    public void FrameIntro(Transform boss)
    {
        if (boss == null) return;
        introOther = boss;
        introActive = true;
        SnapToTarget();
    }

    // Called when the fight starts: LateUpdate then eases the camera back to following the player.
    public void EndIntro()
    {
        introActive = false;
        introOther = null;
    }

    Vector3 GetDesiredPosition()
    {
        if (introActive && introOther != null && cam != null) return GetIntroPosition();

        Vector3 desired = target.position + offset;
        if (hasFloorBounds && cam != null) return ClampToFloorBounds(desired);
        if (clampViewToBounds && cam != null && cam.orthographic) return ClampToViewBounds(desired);
        desired.x = Mathf.Clamp(desired.x, minX, maxX);
        desired.y = Mathf.Clamp(desired.y, minY, maxY);
        return desired;
    }

    // Centered between the player and the boss, at the height of their middles ("eye level"), with that
    // height placed at introScreenY on screen. Perspective cameras pull back if the pair wouldn't fit.
    Vector3 GetIntroPosition()
    {
        Bounds a = VisualBounds(target);
        Bounds b = VisualBounds(introOther);
        float centerX = (a.center.x + b.center.x) * 0.5f;
        float eyeY = (a.center.y + b.center.y) * 0.5f;

        // How much of the world must be visible: both characters side by side, and the top half of
        // the taller one fitting between eye level and the top of the screen.
        float spanX = Mathf.Abs(a.center.x - b.center.x) + Mathf.Max(a.extents.x, b.extents.x) * 2f + introPadding * 2f;
        float spanY = Mathf.Max(a.size.y, b.size.y) + introPadding;

        if (cam.orthographic)
        {
            float h = cam.orthographicSize * 2f;
            return new Vector3(centerX, eyeY - (introScreenY - 0.5f) * h, target.position.z + offset.z);
        }

        float tan = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float dist = Mathf.Abs(offset.z);
        dist = Mathf.Max(dist, spanX / (2f * tan * cam.aspect));        // fit side to side
        dist = Mathf.Max(dist, spanY / (4f * tan * (1f - introScreenY))); // fit above the box
        float height = 2f * dist * tan;

        float planeZ = (a.center.z + b.center.z) * 0.5f;
        float camZ = planeZ + (offset.z <= 0f ? -dist : dist);
        return new Vector3(centerX, eyeY - (introScreenY - 0.5f) * height, camZ);
    }

    // The area a character's sprite covers (its own sprite first, else the first one under it).
    static Bounds VisualBounds(Transform t)
    {
        Renderer r = t.GetComponent<SpriteRenderer>();
        if (r == null) r = t.GetComponentInChildren<SpriteRenderer>();
        return r != null ? r.bounds : new Bounds(t.position, new Vector3(2f, 2f, 0f));
    }

    // Keep the whole visible area inside viewBoundsMin..viewBoundsMax.
    // Uses the live screen aspect, so it works at any resolution. If the bounds are smaller
    // than the view on an axis, the camera centers on that axis.
    Vector3 ClampToViewBounds(Vector3 pos)
    {
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;
        pos.x = ClampAxis(pos.x, viewBoundsMin.x + halfW, viewBoundsMax.x - halfW);
        pos.y = ClampAxis(pos.y, viewBoundsMin.y + halfH, viewBoundsMax.y - halfH);
        return pos;
    }

    // The arena box from the "Floor..." objects: wide pieces (ground, ceiling) give the bottom and
    // top, tall pieces (side walls) give the left and right. The walls are much taller than the room,
    // so their height is ignored. Outer edges are used, so the floor and walls stay in view.
    void FindFloorBounds()
    {
        float left = float.PositiveInfinity, right = float.NegativeInfinity;      // from walls
        float bottom = float.PositiveInfinity, top = float.NegativeInfinity;      // from ground/ceiling
        float flatLeft = float.PositiveInfinity, flatRight = float.NegativeInfinity;
        int flatCount = 0;

        foreach (Collider2D c in FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
        {
            if (!c.enabled || c.isTrigger || !c.gameObject.name.StartsWith(floorNamePrefix)) continue;
            Bounds bb = c.bounds;
            if (bb.size.x >= bb.size.y)
            {
                bottom = Mathf.Min(bottom, bb.min.y);
                top = Mathf.Max(top, bb.max.y);
                flatLeft = Mathf.Min(flatLeft, bb.min.x);
                flatRight = Mathf.Max(flatRight, bb.max.x);
                flatCount++;
            }
            else
            {
                left = Mathf.Min(left, bb.min.x);
                right = Mathf.Max(right, bb.max.x);
            }
        }

        if (flatCount == 0)
        {
            hasFloorBounds = false;
            Debug.LogWarning("CameraFollow: boundsFromFloors is on but no '" + floorNamePrefix + "' floor colliders were found.");
            return;
        }
        if (float.IsInfinity(left)) { left = flatLeft; right = flatRight; } // no walls: use the floor's ends
        if (flatCount == 1) top = float.PositiveInfinity;                     // ground only: no ceiling limit

        floorBounds = Rect.MinMaxRect(left, bottom, right, top);
        hasFloorBounds = true;
    }

    // Keep the visible area (at the player's depth) inside the floor box.
    Vector3 ClampToFloorBounds(Vector3 pos)
    {
        float halfH, halfW;
        if (cam.orthographic) halfH = cam.orthographicSize;
        else halfH = Mathf.Abs(target.position.z - pos.z) * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        halfW = halfH * cam.aspect;
        pos.x = ClampAxis(pos.x, floorBounds.xMin + halfW, floorBounds.xMax - halfW);
        pos.y = ClampAxis(pos.y, floorBounds.yMin + halfH, floorBounds.yMax - halfH);
        return pos;
    }

    static float ClampAxis(float v, float lo, float hi)
    {
        return lo <= hi ? Mathf.Clamp(v, lo, hi) : (lo + hi) * 0.5f;
    }

    void LateUpdate()
    {
        if (target == null) return;

        //moves toward where the camera wants to be
        basePosition = Vector3.Lerp(basePosition, GetDesiredPosition(), smoothSpeed * Time.deltaTime);

        //wobble that fades out
        Vector3 shake = Vector3.zero;
        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.deltaTime;
            float fade = shakeTimer / currentDuration;
            shake = Random.insideUnitCircle * currentMagnitude * fade;
        }

        Vector3 final = basePosition + shake;
        // Don't let a shake peek past the bounds either.
        if (!introActive && hasFloorBounds && cam != null) final = ClampToFloorBounds(final);
        else if (!introActive && clampViewToBounds && cam != null && cam.orthographic) final = ClampToViewBounds(final);
        transform.position = final;
    }
    public void Shake()
    {
        Shake(hitShakeDuration, hitShakeMagnitude);
    }

    public void Shake(float duration, float magnitude)
    {
        currentDuration = duration;
        currentMagnitude = magnitude;
        shakeTimer = duration;
    }
}