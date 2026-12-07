using UnityEngine;

public class JupiterMovement : MonoBehaviour
{
    [SerializeField] float speed = 5f;

    [Header("Bounds (world units)")]
    [SerializeField] float minX = -8f;
    [SerializeField] float maxX = 8f;
    [SerializeField] float minY = -4f;
    [SerializeField] float maxY = 4f;

    Vector2 direction;
    Vector2 halfSize;

    void Start()
    {
        // random angle, avoiding near-horizontal/vertical so it doesn't crawl along one wall
        float angle = Random.Range(20f, 70f);
        float x = Mathf.Cos(angle * Mathf.Deg2Rad) * (Random.value < 0.5f ? -1f : 1f);
        float y = Mathf.Sin(angle * Mathf.Deg2Rad) * (Random.value < 0.5f ? -1f : 1f);
        direction = new Vector2(x, y);

        // half the object's size, so its edge (not its center) touches the wall
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) halfSize = sr.bounds.extents;
    }

    void Update()
    {
        Vector3 pos = transform.position;
        pos += (Vector3)(direction * speed * Time.deltaTime);

        // right / left wall
        if (pos.x + halfSize.x > maxX) { pos.x = maxX - halfSize.x; direction.x = -Mathf.Abs(direction.x); }
        if (pos.x - halfSize.x < minX) { pos.x = minX + halfSize.x; direction.x = Mathf.Abs(direction.x); }

        // top / bottom wall
        if (pos.y + halfSize.y > maxY) { pos.y = maxY - halfSize.y; direction.y = -Mathf.Abs(direction.y); }
        if (pos.y - halfSize.y < minY) { pos.y = minY + halfSize.y; direction.y = Mathf.Abs(direction.y); }

        transform.position = pos;
    }
}