using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public static CameraFollow Instance { get; private set; } //lets other scripts call CameraFollow.Instance.Shake()

    [SerializeField] private Transform target; //target used for player
    [SerializeField] private Vector3 offset = new Vector3(0f, 5f, -5f); //initial offset of camera
    [SerializeField] private float smoothSpeed = 5f; //movement speed of camera
    [SerializeField] private Renderer bounds; 
    [SerializeField] private Renderer topBound; 
    [SerializeField] private bool snapOnStart = true; //start already on the target instead of gliding/zooming to it

    [Header("Hit Shake")]
    [SerializeField] private float hitShakeDuration = 0.2f; //how long the shake lasts
    [SerializeField] private float hitShakeMagnitude = 0.3f; //how far the camera moves at the start of the shake

    private Camera cam;
    private Vector3 basePosition; //where the camera would be without any shake
    private float shakeTimer;
    private float shakeDuration;
    private float shakeMagnitude;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        cam = GetComponent<Camera>();
        basePosition = transform.position;
        if (snapOnStart) SnapToTarget(); 
    }

    public void SnapToTarget()
    {
        if (target == null) return;
        basePosition = GetDesiredPosition(); //jump straight to the target without gliding
        transform.position = basePosition;
    }

    public void Shake()
    {
        Shake(hitShakeDuration, hitShakeMagnitude);
    }

    public void Shake(float duration, float magnitude)
    {
        // if already shaking, keep whichever shake is stronger
        if (shakeTimer > 0f && magnitude < shakeMagnitude * (shakeTimer / shakeDuration)) return;

        shakeDuration = duration;
        shakeMagnitude = magnitude;
        shakeTimer = duration;
    }

    void LateUpdate()
    {
        if (target != null)
            basePosition = Vector3.Lerp(basePosition, GetDesiredPosition(), smoothSpeed * Time.deltaTime); //move the camera

        Vector3 shakeOffset = Vector3.zero;
        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.deltaTime;
            float falloff = Mathf.Clamp01(shakeTimer / shakeDuration); //shake fades out over time
            Vector2 random = Random.insideUnitCircle * shakeMagnitude * falloff;
            shakeOffset = new Vector3(random.x, random.y, 0f);
        }

        transform.position = basePosition + shakeOffset;
    }

    Vector3 GetDesiredPosition()
    {
        Vector3 desiredPosition = target.position + offset; //calculate desired position of camera based on target position and offset
        if (bounds != null) desiredPosition.x = ClampToBounds(desiredPosition); //keep the view inside the bounds
        if (topBound != null) desiredPosition.y = ClampToTop(desiredPosition); //don't look over the top of the wall
        return desiredPosition;
    }

    float ClampToBounds(Vector3 cameraPosition)
    {
        Bounds b = bounds.bounds;

        // half the width the camera can see at the depth of the bounds object
        float halfWidth = HalfViewHeight(b, cameraPosition) * cam.aspect;

        float minX = b.min.x + halfWidth;
        float maxX = b.max.x - halfWidth;
        if (minX > maxX) return b.center.x; // bounds narrower than the view: just center on it

        return Mathf.Clamp(cameraPosition.x, minX, maxX);
    }

    float ClampToTop(Vector3 cameraPosition)
    {
        Bounds b = topBound.bounds;

        // lowest point is still free, only the top of the view is held at the wall's top edge
        float maxY = b.max.y - HalfViewHeight(b, cameraPosition);
        return Mathf.Min(cameraPosition.y, maxY);
    }

    // half the height the camera can see at the depth of the given object
    float HalfViewHeight(Bounds b, Vector3 cameraPosition)
    {
        if (cam.orthographic) return cam.orthographicSize;
        return Mathf.Abs(b.center.z - cameraPosition.z) * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
    }
}