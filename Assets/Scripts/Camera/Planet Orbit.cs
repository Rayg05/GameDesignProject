using UnityEngine;

public class Orbit : MonoBehaviour
{
    public Transform target; // The object to rotate around
    public Vector3 rotationAxis = Vector3.up; 
    public float speed = 50f;

    void Update()
    {
        if (target != null)
        {
            // Rotates the object around the target's position
            transform.RotateAround(target.position, rotationAxis, speed * Time.deltaTime);
        }
    }
}
