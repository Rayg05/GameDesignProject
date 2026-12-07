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

    Vector3 GetDesiredPosition()
    {
        Vector3 desired = target.position + offset;
        if (clampViewToBounds && cam != null && cam.orthographic) return ClampToViewBounds(desired);
        desired.x = Mathf.Clamp(desired.x, minX, maxX);
        desired.y = Mathf.Clamp(desired.y, minY, maxY);
        return desired;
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
        if (clampViewToBounds && cam != null && cam.orthographic) final = ClampToViewBounds(final);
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