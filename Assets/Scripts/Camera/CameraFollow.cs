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

    Vector3 basePosition;
    float shakeTimer;
    float currentDuration;
    float currentMagnitude;

    void Awake()
    {
        Instance = this;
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
        desired.x = Mathf.Clamp(desired.x, minX, maxX);
        desired.y = Mathf.Clamp(desired.y, minY, maxY);
        return desired;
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

        transform.position = basePosition + shake;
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