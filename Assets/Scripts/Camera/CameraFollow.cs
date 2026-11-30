using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target; //target used for player
    [SerializeField] private Vector3 offset = new Vector3(0f, 5f, -5f); //initial offset of camera
    [SerializeField] private float smoothSpeed = 5f; //movement speed of camera
    [SerializeField] private Renderer bounds; //optional: camera won't show past the left/right edges of this (e.g. the floor)
    [SerializeField] private Renderer topBound; //optional: camera won't show above the top edge of this (e.g. the back wall)
    [SerializeField] private bool snapOnStart = true; //start already on the target instead of gliding/zooming to it
    [SerializeField] private float lookAhead = 4f; //how far the camera leads in the direction the target is facing
    [SerializeField] private float lookAheadSmoothTime = 0.4f; //how quickly the lead swings over when the target turns

    private Camera cam;
    private Vector3 velocity; //used by SmoothDamp
    private float currentLookAhead;
    private float lookAheadVelocity;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (snapOnStart) SnapToTarget(); //skip the intro zoom
    }

    public void SnapToTarget()
    {
        if (target == null) return;
        currentLookAhead = Facing() * lookAhead;
        transform.position = GetDesiredPosition(); //jump straight to the target without gliding
        velocity = Vector3.zero;
    }

    void LateUpdate()
    {
        if (target == null) return; // base case

        // lead the view in the facing direction, easing over when the target turns around
        currentLookAhead = Mathf.SmoothDamp(currentLookAhead, Facing() * lookAhead, ref lookAheadVelocity, lookAheadSmoothTime);

        // SmoothDamp eases in and out (no jitter or sudden starts); smoothSpeed 5 = about 0.2s to catch up
        float smoothTime = 1f / Mathf.Max(smoothSpeed, 0.01f);
        transform.position = Vector3.SmoothDamp(transform.position, GetDesiredPosition(), ref velocity, smoothTime);
    }

    // the player flips by mirroring its x scale
    float Facing()
    {
        return target.lossyScale.x >= 0f ? 1f : -1f;
    }

    Vector3 GetDesiredPosition()
    {
        Vector3 desiredPosition = target.position + offset; //calculate desired position of camera based on target position and offset
        desiredPosition.x += currentLookAhead;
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
