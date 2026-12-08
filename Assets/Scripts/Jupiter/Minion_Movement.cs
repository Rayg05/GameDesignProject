using UnityEngine;

public class Minion_Movement : MonoBehaviour
{
    [SerializeField] float leftX = -75f;
    [SerializeField] float rightX = 75f;
    [SerializeField] float speed = 25f;
    [SerializeField] Transform visual;   // the sprite to spin (child object); leave empty to spin this object

    float targetX;
    float curY;
    float radius;

    void Start()
    {
        curY = transform.position.y;
        if (visual == null) visual = transform;

        SpriteRenderer sr = visual.GetComponentInChildren<SpriteRenderer>();
        radius = sr != null ? sr.bounds.extents.x : 1f;

        // start by heading to whichever edge is farther away
        float x = transform.position.x;
        targetX = Mathf.Abs(x - rightX) > Mathf.Abs(x - leftX) ? rightX : leftX;
    }

    void Update()
    {
        float oldX = transform.position.x;
        float newX = Mathf.MoveTowards(oldX, targetX, speed * Time.deltaTime);
        transform.position = new Vector3(newX, curY, transform.position.z);

        float distance = newX - oldX;
        float degrees = distance / radius * Mathf.Rad2Deg;
        visual.Rotate(0f, 0f, -degrees);   // moving right = clockwise

        if (Mathf.Approximately(newX, targetX))
            targetX = Mathf.Approximately(targetX, rightX) ? leftX : rightX;
    }
}